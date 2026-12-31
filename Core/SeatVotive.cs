using E=Sovereign.Core.NationEffect;
using R=Sovereign.Core.Resource;

namespace Sovereign.Core;

internal static class SeatVotiveRules
{
    internal static void Validate(SeatState s,int day)
    {
        int V(string k)=>s.Read(k);
        bool invalid;
        if(s.Number==12)
        {
            int title=V("protectorate");
            invalid=V("charts")<0||V("losses")<0||V("course") is <0 or >1||
                V("return")<0||V("return")>day+7||V("range")<0||V("expedition") is <0 or >1||
                V("expedition")==1&&(V("return")==0||V("flagship")<=0)||
                V("admiral")<0||V("selection")<0||V("nextKin")<0||V("family")<0||
                V("charted")<0||V("landfall")<0||V("return")==0&&(V("admiral")!=0||V("nextKin")!=0||V("landfall")!=0)||
                V("anchorage")<0||V("watchEnd")<0||V("watchEnd")>day+5||
                V("proved") is <0 or >1||V("proved")>0&&(V("anchorage")==0||V("watchEnd")==0)||
                V("patentTown")<0||V("patentEnd")<0||V("patentEnd")>day+8||
                (V("patentTown")==0)!=(V("patentEnd")==0)||
                title<0||V("warden")<0||V("overseas") is <0 or >1||
                V("convoyBy")<0||V("convoyBy")>day+8||V("lastConvoy")<0||V("lastConvoy")>day||
                (title>0?V("warden")==0||V("convoyBy")==0||V("lastConvoy")==0:
                    V("warden")!=0||V("overseas")!=0||V("convoyBy")!=0||V("lastConvoy")!=0);
        }
        else
        {
            int pledge=V("vowKind");
            invalid=V("obligations")<0||V("blessings")<0||V("devotion") is <0 or >100||
                pledge is <0 or >2||V("vowEnd")<0||V("vowEnd")>day+10||V("vowDay")<0||
                V("vowEnd")<V("vowDay")||V("vowDay")>day+5||
                V("renewed") is <0 or >1||V("anointedTerm")<0||V("anointed")<0||
                (V("anointedTerm")==0)!=(V("anointed")==0)||
                V("lastRite")<0||V("lastRite")>day||V("lastJourney")<0||V("lastJourney")>day||
                (pledge==0?V("vowHost")!=0||V("vowGuest")!=0||V("shrine")!=0||
                    V("vowTerm")!=0||V("vowEnd")!=0||V("renewed")!=0:
                    V("vowHost")<=0||V("shrine")<=0||V("vowTerm")<=0||V("vowDay")<=0||
                    (pledge==2?V("vowGuest")<=0||V("vowHost")==V("vowGuest"):V("vowGuest")!=0));
        }
        if(invalid)throw new InvalidDataException($"Invalid royal commission for charter {s.Number:000}.");
    }
}

public sealed partial class NationPolicy
{
    private static void VotiveEffects(SeatState s,Action<E,float> change)
    {
        if(s.Number==12)
        {
            change(E.Sailing,.04f*s.Read("charts"));
            if(s.Read("protectorate")!=0)change(E.Trade,s.Read("overseas")!=0?.09f:.05f);
        }
        else
        {
            change(E.Happiness,s.Read("blessings")-s.Read("obligations"));
            if(s.Read("devotion",55)<35)change(E.Influence,-.08f);
            else if(s.Read("anointedTerm")>0&&s.Read("devotion",55)>=70)change(E.Influence,.08f);
        }
    }
}

public sealed partial class Simulation
{
    private void VotiveBoard(Nation n,SeatBoard b)
    {
        if(n.Seat.Number==12)RoyalChartBoard(n,b);
        else SacredBoard(n,b);
    }
    private void VotiveDay(Nation n)
    {
        if(n.Seat.Number==12)RoyalChartDay(n);
        else SacredDay(n);
    }
    private void CloseVotive(Nation n)
    {
        var s=n.Seat;
        if(s.Number==12)
        {
            if(s.Read("protectorate")!=0)WithdrawPatent(n,false);
            if(s.Read("anchorage")>0||s.Read("return")>0)
                Minute(n,"Commissions closed","The charter ended royal commissions. Ship orders remain with the fleet.",-2);
            if(s.Read("losses")>0)Minute(n,"Unsettled memorial","The new charter closes the mariners’ unpaid claim.",-4);
        }
        else if(s.Read("vowKind")>0)BrokenVow(n,"A change of charter cancelled the public promise.");
        else if(s.Read("obligations")>1)Minute(n,"Calendar closed","The old court left observances overdue.",-3);
    }

