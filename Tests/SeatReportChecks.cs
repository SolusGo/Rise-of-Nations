namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void CheckSeatReports(Balance rules)
    {
        void Need(bool value,string text){if(!value)throw new InvalidOperationException(text);}
        var profiles=rules.Nations.CampaignProfiles(3,42);
        profiles[0]=profiles[0] with {Government=Government.Monarchy,Traits=[]};
        Simulation Start(int age)
        {
            var game=New(rules,42,profiles,new WorldSettings(Ages:age==0?null:new(age,16),Diplomacy:true));
            var n=game.State.Nations[0];n.SetTreasury(250);
            var site=game.State.Buildings.Values.Single(x=>x.Nation==0 && x.Kind==BuildingKind.TownHall);
            n.Seat.Project=new(){Number=1,Host=site.Id,Ready=true,PaidUntil=5,Work=11};
            var citizen=game.AddCitizen(0,site.Position,20);
            citizen.Happiness=80;citizen.Workplace=site.Id;citizen.Activity=Activity.Working;
            n.Ministry.Cabinet[Portfolio.Education]=new(citizen.Id,1,60,60,0,0);
            n.Seat.Set("estates",1);
            game.RefreshSettlementLinks();game.RefreshAssignments();game.RefreshPeople();
            game.SeatProjectDay(n);
            Need(n.Seat.Project is {Active:true,Output:1},"No report produced at Age "+age);
            return game;
        }
        for(int age=1;age<=16;age++)
        {
            var g=Start(age);
            string before=g.Save();
            var choices=g.ReportUses(0).ToList();
            Need(choices.Count==5 && choices.All(o=>o.MinimumAge<=age || o.Issue?.Contains("Opens in Age")==true),"Age gate failed.");
            Need(g.Save()==before && g.NationalBulletins().Any(b=>b.Route==BulletinRoute.Rooms && b.Detail.Contains("report 1")),
                "Publication alert or preview failed.");
        }
        foreach(var use in Enum.GetValues<ReportUse>())
        {
            var game=Start(0);
            var n=game.State.Nations[0];var room=n.Seat.Project!;
            if(use==ReportUse.Exchange)
            {
                var (offer,why)=game.ProposeTreaty(0,1,TreatyKind.ResearchPact,20);
                Need(offer!=null && game.AnswerTreaty(1,offer.Id,true)==null,why??"No research pact.");
            }
            if(use==ReportUse.Study)
            {
                const string topic="crop-selection";
                var school=game.AddBuilding(0,BuildingKind.School,n.Capital+new Point(12,8),1);
                var researcher=game.AddCitizen(0,school.Position,33);
                researcher.Workplace=school.Id;researcher.Activity=Activity.Working;
                game.RefreshSettlementLinks();game.RefreshAssignments();game.RefreshPeople();
                Need(game.QueueTechnology(0,topic)==null,"Cannot start research.");
                Need(game.ReportUses(0).Single(r=>r.Use==use).Issue!=null,"Unfunded study accepted.");
                n.Research.Funded.Add(topic);
            }
            var plan=game.ReportUses(0).SingleOrDefault(o=>o.Use==use)??throw new InvalidOperationException($"Missing option {use} in charter {n.Seat.Number} at room {room.Number}.");
            Need(plan.Issue==null,$"{use} refused · {plan.Issue}");
            double funds=n.Treasury;
            n.Seat.Reserve=(int)funds;
            Need(game.PublishReport(0,room.Host,1,plan)!=null && n.Treasury==funds,"Budget bypass.");
            n.Seat.Reserve=20;
            Need(game.PublishReport(0,room.Host,1,plan with {Gold=0})!=null,"Changed quote accepted.");
            var second=Load(rules,game.Save());
            foreach(var g in new[]{game,second})
            {
                var country=g.State.Nations[0];
                var problem=g.PublishReport(0,room.Host,1,plan);
                Need(problem==null && country.Treasury==funds-plan.Gold,$"{use} · {problem??"incorrect charges"}");
                Need(g.PublishReport(0,room.Host,1,plan)!=null && country.Treasury==funds-plan.Gold &&
                    g.ReportUses(0).All(p=>p.Issue!=null),"Report used twice.");
                if(use==ReportUse.Study)Need(country.Research.Progress[plan.Key]>0 &&
                    !country.Research.Completed.Contains(plan.Key),"Research bypass.");
                if(use==ReportUse.Cabinet)Need(country.Ministry.Cabinet[Portfolio.Education].Experience==2,"Missing minister training.");
            }
            Need(game.Save()==second.Save() && Load(rules,game.Save()).ReportUses(0).All(p=>p.Issue!=null),"Report diverged on reload.");
        }
        Console.WriteLine("Five report uses · 16 Age gates, alerts, unstaffed early capital, reserve, terms, physical beneficiaries and reload.");
    }
}
