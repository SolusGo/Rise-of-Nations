using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class ExileOffice
    {
        // Record counterparties at settlement. The active docket may change
        // before a member chooses to act on a completed case.
        void Endorsement()
        {
            switch(S.Number)
            {
                case 477:Set("returned",V("speaker"));break;
                case 479:Set("guide",V("host"));Set("newcomer",V("guest"));Set("home",Member("guest")!.Home);break;
                case 480:Set("officer",V("guard"));Set("district",V("town"));break;
                case 483:Set("driver",V("carrier"));Set("start",V("origin"));Set("end",V("site"));Set("material",V("goods"));break;
                case 484:Set("family",V("patron"));Set("sponsor",V("endorsed"));break;
                case 485:Set("founder",V("worker"));Set("employer",V("site"));break;
            }
        }
        void Restoration()
        {
            int term=3+Grade;
            void Award(string k){Add(k);Set("returnDays",term);}
            bool Kept(string key,bool valid,string title)
            {
                if(valid)
                {
                    Add(key,-1);
                    return V(key)==0;
                }
                Set(key,0);sim.Minute(n,title,"The terms lapsed. Committed payments and materials were spent.",-2);return false;
            }
            if(Review)
            {
                if(V("returnDays")>0)Add("returnDays",-1);
                switch(S.Number)
                {
                    case 477 when V("reunion")>0:
                    {
                        int country=V("ally")-1;
                        bool good=Member("returnee")!=null && Member("sponsor")!=null && n.MealCoverage>=.95f && (country<0 || Alliance(country));
                        if(Kept("reunion",good,"Reunion interrupted"))
                        {
                            if(country>=0){sim.ChangeRelation(country,Id,2,-1,"Returned chapter supported a joint household meeting");Add("joint");}
                            Award("reunions");CollectiveSide(S,PoliticalInterest.Regional,4);
                            sim.Minute(n,"Chapter reunion","A supported household meeting improved recovery by 8%.",2);
                        }
                        break;
                    }
                    case 478 when V("hearing")>0:
                    {
                        int candidate=V("nominee");
                        bool ok=Member("mediator")!=null && Local(candidate)!=null &&
                            (V("candidate")==candidate && n.Ministry.CrownHeir==candidate || n.Leader?.Citizen==candidate);
                        if(Kept("hearing",ok,"Compact hearing cancelled"))
                        {
                            Set("elders",Math.Min(100,V("elders",55)+5));Set("heirs",Math.Min(100,V("heirs",55)+5));
                            Award("hearings");sim.Minute(n,"Family settlement","Both branches heard the nominee. Legitimacy rose by two.",2);
                            S.Legitimacy=Math.Min(100,S.Legitimacy+2);
                        }
                        break;
                    }
                    case 479 when V("mentorDays")>0:
                    {
                        var mentor=Member("mentor");var student=Member("student");
                        bool ok=mentor!=null && student!=null && student.Home==V("address") && sim.WorksTarget(n,student.Home)?.Complete==true &&
                            student.Position.DistanceTo(mentor.Position)<=25+4*Grade && sim.SameShore(student.Position,mentor.Position);
                        if(Kept("mentorDays",ok,"Neighbourhood classes closed"))
                        {
                            if(student!.LearningLanguage is {} language && !student.Speaks(language) && mentor!.Speaks(language))
                                student.Integration=Math.Min(1,student.Integration+.08f);
                            student.Happiness=Math.Min(100,student.Happiness+5);
                            Award("lessons");sim.Minute(n,"Neighbourhood classes","The newcomer completed two additional meetings. Housebuilding +8%.",2);
                        }
                        break;
                    }
                    case 482 when V("passes")>0 && !Busy:Set("passes",0);break;
                    case 483 when V("sustain")>0:
                    {
                        var route=Local(V("courier"))?.Freight;
                        var depot=sim.WorksTarget(n,V("depot"));
                        var district=sim.CollectiveTown(n,V("district"));
                        if(route==null || depot==null || district==null || depot.Settlement!=district.Id || route.Origin!=V("source") ||
                            route.Destination!=depot.Id || (int)route.Material!=V("product") || route.TreatyId!=0 || route.ExportContract!=0)
                        {Set("sustain",0);sim.Minute(n,"District service lost","The original domestic freight agreement changed.",-2);}
                        else if(route.Delivered>=V("additional")+2)
                        {
                            Set("sustain",0);Award("links");MandateLoyalty(district,4);
                            sim.Minute(n,"Second delivery","Two more units reached the same district. Trade +8%.",2);
                        }
                        else
                        {
                            Add("sustain",-1);if(V("sustain")==0)sim.Minute(n,"District service late","No new qualifying receipts arrived.",-1);
                        }
                        break;
                    }
                }
                return;
            }
            void Note(string text)=>board!.Describe(board.Title,board.Briefing+"\n"+text);
            void Decide(string id,string label,string detail,int fee,int rank,string? reason,Action act)=>
                Offer(id,label,detail,fee,reason,rank,()=>{act();return detail;});
            string? wait=V("returnDays")>0?"The last agreement benefit remains active.":null;
            if(wait!=null)Note($"Civic benefit · {V("returnDays")} days. Active disruptions suspend this benefit.");
            switch(S.Number)
            {
                case 476:
                {
                    var envoy=Member("reporter");var destination=sim.CollectiveSite(n,V("outpost"));
                    bool opened=V("agreement")>0;
                    Note($"Expedition reports {V("reports")} · last meeting #{V("outpost")}");
                    Decide("report","Publish a frontier report",$"Pay {envoy?.PersonalName??"the returning envoy"} two gold. "+
                        (opened?$"Share the new market survey for 8% scouting over {term} days.":"Clear the unsuccessful negotiation and prepare the next permit. A failed visit still confers no trade."),
                        2,Blocked?105:85,wait??(Busy || envoy==null || destination==null || V("meeting")<=V("submitted")?
                            "Requires a new frontier meeting, its envoy and the same operating site. A missed journey has no report.":null),()=>{
                            Set("submitted",V("meeting"));envoy!.Wealth+=2;Add("reports");
                            if(opened)Set("returnDays",term);else{Set("risk",0);Set("brief",1);}
                            CollectiveSide(S,PoliticalInterest.Commerce,3);
                        });break;
                }
                case 477:
                {
                    bool joint=V("pardons")>V("received") && Member("returned")!=null && Alliance(V("last")-1);
                    var sponsor=Member(joint?"returned":"speaker");
                    var delegateMember=Pool().Where(c=>c!=sponsor && c.Id!=V("returnee")).MinBy(c=>c.Wealth);
                    Note($"Reunions {V("reunions")} · allied meetings {V("joint")} · {V("reunion")} review days");
                    Decide("reunion",joint?"Hold an allied chapter reunion":"Host a domestic chapter meeting",
                        $"Pay {delegateMember?.PersonalName??"a resident"} two gold and keep both participants willing and meals adequate for two days. "+
                        (joint?"Maintain the defensive alliance to improve relations. ":"Domestic service confers no foreign pardon. ")+$"Gain 8% recovery for {term} days.",2,
                        joint?91:PartnerAvailable()?25:69,wait??(sponsor==null || delegateMember==null || V("reunion")>0 || !joint && V("localMeeting")>0?
                            "Requires a sponsor, a different volunteer and either a fresh allied pardon or the first domestic meeting.":null),()=>{
                            Set("returnee",delegateMember!.Id);Set("sponsor",sponsor!.Id);Set("reunion",2);delegateMember.Wealth+=2;
                            if(joint){Set("ally",V("last"));Set("received",V("pardons"));}else{Set("ally",0);Set("localMeeting",1);}
                        });
                    bool PartnerAvailable()=>sim.HasDiplomacy && sim.State.Nations.Any(country=>country.Id!=Id && Partner(country.Id));
                    break;
                }
                case 478:
                {
                    var heir=Member("candidate");
                    var chair=Pool().FirstOrDefault(c=>c!=heir && c.Id!=n.Leader?.Citizen && c.Family!=heir?.Family);
                    Note($"Mediated nominations {V("hearings")} · {V("hearing")} days remaining");
                    Decide("mediate","Invite a neutral family",$"Pay {chair?.PersonalName??"a neutral chair"} two gold. Give the same nominee two reviews to win five loyalty from each branch and 8% influence for {term} days. Succession still requires taking office.",2,85,
                        wait??(heir==null || chair==null || V("hearing")>0 || heir.Id==V("nominee") || n.Ministry.CrownHeir!=heir.Id?
                        "Needs a fresh recognised nominee and a willing mediator outside that family.":null),()=>{
                            chair!.Wealth+=2;Set("mediator",chair.Id);Set("nominee",heir!.Id);Set("hearing",2);
                        });break;
                }
                case 479:
                {
                    var host=Member("guide");var newcomer=Member("newcomer");
                    Note($"Neighbourhood courses {V("lessons")} · remaining classes {V("mentorDays")}");
                    Decide("class","Arrange follow-up language classes",$"Pay the original host two gold. Keep both residents close and the same housing for two days. A shared target language can improve integration. Housebuilding +8% for {term} days.",2,92,
                        wait??(V("integrated")<=V("enrolled") || V("mentorDays")>0 || host==null || newcomer==null || newcomer.Home!=V("home")?
                        "Need a new completed exchange, the original host and the guest still at home.":null),()=>{
                            Set("enrolled",V("integrated"));Set("student",newcomer!.Id);Set("address",newcomer.Home);
                            Set("mentor",host!.Id);host.Wealth+=2;Set("mentorDays",2);
                        });break;
                }
                case 480:
                {
                    var officer=sim.DefenceOfficer(n,V("officer"));var district=sim.CollectiveTown(n,V("district"));
                    Note($"Service attestations {V("attestations")} · guard #{V("officer")}");
                    Decide("attest","Invite a district attestation",$"Pay the guard two gold after a completed term while still supplied and on watch. Restore {6+Grade} recognition and gain three loyalty in the district. No soldier receives a new order.",2,93,
                        V("services")<=V("attested") || V("standing")==0 || officer==null || district==null || !sim.DefenceWatch(officer,n,district.Center,24+Grade*4)?
                        "Need an unreviewed term during its service bonus and the same guard still on watch.":null,()=>{
                            Set("attested",V("services"));officer!.Wealth+=2;Add("attestations");
                            Set("recognition",Math.Min(100,V("recognition",45)+6+Grade));MandateLoyalty(district!,3);
                        });break;
                }
                case 481:
                {
                    var one=Member("firstWitness");var two=Member("secondWitness");
                    Note($"Verified witness allowances {V("expenses")} · last certified case {V("verified")}");
                    Decide("expenses","Reimburse both witnesses",$"Pay each independent witness one gold after a fully documented settlement. Gain four public trust. No additional claim payment.",2,86,
                        V("verified")<=V("compensated") || one==null || two==null || one==two?"Requires a new two-statement settlement and both witnesses still willing.":null,()=>{
                            Set("compensated",V("verified"));one!.Wealth+=1;two!.Wealth+=1;Add("expenses");
                            S.Trust=Math.Min(100,S.Trust+4);
                        });break;
                }
                case 482:
                {
                    Note($"Complimentary admissions {V("free")} · vouchers available {V("passes")}");
                    Decide("passes","Open a community session","Waive the next two admission charges for lower-wealth residents during the current session. Each admission offsets one pressure. Existing receipts remain unchanged.",0,86,
                        !Busy || V("waiver")==V("season") || V("passes")>0?"Need a live market that has not issued vouchers.":null,()=>{
                            Set("passes",2);Set("waiver",V("season"));
                        });break;
                }
                case 483:
                {
                    var courier=Local(V("driver"));var job=courier?.Freight;
                    Note($"Sustained district routes {V("links")} · remaining days {V("sustain")}");
                    Decide("sustain","Monitor a second consignment",$"Pay the same carrier two gold to continue the route. Verify two additional domestic units within {4+Grade} reviews to gain four district loyalty and 8% trade for {term} days. Freight orders stay in place.",2,87,
                        wait??(V("supplies")<=V("followed") || V("sustain")>0 || Busy || job==null || job.Destination!=V("end") || job.Origin!=V("start") ||
                            (int)job.Material!=V("material") || job.ExportContract!=0 || job.TreatyId!=0?"Need a fresh delivery with its original domestic route.":null),()=>{
                            courier!.Wealth+=2;Set("courier",courier.Id);Set("district",V("last"));Set("source",job!.Origin);Set("depot",job.Destination);
                            Set("product",(int)job.Material);Set("followed",V("supplies"));Set("additional",(int)Math.Ceiling(job.Delivered));Set("sustain",4+Grade);
                        });break;
                }
                case 484:
                {
                    var patron=Member("family");var witness=Member("sponsor");
                    Note($"Public dedications {V("dedications")} · accepted record #{V("last")}");
                    Decide("dedicate","Dedicate an honour to the district",$"Spend ten family standing and two local wood to dedicate a public record. Gain six regional support and 8% civic construction for {term} days. The same evidence cannot be presented again.",1,
                        V("status")>=85?93:41,wait??(patron==null || witness==null || patron.Id!=V("patron") || V("honours")<=V("dedicated") || V("status")<10 ||
                            !sim.CanPayNearby(Id,new(){[R.Wood]=2},n.Capital)?"Requires an unused honour, its sponsor and endorser, ten standing and two timber.":null),()=>{
                            sim.SpendNear(Id,R.Wood,2,n.Capital);Add("status",-10);Set("dedicated",V("honours"));Award("dedications");
                            CollectiveSide(S,PoliticalInterest.Regional,6);
                            sim.Record(HistoricalEventKind.Community,Id,patron!.Id,patron.PersonalName,patron.Position,
                                $"House {patron.Family} shared an honour with its district. Witnessed by {witness!.PersonalName}.");
                        });break;
                }
                case 485:
                {
                    var resident=sim.CareResident(n,V("payer"));var worker=Member("founder");
                    Note($"Repaid dues {V("returns")} · last contributor {resident?.PersonalName??"none"}");
                    Decide("repay","Return the last private contribution",$"Use one treasury gold to return a documented payment to {resident?.PersonalName??"the contributor"} following a new enterprise licence. Recover two trust and gain 8% industry for {term} days. Keep collection suspended.",1,88,
                        wait??(V("collect")!=0 || V("enterprises")<=V("released") || V("receipts")<=V("repaid") || resident==null || worker==null ||
                            worker.Workplace!=V("employer") || sim.CollectiveSite(n,worker.Workplace)==null?"Need a new licensed enterprise, the same worker, suspended collection and an outstanding contributor.":null),()=>{
                            resident!.Wealth+=1;Set("released",V("enterprises"));Set("repaid",V("receipts"));Award("returns");
                            S.Trust=Math.Min(100,S.Trust+2);
                        });break;
                }
            }
        }
    }
}

