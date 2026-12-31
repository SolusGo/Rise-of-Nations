using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void KinRoutes(Nation n,SeatBoard b,int stage)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Add(string key,int delta=1)=>s.Add(key,delta);
        void Brief(string detail)=>b.Describe(b.Title,b.Briefing+"\n"+detail);
        void Act(string id,string title,string detail,int price,int priority,string? issue,Action action)=>
            b.Offer(id,title,detail,price,issue,priority,()=>{action();return detail;});
        IEnumerable<Citizen> Volunteers()=>Trials(n).Where(c=>CareVolunteer(n,c.Id)!=null);
        Citizen? Member(string key)=>Competitor(n,V(key));
        string? service=V("kinService")>0?"An earlier agreement is still active.":null;
        switch(s.Number)
        {
            case 111:
            {
                var town=CollectiveTown(n,V("ford"));
                // Check only the land already charted by this nation. The
                // existing inland crossing remains useful on dry maps.
                bool coast=false;
                if(town!=null)
                    for(int i=0;i<16 && !coast;i++)
                    {
                        Point p=town.Center+Point.Polar(i*MathF.Tau/16,18+stage*3);
                        coast=Math.Abs(p.X)<Terrain.Half && Math.Abs(p.Y)<Terrain.Half &&
                            VisibilityAt(n.Id,p)!=Sight.Unexplored && Terrain.Height(p)<=0;
                    }
                Brief($"Charted shoreline {(coast?"in reach":"not found")} · two-day circuits {V("voyages")} · next return day {V("voyage")} · trade support {V("kinService")} days.");
                if(V("missed")!=0)b.Warn("A ferry missed its connection. Renew maintenance and promise another circuit.");
                Act("circuit",coast?"Promise a shoreline circuit":"Promise an inland circuit",
                    $"Maintain capital access and a working ferry for two consecutive reviews. Gain four loyalty and 8% trade for {3+stage} days. Charted water reduces the cost by two.",coast?1:3,
                    V("maintenance")>=4?12:0,service??(town==null || !town.CapitalAccess || V("boats")<2 || V("maintenance")<3 || V("voyage")>0?
                    "Needs a connected crossing with two ferry days and three maintenance.":null),()=>
                {
                    Set("port",town!.Id);Set("voyage",Day+2);Set("expected",V("returns")+1);Set("missed",0);
                });
                break;
            }
            case 112:
            {
                var caretaker=Member("custodian");
                var proxy=Volunteers().Where(c=>c!=caretaker && c.Id!=V("record"))
                    .OrderByDescending(c=>c.Parent==V("record")).ThenByDescending(c=>c.Family==caretaker?.Family).ThenBy(c=>c.Age).FirstOrDefault();
                Brief($"Designated successor {Member("successor")?.PersonalName??"none"} · inherited vows {V("inherited")} · recorded witness #{V("record")}.");
                Act("bequest","Designate a successor",$"{proxy?.PersonalName??"A younger witness"} inherits this particular vow if the custodian leaves. Children of the recorded person have priority. Allow {2+stage} days to fulfil an inherited promise.",2,
                    caretaker?.Health<65?15:5,proxy==null || caretaker==null || V("vow")==0 || V("successor")>0 || V("succeeded")!=0?
                    "One successor per outstanding promise. A third willing witness is required.":null,()=>
                {
                    Set("successor",proxy!.Id);
                    Record(HistoricalEventKind.Community,n.Id,proxy.Id,proxy.PersonalName,proxy.Position,
                        $"Accepted responsibility for {caretaker!.PersonalName}’s family vow.",V("record"));
                });
                break;
            }
            case 113:
            {
                int forest=V("grove")-1;
                if((uint)forest>=Terrain.Deposits.Count || Terrain.Deposits[forest].Kind!=DepositKind.Forest)break;
                var tree=Terrain.Deposits[forest];
                int radius=(int)tree.Radius+15+stage*5;
                var families=_people.Around(tree.Position,radius).Where(c=>CareVolunteer(n,c.Id)!=null &&
                    c.Position.DistanceTo(tree.Position)<=radius).DistinctBy(c=>c.Family).Take(6).ToArray();
                Brief($"Ceremonial gatherings {V("gathered")} · {families.Length} families present within {radius} m · influence {V("kinService")} days.");
                Act("gather","Hold a grove assembly",$"Hear {string.Join(", ",families.Select(c=>c.PersonalName))}. Spend two buffer days. Each family’s caucus gains two support and public influence rises by 9% for {4+stage} days.",3,11,
                    service??(families.Length<2 || V("buffer")<2 || V("damage")!=0?"Two volunteer families must be near an undamaged grove with two buffer days.":null),()=>
                {
                    foreach(var person in families)CollectiveSide(s,Interest(person),2);
                    Add("buffer",-2);Add("gathered");Set("kinService",4+stage);
                    Record(HistoricalEventKind.Community,n.Id,forest+1,"Grove assembly",tree.Position,$"{families.Length} families heard.",families[0].Id);
                });
                break;
            }
            case 114:
            {
                int from=KinHomeTown(n,V("guest")),to=KinHomeTown(n,V("host"));
                Brief($"Cross-town unions {V("unions")} · registered towns {V("kinTownA")} and {V("kinTownB")} · road cooperation {V("kinService")} days.");
                Act("union","Register a two-town charter",$"Keep both homes in separate free towns through the pledge. Earn seven regional support and 10% roadworks for {4+stage} days. If the charter fails a breach remains.",2,16,
                    service??(from==0 || to==0 || from==to || V("pledged")<=Day || V("kinTownA")!=0?
                    "Both pledged households need homes in different free settlements.":null),()=>
                {Set("kinTownA",from);Set("kinTownB",to);Set("initialTies",V("ties"));});
                break;
            }
            case 115:
            {
                int reserve=Math.Max(10,s.Reserve);
                string target=CurrentSeason switch
                {
                    Season.Spring=>"95% meal coverage",Season.Summer=>$"{reserve} treasury gold",
                    Season.Autumn=>"positive timber, stone or iron output",_=>"all adult residents housed"
                };
                Brief($"Seasonal programmes completed {V("programmes")} · next deadline {V("programmeEnd")} · target {target}.");
                if(V("broken")!=0)b.Warn("The seasonal delegation failed its programme. Publish the shortfall to rebuild support.");
                Act("programme","Publish seasonal priorities",$"Keep the speaker in office and maintain {target} for two daily reviews. Gain four trust and {5+stage} support from {KinSeasonInterest(V("season"))}.",2,8,
                    V("broken")>0 || DaysToNextSeason<=2 || Member("speaker")==null || V("programmeEnd")!=0 || V("season")!=(int)CurrentSeason+1 || V("termClose")==Day+DaysToNextSeason?
                    "A current speaker needs two reviews before turnover. One programme per season.":null,()=>
                {
                    Set("author",V("speaker"));Set("planSeason",V("season"));Set("summerReserve",reserve);
                    Set("programmeEnd",Day+2);Set("termClose",Day+DaysToNextSeason);
                });
                Act("report","Publish the shortfall","Acknowledge failure. Lose two authority to reopen programmes next season.",0,13,
                    V("broken")==0?"No broken programme.":null,()=>{Set("broken",0);s.Legitimacy=Math.Max(0,s.Legitimacy-2);});
                break;
            }
            case 116:
            {
                Brief($"Available mandate through day {V("mandateEnd")} · speeches {V("speeches")} · relief grants {V("reliefGrants")}.");
                string? closed=V("mandateEnd")<Day?"Obtain an unspent mandate with an absolute majority present.":null;
                var term=n.Ministry.Current;
                int skill=(int)LeadershipSkill.Speaking;
                Act("acclaim","Hear the leader",$"Use the mandate to improve the current leader’s public speaking by {1+stage/2}. Give up the household grant.",2,10,
                    closed??(term==null || term.Skills[skill]>=100?"A serving leader needs room to learn.":null),()=>
                {
                    term!.Skills[skill]=Math.Min(100,term.Skills[skill]+1+stage/2);Set("mandateEnd",0);Add("speeches");
                });
                var delegates=Volunteers().Where(c=>c.Position.DistanceTo(n.Capital)<=V("radius")).OrderBy(c=>c.Wealth)
                    .DistinctBy(HouseholdAccount).Take(2+stage).ToArray();
                Act("grant","Vote a household grant",$"Pay each of the {delegates.Length} least wealthy participating households one treasury gold. Spend the mandate and gain four labour support.",
                    delegates.Length,s.Census.Unhoused>0?15:7,closed??(delegates.Length==0?"No household delegates remain nearby.":null),()=>
                {
                    foreach(var delegateNow in delegates)delegateNow.Wealth+=1;
                    Set("mandateEnd",0);Add("reliefGrants",delegates.Length);CollectiveSide(s,PoliticalInterest.Labour,4);
                });
                break;
            }
            case 117:
            {
                var town=CollectiveTown(n,V("passTown"));
                Brief($"Road repairs {V("restored")} · two packs and two timber repair a damaged pass road. Normal connection rules still apply.");
                if(town==null)break;
                foreach(var road in ReviewSites(n.Id).Where(site=>site.Nation==n.Id && site.Kind==B.Road && site.Complete &&
                    site.Health>0 && site.Health<MaxStructureHealth(site) && site.Improvement==null &&
                    site.Position.DistanceTo(town.Center)<=32+stage*6 &&
                    (SettlementOf(site) is not {} district || Occupant(district)==null)).Take(3))
                {
                    var at=BuildingEntrance(road);
                    float repair=Math.Min(MaxStructureHealth(road)-road.Health,12+stage*5);
                    Act("pass-"+road.Id,"Repair road #"+road.Id,$"Restore {repair:0} health near {town.Name}. Spend two timber and two packs to settle one closure.",1,
                        V("closures")>0?16:8,V("supplies")<2 || !CanPayNearby(n.Id,new(){[R.Wood]=2},at)?"Need two timber nearby and two available packs.":null,
                        ()=>{SpendNear(n.Id,R.Wood,2,at);Add("supplies",-2);road.Health+=repair;Add("restored");Set("closures",Math.Max(0,V("closures")-1));});
                }
                break;
            }
            case 118:
            {
                var pair=Volunteers().DistinctBy(HouseholdAccount).Take(2).ToArray();
                Brief($"Household watch {Member("lookoutA")?.PersonalName??"vacant"} and {Member("lookoutB")?.PersonalName??"vacant"} · chartered watches {V("watches")}.");
                Act("relief","Rotate rescue responsibility",$"Pay two willing households one gold each. Extend the watch by up to {2+stage} days and clear one fishing grievance. If either lookout leaves early, the grievance returns.",
                    2,V("pressure")>0?12:4,V("lookoutA")!=0 || V("watch")==0 || V("watch")>=6 || pair.Length<2?
                    "A running watch needs room for a shift and two independent household volunteers.":null,()=>
                {
                    Set("lookoutA",pair[0].Id);Set("lookoutB",pair[1].Id);foreach(var c in pair)c.Wealth+=1;
                    Set("watch",Math.Min(6,V("watch")+2+stage));Set("pressure",Math.Max(0,V("pressure")-1));Add("watches");
                });
                break;
            }
            case 119:
            {
                var narrator=Member("narrator");var listener=Member("listener");
                Brief($"Attested stories {V("testimony")} · preserved verses {V("memory")}/2. When a narrator leaves, preserved verses may be handed to a successor.");
                // Only offer recent domestic events, with an explicit visibility
                // check and stable append-only history index to prevent repeats.
                int offered=0;
                for(int i=State.History.Count-1;i>=Math.Max(V("told"),State.History.Count-80) && offered<3;i--)
                {
                    var e=State.History[i];
                    if(e.Nation!=n.Id || e.Witnesses is {} seen && !seen.Contains(n.Id) ||
                        e.Kind is not (HistoricalEventKind.SettlementFounded or HistoricalEventKind.StructureCompleted or
                        HistoricalEventKind.Birth or HistoricalEventKind.Honour or HistoricalEventKind.Technology or HistoricalEventKind.Rescue))continue;
                    int index=i+1;offered++;
                    Act("remember-"+index,"Recall "+e.Name,$"Day {e.Day} · {e.Kind}. Teach one verse to {listener?.PersonalName??"the listener"} and safeguard one already known. Earlier events then leave the shortlist.",2,
                        V("memory")<2?9:0,narrator==null || listener==null || V("verses")==0 || V("memory")>=2?
                        "A narrator and listener need one known verse and room in the record.":null,()=>
                    {
                        Set("told",index);Add("testimony");Add("memory");Set("verses",Math.Min(6,V("verses")+1));Set("lastTelling",Day);
                        Set("forgotten",0);CollectiveSide(s,PoliticalInterest.Scholarship,2+stage);
                    });
                }
                break;
            }
            case 120:
            {
                var bearer=Member("envoy");
                var recipient=Trials(n).Where(c=>bearer!=null && CareReceiver(n,c) && HouseholdAccount(c)!=HouseholdAccount(bearer) &&
                    c.Id!=V("recipient") && c.Hunger>=12).MaxBy(c=>c.Hunger);
                var meal=CollectiveMeal(n,recipient,2);
                Brief($"Food gifts {V("supperGifts")} · the next meal goes to the hungriest eligible household. Only one obligation may be outstanding.");
                b.Offer("provisions","Give a ceremonial meal",$"Serve {recipient?.PersonalName??"a hungry household"} a full local meal. Preserve two days of reserves. Request two gold after {6-stage} days or waive the obligation.",0,
                    V("due")>0 || bearer==null?"Appoint an envoy and settle any previous obligation.":meal.Reason,recipient?.Wealth>=2?11:0,()=>
                {
                    int gifts=V("supperGifts");string text=CollectiveServe(n,recipient!,meal.Store,meal.Kind,"supperGifts");
                    if(gifts!=V("supperGifts"))
                    {
                        Set("recipient",recipient!.Id);Set("due",Day+6-stage);Add("gifts");CollectiveSide(s,PoliticalInterest.Commerce,3);
                    }
                    return text;
                });
                break;
            }
        }
    }
}
