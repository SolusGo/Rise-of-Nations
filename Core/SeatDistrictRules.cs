namespace Sovereign.Core;

internal static class SeatDistrictRules
{
    internal static void Validate(SeatState s,int day)
    {
        int V(string key)=>s.Read(key);
        bool Any(params string[] keys)=>keys.Any(k=>V(k)!=0);
        bool bad=s.Number switch
        {
            18=>V("levies")>8||V("arrears")>3||V("bannerBreach") is <0 or >1||V("cadet")<0||
                (V("cadet")==0)!=(V("camp")==0)||V("camp")<0||
                (V("banner")==0?Any("bannerTown","bannerSite","bannerTerm","bannerDue","bannerBreach","bannerFee"):
                V("banner")<0||V("bannerTown")<=0||V("bannerSite")<=0||V("bannerTerm")<=0||
                V("bannerDue")<=0||V("bannerDue")>day+8||V("bannerFee") is <2 or >6||V("cadet")!=0),
            19=>V("settled")<0||V("settled")>V("homes")||V("displaced")<0||
                Enumerable.Range(1,3).Any(i=>V("tenant"+i)<0||V("deed"+i)<0||
                    V("deed"+i)>0&&V("tenant"+i)==0||i>V("settled")&&V("tenant"+i)!=0)||
                Enumerable.Range(1,3).Select(i=>V("tenant"+i)).Where(id=>id!=0).GroupBy(i=>i).Any(g=>g.Count()>1),
            20=>V("inspection")<0||V("inspection")>day+7||V("mandate") is <0 or >2||
                V("mandate")!=0&&(V("inspection")==0||V("pledgedBy")<=0||V("warden")==V("pledgedBy")||
                V("district")<=0||V("warden")<=0||V("mandate")==2&&V("watchRadius") is <12 or >20),
            21=>V("witnessed") is <0 or >1||V("concord") is <0 or >1||
                V("concord")==1&&(V("trained")<1||V("cared")<1)||V("witnessed")==1&&V("served")==0,
            22=>V("junior")<0||V("rentDay")<0||V("rentDay")>day||
                Enumerable.Range(1,6).Any(i=>V("holder"+i)<0||i>V("fiefs")&&V("holder"+i)>0)||
                Enumerable.Range(1,6).Count(i=>V("holder"+i)>0)+V("unassigned")>V("fiefs"),
            23=>V("chairs")>6||V("tuition")>10||V("censure") is <0 or >1||
                (V("printDay")==0?Any("editor","printTerm"):
                V("printDay")<0||V("printDay")>day+10||V("chairs")==0||V("editor")<=0||V("printTerm")<=0||V("censure")!=0),
            24=>V("lastFeastDay")>day||V("guests")<0||
                (V("procession")==0?Any("festivalEnd","host","guest"):
                V("procession")<0||V("guest")<=0||V("host")<=0||V("host")==V("guest")||V("festivalEnd")<=0||V("festivalEnd")>day+4),
            25=>V("titles")>24||V("suspendedTitles")<0||V("suspendedTitles")>V("titles")||V("disputed") is <0 or >1,
            _=>false
        };
        if(bad)throw new InvalidDataException($"Invalid district commitment for charter {s.Number:000}.");
    }
}
