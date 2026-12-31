using E=Sovereign.Core.NationEffect;
using R=Sovereign.Core.Resource;

namespace Sovereign.Core;

internal static class SeatPrerogativeChecks
{
    public static void Run(Balance rules)=>Simulation.CheckPrerogative(rules);
}

public sealed partial class Simulation
{
    internal static void CheckPrerogative(Balance rules)
    {
        RuralTrial Start(int number,int age=0)
        {
            var g=new RuralTrial(RuralStart(rules,number,age:age));
            foreach(var person in g.Sim.Trials(g.N))
            {
                person.Household=person.Id;person.Happiness=75;person.Fatigue=0;person.Health=95;
                person.Age=32;person.Hunger=0;person.Wealth=4;person.Reserved=false;
            }
            g.S.Legitimacy=g.S.Trust=g.N.Ministry.Approval=80;
            g.N.Stock[(int)R.Wood]=24;g.N.Stock[(int)R.Food]=75;
            return g;
        }
        RuralTrial Copy(RuralTrial g)=>new(Load(rules,g.Sim.Save()));
        static void Play(RuralTrial g,params string[] orders)
        {
            foreach(string id in orders){g.Act(id);g.Next();}
        }
        static void Reject(RuralTrial g,string id)
        {
            var before=g.S.Accounts.ToArray();int day=g.S.Acted;double gold=g.N.Treasury;
            var stock=(float[])g.N.Stock.Clone();
            g.Need(g.Sim.DecideSeat(0,id)!=null&&g.N.Treasury==gold&&day==g.S.Acted&&
                g.S.Accounts.SequenceEqual(before)&&g.N.Stock.SequenceEqual(stock),"Rejected order changed accounts · "+id);
        }
        static void Until(RuralTrial g,string key,int extra=0)
        {
            int duration=g.R(key)+extra-g.Sim.Day;
            g.Need(duration>=0&&duration<=12,"Invalid deadline · "+key);g.Next(duration);
        }
        static void Equal(RuralTrial a,RuralTrial b)
        {
            a.Need(a.N.Treasury==b.N.Treasury&&a.N.Stock.SequenceEqual(b.N.Stock)&&a.S.Trust==b.S.Trust&&
                a.S.Legitimacy==b.S.Legitimacy&&a.S.Accounts.SequenceEqual(b.S.Accounts)&&a.S.Log.SequenceEqual(b.S.Log)&&
                a.Sim.State.Citizens.Values.Select(c=>(c.Id,c.Wealth,c.Happiness,c.Fatigue)).SequenceEqual(
                b.Sim.State.Citizens.Values.Select(c=>(c.Id,c.Wealth,c.Happiness,c.Fatigue))),"Prerogative replay diverged.");
        }
        static Citizen Person(RuralTrial g,string key)=>g.Sim.State.Citizens[g.R(key)];
        static Building Hall(RuralTrial g)=>g.Sim.State.Buildings.Values.First(b=>b.Nation==0&&b.Kind==BuildingKind.TownHall);
        static void Invalid(RuralTrial g)
        {
            bool caught=false;try{g.Validate();}catch(InvalidDataException){caught=true;}
            g.Need(caught,"Impossible court ledger passed validation.");
        }
        int stage=0;
        foreach(int age in new[]{1,5,8,11,14})
        {
            var bill=Start(5,age);
            int threshold=56-3*stage;
            bill.N.Ministry.Approval=bill.S.Trust=bill.S.Legitimacy=threshold-8;
            bill.Sim.SetTax(0,.2f);
            float oldRate=bill.Sim.Policy(0).Adjustment(E.CivicBuilding);
            Play(bill,"table");Reject(bill,"assent");Play(bill,"ceiling");Reject(bill,"purse");
            bill.Need(bill.N.Tax==.2f,"An unratified clause changed tax.");
            var saved=Copy(bill);
            foreach(var g in new[]{bill,saved})
            {
                g.Act("assent");g.Need(g.N.Tax==.12f&&g.R("floorScore")==threshold+2&&
                    Math.Abs(g.Sim.Policy(0).Adjustment(E.CivicBuilding)-oldRate-.10f)<.001f,"No conditional supply or age floor.");
                Until(g,"supply");
                g.Need(g.R("undertakings")==1&&g.R("supply")==0&&g.R("rider")==0&&
                    Math.Abs(g.Sim.Policy(0).Adjustment(E.CivicBuilding)-oldRate)<.001f,"Tax guarantee failed to end.");
            }
            Equal(bill,saved);

            var edict=Start(6,age);var hall=Hall(edict);
            hall.Health=edict.Sim.MaxStructureHealth(hall)-12;
            float health=hall.Health,construction=edict.Sim.Policy(0).Adjustment(E.Construction);
            edict.Act("edict1");
            edict.Need(edict.R("expires")==edict.Sim.Day+3+stage&&
                Math.Abs(edict.Sim.Policy(0).Adjustment(E.Construction)-construction-.18f)<.001f,"Wrong order term or effect.");
            edict.Next();var continuation=Copy(edict);
            foreach(var g in new[]{edict,continuation})
            {
                g.N.Stock[(int)R.Wood]=2;Reject(g,"dispatch");g.N.Stock[(int)R.Wood]=3;
                Play(g,"dispatch");Reject(g,"dispatch");
                g.Need(Hall(g).Health==health+12&&g.N.Amount(R.Wood)==0&&g.R("detail")==1&&
                    Person(g,"foreman").Fatigue==12&&g.R("opposition")==4,"Repairs ignored cap, timber, worker or opposition.");
                float food=g.N.Amount(R.Food);g.Act("wages");
                g.Need(g.N.Amount(R.Food)==food-2&&g.R("opposition")==2,"Workforce payment ignored supplies.");
                Until(g,"expires");g.Need(g.R("fulfilled")==1&&g.R("edict")==0&&
                    Math.Abs(g.Sim.Policy(0).Adjustment(E.Construction)-construction)<.001f,"Order outlived its term.");
                g.Act("edict2");g.Next();g.Act("cadre");
                g.Need(g.R("opposition")==6&&g.R("petitionDue")==g.Sim.Day+2+stage,"Wrong petition deadline.");
            }
            Equal(edict,continuation);stage++;
        }

        var grant=Start(5);Play(grant,"table","purse","assent");
        int first=grant.R("grantee1"),second=grant.R("grantee2");
        grant.Need(first!=second&&grant.N.Treasury==491&&grant.R("supplyFund")==4,"A grant failed to reserve exactly four gold.");
        Play(grant,"disburse");var copy=Copy(grant);var expired=Copy(grant);var reform=Copy(grant);
        foreach(var g in new[]{grant,copy})
        {
            Play(g,"disburse");Reject(g,"disburse");
            g.Need(g.Sim.State.Citizens[first].Wealth==6&&g.Sim.State.Citizens[second].Wealth==6&&
                g.N.Treasury==491&&g.R("supplyFund")==0&&g.R("grants")==2,"Duplicate or unbalanced grants.");
            Until(g,"supply");g.Need(g.R("undertakings")==1,"No record of completed household grants.");
        }
        Equal(grant,copy);
        Until(expired,"supply");expired.Warning();
        expired.Need(expired.N.Treasury==493&&expired.R("supplyFund")==0&&expired.R("refusal")==1,"Lapse refunded a paid grant.");
        Play(expired,"confidence");expired.Warning(false);expired.Need(expired.N.Treasury==493,"Recovered twice.");
        reform.Need(reform.Sim.AdoptCharter(0,Government.AbsoluteMonarchy)==null&&reform.N.Treasury==493-TransitionGold&&
            reform.Sim.State.Citizens[first].Wealth==6&&reform.R("supplyFund")==0,"Charter transfer lost or duplicated the fund.");

        var replacement=Start(5);Play(replacement,"table","purse","assent");int dead=replacement.R("grantee1");
        replacement.Sim.State.Citizens[dead].Health=0;Reject(replacement,"disburse");
        Play(replacement,"reassign","disburse","disburse");
        replacement.Need(replacement.R("grantee1")!=dead&&replacement.R("grants")==2&&
            replacement.Sim.State.Citizens[dead].Wealth==4,"A stale grantee received a payment.");

        var veto=Start(5);Play(veto,"reserve","table","purse","veto");
        veto.Need(veto.N.Treasury==497&&veto.R("powers")==0&&veto.R("supplyFund")==0&&
            veto.R("vetoes")==1&&veto.R("assents")==0,"Veto retained a rider or counted as assent.");
        var breach=Start(5);Play(breach,"table","ceiling","assent");
        breach.Sim.SetTax(0,.2f);breach.Next();breach.Warning();
        breach.Need(breach.R("supply")==0&&breach.R("defeats")==1&&breach.R("undertakings")==0,"A violated ceiling kept supply.");
        var handover=Start(5);Play(handover,"table","bench");
        handover.Need(handover.Sim.RetireLeader(0)==null,"No transfer for the Commons.");
        Reject(handover,"assent");Play(handover,"carry");Reject(handover,"carry");handover.Act("assent");
        handover.Need(handover.R("assents")==1&&handover.R("bench")==0,"An old signature carried into the new bill.");

        var drill=Start(6);Play(drill,"edict2");
        var soldier=drill.Sim.Trials(drill.N).First(c=>c.Id!=drill.N.Leader?.Citizen&&c.Id!=drill.R("foreman"));
        soldier.Unit=UnitKind.Infantry;soldier.Field=new(){Drill=19};float pantry=drill.N.Amount(R.Food);
        Play(drill,"muster");Reject(drill,"muster");Reject(drill,"cadre");
        drill.Need(soldier.Field.Drill==20&&soldier.Fatigue==10&&drill.N.Amount(R.Food)==pantry-1,
            "A field inspection bypassed the drill cap or supplies.");
        Play(drill,"suspend");drill.Need(drill.R("fulfilled")==0&&drill.R("opposition")==2,"A revoked decree earned honours.");

        var unrest=Start(6);unrest.Act("edict1");Until(unrest,"expires");unrest.Act("edict2");unrest.Warning();
        var hearing=Copy(unrest);var late=Copy(unrest);var delayed=Copy(unrest);
        hearing.Next();int elector=hearing.R("petitionName");double funds=hearing.N.Treasury;
        float priorHappiness=hearing.Sim.State.Citizens[elector].Happiness;
        hearing.Act("memorial");hearing.Warning(false);
        hearing.Need(hearing.N.Treasury==funds-3&&hearing.Sim.State.Citizens[elector].Wealth==7&&hearing.R("opposition")==2&&
            hearing.R("edict")==2,"Hearing did not redress the petitioner or preserve the order.");
        foreach(var g in new[]{late,delayed})
        {
            Until(g,"petitionDue");g.Need(g.R("resistance")==0,"The final petition day was skipped.");
            g.Next();g.Warning();
            g.Need(g.R("resistance")==1&&g.R("fulfilled")==1&&g.R("lapsed")==1&&
                g.Sim.State.Citizens[elector].Happiness==priorHappiness-5,"The court honoured an order refused by its subjects.");
            g.Act("amnesty");g.Warning(false);g.Need(g.R("opposition")==0&&g.R("resistance")==0,"Amnesty failed.");
        }
        Equal(late,delayed);
        var succession=Start(6);Play(succession,"edict1","wages");
        succession.Need(succession.Sim.RetireLeader(0)==null,"No transfer for the seal.");
        succession.Next();succession.Warning();Reject(succession,"dispatch");succession.Act("seal");
        succession.Next();Reject(succession,"wages");Until(succession,"expires");
        succession.Need(succession.R("confirmed")==1&&succession.R("fulfilled")==1,"A confirmed order was lost.");

        var archived=Start(5);Play(archived,"table");archived.S.Accounts.Remove("billTerm");archived=Copy(archived);
        archived.Act("assent");archived.Need(archived.R("assents")==1,"An ordinary historic bill could not pass.");
        var legacy=Start(6);legacy.S.Set("opposition",6);legacy=Copy(legacy);legacy.Next();
        legacy.Need(legacy.R("petitionDue")>legacy.Sim.Day,"Old opposition had no opportunity for redress.");
        var bad=Start(5);bad.S.Set("supplyFund",4);Invalid(bad);
        var impossible=Start(6);impossible.S.Set("target",17);Invalid(impossible);

        foreach(int number in new[]{5,6})
        {
            var ai=Start(number);ai.N.Computer=true;
            for(int day=0;day<48;day++){ai.Next();ai.Sim.RunDelegation(ai.N,ai.Sim.SeatOptions(0));ai.Validate();}
            ai.Need(ai.N.Treasury>=ai.S.Reserve&&(number==5?
                ai.R("rights")==3&&ai.R("powers")==1&&ai.R("assents")>0&&ai.R("defeats")==0:
                ai.R("issued")==4&&ai.R("fulfilled")==4&&ai.R("opposition")==0&&ai.R("refusals")==0),
                $"Delegation stalled · powers {ai.R("powers")}, assents {ai.R("assents")}, orders {ai.R("issued")}/{ai.R("fulfilled")}, opposition {ai.R("opposition")}.");
        }
        Console.WriteLine("Prerogatives · five Ages, floor bargains, reconciled grants, succession, field drill, repairs, remonstrance, recovery, AI and replay.");
    }
}
