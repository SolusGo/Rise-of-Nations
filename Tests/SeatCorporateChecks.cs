using Sovereign.Core;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void CheckCorporate(Balance rules)
    {
        static void Assert(bool ok,string why)
        {
            if(!ok)throw new InvalidOperationException("Corporate register · "+why);
        }
        var profiles=rules.Nations.CampaignProfiles(3,42);
        profiles[0]=profiles[0] with { Government=Government.CorporateDictatorship, Traits=[] };
        var sim=New(rules,42,profiles,new WorldSettings());
        var nation=sim.State.Nations[0];
        var seat=nation.Seat;
        nation.SetTreasury(0);
        Assert(sim.DecideSeat(0,"concession")!=null && seat.Read("licences")==0,"unfunded title");
        nation.SetTreasury(500);
        Assert(sim.DecideSeat(0,"concession")==null && nation.Treasury==494,"concession price");
        int id=seat.Read("site0"),owner=seat.Read("holder0");
        Assert(id>0 && sim.CouncilVoters(0).Single().Id==owner && owner!=nation.Leader!.Citizen,"shareholder franchise");
        Assert(sim.DecideSeat(0,"trustees")!=null && nation.Treasury==494,"second decision");
        sim=Load(rules,sim.Save());
        nation=sim.State.Nations[0];seat=nation.Seat;
        var plant=sim.State.Buildings[id];
        Assert(sim.CouncilVoters(0).Single().Id==owner,"lost shareholder");
        // Drive the actual day transition and check a live board decision at each end.
        void Tomorrow()
        {
            int target=sim.Day+1;
            for(int i=0;i<rules.TickRate*rules.SecondsPerDay*2 && seat.Reviewed<target;i++)sim.Advance();
            Assert(seat.Reviewed==target,"daily review");
        }
        Tomorrow();
        Assert(sim.DecideSeat(0,"trustees")==null && sim.CouncilVoters(0).Count()==2,"worker representation");
        var delegates=sim.CouncilVoters(0).Select(p=>p.Id).ToHashSet();
        var pool=sim.State.Citizens.Values.Where(p=>CanServe(p,0)).ToArray();
        var (winner,_)=sim.ChooseLeader(nation,SuccessionMode.CorporateBoard,nation.Leader,2,pool,pool);
        Assert(delegates.Contains(winner.Id) && nation.Elections![^1].Turnout==2,"corporate ballot");
        var health=plant.Health;
        plant.Health=0;
        Assert(sim.CouncilVoters(0).Single().Id==nation.Leader!.Citizen,"inactive site still votes");
        plant.Health=health;
        Assert(sim.CouncilVoters(0).Count()==2,"resumed site");
        seat.Set("opposition",11);
        Tomorrow();
        Assert(sim.SeatOptions(0).Crisis!=null && sim.Policy(0).Adjustment(NationEffect.Industry)<0,"strike");
        Assert(sim.DecideSeat(0,"arbitrate")==null && sim.SeatOptions(0).Crisis==null,"arbitration failed");
        var corrupt=Load(rules,sim.Save());
        corrupt.State.Nations[0].Seat.Set("trust0",owner);
        try{Load(rules,corrupt.Save());throw new InvalidOperationException("Duplicate shareholder accepted.");}
        catch(InvalidDataException){}
        plant.Nation=1;
        sim.CorporateDay(nation);
        Assert(seat.Read("site0")==0 && sim.CouncilVoters(0).Single().Id==nation.Leader!.Citizen,"foreign title survived loss");
        foreach(int age in new[]{0,1,4,7,10,13,16})
        {
            var g=new RuralTrial(RuralStart(rules,66,age:age));
            var hall=g.Sim.State.Buildings.Values.First(b=>b.Nation==0 && b.Kind==BuildingKind.TownHall);
            if(!g.Sim.SiteOperational(hall))
            {
                var teacher=g.Sim.AddCitizen(0,hall.Position,32);
                teacher.Workplace=hall.Id;teacher.Activity=Activity.Working;
                g.Sim.CountWorker(teacher);
            }
            foreach(var person in g.Sim.Trials(g.N))person.Wealth=30;
            g.Act("concession");g.Next();
            int plantId=g.R("site0"),seller=g.R("holder0");
            g.Act("trustees");g.Next();
            int trustee=g.R("trust0");
            foreach(var person in g.Sim.Trials(g.N))person.Happiness=75;
            g.Sim.State.Citizens[seller].Happiness=30;
            string bid="tender-"+plantId;
            Assert(g.Sim.DecisionAdvice(0,g.Sim.SeatOptions(0)).Action==g.Sim.SeatOptions(0).Choices.First(o=>o.Id==bid).Name,"successor not recommended");
            double budget=g.N.Treasury;
            g.Act(bid);
            int buyer=g.R("bidder"),cash=g.R("bidCash");
            Assert(cash==2+g.Sim.RegisterLimit(0) && g.Sim.State.Citizens[buyer].Wealth==30-cash &&
                g.N.Treasury==budget-2 && g.R("holder0")==seller,"deposit, filing fee or premature voting rights");
            Assert(g.Sim.NationalBulletins(false).Any(x=>x.Title=="Concession hearing" && !x.Urgent && x.Deadline==g.Sim.Day+2),
                "committed hearing was hidden with suggestions");
            string copy=g.Sim.Save();
            RuralTrial Reload()=>new(Load(rules,copy));
            var paired=Reload();
            foreach(var game in new[]{g,paired})
            {
                game.Next();
                game.Sim.SetDecisionControl(0,DecisionControl.Delegated);
                game.Sim.RunDelegation(game.N,game.Sim.SeatOptions(0));
                game.Need(game.R("holder0")==buyer && game.R("transfers")==1 && game.R("bidder")==0 &&
                    game.R("trust0")==trustee && game.Sim.State.Citizens[seller].Wealth==30+cash &&
                    game.Sim.State.Citizens[trustee].Wealth==32 && game.N.Treasury==budget-4 &&
                    game.Sim.CouncilVoters(0).Select(c=>c.Id).ToHashSet().SetEquals(new[]{buyer,trustee}),
                    "delegated purchase, trust vote or settlement failed");
                game.Validate();
            }
            Assert(g.S.Accounts.SequenceEqual(paired.S.Accounts)&&g.S.Log.SequenceEqual(paired.S.Log),"tender replay");
            void Refunded(RuralTrial game)
            {
                game.Need(game.R("bidder")==0 && game.Sim.State.Citizens[buyer].Wealth==30 &&
                    game.N.Treasury==budget-2,"lost or duplicated deposit");
            }
            var settlement=Reload();settlement.Next();settlement.S.Set("opposition",6);
            settlement.Act("worker-option");
            settlement.Need(settlement.R("holder0")==seller&&settlement.R("trust0")==trustee&&settlement.R("opposition")==2&&
                settlement.R("bidSlot")==0&&settlement.Sim.State.Citizens[buyer].Wealth==30&&settlement.Sim.State.Citizens[trustee].Wealth==34&&
                settlement.N.Treasury==budget-6,"Settlement moved the vote or lost the deposit.");
            var takeover=Reload();takeover.Next();takeover.S.Set("opposition",5);
            Assert(takeover.Sim.NationalBulletins(false).Any(x=>x.Title=="Concession hearing" && x.Urgent && x.Timing(takeover.Sim.Day)=="Tomorrow"),"hearing did not escalate");
            Assert(takeover.Sim.DecideSeat(0,"ratify-bid")!=null,"worker objection bypassed");
            int trust=takeover.S.Trust;
            takeover.Act("impose-bid");
            Assert(!takeover.Sim.NationalBulletins().Any(x=>x.Title=="Concession hearing"),"settled sale still pending");
            Assert(takeover.S.Trust==trust-8 && takeover.R("opposition")==11 && takeover.R("holder0")==buyer &&
                takeover.R("trust0")==trustee && takeover.Sim.SeatOptions(0).Crisis!=null,"forced sale ignored labour or votes");
            takeover.Next();takeover.Act("arbitrate");takeover.Warning(false);
            var expired=Reload();expired.Next(3);Refunded(expired);
            var changed=Reload();changed.N.Leader=changed.N.Leader! with{Sequence=changed.N.Leader.Sequence+1};changed.Next();Refunded(changed);
            var vacant=Reload();vacant.N.Leader=null;vacant.Next();Refunded(vacant);
            var lost=Reload();lost.Sim.State.Buildings[plantId].Nation=1;lost.Next();Refunded(lost);
            Assert(lost.R("site0")==0,"foreign site retained a vote");
            var dissolved=Reload();dissolved.Next();dissolved.Act("dissolve0");Refunded(dissolved);
            var withdrawn=Reload();withdrawn.Next();withdrawn.Act("cancel-bid");withdrawn.Next(3);Refunded(withdrawn);
            var reform=Reload();reform.N.Ministry.Approval=90;
            Assert(reform.Sim.AdoptCharter(0,Government.Parliamentary)==null && reform.S.Number!=66 &&
                reform.N.Treasury==budget-2-TransitionGold && reform.Sim.State.Citizens[buyer].Wealth==30 &&
                reform.R("bidCash")==0,"charter failed to wind up the pending sale");
            var invalid=Reload();invalid.S.Set("bidder",trustee);
            try{Load(rules,invalid.Sim.Save());throw new InvalidOperationException("Conflicted industrial bid accepted.");}
            catch(InvalidDataException){}
        }
        Console.WriteLine("Corporate tenders, votes, contested transfer, refunds, reform, replay, labour recovery and delegated settlement across five Age bands and Timeless.");
        Console.WriteLine("Corporate ownership, motion electorate, worker trustees, leadership ballot, suspension, strike, arbitration, transfer and invalid duplicate checked.");
    }
}
