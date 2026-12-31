using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void DefenceDepth(Balance rules)
    {
        static Settlement District(RuralTrial g)
        {
            var other=new Settlement{Id=g.Sim.State.NextSettlementId++,Name="Upper village",Center=g.N.Capital+new Point(48,0),Nation=0,Residents=3,Loyalty=31};
            g.Sim.State.Settlements.Add(other.Id,other);return other;
        }
        static void Treaty(RuralTrial g,TreatyKind kind)
        {
            var (accord,reason)=g.Sim.ProposeTreaty(0,1,kind,16);
            g.Need(accord!=null&&g.Sim.AnswerTreaty(1,accord.Id,true)==null,"No agreed treaty "+kind+" "+reason);
        }
        ArmedPair(rules,179,"charter",g=>{
            var rank=ArmedRanks(g,4);g.Sim.FormCompany(0,[rank[0].Id,rank[1].Id],"First");
            g.Sim.FormCompany(0,[rank[2].Id,rank[3].Id],"Second");
            g.Next();g.Act("exercise");g.Next();g.Act("clinic");
            g.Need(g.R("strain")==0&&g.R("wins")==0&&g.R("clinics")==1&&rank.Count(c=>c.Experience>0)==3,
                "The defending officers did not instruct two junior ranks.");
        });
        ArmedPair(rules,180,"breed",g=>{
            var pen=g.Build(B.Pasture);
            var worker=g.Sim.Trials(g.N).First(c=>c.Id!=g.N.Leader!.Citizen);
            worker.Workplace=pen.Id;worker.Activity=Activity.Working;g.Sim.RefreshAssignments();
            var herd=new Herd{Nation=0,Species=StockKind.Horses,Adults=3,Protected=2,Health=.70f,Pasture=.8f};
            g.Sim.Food.Herds[pen.Id]=herd;g.Next();g.Act("holdStud");
            var rider=ArmedRanks(g,1,UnitKind.Scout)[0];rider.Position=pen.Position;rider.Field!.Dismounted=true;rider.Field.Horse=0;
            g.Next();g.Need(g.R("rested")==1&&herd.Health>.71f&&g.Sim.DecideSeat(0,"remount")!=null,
                "The breeding reserve was available to the remount service.");
            g.Act("releaseStud");g.Next();g.Act("remount");
            g.Need(herd.Adults==2&&rider.Field.Horse==100&&rider.Field.Dismounted,"Remount ignored protected stock or overwrote stance.");
        });
        ArmedPair(rules,181,"tables",g=>{
            var ranks=ArmedRanks(g,4);var a=ranks[0];var b=ranks[1];var c=ranks[2];var d=ranks[3];
            foreach(var gun in new[]{a,c}){gun.Unit=UnitKind.Archer;gun.Kit=new(){Equipped="field-cannons",LastMove=-1000};}
            foreach(var member in ranks){member.Field!.Wing=1;member.Field.UnderOrders=true;}
            g.Sim.FieldArmy.Wings[1]=new(){Id=1,Nation=0,Members=[a.Id,b.Id,c.Id,d.Id]};
            b.Position=a.Position;d.Position=c.Position=a.Position+new Point(1,0);
            g.Sim.RefreshPeople();g.N.Stock[(int)R.Iron]=2;
            g.Next();g.Act("drill");g.Next();g.Act("loading");
            g.Need(g.N.Amount(R.Iron)==1&&g.R("specialist")>0&&g.R("lessons")==1,"The assistant qualified without an iron fitting.");
            g.Next();g.Act("tables");g.Next();g.Act("battery");g.Next();
            g.Need(g.R("days")==3,"A coordinated pair with distinct loaders dispersed.");
            d.Position=g.N.Capital+new Point(48,0);g.Sim.RefreshPeople();g.Next();
            g.Need(g.R("days")==0,"A single loader operated two guns.");
        });
        ArmedPair(rules,182,"liaison",g=>{
            var other=District(g);Treaty(g,TreatyKind.DefensiveAlliance);
            var ranks=ArmedRanks(g,2);ranks[0].Position=g.N.Capital;ranks[1].Position=other.Center;
            g.Sim.RefreshPeople();g.Next();g.Act("coordinate");g.Next();
            g.Act("auxiliary");g.Need(g.R("jointWatches")==1&&g.R("served")==1&&other.Loyalty==37,"Extended defence stole attendance.");
            g.Next(2);g.Need(g.R("missions")==1,"First district never completed its watch.");
        });
        ArmedPair(rules,183,"contract",g=>{
            var rank=ArmedRanks(g,1)[0];g.Sim.FormCompany(0,[rank.Id],"Arms service");
            rank.EquipmentWear=65;g.N.Production[(int)R.Wood]=6;g.N.Stock[(int)R.Iron]=1;g.Next();
            g.Act("deliver");g.Next();g.Act("refit");
            g.Need(g.R("kits")==1&&g.R("issued")==0&&g.N.Amount(R.Iron)==0&&rank.EquipmentWear==25,"Kits or iron duplicated on repair.");
        });
        var shifts=new RuralTrial(RuralStart(rules,183,age:1));
        shifts.N.Production[(int)R.Wood]=.75f;
        shifts.Need(shifts.Sim.SeatOptions(0).Choices.Single(x=>x.Id=="contract").Priority==0,
            "Unattainable quota recommended.");
        shifts.N.Production[(int)R.Wood]=1.5f;
        shifts.Need(shifts.Sim.SeatOptions(0).Choices.Single(x=>x.Id=="contract").Priority>0,
            "Achievable production ignored.");
        shifts.Act("contract");shifts.Next();
        shifts.Need(shifts.R("made")==1&&shifts.R("partMade")==500,"Fractional output discarded.");
        var restored=new RuralTrial(Load(rules,shifts.Sim.Save()));
        foreach(var g in new[]{shifts,restored})
        {
            g.N.Production[(int)R.Wood]=1.125f;
            g.Next(2);
            int authority=g.S.Legitimacy;
            g.Act("extend-shift");
            g.Need(g.R("days")==4&&g.S.Legitimacy==authority-3&&g.R("partMade")==750,"Extension fabricated output.");
            var offer=g.Sim.NationalBulletins(false).Single(b=>b.Title=="Ordnance delivery");
            g.Need(offer.Deadline==g.Sim.Day+3&&offer.Group==BulletinGroup.Petition,"Extension reminder drifted.");
            g.Next();
            g.Need(g.Sim.DecideSeat(0,"extend-shift")!=null&&g.Sim.DecideSeat(0,"deliver")!=null,"Unfinished or repeated delivery.");
            g.Next();
            float timber=g.N.Amount(R.Wood);
            g.Need(g.Sim.DecideSeat(0,"extend-shift")!=null,"Second extension.");
            g.Act("deliver");
            g.Need(!g.Sim.NationalBulletins(false).Any(b=>b.Title=="Ordnance delivery"),"Closed shipment still due.");
            g.Need(g.R("filled")==1&&g.R("kits")==3&&g.R("overtime")==0&&g.R("partMade")==0&&
                g.N.Amount(R.Wood)==timber-6,"Final shipment did not conserve stocks.");
        }
        shifts.Need(shifts.Sim.Save()==restored.Sim.Save(),"Resumed supply contract diverged.");
        ArmedPair(rules,184,"academy",g=>{
            var employee=ArmedRanks(g,1)[0];g.Next();g.Act("post");double balance=employee.Wealth;
            g.N.SetTreasury(g.S.Reserve);g.Next();g.Act("freeze");g.Next(2);
            g.Need(g.R("arrears")==2&&g.R("frozen")==1,"Frozen post accrued wages.");
            g.N.SetTreasury(g.S.Reserve+4);g.Act("partPay");g.Next();g.Act("arrears");g.Next();
            g.Need(Math.Abs(employee.Wealth-balance-4)<.0001&&g.R("paid")==1&&g.N.Treasury==g.S.Reserve&&g.R("frozen")==0,
                $"Deferred wages did not reconcile. Wallet {employee.Wealth-balance}, paid {g.R("paid")}, funds {g.N.Treasury}/{g.S.Reserve}.");
        });
        ArmedPair(rules,185,"network",g=>{
            var town=g.Sim.State.Settlements[g.R("district")];town.Residents=5;
            g.Need(g.Sim.DeclareWar(1,0,"District dispute")==null,"Unable to stage an occupied district.");
            town.OccupyingNation=1;town.OccupationDays=3;g.Next();
            double money=g.Sim.Trials(g.N).Sum(c=>(double)c.Wealth),cash=g.N.Treasury;
            g.Act("relief");
            g.Need(Math.Abs(g.Sim.Trials(g.N).Sum(c=>(double)c.Wealth)-money-2)<.0001&&g.N.Treasury==cash-2&&g.R("aid")==0&&g.R("held")==1,
                "Occupied household payment did not debit the grant and treasury.");
        });
        ArmedPair(rules,186,"admiralty",g=>{
            var crew=g.Sim.Trials(g.N).Where(c=>c.Id!=g.N.Leader!.Citizen).Take(2).ToArray();
            var ship=new Vessel{Id=g.Sim.State.NextId++,Nation=0,Kind=VesselKind.Warship,Health=90,Crew=crew.Select(c=>c.Id).ToArray(),Patrolling=true};
            foreach(var c in crew)c.Embarked=ship.Id;
            g.Sim.State.Vessels.Add(ship.Id,ship);
            g.Next();g.Act("flag-"+ship.Id);g.Next(2);g.Act("mate");
            int mate=g.R("mate");g.Sim.State.Citizens[g.R("captain")].Embarked=0;ship.Crew=[mate];g.Next();
            g.Need(g.R("captain")==mate&&g.R("seaDays")==1&&ship.Patrolling&&g.R("successions")==1,"Flag transfer copied past sea credit or stopped patrol.");
        });
        ArmedPair(rules,187,"scarcity",g=>{
            var home=g.Sim.State.Settlements[g.R("area0")];var next=District(g);
            g.Next();g.Act("scarcity");g.Next();g.Act("first-"+home.Id);
            home.Loyalty=50;g.S.Set("reserves",1);g.N.MealCoverage=.6f;g.Next();
            g.Need(home.Loyalty==54&&next.Loyalty==31&&g.R("responses")==1&&g.R("strain")==1,"Priority theatre bypassed or supply duplicated.");
        });
        ArmedPair(rules,188,"insignia",g=>{
            var ranks=ArmedRanks(g,2);ranks[0].Experience=25;g.Next();g.Act("investiture");g.Next(2);
            ranks[0].Position=g.N.Capital+new Point(42,0);g.Sim.RefreshPeople();g.Act("substitute");
            g.Need(g.R("guard")==ranks[1].Id&&g.R("watches")==1&&g.R("insignia")==0,"Replacement kept too many watches.");
            g.Next(2);g.Need(g.R("honours")==1&&ranks[1].Experience>0,"Successor did not earn the watch.");
        });
        ArmedPair(rules,189,"liaison",g=>{
            Treaty(g,TreatyKind.DefensiveAlliance);Treaty(g,TreatyKind.MilitaryAccess);
            var troops=ArmedRanks(g,2);g.Next();g.Act("mandate");
            var host=g.Sim.State.Settlements[g.R("region")];
            foreach(var c in troops)c.Position=host.Center;
            troops[0].Health=45;troops[1].Health=100;g.Sim.RefreshPeople();g.Next();
            g.Act("outreach");g.Need(troops[0].Health>45&&g.R("outreach")==1&&g.R("served")==1,"Peacekeeping aid counted as a second review.");
            g.Sim.State.Treaties.Values.First(t=>t.Kind==TreatyKind.MilitaryAccess).Ended=g.Sim.Day;g.Next();
            g.Need(g.R("days")==0&&g.R("missions")==0&&g.Sim.DecideSeat(0,"outreach")!=null,"Aid continued after the host withdrew access.");
        });
        ArmedPair(rules,190,"shelter",g=>{
            var receiving=District(g);var home=g.Build(B.House);home.Settlement=receiving.Id;
            g.Next();float wood=g.N.Amount(R.Wood);g.Act("haven");
            g.Need(g.R("haven")==home.Id&&g.N.Amount(R.Wood)==wood-2,"Reception house lacked a physical host or timber.");
            g.N.SeatLostDay=g.Sim.Day;g.Next();
            g.Need(g.R("refugeDays")==1&&receiving.Loyalty==33&&g.R("evacuated")==0,"Empty-bed review manufactured a journey.");
            home.Health=0;g.Next();g.Need(g.R("haven")==0,"Destroyed house retained its reception service.");
        });
        var invalid=ArmedStart(rules,187);
        invalid.S.Set("priority",42);
        bool blocked=false;
        try{Load(rules,invalid.Sim.Save());}catch(InvalidDataException){blocked=true;}
        invalid.Need(blocked,"A non-existent theatre retained reserve priority.");
        ArmedAgeReviews(rules,179,190);
        Console.WriteLine("Defence · 12 paired continuations, treaties, contested relief, payroll, crew continuity, 60 Age openings.");
    }
}
