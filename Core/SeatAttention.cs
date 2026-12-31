namespace Sovereign.Core;

// Derived from a committed world. Never saved, announced or used by the AI.
public enum BulletinGroup { Emergency, Petition, Decisions, Diplomacy, Buildings, Dispatches }
public enum BulletinRoute { Overview, Capital, Town, Local, Evacuate, Leadership, Ministry, Government, Tasks,
    Docket, Council, Embassy, Assembly, Rooms, Site, Design, Storage, Processing, Dispatch, Food, Payroll, Programme, Nutrition, MarketDelivery }
public sealed record Bulletin(BulletinGroup Group, BulletinRoute Route, string Title, string Detail,
    int Target=0, int Deadline=0, bool Urgent=false)
{
    public string Timing(int day) => Deadline==0 ? "" : Deadline<=day ? "Today" :
        Deadline==day+1 ? "Tomorrow" : $"{Deadline-day} days";
    public static IOrderedEnumerable<Bulletin> Ordered(IEnumerable<Bulletin> items) =>
        items.OrderByDescending(i=>i.Urgent).ThenBy(i=>i.Deadline==0?int.MaxValue:i.Deadline)
            .ThenBy(i=>i.Group).ThenBy(i=>i.Route);
}

public sealed partial class Simulation
{
    // Reuse the daily decision board between dispatch surveys. Keep only strings,
    // never delegates capturing citizens, courts, or candidate lists.
    private sealed record Brief(int Day,SeatState Seat,int Leader,int Acted,string Title,string? Crisis,string? Choices,string? Task);
    private Brief? _playerBrief;
    private Brief RememberBoard(Nation n,SeatBoard board)
    {
        var ready=board.Choices.Where(c=>c.Problem==null).ToArray();
        string? names=ready.Length==0?null:$"{ready.Length} available · "+
            string.Join(" · ",ready.Take(3).Select(c=>c.Name))+(ready.Length>3?" …":"");
        string? task=n.Seat.Orders?.Queue.FirstOrDefault() is {} job?
            TaskProblem(n.Id,job,board)??job.ApprovalLabel+" · approved for the next review.":null;
        return _playerBrief=new(Day,n.Seat,n.Leader?.Citizen??0,n.Seat.Acted,board.Title,board.Crisis,names,task);
    }

    // This is a player query. Respect the same contact, audience and response
    // restrictions as the embassy, the congress and the council.
    public Bulletin? MarketDeliveryNotice()
    {
        if(!HasLocalInventories || State.Nations[0].MissedPay is not {Count:>0})return null;
        foreach(var c in ProjectCarriers())
        {
            if(c.Nation!=0 || c.Health<=0 || c.Activity!=Activity.Hauling || c.TrafficWait<8 ||
                c.Supply is not {Collected:false,Source:>0} trip || c.Workplace!=trip.Site ||
                !State.Buildings.TryGetValue(trip.Site,out var site) || site.Nation!=0 || site.Health<=0 ||
                site.Complete || site.Kind!=BuildingKind.Marketplace ||
                !State.Buildings.TryGetValue(trip.Source,out var store) || store.Nation!=0 || store.Health<=0)continue;
            return new(BulletinGroup.Emergency,BulletinRoute.MarketDelivery,"Market construction delayed",
                $"Marketplace #{site.Id} · {c.PersonalName} is waiting for {trip.Quantity:0.#} {trip.Material} at {Rules.Buildings[store.Kind].Name} #{store.Id}. Check the pickup route and access to the depot.",
                site.Id,Urgent:true);
        }
        return null;
    }

