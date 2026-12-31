using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

internal static class SeatPalaceChecks
{
    public static void Run(Balance rules)=>Simulation.CheckPalaceTrials(rules);
}

public sealed partial class Simulation
{
    internal static void CheckPalaceTrials(Balance rules)
    {
        RuralTrial Start(int id,int age=0)
        {
            var g=new RuralTrial(RuralStart(rules,id,age:age));
            var town=g.Sim.VotingTowns(g.N).Single(t=>t.Capital);town.Residents=5;town.Loyalty=65;
            foreach(var c in g.Sim.Trials(g.N))
            {
                c.Happiness=75;c.Age=30;c.Fatigue=0;c.Hunger=0;c.Health=100;c.Wealth=12;
                c.Position=town.Center;c.Household=c.Id;
            }
            g.S.Legitimacy=80;g.S.Trust=75;g.N.Ministry.Approval=70;g.N.Stock[(int)R.Wood]=100;
            g.N.Ministry.Cabinet.Clear();
            return g;
        }
        static void Deny(RuralTrial g,string id)
        {
            var gold=g.N.Treasury;var accounts=g.S.Accounts.ToArray();var materials=g.N.Amount(R.Wood);
            var people=g.Sim.Trials(g.N).Select(c=>(c.Id,c.Health,c.Happiness,c.Wealth)).ToArray();
            g.Need(g.Sim.DecideSeat(0,id)!=null&&g.N.Treasury==gold&&g.N.Amount(R.Wood)==materials&&
                g.S.Accounts.SequenceEqual(accounts)&&g.Sim.Trials(g.N).Select(c=>(c.Id,c.Health,c.Happiness,c.Wealth)).SequenceEqual(people),
                "Rejected action affected people or assets · "+id);
        }
        void Invalid(RuralTrial g,string key,int value)
        {
            int old=g.R(key);g.S.Set(key,value);bool caught=false;
            try{Load(rules,g.Sim.Save());}catch(InvalidDataException){caught=true;}
            g.S.Set(key,old);g.Need(caught,"Malformed register accepted · "+key);
        }
        void Pair(RuralTrial g,Action<RuralTrial> follow)
        {
            var copy=new RuralTrial(Load(rules,g.Sim.Save()));
            follow(g);follow(copy);
            g.Need(g.S.Accounts.SequenceEqual(copy.S.Accounts)&&g.S.Relations.SequenceEqual(copy.S.Relations)&&
                g.S.Log.SequenceEqual(copy.S.Log)&&g.S.Trust==copy.S.Trust&&g.S.Legitimacy==copy.S.Legitimacy&&
                g.N.Stock.SequenceEqual(copy.N.Stock)&&g.N.Treasury==copy.N.Treasury&&
                g.N.Ministry.Cabinet.SequenceEqual(copy.N.Ministry.Cabinet)&&
                g.Sim.State.Settlements.Values.Select(t=>t.Loyalty).SequenceEqual(copy.Sim.State.Settlements.Values.Select(t=>t.Loyalty))&&
                g.Sim.State.Citizens.Values.Select(c=>(c.Health,c.Fatigue,c.Wealth,c.Happiness)).SequenceEqual(
                    copy.Sim.State.Citizens.Values.Select(c=>(c.Health,c.Fatigue,c.Wealth,c.Happiness))),"A live review diverged after reload.");
        }
        static void Sponsor(RuralTrial g)
        {
            g.Act("staff");g.Next();g.Act("patron");g.Next();
        }
        static Citizen Local(RuralTrial g)=>g.Sim.Trials(g.N).First(c=>c.Id!=g.N.Leader!.Citizen);
        static void Academy(RuralTrial g)
        {
            Local(g).Health=72;Local(g).Fatigue=32;
            g.Act("academy");g.Next();
        }
        foreach(var (age,tier) in new[]{(1,1),(5,2),(9,3),(0,3),(11,4),(14,5)})
        {
            var g=Start(16,age);Deny(g,"palaceHearing");Sponsor(g);
            g.Act("palaceHearing");
            g.Need(g.R("palaceTier")==tier&&g.N.Amount(R.Wood)==(tier==3?97:100),"Wrong appointment procedure or timber bill.");
            Invalid(g,"palaceRival",g.R("palaceInc"));
            Pair(g,t=>{
                t.Next();var office=(Portfolio)(t.R("palaceOffice")-1);
                int rival=t.R("palaceRival"),inc=t.R("palaceInc");
                if(tier==4)
                {
                    t.N.Ministry.Approval=30;Deny(t,"palaceReplace");t.Warning();
                    t.N.Ministry.Approval=70;
                }
                if(tier==5)
                {
                    var observer=t.Sim.State.Citizens[t.R("palaceWitness")];
                    observer.Happiness=20;Deny(t,"palaceConfirm");observer.Happiness=75;
                }
                t.Act("palaceTest");t.Next();Deny(t,"palaceTest");
                var old=t.Sim.State.Citizens[inc];
                t.Act("palaceReplace");
                t.Need(t.N.Ministry.Cabinet[office].Citizen==rival&&t.R("client")==rival&&t.R("palaceDue")==0&&
                    t.R("lastLoser")==inc&&t.R("palaceRotations")==1&&old.Happiness<79,"Portfolio or household effects missing.");
                if(t.R("palaceService")>0)
                {
                    t.Need(t.R("palaceService")==5+tier&&t.N.Ministry.Cabinet[office].Loyalty==63,"Accepted mandate missing.");
                    t.Sim.AssignMinister(0,office,0);t.Next();
                    t.Need(t.R("palaceService")==0,"Vacant office kept a mandate.");
                }
                else
                {
                    t.Need(t.R("palaceOverrides")==1&&t.N.Ministry.Cabinet[office].Loyalty==47,"Override escaped opposition.");
                    t.Next();t.Act("petition");t.Warning(false);
                }
            });
            var h=Start(17,age);Deny(h,"pilotRest");Academy(h);
            h.Act("pilotRest");
            h.Need(h.R("pilotTier")==tier&&h.N.Amount(R.Wood)==(tier==3?98:100),"Wrong field protocol or record bill.");
            Invalid(h,"pilotWork",6);
            Pair(h,t=>{
                var resident=t.Sim.State.Citizens[t.R("pilotPerson")];var fellow=t.Sim.State.Citizens[t.R("pilotFellow")];
                var town=t.Sim.State.Settlements[t.R("pilotTown")];
                if(tier==2)town.Loyalty=25;
                else if(tier==4)t.N.Ministry.Approval=35;
                else if(tier==5)t.Sim.State.Citizens[t.R("pilotPeer")].Happiness=20;
                else fellow.Fatigue=90;
                t.Next();t.Warning();Deny(t,"pilotEnact");
                t.Need(resident.Health==72&&resident.Fatigue==32&&t.R("pilotWork")==PilotLength(tier),"Blocked field work counted.");
                town.Loyalty=65;t.N.Ministry.Approval=70;fellow.Fatigue=0;
                if(tier==5)t.Sim.State.Citizens[t.R("pilotPeer")].Happiness=75;
                t.Next(PilotLength(tier));t.Warning(false);
                t.Need(resident.Health>72&&resident.Fatigue<32&&fellow.Fatigue>0,"Observation had no personal effects.");
                t.Act("pilotEnact");t.Warning();
                t.Need(t.R("pilotDays")==6+tier&&t.R("pilotLaw")==1&&t.R("enactedPilots")==1,"National directive missing.");
                t.Next();t.Act("exempt");t.Warning(false);t.Next(5+tier);
                t.Need(t.R("pilotDays")==0&&t.R("pilotLaw")==0,"The directive failed to expire.");
            });
        }
        var dismissed=Start(16);Sponsor(dismissed);dismissed.Act("palaceHearing");
        var seat=(Portfolio)(dismissed.R("palaceOffice")-1);
        dismissed.Sim.AssignMinister(0,seat,0);dismissed.Next();Deny(dismissed,"palaceReplace");
        dismissed.Need(!dismissed.N.Ministry.Cabinet.ContainsKey(seat),"An earlier contest overruled the player's dismissal.");
        var lost=Start(16);Sponsor(lost);lost.Act("palaceHearing");lost.Next(5);
        lost.Need(lost.R("palaceLapses")==1&&lost.R("palaceDue")==0,"Deadlock failed to trigger.");lost.Warning();lost.Act("petition");lost.Warning(false);

        var local=Start(17,5);Academy(local);
        var applicant=Local(local);applicant.Home=0;
        var traveller=local.Sim.Trials(local.N).First(c=>c.Id!=local.N.Leader!.Citizen&&c!=applicant);
        traveller.Home=0;traveller.Wealth=1;
        traveller.Position=local.Sim.VotingTowns(local.N).Single(t=>t.Capital).Center+new Point(60,0);
        local.N.Stock[(int)R.Wood]=0;Deny(local,"pilotHousing");
        local.N.Stock[(int)R.Wood]=100;local.Act("pilotHousing");
        var participant=local.Sim.State.Citizens[local.R("pilotPerson")];
        local.Need(participant==applicant&&participant.Home==0&&participant.Wealth==15&&local.N.Amount(R.Wood)==96&&
            traveller.Wealth==1&&local.R("pilotFellow")!=traveller.Id,"A poorer traveller displaced a viable local recipient or served remotely.");
        local.Next(2);local.Act("pilotLocal");
        local.Need(local.R("localPilots")==1&&local.R("pilotDays")==0&&local.Sim.State.Settlements[local.R("lastPilotTown")].Loyalty==71,
            "Local publication failed to reach the district.");
        var expired=Start(17);Academy(expired);expired.Act("pilotRest");expired.Next(7);
        expired.Need(expired.R("reviewDue")==0&&expired.R("failedPilots")==1,"Missed pilot deadline went unnoticed.");
        expired.Warning();expired.Act("exempt");expired.Warning(false);
        foreach(int id in new[]{16,17})
        {
            var t=Start(id,5);t.N.Computer=true;Local(t).Health=80;
            for(int i=0;i<8;i++){t.Sim.RunDelegation(t.N,t.Sim.SeatOptions(0));t.Next();}
            t.Need(id==16?t.R("palaceRulings")>0:t.R("enactedPilots")+t.R("localPilots")>0,"Delegation missed a viable case.");
        }
        Console.WriteLine("Palace contests and field trials · Timeless and five tiers, paired saves, withdrawal, costs, directives, deadlines and delegation.");
    }
}
