using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] ScienceSites()=>
    [
        new(241,"Collaborative Study Hall",B.School,"Offer a fellowship","fellows",E.Research),
        new(242,"Practical Examination Yard",B.Quarry,"Select a practical examiner","examiner",E.Construction),
        new(243,"Almanac Observatory",B.University,"Establish an observatory","stations",E.Sailing),
        new(244,"Conservation Garden",B.Farm,"Open a garden","garden",E.Foraging),
        new(245,"Topographic Survey House",B.CivicOffice,"Commission a survey","sheets",E.Scouting),
        new(246,"Inventors’ Workshop",B.Toolworks,"License a design","licences",E.Industry),
        new(247,"Technical Standards Bureau",B.CivicOffice,"Open a register","register",E.Research),
        new(248,"Measurement Laboratory",B.ResearchInstitute,"Install an instrument","slots",E.Research),
        new(249,"Reconstruction Archive",B.University,"Appoint a curator","curator",E.Influence),
        new(250,"Mineral Map Library",B.IronMine,"Survey a mineral deposit","deposits",E.IronMining),
        new(251,"Seasonal Observation Post",B.Watchtower,"Establish a station","station",E.Harvest),
        new(252,"Hydrographic Office",B.Dock,"Complete a voyage","voyages",E.Sailing),
        new(253,"School of Geometry",B.School,"Complete a planning proof","proofs",E.CivicBuilding)
    ];
}

internal static class SeatScienceRules
{
    public static void Validate(SeatState seat)
    {
        if(seat.Number is <241 or >253)return;
        SeatScienceEvidence.Validate(seat);
        int V(string key)=>seat.Read(key);
        void Check(bool valid)
        {
            if(!valid)throw new InvalidDataException($"Invalid science register #{seat.Number}.");
        }
        void Unique(string prefix,int count,int limit)
        {
            Check(count<=limit);
            var unique=new HashSet<int>();
            for(int i=0;i<count;i++)Check(V(prefix+i)>0 && unique.Add(V(prefix+i)));
        }
        Check(seat.Accounts!=null && seat.Accounts.Values.All(x=>x is >=0 and <=1000000) && V("risk")<=6 && V("days")<=21);
        switch(seat.Number)
        {
            case 241:Unique("scholar",V("fellows"),4);Check(V("split")<=V("fellows") && V("soil")<=12 && V("structures")<=12);break;
            case 242:Check(V("extended")<=1 && (V("site")==0)==(V("days")==0));break;
            case 243:Unique("sky",V("stations"),3);Check(V("readings")<=12 && (V("days")==0)==(V("observer")==0));break;
            case 244:Unique("plant",V("varieties"),10);
                for(int i=0;i<V("varieties");i++)Check(V("plant"+i)<=3 || CropRule.All.Any(c=>4+(int)c.Kind==V("plant"+i)));break;
            case 245:Check(V("surveyed")<4096 && V("sheets")==System.Numerics.BitOperations.PopCount((uint)V("surveyed")) &&
                V("risk")<=3 && V("verified")+V("risk")<=V("sheets"));break;
            case 246:Check(V("prototype")<=2 && V("trials")<=2 && V("line")<=3 && V("licensed")<=3 && V("risk")<=2);break;
            case 247:Check(V("register")<=1 && V("sector")<=3 && V("merit")<=7 && (V("days")==0 || V("expert")>0));break;
            case 248:Unique("lab",V("slots"),3);Check(V("motion")<=9 && V("light")<=9 && V("study")<=2);break;
            case 249:Check(V("records")<=3 && (V("records")==0 || V("ruin")>0));break;
            case 250:Unique("ore",V("deposits"),10);Check(V("published")<=3 && V("known")<=3 && V("pending")<=3 && V("guide")<=2 && V("risk")<=2);break;
            case 251:Check(V("readings")<=8 && V("short")<=1 && (V("station")==0)==(V("observer")==0));break;
            case 252:Check(V("charts")<=6 && V("samples")<=3 && V("chartDays")<=10 && (V("days")==0)==(V("ship")==0));
                for(int i=0;i<V("samples");i++)Check(V("x"+i)>0 && V("y"+i)>0);break;
            case 253:Check(V("methods")<=7 && V("problem")<=3 && V("grant")<=3 && V("credits")<=9 && V("risk")<=2 &&
                (V("problem")==0 || V("width") is >=6 and <=22 && V("width")%2==0 && V("height") is >=3 and <=9));break;
        }
    }
}
