namespace Sovereign.Core;

// The operator buys a finite charter. A partner voluntarily places the
// fare in escrow. Neither country gets a benefit before the final shift.
public sealed class LaunchBooking
{
    public int Site {get;set;}
    public int Operator {get;set;}
    public int Customer {get;set;}
    public int Expires {get;set;}
    public int Shifts {get;set;}
}

public sealed partial class Simulation
{
    private bool LaunchPartners(int buyer,int owner)=>HasDiplomacy&&buyer!=owner&&ValidParties(buyer,owner)&&
        KnowsNation(buyer,owner)&&KnowsNation(owner,buyer)&&!MayFight(buyer,owner)&&!TradeRestricted(buyer,owner)&&
        LiveTreaties(buyer,owner,TreatyKind.ResearchPact).Any();

    public IEnumerable<Building> CivilianLaunches(int buyer)
    {
        if(!HasAges||!HasDiplomacy)yield break;
        foreach(var host in State.Nations)
        {
            if(!LaunchPartners(buyer,host.Id))continue;
            foreach(var b in State.Buildings.Values.Where(s=>s.Nation==host.Id&&s.Kind==BuildingKind.Spaceport&&
                s.Design is {Permits:>0,Paused:false,ReservedBy:0,Order:""} d&&d.ListedUntil>Day&&d.PlatformUntil>Day&&
                s.Complete&&s.Health>0).OrderBy(s=>s.Id))
                yield return b;
        }
    }
    public string? BookLaunch(int buyer,int site)
    {
        var port=CivilianLaunches(buyer).FirstOrDefault(s=>s.Id==site);
        if(port==null)return "Requires an advertised charter and an active research pact";
        var client=State.Nations[buyer];var k=Studies(buyer);
        if(k.Booked!=null||k.LabUntil>Day)return "You already have a booking or laboratory";
        if(client.Amount(Resource.Gold)<8)return "Set aside eight gold";
        client.Spend(Resource.Gold,8);
        var d=port.Design!;d.Permits--;
        d.ReservedBy=buyer+1;
        k.Booked=new(){Customer=buyer,Operator=port.Nation,Site=site,Expires=Day+8};
        Tell(port.Nation,client.Name+" reserved a charter. Keep the launchpad staffed and supplied with power for three shifts.");
        return null;
    }

