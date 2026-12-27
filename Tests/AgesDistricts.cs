namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void CheckDistricts(Balance balance,int seed)
    {
        var trial=Works.TakeWhile(o=>o.Study!="orbital-charters").ToArray();
        if(trial.Length!=41)throw new InvalidOperationException("Unexpected district service count");
        foreach(var job in trial)
        {
            string key=job.Study;
            void Check(bool ok,string note)
            {
                if(!ok)throw new InvalidOperationException("District programme "+key+" "+note);
            }
            var w=New(balance,seed,world:new(Nations:1,Ages:new(16)));
            var n=w.State.Nations[0];var k=w.Studies(0);
            foreach(var r in Enum.GetValues<Resource>())n.Stock[(int)r]=300;
            n.Research.Queue.Clear();n.Research.Queue.Add("synthesis");
            Point focus=n.Capital;
            var b=w.AddBuilding(0,job.Site,focus+new Point(7,0),1);
            var d=b.Design!;
            var home=w.AddBuilding(0,BuildingKind.House,focus+new Point(0,7),1);home.Design!.PoweredUntil=20;
            var other=w.AddBuilding(0,BuildingKind.Watchtower,focus+new Point(0,-7),1);
            var field=w.AddBuilding(0,BuildingKind.Farm,focus+new Point(-8,0),1);field.CropStock=0;
            var kiln=w.AddBuilding(0,BuildingKind.CharcoalKiln,focus+new Point(10,6),1);
            kiln.Factory=new(){Pollution=6};
            Citizen Neighbour(Point p)
            {
                var person=w.AddCitizen(0,p,35);w._people.Add(p,person);return person;
            }
            var manager=Neighbour(b.Position);manager.Workplace=b.Id;manager.Activity=Activity.Working;
            manager.CareerStudy=new(){Work=45};
            var civilian=Neighbour(b.Position);civilian.Happiness=35;civilian.Health=35;civilian.Home=0;
            var far=Neighbour(b.Position+new Point(32,0));
            var soldier=Neighbour(b.Position);soldier.Unit=UnitKind.Infantry;soldier.Health=30;
            n.Research.Completed.Remove(key);
            Check(w.OrderWorks(0,b,job)!=null,"no technology lock");
            n.Research.Completed.Add(key);
            var message=w.OrderWorks(0,b,job);
            Check(message==null,message??"declined");
            Check(w.OrderWorks(0,b,job)!=null,"double charge");
            foreach(var (r,price) in job.Price)Check(n.Amount(r)==300-price,"charge "+r);
            if(job.Electricity)
            {
                w.ServiceDay(n);
                Check(d.Steps==0&&d.Order==key,"progress without power");
                d.PoweredUntil=10;
            }
            float purse=w.Candidates(b,key).Take(4).Sum(c=>c.Wealth);
            int careers=w.State.Citizens.Values.Count(c=>c.CareerStudy!=null);
            for(int j=0;j<job.Days;j++)w.ServiceDay(n);
            Check(d.Order==""&&d.Operations>0,d.Block);
            bool changed=key switch
            {
                _ when Exhibits.Contains(key)=>d.Patron>0&&d.Subject!=""&&d.Exhibit==key&&k.Chronicle.Any(e=>e.Id=="exhibit"),
                _ when FieldGrants.Contains(key)=>k.GrantUntil>w.Day,
                _ when News.Contains(key)=>home.Design.NewsUntil>w.Day,
                "remote-teaching"=>far.CareerStudy?.Work>0,
                _ when LocalClasses.Contains(key)=>w.State.Citizens.Values.Count(c=>c.CareerStudy!=null)>careers,
                "irrigation"=>d.WaterUntil>w.Day&&w.FieldConditions(b)>w.CropWeather(b.Position),
                "orchards"=>d.OrchardUntil>w.Day&&w.FieldConditions(b)>w.CropWeather(b.Position),
                "closed-farms"=>w.FieldConditions(b)==1.45f,
                "seed-exchanges"=>field.CropStock>0,
                "aqueducts"=>home.Design.WaterUntil>w.Day,
                "hearthcraft"=>home.Design.WarmUntil>w.Day,
                "herbal-lore"=>civilian.Health>35,
                "field-dressings"=>soldier.Health>30,
                "regimental-command" or "staff-college"=>soldier.Experience>0,
                "welfare-services"=>w.State.Citizens.Values.Where(c=>c.Unit==null&&c.Home==0).Sum(c=>c.Wealth)>purse&&n.Amount(Resource.Gold)<300,
                "theatres"=>civilian.Happiness>35,
                "signal-fires" or "autonomous-probes"=>d.SignalUntil>w.Day,
                "beacon-lines" or "radio"=>other.Design!.SignalUntil>w.Day,
                "orbital-warning"=>k.WarningUntil>w.Day,
                "planetary-relay"=>k.RelayUntil>w.Day,
                "disaster-planning"=>home.Design.ShelterUntil>w.Day,
                "civil-shields"=>w.CivilProtection(civilian,10)<4&&w.CivilProtection(civilian,10)==10&&d.Shield==11,
                "ecological-restoration"=>d.RestorationUntil>w.Day,
                _=>false
            };
            Check(changed,"no effect");
            if(key=="ecological-restoration"){w.ServiceDay(n);Check(kiln.Factory.Pollution<6,"pollution");}
            var copy=Load(balance,w.Save());
            Check(copy.State.Buildings[b.Id].Design!.Operations==d.Operations&&copy.Studies(0).GrantUntil==k.GrantUntil,"reload");
        }
        Console.WriteLine("41 district programmes locked, paid, staffed, operated and reloaded with outcome checks.");
    }
}
