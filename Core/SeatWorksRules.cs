using E=Sovereign.Core.NationEffect;
using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] WorksSites()=>
    [
        new(311,"Mineral Rights Registry",B.IronMine,"Register mining rights","clerk",E.IronMining),
        new(312,"Tender Office",B.CivicOffice,"Authorise development tenders","bids",E.Construction),
        new(313,"Emergency Dispatch Centre",B.PowerStation,"Survey the power network","grid",E.Repairs),
        new(314,"Pane Finishing Workshop",B.Quarry,"Fire a glass batch","panes",E.Housebuilding),
        new(315,"Structural Steel Exchange",B.Foundry,"Issue steel contracts","warrants",E.Industry),
        new(316,"Forest Rotation Office",B.LumberCamp,"Award forestry concessions","permits",E.Timber),
        new(317,"Geothermal Field Station",B.Quarry,"Map geothermal potential","survey",E.Industry),
        new(318,"Shift Planning Office",B.Toolworks,"Fund a production line","line",E.Industry),
        new(319,"District Supply Exchange",B.Foundry,"Charter a manufacturing district","district",E.Hauling),
        new(320,"Hull Reclamation Yard",B.Shipyard,"License a breakers’ yard","yard",E.Shipbuilding)
    ];
}
internal static class SeatWorksRules
{
    public static void Validate(SeatState seat)
    {
        if(seat.Number is <311 or >320)return;
        int V(string k)=>seat.Read(k);
        void Check(bool valid)
        {
            if(!valid)throw new InvalidDataException($"Invalid industrial register #{seat.Number}.");
        }
        Check(seat.Accounts!=null && seat.Accounts.Values.All(x=>x is >=0 and <=1000000) && V("risk")<=12 && V("days")<=12);
        int risk=V("risk"),days=V("days");bool site=V("site")>0;
        Check(V("rotation")<=1 && V("priority")<=1);
        Check(WorksPledgeRules.Valid(seat));
        switch(seat.Number)
        {
            case 311:Check(days<=8 && risk<=3 && V("shifts")<=2 && V("metals")<=3 && (days==0 || site && V("trade") is 1 or 2 && V("clerk")>0));break;
            case 312:Check(V("bids")<=2 && V("crews")<=1 && V("extended")<=1 && risk<=1 && (days==0 || site));break;
            case 313:Check(days<=2 && V("grid")<=1 && V("reserve")<=6 && risk<=5 && (V("reserve")==0 || V("grid")==1));break;
            case 314:Check(days<=2 && V("windows")<=4 && V("lenses")<=5 && V("uses")<=3 && risk<=4 &&
                V("stock")+V("pending")<=20 && (days==0?V("pending")==0:V("pending") is >=3 and <=7 && risk<4));break;
            case 315:Check(days<=10 && risk<=1 && V("warrants")<=2 && V("supply")<=5 && (days==0 || site));break;
            case 316:Check(days<=3 && risk<=1 && V("permits")<=2 && V("cover")<=10 && V("shifts")<=3 && (days==0 || site && V("cut") is 3 or 5));break;
            case 317:Check(days<=3 && V("survey")<=1 && V("plan")<=1 && (days==0 || V("survey")==1 && site && V("heat") is >=1 and <=4));break;
            case 318:Check(risk<=10 && V("line")<=1 && V("limit") is 0 or 4 or 6 && V("shift")<=2 &&
                (!site || V("line")==1 && V("shift")>0 && V("limit")>0));break;
            case 319:Check(days<=11 && risk<=1 && V("district")<=1 && V("stage")<=2 && V("supply")<=5 &&
                (days==0?V("stage")==0:site && V("second")>0 && V("second")!=V("site") && V("stage")>0));break;
            case 320:Check(V("yard")<=1 && risk<=1 && (V("hull")==0 || V("yard")==1));break;
        }
    }
}