    private Vessel? CrownShip(Nation n,int id)=>State.Vessels.TryGetValue(id,out var ship)&&
        ship.Nation==n.Id&&ship.Health>0?ship:null;
    private Citizen? SurveyOfficer(Nation n,Vessel ship)=>ship.Crew.Select(c=>DefenceCaptain(n,ship.Id,c)).FirstOrDefault(c=>c!=null);
    private static bool InRoadstead(Vessel ship,Settlement town)=>ship.Position.DistanceTo(town.Center)<=18;
    private Vessel? GuardShip(Nation n,Settlement town,bool crew)=>State.Vessels.Values.FirstOrDefault(ship=>
        ship.Nation==n.Id&&ship.Health>0&&InRoadstead(ship,town)&&(!crew||HasCrew(ship)));
    private Settlement? CrownPort(Nation n,int id)=>MissionStop(n,id) is {Capital:false} town?town:null;
    private static void EndHarbourWatch(SeatState s)
    {
        s.Set("anchorage",0);s.Set("watchEnd",0);s.Set("proved",0);
    }
    private static void EndPortOffer(SeatState s){s.Set("patentTown",0);s.Set("patentEnd",0);}
    private void WithdrawPatent(Nation n,bool failed)
    {
        var s=n.Seat;
        var town=CrownPort(n,s.Read("protectorate"));
        if(town!=null)MandateLoyalty(town,failed?-8:-3);
        Minute(n,"Royal protection ended",failed?"The crown lost access or missed its resupply. The district keeps its ordinary government.":
            "Royal support ended. Local ownership and naval orders are unchanged.",failed?-5:-2);
        if(failed)s.Add("lapses",1);
        s.Set("protectorate",0);s.Set("warden",0);s.Set("lastConvoy",0);s.Set("convoyBy",0);s.Set("overseas",0);
    }

    private void RoyalChartDay(Nation n)
    {
        var s=n.Seat;
        int V(string k)=>s.Read(k);
        void Set(string k,int value)=>s.Set(k,value);
        if(V("return")>0)
        {
            var ship=CrownShip(n,V("flagship"));
            if(ship!=null&&V("expedition")>0)
            {
                var origin=new Point(V("chartX")/10f,V("chartY")/10f);
                Set("range",Math.Max(V("range"),(int)ship.Position.DistanceTo(origin)));
                // Home waters can produce ordinary charts. A patent needs
                // evidence of a crewed arrival from outside this roadstead.
                if(V("range")>=8&&V("landfall")==0&&V("admiral")>0&&DefenceCaptain(n,ship.Id,V("admiral"))!=null)
                {
                    var town=VotingTowns(n).FirstOrDefault(t=>!t.Capital&&t.Residents>0&&
                        t.Center.DistanceTo(origin)>18&&InRoadstead(ship,t));
                    if(town!=null)
                    {
                        Set("landfall",town.Id);
                        Minute(n,"Regional landfall",$"The expedition recorded {town.Name}. Keep the flagship afloat until review.");
                    }
                }
            }
            if(Day>=V("return"))
            {
                if(ship!=null&&(V("expedition")==0||V("range")>=8))
                {
                    s.Add("charts",1);s.Add("surveys",1);
                    var officer=SurveyOfficer(n,ship);
                    var town=CrownPort(n,V("landfall"));
                    bool verified=town is {Residents:>0}&&DefenceCaptain(n,ship.Id,V("admiral"))!=null;
                    if(verified)Set("charted",town!.Id);
                    Minute(n,"Survey returned",verified?$"{town!.Name} can seek a patent after five days of crewed protection.":
                        "The chart entered the royal archive.",3);
                    RoyalHonour(n,officer,"Served on the royal hydrographic survey.");
                }
                else if(ship==null)
                {
                    s.Add("losses",1);
                    if(V("family")==0)Set("family",V("nextKin"));
                    Minute(n,"Expedition lost","The flagship did not return. The mariners’ fund is open.",-5);
                }
                else Minute(n,"Inshore voyage","The ship stayed too close to home to chart new water.",-3);
                Set("return",0);Set("expedition",0);Set("landfall",0);Set("admiral",0);Set("nextKin",0);
            }
        }
        if(V("charted")>0&&CrownPort(n,V("charted"))==null)Set("charted",0);
        if(V("anchorage")>0)
        {
            var port=CrownPort(n,V("anchorage"));
            var ship=port==null?null:GuardShip(n,port,false);
            if(ship==null)
            {
                EndHarbourWatch(s);if(port!=null)MandateLoyalty(port,-12);
                Minute(n,"Naval protection withdrawn","The harbour no longer has an escort.",-5);
            }
            else
            {
                if(V("proved")!=0&&(port!.Residents==0||!HasCrew(ship)&&GuardShip(n,port,true)==null))Set("proved",0);
                if(Day>=V("watchEnd"))
                {
                    bool patent=V("proved")!=0;
                    if(patent){Set("patentTown",port!.Id);Set("patentEnd",Day+8);}
                    EndHarbourWatch(s);s.Add("escorts",1);
                    Minute(n,"Harbour secured",port!.Name+(patent?" may accept a royal patent within eight days.":" completed five days of naval cover."),5);
                }
            }
        }
        if(V("patentTown")>0&&(Day>V("patentEnd")||CrownPort(n,V("patentTown"))==null))
        {
            EndPortOffer(s);Minute(n,"Unclaimed patent","The offer closed. Another watch can secure a new offer.");
        }
        if(V("protectorate")>0&&(Day>V("convoyBy")||CrownPort(n,V("protectorate")) is not {Residents:>0}))
            WithdrawPatent(n,true);
    }

