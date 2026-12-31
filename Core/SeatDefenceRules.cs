using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] DefenceSites()=>
    [
        new(179,"Federation Parade Ground",B.Barracks,"Charter the company games","charter",E.Training),
        new(180,"Remount Paddock",B.Pasture,"Fund a breeding programme","programmes",E.March),
        new(181,"Battery Range School",B.Barracks,"Certify a gun crew","crews",E.Siege),
        new(182,"Allied Situation Room",B.CivicOffice,"Name a defence liaison","liaison",E.Fortification),
        new(183,"Ordnance Inspection Hall",B.Toolworks,"Order a production run","orders",E.Industry),
        new(184,"Service Pension Bureau",B.CivicOffice,"Open a career academy","academy",E.Training),
        new(185,"District Relief Circle",B.MeetingHouse,"Charter a resistance network","local",E.Scouting),
        new(186,"Admiralty Chart House",B.Shipyard,"Open the admiralty","admiralty",E.Sailing),
        new(187,"Contingency Map Room",B.Watchtower,"Draft a theatre plan","plans",E.Repairs),
        new(188,"Gallery of the Sash",B.Barracks,"Complete a watch","honours",E.Influence),
        new(189,"Mandate Secretariat",B.CivicOffice,"Name a neutral liaison","liaison",E.Recovery),
        new(190,"Fallback Shelter",B.Watchtower,"Prepare a shelter layer","layers",E.Fortification)
    ];
}

internal static class SeatDefenceRules
{
    public static void Validate(SeatState seat)
    {
        if(seat.Number is <179 or >190)return;
        int V(string k)=>seat.Read(k);
        void Check(bool valid)
        {
            if(!valid)throw new InvalidDataException($"Invalid defence register #{seat.Number}.");
        }
        Check(seat.Accounts!=null && seat.Accounts.Values.All(x=>x is >=0 and <=1000000));
        Check(V("days")<=11 && V("strain")<=6);
        switch(seat.Number)
        {
            case 179:Check(V("charter")<=1 && V("wins")<=V("games") && (V("wins")==0 || V("victor")>0));break;
            case 180:Check(V("tradition")<=6 && V("days")<=10&&V("reserve")<=1&&
                (V("reserve")==0||V("pen")>0&&V("days")>0));break;
            case 181:Check(V("kits")<=7 && (V("days")==0 || V("gun")>0&&V("pair")>0&&V("gun")!=V("pair"))&&
                V("lessons")<=V("crews")&&(V("lessons")==0||V("specialist")>0));break;
            case 182:
            case 189:Check(V("served")<=3 && V("assistance")<=1 && (V("days")==0 || V("ally")>0 && V("region")>0 && V("liaison")>0));break;
            case 183:
                Check(V("material")<=1&&V("kits")<=12&&V("made")<=(V("material")==1?2:6));
                Check(V("partMade") is >=0 and <1000&&V("overtime") is 0 or 1);
                if(V("partMade")>0)Check(V("days")>0 && V("made")<(V("material")==1?2:6));
                if(V("overtime")!=0)Check(V("days") is >=1 and <=4);
                break;
            case 184:Check(V("academy")<=1 && V("days")<=5 && V("arrears")<=20 && V("promoted")<=1 &&
                (V("days")==0 && V("arrears")==0 || V("service")>0)&&V("frozen")<=1&&
                (V("frozen")==0||V("days")==0&&V("arrears")>0));break;
            case 185:Check(V("aid")<=9 && (V("local")==0)==(V("district")==0));break;
            case 186:Check(V("admiralty")<=1 && V("brief")<=2 && (V("ship")==0)==(V("captain")==0) && (V("brief")==0)==(V("ship")==0)&&
                (V("mate")==0||V("ship")>0&&V("mate")!=V("captain")));break;
            case 187:
                Check(V("plans")<=3 && V("reserves")<=9 && V("theatres")<=2 && V("supplyDays")<=3);
                var regions=new HashSet<int>();
                for(int i=0;i<V("plans");i++)Check(V("area"+i)>0 && regions.Add(V("area"+i)) && V("trigger"+i) is 1 or 2);
                Check(V("priority")==0||regions.Contains(V("priority")));
                break;
            case 188:Check(V("insignia")<=4 && V("watches")<=3 && (V("days")==0 || V("guard")>0));break;
            case 190:Check(V("layers")<=3 && V("supplies")<=9&&(V("haven")==0||V("layers")>0));break;
        }
    }
}
