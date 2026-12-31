using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void CommerceAccountDay(Nation n,int grade)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Add(string key,int amount=1)=>s.Add(key,amount);
        if(V("goodwill")>0)Add("goodwill",-1);
        switch(s.Number)
        {
            case 204 when V("tour")>0:
            {
                var author=CommerceWorker(n,V("tourAuthor"));
                int room=V("room");var site=CollectiveSite(n,room);
                if(author==null || site==null || author.Position.DistanceTo(site.Position)>32+4*grade || !SameShore(author.Position,site.Position))
                {
                    Set("tour",0);Set("cancelled",1);Minute(n,"Reading cancelled","A venue closed or its author could no longer attend.",-2);
                }
                else if(V("tour")==1)
                {
                    Set("tour",0);Set("goodwill",4+grade);Add("tours");CollectiveSide(s,PoliticalInterest.Scholarship,4);
                    Minute(n,"Reading complete",$"{author.PersonalName} presented edition {V("edition")} in reading room #{room}.",3);
                }
                else Add("tour",-1);
                break;
            }
            case 208 when V("relayDays")>0:
            {
                int id=V("remote");
                if(!Enumerable.Range(0,V("members")).Any(i=>V("member"+i)==id))Set("relayDays",0);
                else Add("relayDays",-1);
                if(V("relayDays")==0)Set("remote",0);
                break;
            }
            case 210 when V("lease")>0:
            {
                var tenant=CareResident(n,V("tenant"));
                int house=V("leasedHome");
                if(tenant==null || tenant.Home!=house || CollectiveSite(n,house)==null ||
                    !Enumerable.Range(0,V("houses")).Any(i=>V("house"+i)==house))
                {
                    Set("lease",0);Set("risk",Math.Min(6,V("risk")+2));Minute(n,"Tenancy ended","The supported tenant moved or the property left the estate.",-2);
                }
                else if(V("lease")==1)
                {
                    Set("lease",0);Set("goodwill",4+grade);Add("leases");Set("risk",Math.Max(0,V("risk")-2));
                    Minute(n,"Tenant retained",$"{tenant.PersonalName} completed the tenancy at house #{house}.",3);
                }
                else Add("lease",-1);
                break;
            }
            case 211 when V("inspection")>0:
            {
                int site=V("inspection");
                if(State.Buildings.TryGetValue(site,out var works) && works.Nation==n.Id && works.Health>0 && works.Complete)
                {
                    Set("inspection",0);Set("goodwill",4+grade);Add("inspected");Minute(n,"Inspected works","The project passed its staged inspection.",3);
                }
                else if(V("site")!=site || V("days")==0 || V("checkDays")==1 && (works==null || works.Progress*1000<V("target")))
                {
                    Set("inspection",0);Set("risk",Math.Min(3,V("risk")+1));Minute(n,"Missed milestone","The worksite failed the delivery check.",-2);
                }
                else if(V("checkDays")>0)Add("checkDays",-1);
                break;
            }
            case 212 when V("survey")>0:
            {
                var observer=CommerceWorker(n,V("observer"));
                var site=CollectiveSite(n,V("station"));
                if(observer==null || site==null || observer.Position.DistanceTo(site.Position)>30+4*grade)
                {
                    Set("survey",0);Add("clouded");Minute(n,"Observation cancelled","The observing grant lost its host or volunteer. Committed project money is spent.",-2);
                }
                else
                {
                    Add("survey",-1);
                    if(V("survey")==0)
                    {
                        Set("goodwill",3+grade);Add("charts");Minute(n,"Sky charts","The observer delivered a chart for local scouts.",3);
                    }
                }
                break;
            }
        }
    }

    private void CommerceAccounts(Nation n,SeatBoard b,Citizen[] people,int grade)
    {
        var s=n.Seat;
        int V(string k)=>s.Read(k);
        void Set(string k,int value)=>s.Set(k,value);
        void Add(string k,int amount=1)=>s.Add(k,amount);
        void Note(string detail)=>b.Describe(b.Title,b.Briefing+"\n"+detail);
        void Offer(string id,string name,string detail,int price,int priority,string? block,Action apply)=>
            b.Offer(id,name,detail,price,block,priority,()=>{apply();return detail;});
        string? waiting=V("goodwill")>0?"The previous benefit is still active.":null;
        bool Nearby(Citizen c,Building t,int radius)=>c.Position.DistanceTo(t.Position)<=radius && SameShore(c.Position,t.Position);
        switch(s.Number)
        {
            case 203:
            {
                var hosts=people.Where(c=>CareVolunteer(n,c.Id)!=null).DistinctBy(HouseholdAccount).Take(2+grade).ToArray();
                int need=2;
                Note($"Household testing rounds {V("panels")} · community happiness benefit {V("goodwill")} days.");
                Offer("panel","Test a family puzzle",$"Use two puzzles with {hosts.Length} willing households. Gain two happiness for {3+grade} days, clear shelf age and improve labour support. No sales credit.",1,
                    V("risk")>=3?91:46,waiting??(hosts.Length<2 || V("puzzles")<need?"Need two puzzles and two willing households.":null),()=>
                {
                    Add("puzzles",-need);Set("goodwill",3+grade);Add("panels");Set("risk",0);
                    foreach(var c in hosts)c.Happiness=Math.Min(100,c.Happiness+3);
                    CollectiveSide(s,PoliticalInterest.Labour,hosts.Length);
                });
                break;
            }
            case 204:
            {
                int writer=V("lastAuthor");
                var author=CommerceWorker(n,writer);
                var room=Enumerable.Range(0,V("links")).Select(i=>CollectiveSite(n,V("library"+i)))
                    .FirstOrDefault(x=>x!=null && author!=null && Nearby(author,x,32+4*grade));
                Note($"Author readings {V("tours")} · remaining reviews {V("tour")} · influence benefit {V("goodwill")} days.");
                if(V("cancelled")>0)b.Warn("A reading was interrupted. Restore the venue or commission another edition.");
                Offer("reading","Tour a reading room",$"Pay {author?.PersonalName??"the latest author"} two gold. Keep the author near room #{room?.Id} for two reviews. Earn 8% influence for {4+grade} days and four scholarship support.",2,
                    84,waiting??(room==null || V("tour")>0 || V("edition")==V("books") && V("cancelled")==0?"Need a new book and its author near an open reading room.":null),()=>
                {
                    Set("tour",2);Set("tourAuthor",writer);Set("room",room!.Id);Set("edition",V("books"));Set("cancelled",0);
                    author!.Wealth+=2;
                });
                break;
            }
            case 205:
            {
                var farmer=CommerceWorker(n,V("lastGrower"));
                Note($"Grower awards {V("dividends")} · latest farm #{V("lastFarm")} · faster farm building {V("goodwill")} days.");
                Offer("award","Share the grower surplus",$"Pay {farmer?.PersonalName??"the latest grower"} three treasury gold after a fulfilled contract. Improve farm construction by 10% for {3+grade} days.",3,86,
                    waiting??(farmer==null || farmer.Workplace!=V("lastFarm") || CollectiveSite(n,V("lastFarm"))==null || V("paidContract")==V("fulfilled")?
                    "Need an unpaid fulfilled contract and its grower still at the farm.":null),()=>
                {
                    farmer!.Wealth+=3;Set("paidContract",V("fulfilled"));Set("goodwill",3+grade);Add("dividends");CollectiveSide(s,PoliticalInterest.Labour,4);
                });
                break;
            }
            case 206:
            {
                int price=2;
                var resident=Trials(n).Where(c=>CareReceiver(n,c) && c.Health<85 && c.Id!=V("lastVisit"))
                    .OrderByDescending(c=>c.Home==0).ThenBy(c=>c.Health).FirstOrDefault();
                Note($"Outreach visits {V("visits")} · two vouchers per appointment. Unhoused adults have priority. Alternate recipients.");
                Offer("outreach","Arrange a voluntary home visit",$"Spend two vouchers to restore up to {8+grade} health for {resident?.PersonalName??"a willing resident"} below 85 health. Use one remaining day of audited care.",
                    price,resident?.Health<65?96:54,resident==null || V("quality")==0 || V("care")<2?"Need a different eligible patient, two vouchers and current quality approval.":null,()=>
                {
                    resident!.Health=Math.Min(100,resident.Health+8+grade);Set("lastVisit",resident.Id);Add("care",-2);Add("quality",-1);Add("visits");
                });
                break;
            }
            case 207:
            {
                var panel=people.Where(c=>c.Id!=V("maker") && CareVolunteer(n,c.Id)!=null).DistinctBy(HouseholdAccount).Take(2+grade).ToArray();
                var target=panel.GroupBy(c=>c.Culture).OrderByDescending(g=>g.Count()).ThenBy(g=>g.Key).FirstOrDefault();
                int supporters=panel.Count(c=>(int)c.Culture+1==V("culture"));
                bool fits=2*supporters>=panel.Length;
                Note($"Community samples {V("samples")} · {supporters}/{panel.Length} current matches · trade benefit {V("goodwill")} days.");
                Offer("sample","Distribute two samples",$"Spend two packages testing demand. {(fits?"At least half support the brand. Gain 6% trade.":$"The panel favours {target?.Key}. Change the design and clear complaints.")} No payment or sale is recorded.",0,
                    V("risk")>=1?95:51,waiting??(panel.Length<2 || V("culture")==0 || V("stock")<2?"Need a brand, two packages and two independent households.":null),()=>
                {
                    Add("stock",-2);Add("samples");Set("risk",0);
                    if(fits)Set("goodwill",4+grade);else Set("culture",(int)target!.Key+1);
                    foreach(var p in panel)p.Happiness=Math.Min(100,p.Happiness+2);
                });
                break;
            }
            case 208:
            {
                int range=20+8*grade;
                var recipient=Enumerable.Range(0,V("members")).Where(i=>V("address"+i)==0).Select(i=>Competitor(n,V("member"+i)))
                    .FirstOrDefault(c=>c!=null && !CommerceSignal(n,c,range) && CommerceSignal(n,c,range+12+3*grade));
                var supplies=CommerceStock(n,R.Wood,1);
                Note($"Temporary relay {V("relayDays")} days · subscriber #{V("remote")} · extensions {V("extensions")}.");
                Offer("portable","Issue a portable relay",$"Use one timber to extend coverage for {recipient?.PersonalName??"a disconnected customer"} by {12+3*grade} m for up to three reviews. The subscription still expires normally.",1,
                    99,V("relayDays")>0 || recipient==null?"Need a subscriber just beyond a working relay on the same shore.":supplies.Problem,()=>
                {
                    if(!supplies.Debit())return;
                    Set("remote",recipient!.Id);Set("relayDays",3);Add("extensions");
                });
                break;
            }
            case 209:
            {
                var site=State.Buildings.GetValueOrDefault(V("site"));
                int cost=2;
                Note($"Weather repairs {V("repairs")} · reserve cost {cost} gold and two timber from the insured district.");
                bool valid=site!=null && site.Nation==n.Id && site.Complete && site.Health>0 && site.Health<MaxStructureHealth(site) &&
                    site.Improvement==null && (SettlementOf(site) is not {} t || Occupant(t)==null);
                Offer("restore","Repair the insured site",$"After paying claim #{V("repairLoss")}, use two reserve gold and two local timber to restore up to {15+5*grade} health at site #{site?.Id}. Only once per incident.",0,93,
                    !valid || V("repairLoss")!=V("loss") || V("restored")==V("loss") || V("fund")<cost || V("claim")>0 ||
                    !CanPayNearby(n.Id,new(){[R.Wood]=2},BuildingEntrance(site!))?"Need a settled incident, an available damaged property, two reserve gold and two local timber.":null,()=>
                {
                    SpendNear(n.Id,R.Wood,2,BuildingEntrance(site!));Add("fund",-cost);site!.Health=Math.Min(MaxStructureHealth(site),site.Health+15+5*grade);
                    Set("restored",V("loss"));Add("repairs");
                });
                break;
            }
            case 210:
            {
                var applicant=people.Where(c=>c.Id!=V("priorTenant") && c.Home>0 && Enumerable.Range(0,V("houses")).Any(i=>V("house"+i)==c.Home)
                    && CollectiveSite(n,c.Home)!=null).MinBy(c=>c.Wealth);
                Note($"Tenancies kept {V("leases")} · review days {V("lease")} · housebuilding benefit {V("goodwill")} days.");
                Offer("lease","Support an existing lease",$"Pay {applicant?.PersonalName??"a tenant"} three gold. If the tenant remains by choice for three reviews, reduce vacancy concern and gain 8% housebuilding for {4+grade} days. Early departure increases concern.",3,
                    85,waiting??(V("lease")>0 || applicant==null?"Need a different eligible tenant in an enrolled house.":null),()=>
                {Set("tenant",applicant!.Id);Set("leasedHome",applicant.Home);Set("priorTenant",applicant.Id);Set("lease",3);applicant.Wealth+=3;});
                break;
            }
            case 211:
            {
                var site=State.Buildings.GetValueOrDefault(V("site"));
                int target=site==null?0:Math.Min(1000,(int)MathF.Ceiling(site.Progress*1000)+100);
                Note($"Staged inspections {V("inspected")} · progress target {V("target")/10f:0.#}% · repair benefit {V("goodwill")} days.");
                Offer("inspect","Promise a progress milestone",$"Agree to reach {target/10f:0.#}% completion at #{site?.Id} within two reviews. Pass the final deadline as well to gain 10% repairs for {4+grade} days. Failure adds a delay.",1,72,
                    waiting??(site==null || site.Nation!=n.Id || site.Health<=0 || site.Complete || V("inspection")!=0 || V("days")<2 || V("checkedTender")==V("tenders")?
                    "An uninspected tender needs a real unfinished site and two remaining reviews.":null),()=>
                {Set("inspection",site!.Id);Set("checkedTender",V("tenders"));Set("target",target);Set("checkDays",2);});
                break;
            }
            case 212:
            {
                var venue=CommerceHosts(n).Where(x=>x.Kind is B.Observatory or B.MeridianObservatory or B.School or B.TownHall)
                    .OrderBy(x=>x.Kind==B.TownHall).FirstOrDefault();
                var astronomer=people.Where(c=>venue!=null && Nearby(c,venue,30+4*grade)).MaxBy(c=>c.Age);
                Note($"Field charts {V("charts")} · survey reviews {V("survey")} · cancelled {V("clouded")} · scouting bonus {V("goodwill")} days.");
                Offer("chart","Commission a civilian sky chart",$"Spend two prepaid project gold during an astronomy grant. Keep {astronomer?.PersonalName??"an observer"} near #{venue?.Id} for two reviews to earn 10% scouting for {3+grade} days. The grant cannot replace a launch.",0,
                    80,waiting??(V("days")<2 || V("survey")>0 || V("finance")<2 || astronomer==null?"Requires an active grant, two project gold and a local observer.":null),()=>
                {Add("finance",-2);Set("station",venue!.Id);Set("observer",astronomer!.Id);Set("survey",2);});
                break;
            }
            case 213:
            {
                var author=CommerceWorker(n,V("author"));
                int readers=people.Where(c=>c.Id!=V("author") && author!=null && c.Position.DistanceTo(author.Position)<=26+grade*4)
                    .DistinctBy(HouseholdAccount).Count();
                Note($"Readings {V("readings")} · audience {readers} households · happiness benefit {V("goodwill")} days.");
                Offer("encore","Offer a public reading",$"Pay the author two gold for a reading of the illustrated edition. Spend one remaining licence day. Gain three happiness for {3+grade} days and add two audience fatigue.",2,
                    V("premiere")!=0?85:54,waiting??(V("days")<2 || (V("media")&2)==0 || V("risk")>4 || V("reading")==V("volume") || author==null || readers<2?
                    "Need a rested audience from two households, the author, an illustrated edition and two licence days. Once per story.":null),()=>
                {author!.Wealth+=2;Add("days",-1);Add("risk",2);Set("reading",V("volume"));Add("readings");Set("goodwill",3+grade);});
                break;
            }
            case 214:
            {
                var athlete=CommerceWorker(n,V("athlete"));
                var materials=CommerceStock(n,V("design")>=2?R.Textiles:R.Wood,1);
                Note($"Personal race fittings {V("customRaces")} · prepared for #{V("fitted")}.");
                Offer("fit","Tailor the next race kit",$"Spend one feedback and one local {(V("design")>=2?"textile":"wood")} to add {6+grade} points to the next race only. Unused fittings expire with sponsorship.",1,
                    V("data")>=3?91:42,athlete==null || V("data")<1 || V("days")<2 || V("fitted")>0?"Need feedback, a sponsored athlete and time for another race.":materials.Problem,()=>
                {if(!materials.Debit())return;Add("data",-1);Set("fitted",athlete!.Id);});
                break;
            }
        }
    }
}