    private void RoyalChartBoard(Nation n,SeatBoard b)
    {
        var s=n.Seat;
        int V(string k)=>s.Read(k);
        void Set(string k,int value)=>s.Set(k,value);
        void Offer(string id,string name,string detail,int price,int priority,Action action,string? reason=null)=>
            b.Offer(id,name,detail,price,reason,priority,()=>{action();return detail;});

        int stage=RoyalStage(n),term=7-stage,window=4+stage,charts=V("charts");
        bool outAtSea=V("return")!=0,onWatch=V("anchorage")!=0;
        var people=Trials(n).Where(c=>c.Id!=n.Leader?.Citizen).ToArray();
        var tutor=people.FirstOrDefault();
        var ships=State.Vessels.Values.Where(v=>v.Nation==n.Id&&v.Health>0).ToArray();
        var flagship=CrownShip(n,V("selection"))??ships.FirstOrDefault(v=>v.Moving&&HasCrew(v))??
            ships.FirstOrDefault(HasCrew)??ships.FirstOrDefault();
        var captain=flagship==null?null:SurveyOfficer(n,flagship);
        var family=captain==null?null:people.FirstOrDefault(c=>CommonHouse(c,captain)||ImmediateFamily(c,captain));
        var recipient=Competitor(n,V("family"));
        var charted=CrownPort(n,V("charted"));
        var harbour=charted!=null&&ships.Any(v=>InRoadstead(v,charted))?charted:
            VotingTowns(n).FirstOrDefault(t=>!t.Capital&&ships.Take(8).Any(v=>InRoadstead(v,t)));
        var watch=CrownPort(n,V("anchorage"));
        var offer=CrownPort(n,V("patentTown"));
        var protectedTown=CrownPort(n,V("protectorate"));
        bool island=offer!=null&&!SameShore(n.Capital,offer.Center);
        var station=offer==null?null:ships.FirstOrDefault(v=>InRoadstead(v,offer)&&HasCrew(v));
        var officer=station==null?null:SurveyOfficer(n,station);
        var supply=protectedTown==null?null:ships.FirstOrDefault(v=>InRoadstead(v,protectedTown)&&HasCrew(v));
        bool stocked=protectedTown!=null&&CanPayNearby(n.Id,new(){[R.Wood]=2},protectedTown.Center);
        string service=protectedTown==null?"No royal patent":$"{protectedTown.Name} · Resupply by day {V("convoyBy")}";
        b.Describe("Royal chart room",$"Voyage due {V("return")} · Charts {charts} · Memorials owed {V("losses")}\n"+
            $"Survey progress {V("range")}/8 · Watch {watch?.Name??"None"} · Term {term} days\n"+
            $"{service} · Convoy window {window} days · Trust {s.Trust} · Authority {s.Legitimacy}");
        b.Badge("Master of the currents",charts>=3&&V("surveys")>0);
        if(V("losses")>0)b.Warn("Families await compensation after a lost voyage.");
        else if(protectedTown!=null&&Day>=V("convoyBy")-1&&!stocked)
            b.Warn("A royal patent is at risk. Bring two timber to the protected district or surrender the title.");
        else if(protectedTown!=null&&Day>=V("convoyBy")-1&&supply==null)
            b.Warn("The station needs a crewed vessel within 18 m for resupply.");

        Offer("sail","Commission a hydrographic survey",$"Move ship #{flagship?.Id??0} at least 8 m from its start within {term} days. A surviving voyage earns a chart worth 4% sailing. Existing ship orders stand.",12,
            flagship is {Moving:true}&&captain!=null&&charts<4&&V("losses")==0?10:0,()=>{
                Set("flagship",flagship!.Id);Set("selection",0);Set("return",Day+term);Set("range",0);Set("expedition",1);
                Set("admiral",captain?.Id??0);Set("nextKin",family?.Id??0);Set("landfall",0);
                Set("chartX",(int)MathF.Round(flagship.Position.X*10));Set("chartY",(int)MathF.Round(flagship.Position.Y*10));
            },flagship==null||outAtSea?"Requires an available national ship.":null);
        if(!outAtSea)
        foreach(var vessel in ships.Where(v=>v!=flagship).Take(6))
            Offer("select"+vessel.Id,"Name flagship #"+vessel.Id,$"Select this {vessel.Kind} for the next commission. No sailing order is issued.",0,0,()=>Set("selection",vessel.Id));
        Offer("archive","Publish the royal charts","Release one exclusive chart to gain 8 trust. Surrender its 4% sailing bonus.",0,
            charts>=4&&s.Trust<65?7:0,()=>{s.Add("charts",-1);RoyalTrust(s,8);},charts==0?"No charts.":null);
        Offer("station","Place a harbour under royal protection",$"Spend one chart. Support {harbour?.Name??"a regional port"} for five days. Loyalty +10. Keep a ship within 18 m. A charted landfall needs crewed cover for a patent.",5,
            harbour!=null&&V("patentTown")==0&&protectedTown==null&&(charted==harbour||harbour.Loyalty<60)?9:0,()=>{
                Set("anchorage",harbour!.Id);Set("watchEnd",Day+5);s.Add("charts",-1);MandateLoyalty(harbour,10);
                Set("proved",charted==harbour&&harbour.Residents>0&&ships.Any(v=>InRoadstead(v,harbour)&&HasCrew(v))?1:0);
            },harbour==null||charts==0||onWatch?"Requires a chart and a ship near an open regional settlement.":null);
        Offer("relief","Endow the mariners’ fund",recipient==null?"Close the outstanding memorials for lost vessels.":
            $"The fund pays 8 gold to {recipient.PersonalName}, a recorded household or family contact. Close outstanding memorials.",8,20,()=>{
                if(recipient!=null){recipient.Wealth+=8;RoyalMood(recipient,4);s.Add("familyPayments",1);}
                Set("losses",0);Set("family",0);
            },V("losses")==0?"No outstanding losses.":null);
        Offer("school","Teach navigation ashore","Two courses produce one coastal chart. The tutor gains 2 happiness. A course cannot establish an overseas claim.",8,
            charts<3&&(flagship==null||!flagship.Moving)?3:0,()=>{
                RoyalMood(tutor,2);s.Add("course",1);if(V("course")==2){s.Add("charts",1);Set("course",0);}
            });

        string territory=island?"overseas possession":"coastal district";
        if(offer!=null||protectedTown==null)
            Offer("patent","Issue a royal patent",$"Commit 3 local timber for {offer?.Name??"a protected harbour"}. This {territory} gains 5 loyalty. Trade +{(island?9:5)}% while supplied. Resupply every {window} days.",4,16,()=>{
                SpendNear(n.Id,R.Wood,3,offer!.Center);Set("protectorate",offer.Id);Set("overseas",island?1:0);
                Set("warden",officer!.Id);Set("convoyBy",Day+window);Set("lastConvoy",Day);s.Add("patents",1);
                if(island)s.Add("possessions",1);
                MandateLoyalty(offer,5);EndPortOffer(s);
                RoyalHonour(n,officer,$"Accepted the naval warrant for {offer.Name}.");
            },V("protectorate")!=0?"Only one district can hold a patent.":offer==null||Day>V("patentEnd")?
                "Record a crewed landfall, then cover that district for five days.":offer.Residents==0||officer==null?
                "Needs a populated district and a crewed vessel within 18 m.":!CanPayNearby(n.Id,new(){[R.Wood]=3},offer.Center)?
                "Bring three timber to the district.":null);
        if(V("protectorate")!=0)
        {
            Offer("convoy","Supply the station",$"Use 2 local timber at {protectedTown?.Name??"the harbour"} with a crewed ship within 18 m. Renew for {window} days and add 2 local loyalty.",0,
                Day>=V("convoyBy")-1?24:0,()=>{
                    SpendNear(n.Id,R.Wood,2,protectedTown!.Center);Set("lastConvoy",Day);Set("convoyBy",Day+window);s.Add("convoys",1);
                    MandateLoyalty(protectedTown,2);
                },protectedTown==null||protectedTown.Residents==0||Day>V("convoyBy")?"The district is unavailable.":
                    Day<V("lastConvoy")+2?"Wait two days after the last supply.":supply==null||!stocked?
                    "A crewed ship and two nearby timber are required.":null);
            Offer("relinquish","End the patent","Give up royal protection. Lose 3 local loyalty and 2 trust. Ship orders and territory are unchanged.",0,0,()=>WithdrawPatent(n,false));
        }
    }
}
