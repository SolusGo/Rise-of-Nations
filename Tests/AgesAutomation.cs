namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void CheckAutomation(Balance balance,int seed,Action<Simulation,string> capture)
    {
        foreach(bool local in new[]{true,false})
        {
            void Assert(bool ok,string label)
            {
                if(!ok)throw new InvalidOperationException($"Automation ({local}) "+label);
            }
            var w=New(balance,seed,world:new(Nations:1,LocalStores:local,Ages:new(16)));
            var n=w.State.Nations[0];
            n.Research.Completed.Add("adaptive-fabrication");
            var at=n.Capital;
            (Building,Citizen) Start(BuildingKind kind,Point offset)
            {
                var b=w.AddBuilding(0,kind,at+offset,1);
                var c=w.AddCitizen(0,b.Position,31);
                c.Activity=Activity.Working;c.Workplace=b.Id;w._people.Add(c.Position,c);
                return(b,c);
            }
            var (station,_)=Start(BuildingKind.PowerStation,new(11,0));
            var (mill,worker)=Start(BuildingKind.Toolworks,new(0,12));
            var (hub,_)=Start(BuildingKind.RoboticsWorks,new(-11,0));
            void Add(Building b,Resource r,float amount)
            {
                if(local)
                {
                    b.Inventory??=new float[Nation.ResourceCount];b.Inventory[(int)r]+=amount;
                }
                n.Stock[(int)r]+=amount;
            }
            Add(station,Resource.Fuel,32);Add(mill,Resource.Steel,15);Add(mill,Resource.Wood,15);Add(mill,Resource.Iron,15);
            Add(mill,Resource.Fuel,8);Add(mill,Resource.Tools,5);
            int count=w.State.Citizens.Count;
            var robotics=Works.Single(o=>o.Study=="robotics");
            var training=Works.Single(o=>o.Study=="transition-training");
            Assert(w.OrderWorks(0,hub,robotics)==null,"kit price");
            for(int j=0;j<3;j++)w.ServiceDay(n);
            Assert(hub.Design!.Kits==1&&station.Design!.AutomationUntil==0,"equipment made");
            for(int j=0;j<10;j++)w.AdvanceFactories();
            w.ServiceDay(n);
            Assert(mill.Design!.AutomationUntil>w.Day&&hub.Design.Kits==0&&w.PowerSource(mill)==station.Id,"kit installation "+w.FactoryStatus(mill));
            if(local)capture(w,"automation-before");
            Assert(w.OrderWorks(0,hub,training)==null,"training");
            w.ServiceDay(n);
            Assert(hub.Design.Steps==1,"first shift");
            w.SetFactoryPause(0,station.Id,true);w.AdvanceFactories();w.ServiceDay(n);
            Assert(hub.Design.Steps==1&&w.CrewOutput(mill,mill.Factory!)==1,"blackout should pause training");
            Assert(hub.Design.Block.Contains("Restore power"),"missing training outage advice "+hub.Design.Block);
            if(local)capture(w,"automation-outage");
            w.SetFactoryPause(0,station.Id,false);w.AdvanceFactories();w.ServiceDay(n);
            Assert(worker.CareerStudy?.Field==ResearchField.Industry&&worker.Workplace==mill.Id&&count==w.State.Citizens.Count&&
                w.CrewOutput(mill,mill.Factory!)>2.3f,"same worker, skilled line");
            if(local)capture(w,"automation");
            float work=mill.Factory!.Work,tools=n.Amount(Resource.Tools);
            Assert(w.Retool(0,mill.Id)==null&&w.Retool(0,mill.Id)!=null&&w.FactoryStatus(mill).Contains("Changing")&&
                mill.Factory.Work==work*.75f&&w.Line(mill)!.Inputs.ContainsKey(Resource.Iron)&&n.Amount(Resource.Tools)==tools-.5f,"changeover");
            var copy=Load(balance,w.Save());
            var second=copy.State.Buildings[mill.Id];
            mill.Design.SetupUntil=second.Design!.SetupUntil=w.Day;
            float iron=n.Amount(Resource.Iron);
            for(int j=0;j<8;j++){w.AdvanceFactories();copy.AdvanceFactories();}
            Assert(iron>n.Amount(Resource.Iron)&&n.Amount(Resource.Iron)==copy.State.Nations[0].Amount(Resource.Iron)&&
                mill.Factory.Batches==second.Factory!.Batches,"programmed line after reload");
            var homes=Enumerable.Range(0,9).Select(i=>w.AddBuilding(0,BuildingKind.House,at+new Point(12,i+1),1)).ToArray();
            var grid=homes.Append(station).ToArray();
            station.Design!.Conventional=true;
            homes[^1].Design!.Pressure=3;
            n.Research.Completed.Add("public-utilities");
            n.Research.Completed.Remove("intelligent-buildings");
            w.DistrictPower(n,grid);
            Assert(homes.Count(w.Connected)==4&&w.Connected(homes[^1]),"priority housing circuit");
            foreach(var home in homes)home.Design!.PoweredUntil=0;
            n.Research.Completed.Add("intelligent-buildings");
            w.DistrictPower(n,grid);
            Assert(homes.Count(w.Connected)==8&&w.Connected(homes[^1]),"metered apartments");
        }
        Console.WriteLine("Paid robotics, operator retraining across a blackout, changeover, partial work and alternative production passed in both economies.");
    }
}
