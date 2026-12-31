using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Keep commitments in the existing national register. These reviews run
    // after the host institution, so interruptions and expiry are visible.
    private void KinReview(Nation n,int stage)
    {
        var s=n.Seat;
        int V(string k)=>s.Read(k);
        void Set(string k,int value)=>s.Set(k,value);
        void Add(string k,int amount=1)=>s.Add(k,amount);
        if(V("kinService")>0)Add("kinService",-1);
        switch(s.Number)
        {
            case 102 when V("watchUntil")>0:
            {
                var town=CollectiveTown(n,V("post"));
                var first=CareVolunteer(n,V("watchA"));var second=CareVolunteer(n,V("watchB"));
                if(town==null || first==null || second==null ||
                    first.Position.DistanceTo(town.Center)>V("reach") || second.Position.DistanceTo(town.Center)>V("reach"))
                {
                    Set("watchUntil",0);Add("disputes");
                    Minute(n,"Boundary watch","A lookout left the district or the land was lost. Hear the resulting appeal.",-3);
                }
                else if(Day>=V("watchUntil"))
                {
                    Set("watchUntil",0);Add("watches");Set("kinService",4+stage);
                    town.Loyalty=Math.Min(100,town.Loyalty+4);Set("disputes",Math.Max(0,V("disputes")-1));
                    Minute(n,"Shared defence",$"{first.PersonalName} and {second.PersonalName} kept watch at {town.Name}.",3);
                }
                break;
            }
            case 104 when V("channel")>0:
            {
                var site=CollectiveSite(n,V("channel"));
                var worker=CareResident(n,V("grower"));
                if(site==null || worker==null || worker.Workplace!=site.Id || V("water")==0 || V("irrigate")==0)
                {
                    Add("dry");Set("channel",0);
                    Minute(n,"Lost allotment","An irrigation promise failed. Restore staffing and water before reallocating the channel.",-3);
                }
                else
                {
                    Add("water",-1);worker.Happiness=Math.Min(100,worker.Happiness+2);
                    if(Day<V("allotment"))break;
                    Set("channel",0);Add("allotments");Set("kinService",3+stage);
                    CollectiveSide(s,PoliticalInterest.Labour,4);Minute(n,"Crop rotation",$"{worker.PersonalName} received the full water allocation.",3);
                }
                break;
            }
            case 108 when V("standard")>0:
            {
                if(V("honour")==0 || V("dispute")>0 || V("winner")!=V("standard") || Competitor(n,V("standard"))==null)
                    Set("standard",0);
                break;
            }
            case 109 when V("censusEnd")>0:
            {
                var herd=HasFood?WildById(V("observed")):null;
                if(herd==null || !CanTrack(n.Id,herd) || herd.Count<V("observedCount") || CareVolunteer(n,V("warden"))==null)
                {
                    Set("censusEnd",0);Set("surveyLoss",1);
                    Minute(n,"Interrupted census","The warden, herd count or line of sight was lost. Surveyors need a new baseline.",-2);
                }
                else if(Day>=V("censusEnd"))
                {
                    Set("censusEnd",0);Add("censuses");Set("kinService",4+stage);
                    Minute(n,"Seasonal census",$"{herd.Name} held at {herd.Count} or more through the last protected day.",3);
                }
                break;
            }
            case 110 when V("restKeeper")>0:
            {
                if(CareVolunteer(n,V("restKeeper"))==null || V("permit")>0)
                {
                    Set("restKeeper",0);Add("exhaustion");Minute(n,"Rest interrupted","The caretaker left or gathering rights resumed prematurely.",-2);
                }
                else if(Day>=V("restEnd"))
                {
                    Set("restKeeper",0);Add("recoveries");Set("kinService",3+stage);
                    Set("exhaustion",Math.Max(0,V("exhaustion")-3));Minute(n,"Rested grounds","The families completed two days without an exclusive permit.",2);
                }
                break;
            }
            case 111 when V("voyage")>0:
            {
                var port=CollectiveTown(n,V("port"));
                if(port==null || port.Id!=V("ford") || !port.CapitalAccess || V("maintenance")==0 || V("returns")<V("expected"))
                {
                    Set("voyage",0);Set("missed",1);Minute(n,"Missed ferry","The landing could not keep scheduled service. Restore the crossing before trying again.",-3);
                }
                else if(Day>=V("voyage"))
                {
                    Set("voyage",0);Add("voyages");Set("kinService",3+stage);
                    port.Loyalty=Math.Min(100,port.Loyalty+4);Minute(n,"Shore circuit",$"A second consecutive ferry reached {port.Name}.",3);
                }
                else Add("expected");
                break;
            }
            case 114 when V("kinTownA")>0 && V("pledged")==0:
            {
                var a=CollectiveTown(n,V("kinTownA"));var b=CollectiveTown(n,V("kinTownB"));
                bool kept=V("ties")>V("initialTies") && a!=null && b!=null &&
                    KinHomeTown(n,V("guest"))==a.Id && KinHomeTown(n,V("host"))==b.Id;
                if(kept)
                {
                    Add("unions");Set("kinService",4+stage);CollectiveSide(s,PoliticalInterest.Regional,7);
                    Minute(n,"Family federation",$"{a!.Name} and {b!.Name} recognised the visiting households.",4);
                }
                else {Set("breach",1);Minute(n,"Fractured charter","The two towns lost their common household agreement.",-3);}
                Set("kinTownA",0);Set("kinTownB",0);
                break;
            }
            case 115 when V("programmeEnd")>0:
            {
                bool met=V("season")==V("planSeason") && V("speaker")==V("author") && Competitor(n,V("author"))!=null &&
                    (V("planSeason") switch
                    {
                        1=>n.MealCoverage>=.95f,
                        2=>n.Treasury>=V("summerReserve"),
                        3=>n.Production[(int)R.Wood]+n.Production[(int)R.Stone]+n.Production[(int)R.Iron]>0,
                        _=>s.Census.Unhoused==0
                    });
                if(!met)
                {
                    Set("programmeEnd",0);Set("broken",1);
                    Minute(n,"Seasonal shortfall","The delegation fell short of its public target. Review the failure before submitting another plan.",-3);
                }
                else if(Day>=V("programmeEnd"))
                {
                    Set("programmeEnd",0);Add("programmes");CollectiveSide(s,KinSeasonInterest(V("season")),5+stage);
                    Minute(n,"Seasonal mandate",$"{CurrentSeason} priorities were met on both reviews.",4);
                }
                break;
            }
            case 118 when V("lookoutA")>0:
            {
                if(V("watch")==0 || CareVolunteer(n,V("lookoutA"))==null || CareVolunteer(n,V("lookoutB"))==null)
                {
                    Set("lookoutA",0);Set("lookoutB",0);
                    if(V("watch")>0){Add("pressure");Minute(n,"Stand down","A shore representative left the watch.",-2);}
                }
                break;
            }
        }
    }

    private int KinHomeTown(Nation n,int id)
    {
        if(Competitor(n,id) is not {} c || State.Buildings.GetValueOrDefault(c.Home) is not {} home ||
            home.Nation!=n.Id || !home.Complete || home.Health<=0)return 0;
        return SettlementOf(home) is {} town && CollectiveTown(n,town.Id)!=null?town.Id:0;
    }

    private static PoliticalInterest KinSeasonInterest(int season)=>season switch
    {
        1=>PoliticalInterest.Labour,2=>PoliticalInterest.Commerce,3=>PoliticalInterest.Industry,_=>PoliticalInterest.Regional
    };

    private void KinOptions(Nation n,SeatBoard b,int stage)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Add(string key,int delta=1)=>s.Add(key,delta);
        void Brief(string detail)=>b.Describe(b.Title,b.Briefing+"\n"+detail);
        void Act(string id,string title,string detail,int price,int priority,string? issue,Action action)=>
            b.Offer(id,title,detail,price,issue,priority,()=>{action();return detail;});
        IEnumerable<Citizen> Invited()=>Trials(n).Where(c=>CareVolunteer(n,c.Id)!=null);
        Citizen? Member(string key)=>Competitor(n,V(key));
        bool Timber(int amount,Point at)=>CanPayNearby(n.Id,new(){[R.Wood]=amount},at);
        void Hail(Citizen c,string text)=>Record(HistoricalEventKind.Honour,n.Id,c.Id,c.PersonalName,c.Position,text);
        void Mood(Citizen c,int value)=>c.Happiness=Math.Clamp(c.Happiness+value,0,100);
        void Pay(Citizen c,int amount)=>c.Wealth+=amount;
        string? service=V("kinService")>0?"An earlier agreement is still active.":null;
        switch(s.Number)
        {
            case 101:
            {
                if(V("meeting")==0)break;
                foreach(int i in new[]{1,2})
                {
                    var family=Member(i==1?"left":"right");
                    if(family==null)continue;
                    Act("grant"+i,"Hear the "+family.Family+" household",
                        $"Transfer two gold to {family.PersonalName} ({family.Happiness:0} happiness). Gain {8+stage} happiness and three support with their caucus.",2,
                        family.Happiness<45?18:0,(V("concessions")&i)!=0?"This family already received a grant.":null,()=>
                    {
                        Set("concessions",V("concessions")|i);Pay(family,2);Mood(family,8+stage);CollectiveSide(s,Interest(family),3);
                    });
                }
                Brief("Harvest talks need both households at 45 happiness. Only one household grant per speaker at each meeting.");
                break;
            }
            case 102:
            {
                var town=CollectiveTown(n,V("boundary"));
                int radius=30+stage*5;
                var pair=Invited().Where(c=>town!=null && c.Position.DistanceTo(town.Center)<=radius)
                    .DistinctBy(c=>c.Family).Take(2).ToArray();
                Brief($"Joint watches {V("watches")} · watch ends day {V("watchUntil")} · stronger defences {V("kinService")} days.");
                Act("watchpost","Share boundary defence",$"Keep {string.Join(" and ",pair.Select(x=>x.PersonalName))} within {radius} m of {town?.Name??"the boundary"} for three days. Spend three local timber. Success clears one appeal and strengthens fortifications by 10% for {4+stage} days.",
                    2,11,service??(town==null || V("watchUntil")>0 || V("claim")!=0 || pair.Length!=2 || !Timber(3,town.Center)?
                    "Settle a claim and provide three timber and two local volunteers from different families.":null),()=>
                {
                    SpendNear(n.Id,R.Wood,3,town!.Center);Set("post",town.Id);Set("reach",radius);
                    Set("watchA",pair[0].Id);Set("watchB",pair[1].Id);Set("watchUntil",Day+3);
                });
                break;
            }
            case 103:
            {
                var guest=Trials(n).Where(c=>CareReceiver(n,c) && c.Hunger>=12).OrderByDescending(c=>c.Home==0).ThenByDescending(c=>c.Hunger).FirstOrDefault();
                var meal=CollectiveMeal(n,guest,2);
                Brief($"Hot meals served {V("hotMeals")} · priority goes to unhoused adults. One meal uses one fuel and food from the nearest pantry.");
                b.Offer("supper","Serve a lodge supper",$"Feed {guest?.PersonalName??"a hungry adult"} and reduce exposure by two. Preserve two days of food.",0,
                    V("fuel")==0 || V("shelters")==0?"Stock a heated shelter.":meal.Reason,V("exposed")>0?18:7,()=>
                {
                    int count=V("hotMeals");string text=CollectiveServe(n,guest!,meal.Store,meal.Kind,"hotMeals");
                    if(count!=V("hotMeals")){Add("fuel",-1);Set("exposed",Math.Max(0,V("exposed")-2));}
                    return text;
                });
                break;
            }
            case 104:
            {
                Brief($"Crop allotments {V("allotments")} · field #{V("channel")} · extra harvest {V("kinService")} days. Losing water or staff creates a dry field.");
                foreach(var worker in Invited().Where(c=>c.Workplace>0 && CollectiveSite(n,c.Workplace)?.Kind is B.Farm or B.Farmhouse or B.Pasture)
                    .DistinctBy(c=>c.Workplace).Take(4))
                {
                    int site=worker.Workplace;
                    Act("branch-"+site,"Supply field #"+site,$"Divert one extra water per day to {worker.PersonalName} for three days while the gates remain open. Earn another 6% harvest for {3+stage} days.",2,
                        V("water")>=5?12:0,service??(V("channel")!=0||V("water")<3||V("irrigate")==0?"Open the gates, store three water and finish any earlier promise.":null),
                        ()=>{Set("channel",site);Set("grower",worker.Id);Set("allotment",Day+3);});
                }
                break;
            }
            case 105:
            {
                var clans=Invited().DistinctBy(c=>c.Family).Take(2).ToArray();
                Brief($"Ceremonial oaths kept {V("oathsKept")} · current witnesses {Member("oath")?.PersonalName??"none"} and {Member("otherClan")?.PersonalName??"none"}.");
                Act("oath","Swear a public covenant",$"Two families witness the muster. Gain {5+stage} regional support if both remain willing and the muster succeeds. Failure creates another default.",2,9,
                    V("pledge")==0 || V("oath")>0 || clans.Length<2?"An open muster needs two willing clan representatives.":null,
                    ()=>{Set("oath",clans[0].Id);Set("otherClan",clans[1].Id);});
                break;
            }
            case 106:
            {
                var elder=Member("elder");var pupil=Member("pupil");
                foreach(var skill in new[]{LeadershipSkill.Foresight,LeadershipSkill.Administration})
                {
                    var term=n.Ministry.Current;int i=(int)skill;
                    Act("teach"+i,"Teach "+skill,$"{elder?.PersonalName??"The elder"} and {pupil?.PersonalName??"the apprentice"} spend two recorded lessons tutoring the leader. Gain {1+stage/2} skill. Delay transfer until more lessons are copied.",1,
                        V("notes")>=6?12:0,elder==null || pupil==null || term==null || term.Skills[i]>=100 || V("notes")<2 || V("lesson")>0?
                            "One tutorial between transfers. Needs a leader with room to learn, two notes and both teachers.":null,()=>
                    {
                        term!.Skills[i]=Math.Min(100,term.Skills[i]+1+stage/2);Add("notes",-2);Set("lesson",1);Add("tutorials");
                        Hail(elder!,$"Taught {skill} to the national leader with {pupil!.PersonalName}.");
                    });
                }
                break;
            }
            case 107:
            {
                var chair=Member("matriarch");
                if(chair==null)break;
                var homes=Trials(n).Where(c=>c.Family==chair.Family || c.Id==V("steward")).Select(c=>c.Home).Distinct();
                Brief($"Family repairs {V("repairs")} · spend two visit days and two local wood at a damaged home belonging to the extended family.");
                foreach(int id in homes)
                {
                    if(State.Buildings.GetValueOrDefault(id) is not {} home || home.Kind is not (B.House or B.TownHall) ||
                        !home.Complete || home.Nation!=n.Id || home.Health<=0 || home.Health>=MaxStructureHealth(home) || home.Improvement!=null ||
                        SettlementOf(home) is {} town && Occupant(town)!=null)continue;
                    var entrance=BuildingEntrance(home);
                    Act("mend-"+id,"Repair home #"+id,$"Restore up to {14+stage*4} health. Existing occupants remain in place.",1,12,
                        V("visits")<2||!Timber(2,entrance)?"Need two days of visits and two timber.":null,()=>
                    {
                        SpendNear(n.Id,R.Wood,2,entrance);home.Health=Math.Min(MaxStructureHealth(home),home.Health+14+stage*4);
                        Add("visits",-2);Add("repairs");
                    });
                }
                break;
            }
            case 108:
            {
                var winner=Member("winner");
                Brief($"Standard bearer {Member("standard")?.PersonalName??"vacant"} · service awards {V("awards")}.");
                Act("standard","Award the standard",$"Recognise {winner?.PersonalName??"the winner"} in the national record. Pay two gold and raise officers’ support by {4+stage}. Fortifications gain 8% while the honour lasts.",
                    2,12,winner==null || winner.ServiceDays<3 || V("honour")==0 || V("dispute")>0 || V("contest")>0 || V("awardedTrial")==V("trials")?
                    "Requires an undisputed current winner with three service days and no prior award for this trial.":null,()=>
                {
                    Hail(winner!,"Received the tribal standard after a public field trial.");Pay(winner!,2);
                    Set("standard",winner!.Id);Set("awardedTrial",V("trials"));Add("awards");CollectiveSide(s,PoliticalInterest.Officers,4+stage);
                });
                break;
            }
            case 109:
            {
                var herd=HasFood?WildById(V("herd")):null;
                var warden=Invited().MaxBy(c=>c.ServiceDays);
                int days=CurrentSeason==Season.Winter?2:3;
                Brief($"Seasonal censuses {V("censuses")} · due day {V("censusEnd")} · tracking benefit {V("kinService")} days.");
                if(V("surveyLoss")!=0)b.Warn("A survey failed. Begin another with a visible herd and a willing warden.");
                Act("warden","Protect a seasonal count",$"Close the surveyed ground for {days} days under {warden?.PersonalName??"a warden"}. Maintain sight and population to gain 8% scouting for {4+stage} days.",3,
                    V("surveyLoss")>0?13:9,service??(herd==null || !CanTrack(n.Id,herd) || herd.Count==0 || warden==null || V("rest")>0 || V("censusEnd")>0?
                    "Requires a visible surveyed herd, available warden and open ground.":null),()=>
                {
                    Set("warden",warden!.Id);Set("observed",herd!.Id);Set("observedCount",herd.Count);
                    Set("rest",days);Set("quota",0);Set("baseline",herd.Count);Set("censusEnd",Day+days);Set("surveyLoss",0);
                });
                break;
            }
            case 110:
            {
                var keeper=Invited().FirstOrDefault(c=>c.Id!=V("collector"));
                Brief($"Rest periods {V("recoveries")} · keeper {Member("restKeeper")?.PersonalName??"none"} · recovery benefit {V("kinService")} days.");
                Act("tend","Tend the resting ground",$"Give up exclusive rights for two days. Keep {keeper?.PersonalName??"a new caretaker"} on hand. Rest removes three strain and improves recovery by 8% for {3+stage} days. Early renewal adds strain.",2,
                    V("exhaustion")>=2?19:0,service??(keeper==null||V("permit")==0||V("restKeeper")>0?"Needs an active permit and a new caretaker.":null),()=>
                {Set("permit",0);Set("harvested",0);Set("restKeeper",keeper!.Id);Set("restEnd",Day+2);});
                break;
            }
            default: KinRoutes(n,b,stage);break;
        }
    }
}
