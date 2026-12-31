using Sovereign.Core;

internal static class SeatAttentionChecks
{
    private static void Need(bool condition,string why)
    {
        if(!condition)throw new InvalidOperationException(why);
    }
    public static void Run(Balance rules)
    {
        var profiles=rules.Nations.CampaignProfiles(3,42);
        profiles[0]=profiles[0] with {Government=Government.Monarchy,Traits=[]};
        foreach(bool local in new[]{false,true})
        {
            var sim=Simulation.New(rules,42,profiles,new WorldSettings(LocalStores:local,Diplomacy:true,Food:new FoodSettings()));
            var n=sim.State.Nations[0];
            var hall=sim.State.Buildings.Values.First(b=>b.Nation==0 && b.Kind==BuildingKind.TownHall);
            foreach(var key in new[]{Resource.Wood,Resource.Stone})
            {
                n.Stock[(int)key]=50;
                if(local)hall.Inventory![(int)key]=50;
            }
            n.SetTreasury(250);
            var bill=SeatDebates.Book.Values.First(e=>e.Trigger==SeatTrigger.Culture);
            n.Agenda.Pending=new(bill.Id,sim.Day,sim.Day+1,n.Leader!.Citizen,"Assembly");
            string before=sim.Save();
            var now=sim.NationalBulletins();
            Need(now.Any(i=>i.Route==BulletinRoute.Docket && i.Urgent && i.Timing(sim.Day)=="Tomorrow"),"Petition deadline missing.");
            Need(now.Any(i=>i.Group==BulletinGroup.Decisions && i.Route==BulletinRoute.Government)==
                sim.SeatOptions(0).Choices.Any(c=>c.Problem==null),"Decision readiness disagrees with the government.");
            Need(!sim.NationalBulletins(false).Any(i=>i.Group==BulletinGroup.Decisions && i.Route==BulletinRoute.Government),"Disabled prompt returned.");
            List<Bulletin> Sites(Building b){var list=new List<Bulletin>(); sim.SiteBulletins(b.Id,list);return list;}
            var sites=Sites(hall);
            Need(sites.Any(i=>i.Route==BulletinRoute.Rooms && i.Title=="Royal Palace" && i.Detail.Contains("Harvest") && i.Detail.Contains("6 Wood")),"Missing room benefit or price.");
            int annexes=FoodWorks.Facilities.Count(p=>p.Key!=FoodFacility.Hearth && p.Value.Age<=10 && sim.AdditionProblem(0,hall,p.Key)==null);
            Need(annexes==sites.Count(i=>i.Route is BulletinRoute.Processing or BulletinRoute.Storage),"Inaccurate annex advice.");
            Need(Sites(sim.State.Buildings.Values.First(b=>b.Nation!=0)).Count==0,"Foreign opportunity.");
            Need(sim.Save()==before,"Checking alerts changed state.");
            var copy=Simulation.Load(rules,before);
            Need(copy.NationalBulletins().SequenceEqual(now),"Notices changed across reload.");
            var hungry=copy.State.Citizens.Values.First(c=>c.Nation==0);
            hungry.MealDeficit=1;
            copy.State.Nations[0].MealCoverage=.9f;
            string foodState=copy.Save();
            var warning=copy.NationalBulletins(false).Single(i=>i.Route==BulletinRoute.Nutrition);
            Need(warning.Urgent && warning.Title=="Households missed meals" && copy.Save()==foodState &&
                Simulation.Load(rules,foodState).NationalBulletins(false).Contains(warning),
                "Meal notice missing, mutating or lost on reload.");
            if(local)
            {
                hungry.Unit=UnitKind.Archer;
                Need(copy.NationalBulletins(false).Single(i=>i.Route==BulletinRoute.Nutrition).Title=="Field rations short",
                    "Field ration shortfall sent the player to a house.");
            }
            hungry.MealDeficit=0;
            Need(!copy.NationalBulletins().Any(i=>i.Route==BulletinRoute.Nutrition),"Meal notice outlived recovery.");
            Need(sim.ResolveDocket(0,bill.Id,false)==null && !sim.NationalBulletins().Any(i=>i.Route==BulletinRoute.Docket),"Resolved notice remained.");
            hall.Health=sim.MaxStructureHealth(hall)*.25f;
            Need(Sites(hall).Any(i=>i.Urgent) && !Sites(hall).Any(i=>i.Route==BulletinRoute.Rooms) &&
                Sites(hall).Any(i=>i.Title=="Repair")== (sim.ImprovementProblem(0,hall,ImprovementKind.Repair)==null),
                "Damage or repair misreported.");
            n.Stock[(int)Resource.Wood]=100;
            if(local)hall.Inventory![(int)Resource.Wood]=100;
            Need(Sites(hall).Any(i=>i.Title=="Repair"),"Affordable repair missing.");
            hall.Health=sim.MaxStructureHealth(hall);
            n.SetTreasury(0);
            Need(!Sites(hall).Any(i=>i.Route==BulletinRoute.Rooms),"Unfunded institution suggested.");
            n.SetTreasury(250);
            Need(sim.CommissionSeatProject(0,hall.Id)==null && Sites(hall).Count==0,"Busy workshop reported.");
            n.Seat.Acted=sim.Day;
            sim.State.Motions[1]=new(){Id=1,Nation=0,Policy=CivicPolicy.Education,DecisionDay=sim.Day+2};
            var capital=sim.State.Settlements.Values.First(t=>t.Nation==0 && t.Capital);
            capital.Labour.Stage=LabourStage.Petition;
            capital.Labour.AutonomyRequest=new(n.Leader!.Citizen,"Local signatories",sim.Day,.8f);
            capital.Challenge=new(n.Leader.Citizen,"New ballot",sim.Day,sim.Day+2,6,9,5,7);
            capital.Movement=new(n.Leader.Citizen,"Region",sim.Day,sim.Day+2,6,9,MovementStage.Referendum);
            var localAlerts=sim.NationalBulletins(reliefSignatures:true);
            Need(localAlerts.Any(i=>i.Group==BulletinGroup.Petition && i.Route==BulletinRoute.Local) &&
                localAlerts.Any(i=>i.Route==BulletinRoute.Council && i.Group==BulletinGroup.Petition) &&
                localAlerts.Any(i=>i.Route==BulletinRoute.Local && i.Title=="Coup risk" && i.Urgent) &&
                localAlerts.Any(i=>i.Route==BulletinRoute.Local && i.Title=="Independence vote" && i.Urgent),
                "Local or joint petitions lost.");
            capital.Labour.Stage=LabourStage.Settled;capital.Challenge=null;capital.Movement=null;
            Need(sim.NationalBulletins().All(i=>i.Route!=BulletinRoute.Local),"Closed local petition remained.");
            Need(sim.NationalBulletins().Any(i=>i.Route==BulletinRoute.Council && i.Target==(int)CivicPolicy.Education) &&
                !sim.NationalBulletins().Any(i=>i.Group==BulletinGroup.Decisions && i.Route==BulletinRoute.Government),"Spent action or pending vote.");
        }
        var game=Simulation.New(rules,42,profiles,new WorldSettings(Diplomacy:true,Reconnaissance:true));
        var state=game.State;
        var offer=new TreatyOffer{Id=1,Proposer=1,Receiver=0,UntilDay=game.Day+1};
        state.DiplomaticOffers.Add(1,offer);
        state.Nations[0].Intel.Nations.Remove(1);
        bool Visible()=>game.NationalBulletins().Any(i=>i.Route==BulletinRoute.Embassy && i.Target==1);
        Need(!Visible(),"An unknown nation was revealed.");
        state.Nations[0].Intel.Nations.Add(1);
        Need(Visible() && Bulletin.Ordered(game.NationalBulletins()).First().Urgent,"Urgent incoming treaty hidden.");
        offer.CounterOf=2;
        Need(!Visible(),"Outgoing reply treated as incoming.");
        offer.CounterOf=0;offer.Status=OfferState.Expired;
        Need(!Visible(),"Expired treaty alert persisted.");
        Console.WriteLine("Notices verified for contact, deadlines, decisions, construction, local stock, resolution and reload.");
    }
}
