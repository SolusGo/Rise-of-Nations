namespace Sovereign.Core;
public sealed partial class Simulation
{
    internal static void CheckCharters(Balance balance,int seed,Action<Simulation,string> proof)
    {
        static void Assert(bool ok,string note)
        {
            if(!ok)throw new InvalidOperationException("Frontier projects: "+note);
        }
        var sim=New(balance,seed,world:new(Nations:2,Diplomacy:true,Ages:new(16)));
        var owner=sim.State.Nations[0];var guest=sim.State.Nations[1];guest.Computer=false;
        var k=sim.Studies(0);
        foreach(var item in Enum.GetValues<Resource>())owner.Stock[(int)item]=400;
        foreach(var topic in AgeBook.Current.Technologies.Where(d=>d.Age==16&&d.Common))owner.Research.Completed.Add(topic.Id);
        owner.Research.Queue.Clear();
        var pad=sim.State.Buildings.Values.Single(b=>b.Nation==0&&b.Kind==BuildingKind.Spaceport);
        void Staff(Building b)
        {
            var staff=sim.AddCitizen(0,b.Position,30);staff.Activity=Activity.Working;staff.Workplace=b.Id;
            sim._people.Add(b.Position,staff);b.Design!.PoweredUntil=10;
        }
        void Fund(Building b,string key)
        {
            var order=Works.Single(o=>o.Study==key);
            var issue=sim.OrderWorks(0,b,order);Assert(issue==null,key+" "+issue);
            for(int j=0;j<order.Days;j++)sim.ServiceDay(owner);
            Assert(b.Design!.Order=="",key+" "+b.Design.Block);
        }
        Staff(pad);
        Fund(pad,"orbital-construction");Fund(pad,"orbital-charters");
        Assert(sim.BookLaunch(1,pad.Id)!=null,"private platform");
        var pact=new Treaty{Id=600,Proposer=1,Receiver=0,Kind=TreatyKind.ResearchPact,Since=1,Expires=30};
        sim.State.Treaties.Add(pact.Id,pact);
        Fund(pad,"launch-brokers");
        var fee=guest.Amount(Resource.Gold);var earned=owner.Amount(Resource.Gold);
        Assert(sim.BookLaunch(1,pad.Id)==null&&sim.BookLaunch(1,pad.Id)!=null&&guest.Amount(Resource.Gold)==fee-8,"deposit");
        sim.LaunchDay(guest);
        var aborted=Load(balance,sim.Save());
        aborted.State.Treaties[pact.Id].Ended=aborted.Day;
        var client=aborted.State.Nations[1];
        aborted.LaunchDay(client);aborted.LaunchDay(client);
        Assert(client.Amount(Resource.Gold)==fee&&aborted.State.Buildings[pad.Id].Design!.Permits==2,"refund");
        pad.Design!.PoweredUntil=0;sim.LaunchDay(guest);Assert(guest.Knowledge!.Booked?.Shifts==1,"blackout");
        pad.Design.PoweredUntil=10;
        var clone=Load(balance,sim.Save());
        for(int i=0;i<3;i++){sim.LaunchDay(guest);clone.LaunchDay(clone.State.Nations[1]);}
        Assert(owner.Amount(Resource.Gold)==earned+8&&guest.Knowledge.LabUntil==sim.Day+12&&
            clone.Studies(1).LabUntil==guest.Knowledge.LabUntil&&pad.Design.Permits==1,"charter payment");
        var campus=sim.AddBuilding(0,BuildingKind.Observatory,owner.Capital+new Point(0,8),1);Staff(campus);
        k.Capstone=true;
        float work=sim.ProjectWork(0);
        Fund(campus,"synthesis");
        Assert(sim.ProjectWork(0)==work*.5f,"advanced course");
        var bank=sim.AddBuilding(0,BuildingKind.Bank,owner.Capital+new Point(10,0),1);Staff(bank);
        Fund(bank,"intergenerational-trust");
        Assert(k.Endowment==3&&Load(balance,sim.Save()).Studies(0).Endowment==3,"endowment");
        var gallery=sim.AddBuilding(0,BuildingKind.MeetingHouse,owner.Capital+new Point(0,-9),1);Staff(gallery);
        Assert(sim.WorksProblem(0,gallery,Works.Single(o=>o.Study=="planetary-museum"))!=null,"unverified exhibition");
        owner.Research.Completed.Remove("oral-tradition");
        sim.ExchangeLead(0,1,"Published studies",.15f);owner.Research.Completed.Add("oral-tradition");
        Fund(gallery,"planetary-museum");
        Assert(k.PublicBenefitUntil==sim.Day+18,"public exhibition");
        var works=sim.AddBuilding(0,BuildingKind.CivicOffice,owner.Capital+new Point(-9,0),1);
        var council=sim.AddBuilding(0,BuildingKind.CivicOffice,owner.Capital+new Point(28,0),1);
        works.Settlement=sim.State.Settlements.Values.First(t=>t.Nation==0).Id;
        var town=sim.AddSettlement(0,council.Position,council.Id,"Cape");
        council.Settlement=town.Id;town.Loyalty=50;Staff(works);Staff(council);
        Fund(works,"planetary-works");
        Assert(k.Pledge==works.Settlement,"town pledge");
        Fund(council,"planetary-works");
        Assert(k.Pledge==0&&town.Loyalty==56&&k.PublicBenefitUntil==sim.Day+24,"public works");
        Fund(pad,"interstellar-mission");Fund(pad,"interstellar-mission");
        Assert(sim.OrderWorks(0,pad,Works.Single(o=>o.Study=="interstellar-mission"))==null,"final mission reservation");
        proof(sim,"mission");
        for(int i=0;i<7;i++)sim.ServiceDay(owner);
        Assert(k.MissionStages==3&&sim.OrderWorks(0,pad,Works.Single(o=>o.Study=="interstellar-mission"))!=null,"mission cap");
        proof(sim,"mission-complete");
        var beneficiaries=Load(balance,sim.Save());
        var baseline=Load(balance,sim.Save());
        baseline.Studies(0).MissionStages=0;baseline.Studies(0).PublicBenefitUntil=0;
        int recipient=owner.Leader?.Citizen??0;
        var resident=beneficiaries.State.Citizens.Values.First(c=>c.Nation==0&&c.Id!=recipient&&c.Unit==null);
        resident.Happiness=baseline.State.Citizens[resident.Id].Happiness=55;
        int next=beneficiaries.Day+1;
        while(beneficiaries.Day<next){beneficiaries.Advance();baseline.Advance();}
        Assert(resident.Happiness>baseline.State.Citizens[resident.Id].Happiness,"public projects never reached the household");
        Console.WriteLine($"Civilian {resident.PersonalName} after mission and works {resident.Happiness:0.##} vs {baseline.State.Citizens[resident.Id].Happiness:0.##} without them.");
        var coast=Enumerable.Range(1,20000).Select(i=>Point.Polar(i*2.399f,MathF.Sqrt(i)*sim.Terrain.Half/142))
            .First(p=>sim.Terrain.Walkable(p)&&sim.Berth(p)!=null);
        var dock=sim.AddBuilding(0,BuildingKind.Dock,coast,1);Staff(dock);
        int before=sim.Capacity(dock);
        Fund(dock,"ocean-arcologies");
        Assert(sim.Capacity(dock)==before+4,"habitat beds");
        var local=sim.AddCitizen(0,coast,22);local.Home=dock.Id;
        dock.Design!.HabitatUntil=sim.Day;dock.Design.PoweredUntil=0;
        sim.InspectHabitat(owner,dock);
        Assert(sim.Capacity(dock)==before+1&&local.Home==dock.Id,"habitat retained resident");
        dock.Design.PoweredUntil=sim.Day;float tools=owner.Amount(Resource.Tools);
        sim.InspectHabitat(owner,dock);
        Assert(sim.Capacity(dock)==before+4&&owner.Amount(Resource.Tools)==tools-1,"habitat maintenance");
        Console.WriteLine("Ocean habitat protected its resident during an outage and resumed paid operation.");
        Console.WriteLine("Joint launches, refunds, inspection, civic contribution, exhibition, synthesis, trust and all three mission stages passed.");
    }
}
