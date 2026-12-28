namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void CheckSiteOrders(Balance balance,int seed)
    {
        var table=AgeBook.Current;
        var orders=Works.SkipWhile(o=>o.Study!="barter").Where(o=>o.Study!="transition-training").ToArray();
        if(orders.Length!=44||Works.Length!=130)throw new InvalidOperationException("Review site order coverage");
        foreach(var job in orders)
        {
            string key=job.Study;
            var topic=table.ById[key];
            void Check(bool ok,string issue)
            {
                if(!ok)throw new InvalidOperationException(key+" service: "+issue);
            }
            var profile=balance.Nations.Defaults[0];
            if(!topic.Common)
            {
                var parts=topic.Eligibility.Split('/');
                if(parts[0]=="origin")profile=balance.Nations.Defaults[Array.IndexOf(AgeBook.Origins,parts[1])];
                else
                {
                    var g=parts[0]=="group"?balance.Nations.Governments.First(g=>g.Value.Group.ToString()==parts[1]).Key:
                        Enum.Parse<Government>(parts[1]);
                    profile=profile with {Government=g,Traits=balance.Nations.Governments[g].Traits.Take(2).ToArray()};
                }
            }
            var w=New(balance,seed,[profile],new(Nations:1,LocalStores:key=="travelling-exhibits",Ages:new(16)));
            var n=w.State.Nations[0];var k=w.Studies(0);
            var town=w.State.Settlements.Values.First();town.Loyalty=50;
            var b=w.AddBuilding(0,job.Site,n.Capital+new Point(8,0),1);b.Settlement=town.Id;
            var d=b.Design!;
            d.PoweredUntil=10;
            if(!w.HasLocalInventories)foreach(var r in Enum.GetValues<Resource>())n.Stock[(int)r]=200;
            if(key=="travelling-exhibits")w.AddSettlement(0,n.Capital+new Point(28,0),0,"Crossing");
            if(key is "orbital-industry" or "orbital-solar" or "stellar-collectors")d.PlatformUntil=20;
            if(key=="orbital-industry"){d.CargoOwner=0;d.CargoUntil=9;}
            var clerk=w.AddCitizen(0,b.Position,28);clerk.Workplace=b.Id;clerk.Activity=Activity.Working;
            var patient=w.AddCitizen(0,b.Position,39);patient.Happiness=25;patient.Health=50;
            var soldier=w.AddCitizen(0,b.Position,30);soldier.Unit=UnitKind.Infantry;soldier.Company=0;
            w.RefreshPeople();
            if(key=="replay-analysis")w.State.Battles.Add(1,new(){Id=1,First=new(){Nation=0},EndedDay=1});
            if(key=="interactive-models")
            {
                var line=w.AddBuilding(0,BuildingKind.Toolworks,n.Capital+new Point(6,8),1);
                line.Factory=new(){Batches=1};line.Design!.AutomationUntil=12;
                patient.CareerStudy=new(){Work=5};
            }
            n.Research.Completed.Remove(key);
            Check(w.OrderWorks(0,b,job)!=null,"study lock");
            n.Research.Completed.Add(key);
            var price=n.Stock.ToArray();
            var problem=w.OrderWorks(0,b,job);
            Check(problem==null,problem??"declined");
            Check(w.OrderWorks(0,b,job)!=null,"duplicate");
            foreach(var (r,v) in job.Price)Check(Math.Abs(price[(int)r]-n.Amount(r)-v)<.01f,"payment");
            var funded=n.Stock.ToArray();
            var scholars=w.State.Citizens.Values.Count(c=>c.CareerStudy!=null);
            for(int shift=0;shift<job.Days;shift++)w.ServiceDay(n);
            Check(d.Order==""&&d.Operations>0,"completion "+d.Block);
            if(job.Product is {} product)
                Check(Math.Abs(n.Amount(product)-funded[(int)product]-job.Amount)<.01f,"output "+product);
            bool impact=key switch
            {
                "printing-press"=>k.PressUntil>w.Day,
                "banking"=>k.CreditBalance==22,
                "harvest-feasts"=>k.FestivalUntil>w.Day,
                "assembly-lines" or "robotics"=>d.Kits==1,
                "semiconductors"=>d.Components==1,
                "satellites"=>k.RelayUntil>w.Day,
                "orbital-survey"=>k.MappingUntil>w.Day,
                "orbital-construction"=>d.PlatformUntil>w.Day,
                "orbital-freight"=>d.CargoUntil>w.Day,
                "orbital-industry"=>d.CargoUntil==0,
                "orbital-solar" or "stellar-collectors"=>d.SolarUntil>w.Day,
                "orbital-labs"=>k.LabUntil>w.Day,
                "public-oaths"=>town.Loyalty==58,
                "hidden-markets"=>town.Loyalty==46,
                "public-lectures" or "mass-education"=>w.State.Citizens.Values.Count(c=>c.CareerStudy!=null)>scholars,
                "tournament-circuit" or "living-legends" or "public-games"=>patient.Happiness>25,
                "sanctuary-care"=>patient.Health>50,
                "field-kitchens" or "public-bakeries" or "trail-relays"=>d.PreparedFood==6,
                "reserve-drills" or "relief-columns" or "replay-analysis"=>soldier.Experience>0,
                "interactive-models"=>patient.CareerStudy!.Work==29,
                "civic-wards" or "emergency-care"=>d.ServiceUntil>w.Day,
                "travelling-exhibits"=>d.Exhibition,
                "assistive-care" or "longevity-care"=>d.SupportUntil>w.Day,
                "diagnostic-imaging"=>d.ImagingUntil>w.Day,
                "interstellar-mission"=>k.MissionStages==1,
                _=>job.Product!=null
            };
            Check(impact,"no operational result");
        }
        Console.WriteLine("44 craft, care, orbital and government orders charged exactly once and produced their expected result.");
    }

    internal static void CheckEveryRefit(Balance balance,int seed)
    {
        var w=New(balance,seed,world:new(Nations:2,Ages:new(16)));
        var n=w.State.Nations[0];
        foreach(var r in Enum.GetValues<Resource>())n.Stock[(int)r]=500;
        var barracks=w.AddBuilding(0,BuildingKind.Barracks,n.Capital+new Point(7,0),1);
        foreach(var a in AgeBook.Current.Armaments)
        {
            var c=w.AddCitizen(0,barracks.Position,28);c.Unit=a.Role;c.Experience=34;
            n.Research.Completed.Remove(a.Id);
            if(w.BeginRefit(0,c,a))throw new InvalidOperationException("Premature refit "+a.Id);
            n.Research.Completed.Add(a.Id);
            if(!w.BeginRefit(0,c,a)||w.BeginRefit(0,c,a))throw new InvalidOperationException("Refit payment "+a.Id);
            int seconds=c.Kit!.Seconds;
            barracks.Nation=1;
            w.ServiceEquipment(c);
            if(c.Kit.Seconds!=seconds)throw new InvalidOperationException("Enemy retraining "+a.Id);
            barracks.Nation=0;
            for(int i=0;i<seconds;i++)w.ServiceEquipment(c);
            if(Arm(c)!=a||c.Experience!=34||c.Unit!=a.Role)throw new InvalidOperationException("Veteran refit "+a.Id);
            if(a.Id is "counterweights" or "industrial-artillery")
            {
                bool heavy=a.Id=="industrial-artillery";
                if(w.ArtilleryReady(c))throw new InvalidOperationException("Missing setup delay");
                w.State.Tick+=4*w.Rules.TickRate;
                if(w.ArtilleryReady(c)==heavy)throw new InvalidOperationException("Unconnected howitzer");
                if(heavy)
                {
                    var road=w.AddBuilding(0,BuildingKind.Road,c.Position+new Point(3,0),1);
                    if(!w.ArtilleryReady(c))throw new InvalidOperationException("Missing road support");
                    road.Health=0;
                    if(w.ArtilleryReady(c))throw new InvalidOperationException("Destroyed road support");
                }
                w.StrikeDamage(c,UnitKind.Archer,true,true);
                if(c.ShotsUsed!=1||Ammunition(c)!=(heavy?Resource.Steel:Resource.Wood)||FortDamage(c,true)<3)
                    throw new InvalidOperationException("Siege ammunition "+a.Id);
            }
        }
        Console.WriteLine("Every equipment design kept its veteran and paused during enemy control of the barracks.");
    }
}