internal static class ExileRestoration
{
    internal static bool Valid(SeatState s)
    {
        int V(string k)=>s.Read(k);
        bool Pair(string a,string b)=>V(a)>0 && V(b)>0 && V(a)!=V(b);
        return V("returnDays")<=7 && s.Accounts.Count<=128 && (s.Number switch
        {
            476=>V("submitted")<=V("meeting") && V("meeting")<=V("attempts") && V("agreement")<=1,
            477=>V("received")<=V("pardons") && V("ally")<=WorldSettings.MaximumNations && V("localMeeting")<=1 && V("reunion")<=2 &&
                (V("reunion")==0 || Pair("returnee","sponsor")),
            478=>V("hearing")<=2 && (V("hearing")==0 || Pair("nominee","mediator")),
            479=>V("mentorDays")<=2 && V("enrolled")<=V("integrated") && (V("mentorDays")==0 || Pair("mentor","student") && V("address")>0),
            480=>V("attested")<=V("services") && V("attestations")<=V("attested"),
            481=>V("verified")<=V("settled") && V("compensated")<=V("verified") && (V("verified")==0 || Pair("firstWitness","secondWitness")),
            482=>V("passes")<=2 && V("waiver")<=V("season"),
            483=>V("followed")<=V("supplies") && V("sustain")<=8 && (V("sustain")==0 || V("district")>0 && V("courier")>0 &&
                Pair("source","depot") && V("product")<Nation.ResourceCount),
            484=>V("dedicated")<=V("honours") && V("dedications")<=V("dedicated"),
            485=>V("repaid")<=V("receipts") && V("released")<=V("enterprises") && V("returns")<=V("released"),
            _=>false
        });
    }
}