    public List<Bulletin> NationalBulletins(bool suggestActions=true,bool reuseDailyBoard=false,bool reliefSignatures=false)
    {
        var items=new List<Bulletin>();
        var n=State.Nations[0];
        var s=n.Seat;
        void Danger(BulletinRoute route,string title,string detail,int id=0) =>
            items.Add(new(BulletinGroup.Emergency,route,title,detail,id,Urgent:true));
        void Reply(BulletinGroup group,BulletinRoute route,string title,string detail,int id,int deadline) =>
            items.Add(new(group,route,title,detail,id,deadline,deadline>0 && deadline<=Day+1));
        if(HasDiplomacy)
            foreach(var sender in State.Nations)
                if(sender.Seat.Office?.Outgoing is {Host:0,Accepted:0} visit && visit.Deadline>Day && KnowsNation(0,sender.Id))
                    Reply(BulletinGroup.Diplomacy,BulletinRoute.Embassy,
                        sender.Name+" · "+StateVisitRules.Name(visit.Kind),"Review a visiting delegation at the embassy.",sender.Id,visit.Deadline-1);
        if(HasFood && n.MealCoverage<.999f)
        {
            int field=0,homes=0;
            foreach(var person in State.Citizens.Values)
            {
                if(person.Nation!=n.Id || person.Health<=0 || person.MealDeficit<=.01f) continue;
                if(EatsProvisions(person))field++;
                else homes++;
            }
            if(field+homes>0)
            {
                string title=(field,homes) switch
                {
                    (0,_)=>"Households missed meals",
                    (_,0)=>"Field rations short",
                    _=>"Meals and field rations short"
                };
                string advice=field>0?"Locate the affected units and check their packs and supply routes.":
                    HasLocalInventories && FoodDays(n.Id,Population(n.Id))>=2?
                        "Check the walking route from each home to a stocked depot.":"Check edible reserves and the next harvest.";
                Danger(BulletinRoute.Nutrition,title,$"{homes} residents at home · {field} using provisions · {n.MealCoverage:P1} served. {advice}");
            }
        }
        if(n.Agenda.Pending is {} petition)
            Reply(BulletinGroup.Petition,BulletinRoute.Docket,SeatDebates.Book[petition.Id].Title,
                petition.Reason+" The council will rule at the deadline.",petition.Id,petition.Deadline);
        bool relief=reliefSignatures && !State.Motions.Values.Any(m=>m.Nation==0 && m.Relief!=null &&
            m.Status is MotionStatus.Pending or MotionStatus.Enacted);
        foreach(var m in State.Motions.Values)
            if(m.Nation==0 && m.Status==MotionStatus.Pending)
            {
                bool petitionOpen=relief && m.DecisionDay>Day;
                Reply(petitionOpen?BulletinGroup.Petition:BulletinGroup.Decisions,BulletinRoute.Council,Rules.CivicPolicies[m.Policy].Name,
                    petitionOpen?"Joint relief petition. Review signatures and grant costs before the vote.":
                    "Council vote pending. Review support and funding.",(int)m.Policy,m.DecisionDay);
            }

        if(s.Hearing is {Route:HearingRoute.Petition} appeal && Day<=appeal.Filed+4)
            Reply(BulletinGroup.Petition,BulletinRoute.Programme,"Appeal · "+appeal.Subject,
                "Review the broken promise in Legislation. "+SeatPlatform.Requirement(appeal.Goal),5,appeal.Filed+4);
        if(s.Hearing is {Sitting:true} evidence)
            Reply(BulletinGroup.Dispatches,BulletinRoute.Programme,"Hearing · "+evidence.Subject,
                $"{evidence.Met}/2 qualifying days. {SeatPlatform.Requirement(evidence.Goal)}. Report on day {evidence.Begun+3}.",
                5,evidence.Begun+3);
        if(s.Programme is {Earned:false} promise)
            Reply(BulletinGroup.Dispatches,BulletinRoute.Programme,ProgrammeName(promise),
                $"{promise.Passed}/3 qualifying days. {SeatPlatform.Requirement(promise.Goal)}. Review on day {promise.Deadline}.",
                promise.Order.Bill==0?9:5,promise.Deadline-1);
        if(n.Leader==null) Danger(BulletinRoute.Leadership,"Vacant office","Review the succession and current term.");
        else if(n.Leader.NextDay>Day && n.Leader.NextDay<=Day+3)
            Reply(BulletinGroup.Decisions,BulletinRoute.Leadership,"Term ending",
                $"Review the succession to {n.Leader.Name}.",0,n.Leader.NextDay);
        if(n.Ministry.DisputeUntil>Day)
            Danger(BulletinRoute.Ministry,"Contested succession",$"Cabinet rating −15 until {new CampaignDate(n.Ministry.DisputeUntil)}.");
        // Keep commitments visible when suggestions are off, after the daily
        // order has been spent and while an unrelated task is being held.
        // Show the last playable day, even where a review closes at dawn.
        void Hearing(BulletinGroup group,string title,string detail,int lastDay)
        {
            if(lastDay<Day)return;
            // Keep the reminder, but save the Decisions pennant for a usable action.
            if(group==BulletinGroup.Decisions&&(!suggestActions||s.Acted>=Day))group=BulletinGroup.Dispatches;
            Reply(group,BulletinRoute.Government,title,detail,0,lastDay);
        }
        switch(s.Number)
        {
            case 1 when s.Read("claimPhase")== (int)RoyalClaim.Petition:
                Hearing(BulletinGroup.Petition,"Rival claim to the crown","Seek a compact or convene the peers by this date to protect noble loyalty and authority.",s.Read("claimDay")-1);
                break;
            case 2 when s.Read("due")>0:
                Hearing(BulletinGroup.Petition,"Electoral promise",s.Read("pledge")==2?"Hear the district petition to keep the pledged votes.":"Fund the promised office to keep the pledged votes.",s.Read("due"));
                break;
            case 4 when s.Read("bidClose")>0:
                Hearing(BulletinGroup.Petition,"Patrician bids",$"Silk {s.Read("silkBid")} gold · Iron {s.Read("ironBid")} gold. Accept a bid or release the deposits.",s.Read("bidClose"));
                break;
            case 4 when s.Read("contract")>0:
                Hearing(BulletinGroup.Decisions,"Guild contract","Complete the tender before guilds stop accepting contracts.",s.Read("closing"));
                break;
            case 5 when s.Read("bill")>0:
                Hearing(BulletinGroup.Decisions,"Supply bill","Review the sponsor, majority and royal assent before the bill lapses.",s.Read("close"));
                break;
            case 5 when s.Read("supplyFund")>0||s.Read("rider")==1&&s.Read("supply")>0:
                Hearing(BulletinGroup.Decisions,"Supply conditions",s.Read("supplyFund")>0?"Release the remaining grant.":"Keep the tax rate at or below 12%.",s.Read("supply")-1);
                break;
            case 6:
                if(s.Read("petitionDue")>0)Hearing(BulletinGroup.Petition,"Royal petition","Answer the petition before the opposition acts.",s.Read("petitionDue"));
                if(s.Read("sealNeeded")==1)Hearing(BulletinGroup.Decisions,"Inherited decree","Renew the seal on the inherited order.",s.Read("expires")-1);
                break;
            case 7:
                if(s.Read("loan")>0&&s.Read("default")==0)
                    Hearing(BulletinGroup.Decisions,"Joint credit due","Settle the advance to keep joint credit open.",s.Read("repay"));
                if(s.Read("unionDue")>0)Hearing(BulletinGroup.Petition,"Union compact","Ratify the joint charter or release the delegates before both diets lose trust.",s.Read("unionDue"));
                break;
            case 8 when s.Read("guardianDue")>0:
                Hearing(BulletinGroup.Petition,"Guardian audit","Publish the accounts or discharge the caretaker before influence rises.",s.Read("guardianDue"));
                break;
            case 9 when s.Read("volumeDue")>0:
                Hearing(BulletinGroup.Decisions,"Imperial edition","Keep the archivist and publication conditions ready for the last review.",s.Read("volumeDue")-1);
                break;
            case 10 when s.Read("bondDue")>0:
                Hearing(BulletinGroup.Decisions,"Bonded concession","Fill two orders and settle the merchant deposit.",s.Read("bondDue")-1);
                break;
            case 11 when s.Read("inquestDue")>0:
                Hearing(BulletinGroup.Petition,"Field inquiry","Hear the account of the defeat or acknowledge responsibility before the army loses confidence.",s.Read("inquestDue"));
                break;
            case 12:
                if(s.Read("return")>0)Hearing(BulletinGroup.Decisions,"Royal survey","Sail the flagship beyond the survey radius and keep it afloat.",s.Read("return")-1);
                if(s.Read("watchEnd")>0&&s.Read("anchorage")>0)Hearing(BulletinGroup.Decisions,"Port watch","Keep a patrol near the protected port.",s.Read("watchEnd")-1);
                if(s.Read("convoyBy")>0)Hearing(BulletinGroup.Decisions,"Port resupply","Meet the supply obligation to retain protection.",s.Read("convoyBy"));
                break;
            case 13 when s.Read("vowEnd")>0:
                Hearing(BulletinGroup.Petition,"Promised rites","Complete the promised observance.",s.Read("vowEnd"));
                break;
            case 14 when s.Read("inheritDue")>0:
                Hearing(BulletinGroup.Petition,"House settlement","Witness the household settlement or release the witnesses.",s.Read("inheritDue"));
                break;
            case 15 when s.Read("rotationDay")>0&&s.Read("reneged")==0:
                Hearing(BulletinGroup.Petition,"Promised rotation","Convene the houses in time for succession tomorrow.",s.Read("rotationDay")-1);
                break;
            case 16 when s.Read("palaceDue")>0:
                Hearing(BulletinGroup.Petition,"Cabinet hearing","Settle the selection of a minister before the rivals withdraw.",s.Read("palaceDue")-1);
                break;
            case 17 when s.Read("reviewDue")>0:
                Hearing(BulletinGroup.Decisions,"Reform pilot","Protect participation and decide whether to enact the local proposal.",s.Read("reviewDue")-1);
                break;
            case 18 when s.Read("banner")>0:
                if(s.Read("bannerBreach")!=0)Danger(BulletinRoute.Government,"Disputed muster","Pay a peace grant or release the pledge.");
                else Hearing(BulletinGroup.Petition,"Regional enlistment",s.Read("bannerTerm")!=n.Leader?.Sequence?
                    "Countersign the inherited pledge before enlistment.":"Check the volunteer and barracks before the call expires.",s.Read("bannerDue"));
                break;
            case 19 when s.Read("claimant")!=0:
                Reply(BulletinGroup.Petition,BulletinRoute.Government,"Vacant tenancy","Review the displaced household and its resettlement grant.",0,0);
                break;
            case 20 when s.Read("inspection")!=0:
                Hearing(BulletinGroup.Petition,"Protector inspection","Check loyalty and the promised sponsor before inspection at dawn.",s.Read("inspection")-1);
                break;
            case 21 when s.Read("duty")>0&&s.Read("breach")==0:
                Hearing(BulletinGroup.Petition,"Chapter duty","Deliver supplies near the chapter or arrange witnessed service.",s.Read("duty"));
                break;
            case 22 when s.Read("junior")>0||s.Read("unassigned")>0:
                Reply(BulletinGroup.Petition,BulletinRoute.Government,"Estate settlement","Partition the fiefs or resolve the claims of junior heirs.",0,0);
                break;
            case 23 when s.Read("printDay")>0:
                Hearing(BulletinGroup.Petition,"Royal publication","Finish a discovery while the appointed editor can serve.",s.Read("printDay"));
                break;
            case 24 when s.Read("festivalEnd")>0:
                Hearing(BulletinGroup.Petition,"Royal reception","Gather the host, ruler, local guests and food in the district.",s.Read("festivalEnd"));
                break;
            case 25 when s.Read("pendingTitle")>0&&s.Read("disputed")==0:
                Hearing(BulletinGroup.Petition,"Occupied title","Hear local petitions or withdraw the disputed registration.",s.Read("petitionDay"));
                break;
            case 26 when s.Read("rcDays")>0:
                Hearing(BulletinGroup.Petition,"Ward hearing","Retain a speaker and a seat for the ward. Secure at least 60 support.",Day+s.Read("rcDays")-1);
                break;
            case 27 when s.Read("rcDays")>0:
                Hearing(BulletinGroup.Petition,"Charter witness","Keep both sides balanced and the non-aggression pact in force.",Day+s.Read("rcDays")-1);
                break;
            case 28 when s.Read("convene")>0:
                Hearing(BulletinGroup.Petition,"Assembly sitting","Bring a quorum to the square, extend the meeting or adjourn.",s.Read("convene")+2+s.Read("sitting"));
                break;
            case 30 when s.Read("issue")>0:
                Hearing(BulletinGroup.Petition,"Referendum closes","Compare turnout and support. Debate changes preferences. Outreach raises participation.",s.Read("ballotDay")-1);
                break;
            case 33 when s.Read("due")>0:
                Hearing(BulletinGroup.Petition,"League road due","Finish a new road near the host while both towns have at least 45 loyalty.",s.Read("due")-1);
                break;
            case 34 when s.Read("confidence")>0:
                Hearing(BulletinGroup.Petition,"Vote of confidence","Keep 51% support through a coalition, ministerial guarantee or whip.",s.Read("confidence")-1);
                break;
            case 35 when s.Read("senator")>0:
                Hearing(BulletinGroup.Petition,"Senate term ending","Hear the senator’s proposal before the seat returns to the lottery.",s.Read("term")-1);
                break;
            case 36 when s.Read("bill")>0:
                Hearing(BulletinGroup.Petition,"Levy vote","Use a current mandate to veto the levy or accept both faster training and greater discontent.",s.Read("bill")-1);
                break;
            case 36 when s.Read("rally")>0:
                Hearing(BulletinGroup.Petition,"Presidential rally","Keep the chair and host district ready for the rally.",s.Read("rally")-1);
                break;
            case 37 when s.Read("delegation")>0:
                Hearing(BulletinGroup.Petition,"Joint research visit","Retain both executives, the pact and presidential control of foreign affairs.",s.Read("delegation")-1);
                break;
            case 38 when s.Read("election")>0:
                Hearing(BulletinGroup.Petition,"District vote","Canvass, organise or appoint an independent observer before counting begins.",s.Read("election")-1);
                break;
            case 39 when s.Read("close")>0:
                Hearing(BulletinGroup.Petition,"Citizen budget","Sponsor a proposal while voting is open.",s.Read("close")-1);
                break;
            case 40 when s.Read("civil")>0:
                Hearing(BulletinGroup.Petition,"Works proxy expires","Renew the delegation or choose another proxy.",s.Read("untilcivil")-1);
                break;
            case 40 when s.Read("security")>0:
                Hearing(BulletinGroup.Petition,"Defence proxy expires","Review the defence delegation before it expires.",s.Read("untilsecurity")-1);
                break;
            case 41 when s.Read("objections")>0:
                Hearing(BulletinGroup.Petition,"Unresolved objections","Negotiate with the remaining interests to prevent the talks collapsing.",s.Read("expires")-1);
                break;
            case 42 when s.Read("hearings")>0:
                Hearing(BulletinGroup.Petition,"Panel report","Hear a witness and fill any vacancies before the panel reports.",s.Read("hearings")-1);
                break;
            case 44 when s.Read("deadline")>0:
                Hearing(BulletinGroup.Petition,"Transport bill","Complete both readings and ratification while the houses are sitting.",s.Read("deadline")-1);
                break;
            case 45 when s.Read("draft")>0:
                Hearing(BulletinGroup.Petition,"Charter convention","Obtain two-thirds support and ratify the new article.",s.Read("conventionEnd")-1);
                break;
            case 46 when s.Read("rcDays")>0:
                Hearing(BulletinGroup.Petition,"Woodland audit","Keep protection funded and respect the cut limit until the survey closes.",Day+s.Read("rcDays")-1);
                break;
            case 48 when s.Read("delegate")>0:
                Hearing(BulletinGroup.Petition,"Employee term ends","Consider a dividend or relief before renewing the delegation.",s.Read("renewal")-1);
                break;
            case 49 when s.Read("flag")>0:
                Hearing(BulletinGroup.Petition,"Prize authority expires","Review crew health, prize shares and the purse before the commission closes.",s.Read("commission"));
                break;
            case 51 when s.Read("returns")>0:
                Hearing(BulletinGroup.Petition,"Remote count","Keep enough relay links online until returns arrive.",s.Read("returns")-1);
                break;
            case 52 when s.Read("bill")>0:
                Hearing(BulletinGroup.Petition,"Petition deadline","Collect signatures and submit for legislative approval.",s.Read("deadline"));
                break;
            case 55 when s.Read("deal")>0:
                Hearing(BulletinGroup.Petition,"Coalition settlement","Provide a concession to each partner while the agreement lasts.",s.Read("treatyEnd")-1);
                break;
            case 56:
                for(int slot=0;slot<MaxRegistryFiles;slot++)
                {
                    int due=s.Read("due"+slot);
                    if(due<=Day)continue;
                    if(RegistryPetitioner(n,s.Read("person"+slot)) is {} claimant)
                        Hearing(BulletinGroup.Petition,"Relief appeal · "+claimant.PersonalName,"Hear the hardship claim before the applicant loses happiness and public trust falls.",due-1);
                    else if(RegistryPermit(n,s.Read("parcel"+slot)) is {} site)
                        Hearing(BulletinGroup.Petition,"Site appeal · "+Rules.Buildings[site.Kind].Name+" #"+site.Id,"Inspect the site before two repeat permits enter the queue.",due-1);
                }
                break;
            case 57 when s.Read("exerciseDay")>0:
                Hearing(BulletinGroup.Decisions,"Joint staff muster","Keep both directors paid and close enough to rehearse.",s.Read("exerciseDay")-1);
                break;
            case 59 when s.Read("warrants")>0:
                Hearing(BulletinGroup.Decisions,"Sealed warrants","Unspent warrants expire. Check that the appointed deputy can act.",s.Read("warrantEnd"));
                break;
            case 60 when s.Read("convened")>0:
                Hearing(BulletinGroup.Petition,"Congress sitting","Pass a resolution before delegates disperse. Check the minority amendment.",s.Read("convened"));
                break;
            case 61 when s.Read("powers")>0:
                Hearing(BulletinGroup.Decisions,"Emergency review","Renew only while the hardship persists, or return authority to civilian government.",s.Read("expires")-1);
                break;
            case 62 when s.Read("patrolEnd")>0:
                Hearing(BulletinGroup.Decisions,"Independent inspection","Keep the examiner on oversight and the patrol in its district.",s.Read("patrolEnd")-1);
                break;
            case 63 when s.Read("arrival")>0:
                Hearing(BulletinGroup.Decisions,"Order in transit","Review the destination before the courier arrives.",s.Read("arrival")-1);
                break;
            case 64 when s.Read("plan")>0:
                Hearing(BulletinGroup.Decisions,"Development quota","Check the remaining output and the independent examiner before review.",s.Read("deadline")-1);
                break;
            case 65 when s.Read("sponsor")>0:
                Hearing(BulletinGroup.Petition,"Sponsored motion","Keep the sponsor in office and deliver the promised result.",s.Read("voteEnd")-1);
                break;
            case 68 when s.Read("mandateNext")>0:
                Hearing(BulletinGroup.Decisions,"Command rotation","Seat the promised branch while the witness is available.",Day+4-s.Read("tenure"));
                break;
            case 69 when s.Read("mandateOmbud")>0:
                Hearing(BulletinGroup.Decisions,"Watch findings","Keep a serving chair and active warrants until the public report.",s.Read("reviewDue")-1);
                break;
            case 71 when s.Read("mandateTrustee")>0:
                Hearing(BulletinGroup.Petition,"Civil handover","Fund the ward and return local authority before the undertaking expires.",s.Read("exitDue"));
                break;
            case 72 when s.Read("mandateClerk")>0:
                Hearing(BulletinGroup.Decisions,"Sealed docket","Keep the clerk in civilian service and suspend waivers until review.",s.Read("docketDue")-1);
                break;
            case 73 when s.Read("accord")>0:
                Hearing(BulletinGroup.Petition,"Unity settlement","Hear the caucus demand before the agreement lapses.",Day+s.Read("accord")-1);
                break;
            case 74 when s.Read("days")>0:
                Hearing(BulletinGroup.Decisions,"Distribution quota","Review the final delivery and any shortage that local reserves can cover.",Day+s.Read("days")-1);
                break;
            case 75 when s.Read("mandateReader")>0:
                Hearing(BulletinGroup.Decisions,"Legislative scrutiny","Retain the reader until the extra sitting is reviewed.",s.Read("reportDay")-1);
                break;
            case 76 when s.Read("mandateSurety")>0:
                Hearing(BulletinGroup.Decisions,"Provincial guarantee","Inspect the levy before the guarantor’s final collection.",s.Read("bondDue")-1);
                break;
            case 77 when s.Read("election")>0:
                Hearing(BulletinGroup.Petition,"Independent count","Seat an observer before ballots close to preserve the open result.",Day+s.Read("election")-1);
                break;
            case 78 when s.Read("pledge")>0:
                Hearing(BulletinGroup.Decisions,"Public commitment","Check the target before your personal pledge is judged.",s.Read("deadline")-1);
                break;
            case 83 when s.Read("deadline")>0:
                Hearing(BulletinGroup.Dispatches,"Production review","Compare the food delivered with the full plan before the final review.",s.Read("deadline")-1);
                break;
            case 84 when s.Read("tenant")>0:
                Hearing(BulletinGroup.Dispatches,"Household lease","Preserve both ownership sectors while the tenant is earning a share.",s.Read("leaseEnd")-1);
                break;
            case 85 when s.Read("days")>0:
                Hearing(BulletinGroup.Dispatches,"Syndicate pact","Compare timber and ore production before the agreement ends.",Day+s.Read("days")-1);
                break;
            case 86 when s.Read("days")>0:
                Hearing(BulletinGroup.Petition,"Regional council","Confirm the local workplace and delegate before ratifying the accord.",Day+s.Read("days")-1);
                break;
            case 89 when s.Read("days")>0:
                Hearing(BulletinGroup.Petition,"Welfare mandate","Deliver the pledged programme while the electoral mandate is active.",Day+s.Read("days")-1);
                break;
            case 94 when s.Read("days")>0:
                Hearing(BulletinGroup.Dispatches,"Supply commission","Check qualifying workdays and regional supplies. An extra shift buys one review.",Day+s.Read("days")-1);
                break;
            case 95 when s.Read("days")>0:
                Hearing(BulletinGroup.Dispatches,"Investment target","Check actual production against the amended quota before review.",Day+s.Read("days")-1);
                break;
            case 96 when s.Read("days")>0:
                Hearing(BulletinGroup.Dispatches,"Freight agreement","Keep the receiving enterprise in service and check the inspector.",Day+s.Read("days")-1);
                break;
            case 101 when s.Read("meeting")>0:
                Hearing(BulletinGroup.Petition,"Family negotiations","Hear both speakers before the feast closes.",s.Read("meeting"));
                break;
            case 102 when s.Read("claim")>0:
                Hearing(BulletinGroup.Petition,"Land hearing","Rule on the disputed territory before a missed hearing costs loyalty.",s.Read("claim"));
                break;
            case 104 when s.Read("allotment")>0:
                Hearing(BulletinGroup.Dispatches,"Water allotment","Keep a serving grower on the field until the water review.",s.Read("allotment")-1);
                break;
            case 105 when s.Read("pledge")>0:
                Hearing(BulletinGroup.Dispatches,"Defence covenant","Check service strength and both family witnesses before muster.",s.Read("musterDay")-1);
                break;
            case 108 when s.Read("contest")>0:
                Hearing(BulletinGroup.Dispatches,"Field trials","Review the contenders before the champion is decided.",s.Read("contest")-1);
                break;
            case 109 when s.Read("censusEnd")>0:
                Hearing(BulletinGroup.Dispatches,"Herd census","Protect the observed herd until the new count is complete.",s.Read("censusEnd")-1);
                break;
            case 110 when s.Read("restEnd")>0:
                Hearing(BulletinGroup.Dispatches,"Resting ground","Keep the keeper available while the ground recovers.",s.Read("restEnd")-1);
                break;
            case 111 when s.Read("voyage")>0:
                Hearing(BulletinGroup.Dispatches,"River circuit","Confirm landing access and crossing maintenance before the boat returns.",s.Read("voyage")-1);
                break;
            case 112 when s.Read("vow")>0:
                Hearing(BulletinGroup.Petition,"Household vow","Settle the obligation or name a successor to protect the family record.",s.Read("vow"));
                break;
            case 114 when s.Read("pledged")>0:
                Hearing(BulletinGroup.Dispatches,"Household bond","Keep both speakers and their homes available until review.",s.Read("pledged")-1);
                break;
            case 115 when s.Read("programmeEnd")>0:
                Hearing(BulletinGroup.Dispatches,"Seasonal report","Check the speaker’s programme before the season changes.",s.Read("programmeEnd")-1);
                break;
            case 116 when s.Read("date")>0:
                Hearing(BulletinGroup.Petition,"Great gathering","Bring residents within the meeting radius or request postponement.",s.Read("date")-1);
                break;
            case 120 when s.Read("due")>0:
                Hearing(BulletinGroup.Petition,"Reciprocal gift","Check the recipient’s savings and happiness or forgive the return.",s.Read("due")-1);
                break;
            case 121:
                foreach(var fief in VassalRoll(0))
                {
                    if(fief.OathDeadline>0)
                        Hearing(BulletinGroup.Petition,"Homage · "+fief.Name,
                            $"{fief.Lord} must renew the oath to retain this grant.",fief.OathDeadline-1);
                    if(fief.Muster<=Day+2 && s.Read("excused")<fief.Muster-Day)
                        Hearing(BulletinGroup.Decisions,"Muster · "+fief.Name,
                            $"{fief.Lord} owes military service. Station a fit soldier by the end of this day or negotiate scutage.",fief.Muster-1);
                }
                break;
            case 122 when s.Read("holdMissed")!=0:
                Hearing(BulletinGroup.Petition,"Unpaid household duty","Review failed shifts. Fund compensation, restore output or relieve a household before the next review.",Day);
                break;
            case 123 when s.Read("days")>0:
                Hearing(BulletinGroup.Petition,"Indenture expiry","Review the days still owed. In the final three days, an arms contract can be commuted to works.",Day+s.Read("days")-1);
                break;
            case 124 when s.Read("survey")>0:
                Hearing(BulletinGroup.Dispatches,"Frontier survey","Check the frontier settlement and its commander before the survey expires.",Day+s.Read("survey")-1);
                break;
            case 125 when s.Read("kit")>0:
                Hearing(BulletinGroup.Dispatches,"Equipment allowance","Verify the knight’s weapon and military service before the allowance runs out.",Day+s.Read("kit")-1);
                break;
            case 126 when s.Read("fair")>0:
                Hearing(BulletinGroup.Dispatches,"Labour fair","Review the manor’s share and refusal count before ending the fair.",Day+s.Read("fair")-1);
                break;
            case 127 when s.Read("lease")>0:
                Hearing(BulletinGroup.Petition,"Concession bond","Finish the pledged public works or seek more time before the bond is forfeited.",Day+s.Read("lease")-1);
                break;
            case 128 when s.Read("term")>0:
                Hearing(BulletinGroup.Dispatches,"Benefice review","Check that each promised representative is still eligible.",Day+s.Read("term")-1);
                break;
            case 130 when s.Read("baron0")>0 && s.Read("charter")==0:
                Hearing(BulletinGroup.Petition,"Baronial moot","Ratify with a fresh majority before the barons begin adding defiance each day.",s.Read("opened")+3+MandateEra(n));
                break;
            case 129 when s.Read("drill")>0:
                Hearing(BulletinGroup.Dispatches,"Beacon drill","Protect the original watchkeepers and restore any broken link.",Day+s.Read("drill")-1);
                break;
            case 132 when s.Read("holiday")>0:
                Hearing(BulletinGroup.Dispatches,"Mortgage holiday","Inspect the owner’s wealth before instalments resume.",Day+s.Read("holiday")-1);
                break;
            case 133 when s.Read("tenure")>0:
                Hearing(BulletinGroup.Dispatches,"Settlement patent","Check the resident count and the nominee’s home in the new district.",Day+s.Read("tenure")-1);
                break;
            case 135 when s.Read("term")>0:
                Hearing(BulletinGroup.Petition,"Emergency seal","Return the high lord’s authority voluntarily if the danger has passed.",Day+s.Read("term")-1);
                break;
            case 136 when s.Read("days")>0:
                Hearing(BulletinGroup.Dispatches,"Mandate review","Compare the promise with housing, meal coverage or wage tax.",Day+s.Read("days")-1);
                break;
            case 137 when s.Read("days")>0:
                Hearing(BulletinGroup.Dispatches,"Archive protection","Check division and renew conservation before the protected period ends.",Day+s.Read("days")-1);
                break;
            case 140 when s.Read("days")>0:
                Hearing(BulletinGroup.Dispatches,"Oracle’s test","Check the forecast and arrange provisions or public hearings.",Day+s.Read("days")-1);
                break;
            case 147 when s.Read("days")>0:
                Hearing(BulletinGroup.Dispatches,"Host invitation","Keep the route open and the visiting envoy in service.",Day+s.Read("days")-1);
                break;
            case 148 when s.Read("days")>0:
                Hearing(BulletinGroup.Dispatches,"Voluntary retreat","Maintain the promised restrictions while the volunteer remains in the retreat.",Day+s.Read("days")-1);
                break;
            case 149 when s.Read("days")>0:
                Hearing(BulletinGroup.Dispatches,"Service chair","Inspect the service record of each chapter before the current chair rotates.",Day+s.Read("days")-1);
                break;
            case 152 when s.Read("end")>0:
                Hearing(BulletinGroup.Dispatches,"Guide’s return","Check that the retreat can finish uninterrupted.",s.Read("end")-1);
                break;
            case 154 when s.Read("due")>0:
                Hearing(BulletinGroup.Petition,"Prediction test","Check the promised outcome against the original record or retract the claim.",s.Read("due")-1);
                break;
            case 155 when s.Read("meeting")>0:
                Hearing(BulletinGroup.Petition,"Council adjournment","Consult the remaining representatives before the assembly closes.",s.Read("meeting"));
                break;
            case 156 when s.Read("renewal")>0:
                Hearing(BulletinGroup.Dispatches,"Covenant review","Meet the terms of the promise and clear any outstanding breach.",s.Read("renewal")-1);
                break;
            case 159 when s.Read("arrival")>0:
                Hearing(BulletinGroup.Dispatches,"Travelling court","Check the traveller, the destination and the supplies remaining.",s.Read("arrival")-1);
                break;
            case 161 when s.Read("deadline")>0:
                Hearing(BulletinGroup.Petition,"Emergency vigil","Check the warning and relief kits before the declared date.",s.Read("deadline")-1);
                break;
            case 162 when s.Read("festival")>0:
                Hearing(BulletinGroup.Petition,"Night gathering","Hold the gathering on the recorded date while the alignment lasts.",s.Read("festival"));
                break;
            case 169 when s.Read("deadline")>0&&s.Read("vow")>0:
                Hearing(BulletinGroup.Dispatches,"Company vow","Check the sworn company’s progress before the vow expires.",s.Read("deadline")-1);
                break;
            case 170 when s.Read("term")>0:
                Hearing(BulletinGroup.Dispatches,"Guard contract","Verify the necessary days of service and the patron’s ability to pay.",Day+s.Read("term")-1);
                break;
            case 171 when s.Read("call")>0:
                Hearing(BulletinGroup.Dispatches,"Return of volunteers","Prepare for the volunteer company to resume civilian life.",Day+s.Read("call")-1);
                break;
            case 172 when s.Read("detail")>0:
                Hearing(BulletinGroup.Dispatches,"Protection detail","Check the escort’s position and the ward’s safety.",Day+s.Read("detail")-1);
                break;
            case 176 when s.Read("class")>0:
                Hearing(BulletinGroup.Dispatches,"Field examination","Complete the trainee’s fieldwork while the class is in session.",Day+s.Read("class")-1);
                break;
            case 177 when s.Read("depot")>0:
                Hearing(BulletinGroup.Dispatches,"Forward depot","Check the expedition’s return route before support ends.",Day+s.Read("depot")-1);
                break;
            case 182 when s.Read("days")>0:
                Hearing(BulletinGroup.Dispatches,"Allied watch","Check attendance and defensive consent in the assigned region.",Day+s.Read("days")-1);
                break;
            case 183 when s.Read("days")>0:
                Hearing(BulletinGroup.Petition,"Ordnance delivery","Meet the production quota, then deliver the full local shipment. In the last two days you can request extra shifts.",Day+s.Read("days")-1);
                break;
            case 184 when s.Read("days")>0:
                Hearing(BulletinGroup.Dispatches,"Service pension","Keep enough gold above the reserve to pay the veteran.",Day+s.Read("days")-1);
                break;
            case 188 when s.Read("days")>0:
                Hearing(BulletinGroup.Petition,"Honour watch","Check the guard and arrange a substitute if necessary.",Day+s.Read("days")-1);
                break;
            case 189 when s.Read("days")>0:
                Hearing(BulletinGroup.Dispatches,"Peacekeeping watch","Verify access, host consent and presence in the district.",Day+s.Read("days")-1);
                break;
            case 191 when s.Read("days")>0:
                Hearing(BulletinGroup.Petition,"Architectural commission",
                    "Finish the promised works in the selected district. Review the jury’s receipts before the deadline.",Day+s.Read("days")-1);
                break;
            case 192 when s.Read("order")>0:
                string contract=s.Read("circuit")>0?$"Market #{s.Read("circuit")} · {s.Read("stages")}/2 consecutive staffed trials. Keep the same market open.":
                    s.Read("order")==1?"Provide a road, freight station, vehicle plant or active civilian carrier.":"Staff a barracks or field a company of two.";
                Hearing(BulletinGroup.Petition,"Vehicle proving deadline",
                    (s.Read("parts")==0?"Assemble one batch. ":"One vehicle due. ")+contract,Day+s.Read("deadline")-1);
                break;
            case 193 when s.Read("unveil")>0:
                Hearing(BulletinGroup.Decisions,"Collection launch",
                    $"Two garments packed for {(Season)(s.Read("preview")-1)}. Clear the old rack ({s.Read("rack")}) before opening day to avoid losses.",s.Read("unveil")-1);
                break;
            case 193 when s.Read("rack")>0 && DaysToNextSeason<=2:
                Hearing(BulletinGroup.Decisions,"End of season",
                    $"{s.Read("rack")} garments on the rack. Sell, donate or retire stock before the pattern changes.",Day+DaysToNextSeason-1);
                break;
            case 208 when s.Read("risk")>0:
                Hearing(BulletinGroup.Decisions,"Interrupted subscriptions",
                    $"{s.Read("risk")} complaints · check relay coverage and home addresses. Service credits extend terms. Three reliable days with two or more subscribers can restore trust.",Day);
                break;
            case 445 when s.Read("routePen")>0 || s.Read("milk")==3:
            {
                int last=s.Read("due")-1;
                string detail;
                if(s.Read("milk")==0)
                {
                    int destination=s.Read("store");
                    string pantry=HasLocalInventories?$"store #{destination}":"national stores";
                    float delivered=FoodStock(0,destination,FoodKind.Milk);
                    detail=$"Pasture #{s.Read("routePen")} · {pantry} has {delivered:0.#}/3 milk. " +
                        (delivered>=3?"Collect above the food reserve.":FoodSpace(0,destination)<3-delivered?
                            "Free space for the delivery.":"Check the herd and carriers.");
                }
                else
                {
                    int fresh=s.Read("fresh");
                    if(fresh<=(CurrentSeason==Season.Summer?4:2))last=Day;
                    string next=HasFood && FoodSpace(0,s.Read("source"))<2?
                        (s.Read("wrap")==0?"Free two spaces at the collection store or insulate the churn.":
                            "Free two spaces at the original store. The churn is already insulated."):
                        fresh<8?"Make butter before the milk spoils.":"Make cheese or butter.";
                    detail=$"Freshness {fresh}/20 · {next}";
                }
                Hearing(BulletinGroup.Decisions,"Cooperative milk round",detail,last);
                break;
            }
            case 194 when s.Read("caravan")>0:
                Hearing(BulletinGroup.Decisions,"Merchant expedition",s.Read("fair")>0
                    ? $"{(s.Read("stand")>0?"Hall stand":"Market")} #{s.Read("fair")} · { (s.Read("firstClient")==0?2:1)} bundles left. Serve a different resident on each visit."
                    : "Complete an export, intercity shipment or crewed trading voyage.",Day+s.Read("caravan")-1);
                break;
            case 66 when s.Read("bidSlot")>0:
                Hearing(BulletinGroup.Decisions,"Concession hearing",$"Site #{s.Read("site"+(s.Read("bidSlot")-1))} · {s.Read("bidCash")} gold held. Approve or withdraw the purchase by this date.",s.Read("bidDue")-1);
                break;
        }
        if(s.Number is >=136 and <=165 && s.Read("riteDays")>0 && OfficeBook.For(s.Number) is {} office)
            Hearing(BulletinGroup.Dispatches,"Service review · "+office.Title,office.Advice,Day+s.Read("riteDays")-1);
        if(HasSeatMechanics(s.Number))
        {
            var board=_playerBrief;
            if(!reuseDailyBoard || board==null || board.Day!=Day || board.Seat!=s ||
                board.Leader!=(n.Leader?.Citizen??0) || board.Acted!=s.Acted)
                board=RememberBoard(n,SeatOptions(0));
            if(board.Crisis is {} warning)Danger(BulletinRoute.Government,board.Title,warning);
            if(s.Number>=225 && OfficeBook.For(s.Number) is {} register)
            {
                int last=register.LastOrderDay(s);
                if(last>=Day)
                {
                    string timing=last==Day?"Last day":$"Through day {last}";
                    string status=s.Acted>=Day?"A decision has already been taken today.":board.Choices??"Inspect the register for outstanding work.";
                    Hearing(last<=Day+1?BulletinGroup.Petition:BulletinGroup.Dispatches,
                        "Review · "+register.Title,$"{timing}  ·  {status}",last);
                }
            }
            if(s.Trust<25 || s.Legitimacy<25)
                Danger(BulletinRoute.Government,"Authority at risk",$"Public trust {s.Trust} · legitimacy {s.Legitimacy}.");
            if(s.Orders?.Queue.FirstOrDefault() is {} task)
                items.Add(new(BulletinGroup.Decisions,BulletinRoute.Tasks,task.Name,board.Task??"Review pending decisions."));
            else if(suggestActions && !s.DelegateActions && s.Acted<Day && n.Leader!=null)
            {
                if(board.Choices!=null)
                    items.Add(new(BulletinGroup.Decisions,BulletinRoute.Government,board.Title,board.Choices));
            }
        }
        // Never quote routes during the repeated HUD survey. Eligibility and
        // carrier paths are checked on the proposals page and at dawn.
        if(s.Orders?.Standing is {} standing)
            foreach(var order in standing)
            {
                string name=order.Kind switch {StandingKind.Grant=>"Study funding",StandingKind.StudyDelivery=>"Research freight",
                    StandingKind.Fellowship=>"Research grant",_=>"Company supply"};
                string target=order.Terms?.Name??Rules.Technologies.GetValueOrDefault(order.Project)?.Name??"Study";
                Reply(BulletinGroup.Decisions,BulletinRoute.Tasks,name+" · "+target,
                    order.Term!=n.Leader?.Sequence?"Leadership changed. Review the proposal.":
                    order.Approved?"Approved. Check the research and supply panel for any holds.":"Awaiting approval. Review the proposal.",
                    0,order.Expiry-1);
            }
        if(s.WorksOrder is {} works)
            Reply(BulletinGroup.Buildings,BulletinRoute.Rooms,"Scheduled conversion · #"+works.Host,
                RoomHold(0)??"Approved for the next dawn.",works.Host,works.Expiry-1);
        if(suggestActions && s.Project is {Active:true,Ready:true,Output:>0} latest && latest.Publication?.Report!=latest.Output &&
            latest.Number==s.Number && n.Treasury>=s.Reserve+2)
            items.Add(new(BulletinGroup.Buildings,BulletinRoute.Rooms,SeatFacilities.All[latest.Number].Name,
                $"Review report {latest.Output} before the next issue replaces it.",latest.Host));
        if(s.Project is { Ready:true, Active:false } rooms)
            items.Add(new(BulletinGroup.Buildings,BulletinRoute.Rooms,SeatFacilities.All[rooms.Number].Name,
                rooms.Status,rooms.Host));
        if(n.MissedPay is {Count:>0} missed)
        {
            Danger(BulletinRoute.Payroll,"Unpaid wages or upkeep",$"{missed.Count} missed payments · {missed.Sum(x=>x.Amount):N2} gold short. Review the treasury.");
            if(MarketDeliveryNotice() is {} delivery)items.Add(delivery);
        }
        else if(PayrollTransitionRisk(n))
        {
            var pay=InspectPayday(n);
            string why=!HasAges?"No emergency sales in Timeless.":CurrentAge(0)==6?"Emergency sales end in Age 7.":"Emergency sales have ended.";
            items.Add(new(BulletinGroup.Decisions,BulletinRoute.Payroll,"Market income below payroll",
                $"{why} Last market receipts were {pay.NetCost-pay.RegularIncome:N2} gold below the net bill. Review staffing.",Deadline:Day));
        }
        else if(HasAges && CurrentAge(0)<=6 && !n.Computer && PayrollLimit(n)==0 &&
            n.Treasury<PreviousPayday(n)*1.5 && (n.Amount(Resource.Wood)>PayrollStockFloor(n,Resource.Wood) ||
            n.Amount(Resource.Stone)>PayrollStockFloor(n,Resource.Stone)))
            items.Add(new(BulletinGroup.Decisions,BulletinRoute.Payroll,"Wages at risk",
                $"Cash {n.Treasury:N2} gold. Last payday cost {PreviousPayday(n):N2} after tax. Review surplus sales.",Deadline:Day));
        if(n.Leader!=null && (n.SeatLostDay>0 || n.Exile!=null || State.Settlements.Values.Any(t=>t.Nation==0 && t.Capital && Occupant(t)!=null)))
            Danger(BulletinRoute.Capital,"Seat of power lost","Review safe locations for the government.");
        foreach(var town in State.Settlements.Values)
        {
            if(town.Nation!=0 || town.AbandonedDay!=null)continue;
            if(town.Labour.Stage is LabourStage.Petition or LabourStage.Strike)
            {
                bool strike=town.Labour.Stage==LabourStage.Strike;
                string issue=town.Labour.AutonomyRequest!=null?"Food charter requested":strike?"Workers on strike":"Labour petition";
                items.Add(new(BulletinGroup.Petition,BulletinRoute.Local,issue,town.Name+" · "+town.Labour.Grievance,
                    town.Id,Urgent:strike));
            }
            if(town.Challenge is { Resolution:null } challenge)
                items.Add(new(BulletinGroup.Emergency,BulletinRoute.Local,challenge.CoupRisk?"Coup risk":"Leadership challenge",
                    $"{town.Name} · {challenge.Support}/{challenge.Electorate} adults support a challenge. Review the ballot.",town.Id,challenge.ReviewDay,true));
            if(HasDiplomacy && town.Movement is {Stage:MovementStage.Referendum} movement)
                items.Add(new(BulletinGroup.Decisions,BulletinRoute.Local,"Independence vote",
                    $"{town.Name} · {movement.VotesFor}/{movement.Electorate} in favour. Review recognition and food supplies.",town.Id,movement.ReviewDay,true));
            if(UnderSiege(town))
                Danger(State.World.LivingPopulation?BulletinRoute.Evacuate:BulletinRoute.Overview,
                    "Under siege",town.Name+" · review the civilian situation.",town.Id);
            if(town.Life is {Nation:0, Days.Count:>0} life &&
                life.Days[^1] is {} last && (last.Loyalty<35 || last.ShortMeals>0))
                Danger(BulletinRoute.Town,town.Name,$"{last.ShortMeals} missed meals · {last.Loyalty:0}% loyalty · {last.Concern}",town.Id);
        }
        if(!HasDiplomacy)return items;
        foreach(var other in State.Nations)
            if(other.Demand is {Target:0} demand && KnowsNation(0,other.Id))
                items.Add(new(BulletinGroup.Diplomacy,BulletinRoute.Embassy,"Demand from "+other.Name,
                    demand.Reason,other.Id,demand.Deadline,true));
        foreach(var o in State.DiplomaticOffers.Values)
        {
            if(o.Status!=OfferState.Pending || o.Awaiting!=0 || o.Proposer!=0 && o.Receiver!=0)continue;
            int partner=o.Proposer==0?o.Receiver:o.Proposer;
            if(!KnowsNation(0,partner))continue;
            string type=o.SettlementTerms is {Surrender:true}?"Surrender demand":o.WithdrawalWar>0?"Separate truce":TreatyName(o.Kind);
            Reply(BulletinGroup.Diplomacy,BulletinRoute.Embassy,type,State.Nations[partner].Name+" awaits your reply.",partner,o.UntilDay);
        }
        foreach(var war in State.Wars.Values)
        {
            if(war.Ended!=null || !war.Attackers.Contains(0) && !war.Defenders.Contains(0))continue;
            int rival=war.Attackers.Contains(0)?war.Defender:war.Declarer;
            if(KnowsNation(0,rival))
                Danger(BulletinRoute.Embassy,"At war",State.Nations[rival].Name+" · "+war.Goal,rival);
        }
        foreach(var body in State.Organisations.Values)
        {
            if(body.Dissolved)continue;
            bool member=body.Members.Contains(0);
            bool invited=HasOpenInvitation(0,body);
            foreach(var m in body.Motions.Values)
            {
                if(m.Target==0 && OpenMediation(body,m) &&
                    KnowsNation(0,OtherPrincipal(State.Wars[m.MediationWar],0)))
                    Reply(BulletinGroup.Diplomacy,BulletinRoute.Assembly,"Mediation offered",body.Name,body.Id,m.MediationUntil);
                if(invited && m.Target==0 && m.Proposal==OrganisationProposal.Admit && m.Passed &&
                    !m.InvitationClosed && body.Members.Contains(m.Proposer) && m.ResolvedDay is int day && day>Day-12)
                {
                    Reply(BulletinGroup.Diplomacy,BulletinRoute.Assembly,"Invitation to join",body.Name,body.Id,day+12);
                    invited=false;
                }
                if(member && n.Leader!=null && m.ResolvedDay==null && !m.Votes.ContainsKey(0) &&
                    KnowsNation(0,m.Target) && KnowsNation(0,m.Proposer))
                    Reply(BulletinGroup.Diplomacy,BulletinRoute.Assembly,"Vote requested",body.Name+" · "+m.Proposal,body.Id,0);
            }
        }
        return items;
    }
}
