using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Volunteers may decline before and during service. Political decisions
    // never overwrite a citizen's own belief, family or civilian assignment.
    private static bool SynodWilling(Citizen c) => c.Happiness>=55 && c.Health>=60 && c.Hunger<32 &&
        c.AgentMission==0 && c.Embarked==0 && c.Unit==null && c.Migration==null;
    private Citizen? SynodVolunteer(Nation n,int id) => Competitor(n,id) is {} c && SynodWilling(c)?c:null;
    private Building? SynodHost(Nation n,int id) =>
        State.Buildings.TryGetValue(id,out var site) && InstitutionalHost(n,site) ? site : null;

    private static void SynodDivision(SeatState s,int change) =>
        s.Set("division",Math.Clamp(s.Read("division")+change,0,12));

    private static string SynodEra(int grade)=>grade switch
    {
        0=>"Oral tradition",1=>"Handwritten charters",2=>"Printed records",3=>"Public broadcasts",_=>"Distributed archives"
    };

    // Keep councils local to the opening settlement unless an actual second
    // shrine or hospice is present. Trials uses the bounded census shortlist.
    private void SynodBoard(Nation n,SeatBoard b)
    {
        var s=n.Seat;
        int grade=CurrentAge(n.Id) switch {>=14=>4,>=11=>3,>=8=>2,>=5=>1,_=>0};
        var local=Trials(n);
        var volunteers=local.Where(SynodWilling).ToArray();
        int V(string k,int fallback=0)=>s.Read(k,fallback);
        void Set(string k,int value)=>s.Set(k,value);
        void Add(string k,int value=1)=>s.Add(k,value);
        void Detail(string title,string report,string goal,bool earned,string? crisis=null)
        {
            b.Describe(title,$"{n.Leader?.Name??"Vacancy"} · {SynodEra(grade)}\n{report}\nGoal · {goal}");
            b.Badge(goal,earned);
            if(crisis!=null)b.Warn(crisis);
        }
        void Act(string id,string label,string help,int cost,string? block,int ai,Func<string> apply)=>
            b.Offer(id,label,help,cost,block,ai,apply);
        IEnumerable<Building> Sites()=>ReviewSites(n.Id).Where(site=>InstitutionalHost(n,site));
        int days=V("days"), division=V("division");
        switch(s.Number)
        {
            case 136:
            {
                int authority=V("authority",55),mandate=V("mandate");
                string charge=mandate switch{1=>"Feed households",2=>"Shelter households",3=>"Keep wage tax low",_=>"No reading"};
                Detail("The book of mandates",$"Spiritual authority {authority}/100 · {charge} · Review in {days} days · Kept {V("kept")}\n"+
                    "Interpret the annual charge. Clergy support grows with authority. A broken mandate costs authority and confidence.",
                    "Honour three mandates and reach 75 authority",V("kept")>=3 && authority>=75,
                    authority<30?"Worshippers have lost confidence. Seek reconciliation with the gathering.":null);
                void Interpret(string id,string label,string aim,int type,int priority)
                {
                    Act(id,label,$"Meet the condition in {3+grade} days. {aim} Success adds twelve authority. Failure costs fifteen.",3,
                        days>0?"A reading remains binding.":null,priority,()=>
                        {Set("days",3+grade);Set("mandate",type);return $"{label} · {aim}";});
                }
                Interpret("interpret","Interpret the harvest passage","Reach 99% meal coverage.",1,n.MealCoverage>=.99f?82:28);
                Interpret("shelter","Interpret the house passage","Shelter all surveyed adults.",2,s.Census.Unhoused==0?83:24);
                Interpret("restraint","Interpret the tribute passage","Keep wage tax at or below 14%.",3,n.Tax<=.14f?75:0);
                Act("reconcile","Seek reconciliation","Open a public gathering to restore fifteen spiritual authority. Lose four political authority.",1,
                    authority>=50?"Public confidence is sufficient.":null,99,()=>
                    {Set("authority",authority+15);s.Legitimacy=Math.Max(0,s.Legitimacy-4);return "Local congregations accepted reconciliation.";});
                break;
            }
            case 137:
            {
                int record=-1;
                for(int i=State.History.Count-1;i>=V("cursor") && i>=State.History.Count-256;i--)
                    if(State.History[i].Nation==n.Id){record=i;break;}
                var entry=record>=0?State.History[record]:null;
                int copies=V("copies"),privilege=V("privilege");
                Detail("The sacred register",$"Preserved records {copies}/12 · Risk {division}/12 · Privilege {(privilege==1?"Teaching":privilege==2?"Legal precedent":"none")}\n"+
                    "Only new events in the national chronicle may be copied. An unprotected archive slowly deteriorates.",
                    "Preserve six records and grant a privilege",copies>=6 && privilege!=0,
                    division>=7?"Manuscripts are deteriorating. Restore the archive before another volume is lost.":null);
                Act("copy","Preserve the latest record",entry==null?"Await a new historical event.":$"Copy day {entry.Day} · {entry.Name} · {entry.Cause}.",3,
                    copies>=12?"All shelves occupied.":entry==null?"No uncopied record.":null,82,()=>
                    {Set("cursor",record+1);Add("copies");return $"Preserved {entry!.Name}, day {entry.Day}.";});
                foreach(bool teaching in new[]{true,false})
                    Act(teaching?"readers":"precedent",teaching?"Charter a school of readers":"Claim archival precedent",
                        teaching?"Two copies permit an 11% research bonus.":"Two copies permit an 11% influence bonus.",2,
                        copies<2?"Preserve two volumes.":privilege==(teaching?1:2)?"Privilege active.":null,privilege==0?89:0,()=>
                        {Set("privilege",teaching?1:2);return teaching?"Readers admitted to the archives.":"Precedents published for the court.";});
                Act("restore","Rebind the archive",$"Reset deterioration and protect the collection for {5+grade} days.",2,
                    days>0?"The archive is protected.":null,division>=5?99:record<0?30:0,()=>
                    {Set("division",0);Set("days",5+grade);return "Conservators secured the collection.";});
                break;
            }
            case 138:
            {
                int hosts=V("hosts"),kits=V("kits");
                var site=Sites().Where(t=>t.Kind is B.TownHall or B.Clinic or B.Hospital or B.MeetingHouse)
                    .Where(t=>Enumerable.Range(0,hosts).All(i=>V("host"+i)!=t.Id)).MinBy(t=>t.Id);
                bool Near(Citizen person)=>Enumerable.Range(0,hosts).Any(i=>SynodHost(n,V("host"+i)) is {} place &&
                    person.Position.DistanceTo(place.Position)<=16+grade*3 && SameShore(place.Position,person.Position));
                var injured=local.Where(c=>c.Health<95 && c.AgentMission==0 && Near(c)).MinBy(c=>c.Health);
                var traveller=local.FirstOrDefault(c=>c.Moving && c.Unit==null && c.AgentMission==0 && Near(c));
                Detail("The hospitaller circuit",$"Operating hospices {hosts}/3 · Care kits {kits}/20 · Wounds treated {V("treated")} · Travellers welcomed {V("visits")}\n"+
                    $"A patient must be on the same shore within {16+grade*3} metres. Protection covers civilian care, with no combat immunity.",
                    "Treat three wounds and welcome a traveller",V("treated")>=3 && V("visits")>0,
                    hosts>0 && kits==0?"Hospices are out of supplies. Restock the care network.":null);
                Act("hospice","Open a protected hospice",$"Designate site #{site?.Id} as a sanctuary with four care kits.",5,
                    hosts>=3?"Maximum three hospices.":site==null?"Build another hall, clinic, hospital or meeting house.":null,hosts==0?95:32,()=>
                    {Set("host"+hosts,site!.Id);Add("hosts");Set("kits",Math.Min(20,kits+4));return $"Sanctuary established at site #{site.Id}.";});
                Act("supply","Supply care kits","Fund five kits. One kit is consumed per patient.",3,
                    hosts==0?"Establish a sanctuary.":kits>15?"The supply cabinet is full.":null,kits<2?98:0,()=>
                    {Add("kits",5);return "Five care kits delivered.";});
                Act("wound","Treat a wound",$"{injured?.Name} recovers up to 15 health.",0,kits==0 || injured==null?"Needs a kit and a wounded resident within range.":null,91,()=>
                {Add("kits",-1);Add("treated");Set("patient",injured!.Id);injured.Health=Math.Min(100,injured.Health+15);return $"{injured.Name} received medical care.";});
                Act("guest","Receive a traveller",$"{traveller?.Name} gains five happiness while passing the hospice.",0,
                    kits==0 || traveller==null?"Needs a kit and a passing traveller.":null,78,()=>
                    {Add("kits",-1);Add("visits");traveller!.Happiness=Math.Min(100,traveller.Happiness+5);return $"{traveller.Name} was welcomed.";});
                break;
            }
            case 139:
            {
                var abbot=SynodVolunteer(n,V("abbot"));
                var candidate=volunteers.FirstOrDefault(c=>c.Id!=n.Leader?.Citizen)??volunteers.FirstOrDefault();
                int stores=V("stores"),role=V("discipline");
                Detail("Rule of the cloister",$"Abbot {abbot?.Name??"vacant"} · Self-sufficiency {stores}/8 days · {(role==1?"Cultivation":role==2?"Scholarship":role==3?"Care":"Unchartered")}\n"+
                    "Surplus food production earns days of independent service. Scholarship and care each draw one day of independence per day.",
                    "Provide ten independent service days",V("service")>=10,division>0?"The cloister needs a willing abbot and food surplus. Restore cultivation.":null);
                Act("cloister","Charter a monastery",$"{candidate?.Name} volunteers to administer a cultivation house.",4,
                    abbot!=null?"An abbot is serving.":candidate==null?"Await a healthy willing adult.":null,96,()=>
                    {Set("abbot",candidate!.Id);Set("discipline",1);Set("division",0);return $"{candidate.Name} accepted the charter.";});
                for(int i=1;i<=3;i++)
                {
                    int discipline=i;
                    string label=i==1?"Cultivate gardens":i==2?"Study manuscripts":"Care for neighbours";
                    Act("discipline-"+i,label,$"+{8+grade*2}% "+(i==1?"harvest.":i==2?"research at the expense of independent days.":"recovery at the expense of independent days."),0,
                        abbot==null?"Appoint an abbot.":role==i?"Current discipline.":i!=1 && stores==0?"Build a food surplus first.":null,
                        i==1 && stores<=1?94:i==2 && role==1 && stores>=5?85:0,()=>
                        {Set("discipline",discipline);Set("strength",8+grade*2);Set("division",0);return $"{label} became the cloister discipline.";});
                }
                break;
            }
            case 140:
            {
                int omen=V("omen"),hedge=V("hedge");
                string sign=omen==1?"Food shortage":omen==2?"Public unrest":"No reading";
                Detail("The oracle’s contingency",$"Sign {sign} · Reliability {V("confidence")}% · Test in {days} days · Prepared {(hedge==1?"Provisions":hedge==2?"Public hearings":"none")}\n"+
                    "A reading estimates danger from household needs or approval. Prepare a contingency before the review. The outcome depends on the live campaign.",
                    "Prepare for three realised dangers",V("averted")>=3,division>=3?"Repeated false alarms have discredited the council. Publish an honest account.":null);
                Act("consult","Consult the oracle",$"Interpret household and public signals over {3+grade} days. Readings remain uncertain.",3,
                    days>0?"Await judgement.":null,75,()=>
                    {
                        int risk=Math.Clamp((int)((1-n.MealCoverage)*100)+s.Census.Hungry*3+30,15,90);
                        int unrest=Math.Clamp(90-n.Ministry.Approval,15,90);
                        int pick=risk+RandomInt(Day+n.Id*97,20)>unrest?1:2;
                        Set("confidence",pick==1?risk:unrest);Set("omen",pick);Set("days",3+grade);Set("hedge",0);Add("consultations");
                        return pick==1?"The reading warns of hunger.":"The reading warns of unrest.";
                    });
                foreach(bool food in new[]{true,false})
                    Act(food?"provisions":"hearing",food?"Prepare provisioning":"Prepare a public hearing",
                        food?"Improve harvest by 15% until review. Watch for less than 95% coverage.":"Improve happiness by three until review. Watch for approval below 55%.",2,
                        days==0 || hedge!=0?"Needs an unanswered reading.":null,food==(omen==1)?86:20,()=>
                        {Set("hedge",food?1:2);return "Contingency recorded.";});
                Act("admit","Publish prediction failures","Disclose false alarms and clear division. Lose three authority.",0,
                    division==0?"No failures to disclose.":null,division>=2?95:0,()=>
                    {s.Legitimacy=Math.Max(0,s.Legitimacy-3);Set("division",0);return "The council published its error record.";});
                break;
            }
            case 141:
            {
                var station=SynodHost(n,V("station"));
                var guesthouse=Sites().Where(x=>x.Kind is B.TownHall or B.Marketplace).MinBy(x=>x.Id);
                var route=station==null?null:Sites().Where(x=>x.Id!=station.Id && x.Kind is B.MeetingHouse or B.School or B.CivicOffice)
                    .Where(x=>SameShore(station.Position,x.Position)).MinBy(x=>x.Position.DistanceTo(station.Position));
                int season=(Day-1)%CampaignDate.DaysPerYear/6;
                int attendees=station==null?0:volunteers.Count(c=>c.Position.DistanceTo(station.Position)<=20+grade*3);
                Detail("Seasonal pilgrim roads",$"Guesthouse #{station?.Id??0} · Destination #{V("shrine")} · Calendar quarter {season+1} · Willing guests {attendees}\n"+
                    "Hold one seasonal gathering per quarter. A second, accessible destination increases attendance benefits. Frequent hospitality strains volunteers.",
                    "Welcome guests in all four quarters",V("calendar")==15,division>=4?"The hosts are exhausted. Give the guesthouse a quiet season.":null);
                Act("hostel","Establish a guesthouse",$"Receive nearby guests at site #{guesthouse?.Id}.",4,station!=null?"Guesthouse open.":guesthouse==null?"Needs an operating hall or market.":null,90,()=>
                {Set("station",guesthouse!.Id);return "A guesthouse opened.";});
                Act("route","Mark a pilgrimage route",$"Connect the guesthouse and site #{route?.Id}. Increase trade along the route.",3,
                    route==null || station==null?"Needs a second meeting house, school or civic office on the same shore.":
                    V("shrine")==route.Id?"Route marked.":!StoreReachable(n.Id,BuildingEntrance(station),BuildingEntrance(route),120)?"No accessible route within 120 metres.":null,69,()=>
                    {Set("shrine",route!.Id);return "The route opened to visitors.";});
                Act("festival","Host a seasonal gathering","Willing nearby guests gain three happiness, or five on a marked route. Adds two strain.",2,
                    attendees==0?"No willing guests nearby.":V("quarter")==1+(Day-1)/6?"Gathering held this quarter.":division>=4?"Volunteers need rest.":null,82,()=>
                    {
                        foreach(var c in volunteers.Where(c=>c.Position.DistanceTo(station!.Position)<=20+grade*3))
                            c.Happiness=Math.Min(100,c.Happiness+(V("shrine")>0?5:3));
                        Set("quarter",1+(Day-1)/6);Set("pilgrims",attendees);Set("calendar",V("calendar")|1<<season);SynodDivision(s,2);
                        return $"{attendees} volunteers gathered at the guesthouse.";
                    });
                Act("quiet","Keep a quiet quarter","Clear strain and forgo any remaining gathering this quarter.",0,division==0?"No strain.":null,division>=4?99:0,()=>
                {Set("quarter",1+(Day-1)/6);Set("division",0);return "The hosts rested.";});
                break;
            }
            default: SynodOrders(n,b,volunteers,grade);break;
        }
        SynodServiceBoard(n,b,volunteers,grade);
    }
}