    private void LaunchDay(Nation buyer)
    {
        var k=buyer.Knowledge!;
        if(k.Booked is not {} booking)
        {
            if(buyer.AbsorbedBy==null&&buyer.Computer&&!buyer.Administration.Paused&&k.Age>=13&&k.LabUntil<=Day&&
                buyer.Amount(Resource.Gold)>90&&Day%6==buyer.Id%6&&CivilianLaunches(buyer.Id).FirstOrDefault() is {} offer)
                BookLaunch(buyer.Id,offer.Id);
            return;
        }
        var pad=State.Buildings.GetValueOrDefault(booking.Site);
        var d=pad?.Design;
        bool reserved=d?.ReservedBy==buyer.Id+1;
        bool live=reserved&&pad!.Nation==booking.Operator&&pad.Health>0&&d!.PlatformUntil>Day&&
            booking.Expires>Day&&LaunchPartners(buyer.Id,booking.Operator);
        if(live)
        {
            if(d!.Paused||!OnDuty(pad!)||!Connected(pad!))return;
            if(++booking.Shifts<3)return;
            State.Nations[booking.Operator].Store(Resource.Gold,8,float.PositiveInfinity);
            k.LabUntil=Math.Max(k.LabUntil,Day)+12;
            Record(HistoricalEventKind.Technology,buyer.Id,pad!.Id,"Joint orbital laboratory",pad.Position,"Three inspected launch shifts",pad.Nation);
            Tell(buyer.Id,"Orbital laboratory now operating for twelve days.");
            Tell(pad.Nation,"Charter completed. Eight gold received.");
        }
        else
        {
            buyer.Store(Resource.Gold,8,float.PositiveInfinity);
            if(reserved&&pad!.Nation==booking.Operator)d!.Permits=Math.Min(2,d.Permits+1);
            Tell(buyer.Id,"Charter interrupted. Eight gold returned.");
        }
        if(reserved)d!.ReservedBy=0;
        k.Booked=null;
    }
    private string? ProjectProblem(Nation n,Building b,string key)
    {
        var k=n.Knowledge!;var d=b.Design!;
        return key switch
        {
            "orbital-charters" when d.PlatformUntil<=Day=>"Assemble a service platform here",
            "orbital-charters" when d.Permits>0=>"Use the existing permits first",
            "launch-brokers" when d.PlatformUntil<=Day||d.Permits<1=>"Issue permits at an active platform",
            "launch-brokers" when d.ListedUntil>Day=>"The pad is already listed",
            "launch-brokers" when !State.Nations.Any(p=>LaunchPartners(p.Id,n.Id))=>"Sign a research pact with a known partner",
            "planetary-museum" when !k.Sources.Any(p=>p.Value.StartsWith("Published studies")&&n.Research.Completed.Contains(p.Key))
                =>"Complete a study inspired by a foreign publication",
            "planetary-works" when b.Settlement==0||!State.Settlements.Values.Any(t=>t.Nation==n.Id&&t.Id!=b.Settlement&&t.AbandonedDay==null)
                =>"Requires two inhabited towns",
            "planetary-works" when k.Pledge==b.Settlement=>"Make the next contribution in a different town",
            "intergenerational-trust" when k.Endowment>0=>"Use the current endowment first",
            "ocean-arcologies" when d.Habitat=>"A habitat is already moored here",
            "ocean-arcologies" when Berth(b.Position)==null||NavalBlockade(n.Id,b.Position)=>"Requires an open coastal berth",
            "synthesis" when !k.Capstone||k.Synthesis=>"Complete the ceiling project and use any pending synthesis first",
            "orbital-labs" when k.Booked!=null=>"Finish the existing charter first",
            _=>null
        };
    }
    private void CompleteProject(Nation n,Building b,DesignHistory d)
    {
        var k=n.Knowledge!;
        switch(d.Order)
        {
            case "orbital-charters":d.Permits=2;d.ListedUntil=0;break;
            case "launch-brokers":d.ListedUntil=Day+18;break;
            case "planetary-museum":
                var source=k.Sources.First(p=>p.Value.StartsWith("Published studies")&&n.Research.Completed.Contains(p.Key));
                Record(HistoricalEventKind.Technology,n.Id,b.Id,Rules.Technologies[source.Key].Name,b.Position,"International exhibition · "+source.Value);
                k.PublicBenefitUntil=Math.Max(k.PublicBenefitUntil,Day+18);
                break;
            case "intergenerational-trust":k.Endowment=3;break;
            case "ocean-arcologies":
                d.Habitat=true;d.HabitatUntil=Day+6;
                RefreshAssignments();OfferNewRooms(b,4);
                break;
            case "planetary-works":
                if(k.Pledge==0)k.Pledge=b.Settlement;
                else
                {
                    var settlements=State.Settlements.Values.Where(t=>t.Nation==n.Id&&t.AbandonedDay==null).ToArray();
                    foreach(var town in settlements)town.Loyalty=Math.Min(100,town.Loyalty+6);
                    k.Pledge=0;k.PublicBenefitUntil=Math.Max(k.PublicBenefitUntil,Day+24);
                    Record(HistoricalEventKind.Technology,n.Id,b.Id,"Planetary works",b.Position,"Joint public works completed",b.Settlement);
                }
                break;
            case "synthesis":k.Synthesis=true;break;
        }
    }
    private void InspectHabitat(Nation n,Building port)
    {
        var d=port.Design!;
        if(d.HabitatUntil>Day)return;
        if(d.Paused||!OnDuty(port)||!Connected(port)||NavalBlockade(n.Id,port.Position)||n.MealCoverage<.98f||
            !CanPayNearby(n.Id,new(){{Resource.Tools,1},{Resource.Food,2}},port.Position))
        {
            d.Block="Habitat closed to newcomers. Restore staff, grid, access, one tool and two food.";
            d.Pressure=Math.Min(5,d.Pressure+.5f);
            return;
        }
        SpendNear(n.Id,Resource.Tools,1,port.Position);SpendNear(n.Id,Resource.Food,2,port.Position);
        d.HabitatUntil=Day+6;d.Pressure=0;d.Block="";
        RefreshAssignments();OfferNewRooms(port,Math.Max(0,4-Residents(port.Id)));
    }
}
