namespace Sovereign.Core;

// One immutable snapshot on accession. No ongoing simulation or references to mutable state.
public readonly record struct EntryCensus(int Labour,int Commerce,int Scholarship,int Officers,int Clergy,int Property,int Regional,int Industry)
{
    public int Count(int group)=>group switch
    {
        0=>Labour,1=>Commerce,2=>Scholarship,3=>Officers,4=>Clergy,5=>Property,6=>Regional,7=>Industry,
        _=>throw new ArgumentOutOfRangeException(nameof(group))
    };
}

public sealed record OfficeHandover(int Laws,int Coalition,int CoalitionEnd,int Adults,EntryCensus Interests,string Commitments)
{
    internal bool Invalid()
    {
        if(Laws is <0 or >20||Coalition is < -1 or >7||CoalitionEnd<0||Coalition==-1&&CoalitionEnd!=0||
            Adults<0||Commitments==null||Commitments.Length>200||Commitments.Any(char.IsControl))return true;
        long counted=0;
        for(int i=0;i<8;i++)
        {
            int value=Interests.Count(i);
            if(value<0)return true;
            counted+=value;
        }
        return counted!=Adults;
    }

    internal static OfficeHandover Capture(SeatState s,int number)
    {
        int V(string key)=>s.Read(key);
        string When(string key)=>V(key)>0?"day "+V(key):"—";
        string Reference(string key)=>V(key)>0?"#"+V(key):"—";
        string obligations=number switch
        {
            18=>$"Levy shares {V("levies")}  ·  Grants outstanding {V("arrears")}  ·  Enlistment deadline {When("bannerDue")}",
            19=>$"Returned estates {V("homes")}  ·  Families settled {V("settled")}  ·  Displacement {V("displaced")}",
            20=>$"Marches {V("marches")}  ·  Completed inspections {V("inspections")}  ·  Next review {When("inspection")}",
            21=>$"Oath {V("vow")}  ·  Duties fulfilled {V("services")}  ·  Service by {When("duty")}",
            22=>$"Family holdings {V("fiefs")}  ·  Unallocated {V("unassigned")}  ·  Junior claims {V("junior")}",
            23=>$"Faculty chairs {V("chairs")}  ·  Published papers {V("publications")}  ·  Active review by {When("printDay")}",
            24=>$"Enthusiasm {V("crowd")}/8  ·  Ceremonial strain {V("strain")}  ·  Appear by {When("festivalEnd")}",
            25=>$"Registered titles {V("titles")}  ·  Suspended {V("suspendedTitles")}  ·  Hearings {V("hearings")}",
            26=>$"Ward seats held  ·  Housing {V("homes")}  ·  Workshops {V("yards")}  ·  Markets {V("market")}",
            27=>$"Charter position {V("compact")}  ·  Unsigned clauses {V("clauses")}  ·  Accords {V("accords")}",
            28=>$"Last sitting  ·  Present {V("turnout")}  ·  In favour {V("attendedYes")}  ·  Missed sessions {V("missed")}",
            29=>$"Service due {V("service")} days  ·  Clinics {V("clinics")}  ·  Repair teams {V("teams")}",
            30=>$"Ballots passed {V("passed")}  ·  Rejected {V("rejected")}  ·  Repeals {V("rescinded")}",
            31=>$"Transfer limit {V("share")} gold  ·  Paid {V("paid")} gold  ·  Unpaid {V("arrears")} gold",
            32=>$"Judgements {V("cases")}  ·  Appeals {V("appeals")}  ·  Contempt orders outstanding {V("writ")}",
            33=>$"Routes {V("roads")}  ·  Joint routes {V("joint")}  ·  Withdrawals {V("failed")}",
            34=>$"Confidence votes won {V("survived")}  ·  Last support {V("lastConfidence")}%  ·  Vote by {When("confidence")}",
            35=>$"Senators drawn {V("draws")}  ·  Proposals heard {V("heard")}  ·  Transfers {V("handoffs")}",
            36=>$"Works orders {V("orders")}  ·  Vetoes {V("vetoes")}  ·  Levy expires {When("levy")}",
            37=>$"Cabinet tension {V("rift")}/6  ·  Shared agreements {V("agreements")}  ·  Joint visits {V("visits")}",
            38=>$"Seats won {V("wonSeats")}/{V("contested")}  ·  Majorities {V("victories")}  ·  Counts observed {V("certified")}",
            39=>$"Funded budgets {V("grants")}  ·  Private contributions {V("matched")} gold  ·  Poll closes {When("close")}",
            40=>$"Concentration {V("control")}/6  ·  Works expires {When("untilcivil")}  ·  Defence expires {When("untilsecurity")}",
            41=>$"Agreements {V("compromises")}/4  ·  Paired concessions {V("exchanges")}  ·  Last deadline {When("expires")}",
            42=>$"Reports adopted {V("adopted")}  ·  Replacements {V("substitutions")}  ·  Report by {When("hearings")}",
            43=>$"National motions {V("motions")}/5  ·  Local awards {V("returns")}  ·  Delegation tier {V("tier")}/2",
            44=>$"Transport acts {V("acts")}/4  ·  Freight +{V("freight")}%  ·  Reading deadline {When("deadline")}",
            45=>$"Days in compliance {V("kept")}  ·  Meal claims {V("claims")}  ·  Current breaches {V("breach")}",
            46=>$"Days protected {V("protectedDays")}  ·  Remaining {V("reserveDays")}  ·  Prepaid {V("budget")}",
            47=>$"Days delivered {V("kept")}  ·  Outstanding breaches {V("breaches")}  ·  Safeguards {V("fund")}",
            48=>$"Workplace seats {V("seats")}/5  ·  Employees paid {V("paid")}  ·  Last renewal date {When("renewal")}",
            49=>$"Prize fund {V("purse")} gold  ·  Prizes {V("captures")}  ·  Paid to sailors {V("distributed")} gold",
            50=>$"Frontier seats {V("seats")}  ·  Committed grants {V("promised")}  ·  Delivered grants {V("delivered")}",
            51=>$"Live relays {V("online")}/{V("relay")}  ·  Votes carried {V("passed")}  ·  Outages {V("outages")}",
            52=>$"Initiatives enacted {V("won")}  ·  Petitions lapsed {V("lapsed")}  ·  Latest signatures {V("signatures")}",
            53=>$"Changes of host {V("rotations")}  ·  Accord {V("accord")}/6  ·  Residents heard {V("voices")}",
            54=>$"Recalls {V("recalls")}  ·  Petitioners {V("signers")}  ·  Hearings {V("hearings")}",
            55=>$"Caucus settlements {V("accords")}  ·  Walkouts {V("collapses")}  ·  Programmes delivered {V("platforms")}",
            56=>$"Imperial docket  ·  {Enumerable.Range(0,5).Count(i=>V("due"+i)>0)} appeals  ·  Permits {V("permits")}  ·  Claims {V("claims")}  ·  Clerk away {V("clerkDays")} days",
            57=>$"Staff loyalty {V("fieldLoyalty")} and {V("supplyLoyalty")}  ·  Joint plans {V("plans")}  ·  Exercise by {When("exerciseDay")}",
            58=>$"Wing allegiance {V("allegiance")}  ·  Rival power {V("power")}  ·  Disruption {V("standDown")} days",
            59=>$"Seal authority {V("authority")}  ·  Backlog {V("backlog")}  ·  Unspent warrants {V("warrants")}",
            60=>$"Congress delegates {V("delegates")}  ·  Dissent {V("dissent")}  ·  Resolutions {V("resolutions")}",
            61=>$"Emergency power {V("powers")}  ·  Strain {V("strain")}  ·  Reviews resolved {V("resolved")}",
            62=>$"Wardens {V("staff")}  ·  Inspectors {V("inspectors")}  ·  Open complaints {V("backlog")}",
            63=>$"Dispatches {V("delivered")}  ·  Receipts {V("receipts")}  ·  Incoming order {When("arrival")}",
            64=>$"Directorate plan {V("plan")}  ·  Results certified {V("certified")}  ·  Dissent {V("dissent")}",
            65=>$"Council delegations {V("seal0")} and {V("seal1")}  ·  Rivalry {V("rivalry")}  ·  Pledges met {V("fulfilled")}",
            66=>$"Industrial licences {V("licences")}  ·  Bid deposit {V("bidCash")} gold  ·  Opposition {V("opposition")}",
            67=>$"Founding bureaus {V("cadres")}  ·  Civil terms {V("civicTerms")}  ·  Forum {V("forum")} days",
            68=>$"Command branch {V("chair")}  ·  Rotations {V("rotations")}  ·  Pacts kept {V("pacts")}",
            69=>$"Watch districts {V("watch")}  ·  Protests {V("protests")}  ·  Public reports {V("reports")}",
            70=>$"Autonomous towns {V("autonomy")}  ·  Strain {V("strain")}  ·  Relays completed {V("relays")}",
            71=>$"Territorial petitions {V("petition")}  ·  Funded days {V("aid")}  ·  Local returns {V("returns")}",
            72=>$"Procedure codes {V("forms")}  ·  Pending files {V("delays")}  ·  Corruption {V("graft")}",
            73=>$"Unity accords {V("unions")}  ·  Joint laws {V("jointLaws")}  ·  Walkout pressure {V("estranged")}",
            74=>$"Distribution goal {V("goal")}  ·  Deliveries {V("deliveries")}  ·  Reserve {V("reserveUnits")}",
            75=>$"Extra sittings {V("expedited")}  ·  Reviewed {V("scrutinised")}  ·  Censure {V("censure")}",
            76=>$"Provincial levy {V("quota")}  ·  Arrears {V("arrears")}  ·  Guarantee {V("bondLeft")}",
            77=>$"Ballot restrictions {V("filter")}  ·  Unrest {V("unrest")}  ·  Corrections {V("recounts")}",
            78=>$"Promises kept {V("kept")}  ·  Expectations {V("stakes")}  ·  Loss of face {V("stigma")}",
            79=>$"Reserve tours {V("tours")}  ·  Graduates {V("graduates")}  ·  Fatigue {V("strain")}",
            80=>$"Civil officers {V("clerks")}  ·  Power transfers {V("transfers")}  ·  Vacuum {V("vacuum")}",
            81=>$"Organised contracts {Enumerable.Range(0,8).Count(i=>V("contract"+i)>0)}  ·  Wage units paid {V("paid")}  ·  Closed unclaimed {V("unclaimed")}  ·  Settlement pressure {V("pressure")}",
            82=>$"Mandate active {V("mandate")}  ·  Unassigned surplus {V("surplus")}  ·  Capital stock {V("capital")}  ·  Joint budgets {V("jointBudgets")}",
            83=>$"Plan output {V("output")}  ·  Food quota {V("quota")}  ·  Review {When("deadline")}  ·  Plans completed {V("plans")}",
            84=>$"Public shares {V("stake")}  ·  Independent tenant {Reference("tenant")}  ·  Lease ends {When("leaseEnd")}  ·  Lease payments {V("leasePaid")}",
            85=>$"Compact days {V("days")}  ·  Matched loads {V("links")}  ·  Support shipments {V("loads")}  ·  Unmet work {V("pressure")}",
            86=>$"Council host {Reference("town")}  ·  Delegate {Reference("delegate")}  ·  Days to act {V("days")}  ·  Local ratifications {V("ratified")}",
            87=>$"Plots allotted {V("plots")}  ·  First holder {Reference("farmer0")}  ·  Harvests {V("harvests")}  ·  Meals shared {V("sharedMeals")}",
            88=>$"Trade wins {V("trade")}  ·  Industrial wins {V("industry")}  ·  Profit credits {V("profit")}  ·  Successful challenges {V("comebacks")}",
            89=>$"Endorser {Reference("endorser")}  ·  Mandate days {V("days")}  ·  Kept promises {V("kept")}  ·  Public holdings {V("ownership")}",
            90=>$"First signer {Reference("family")}  ·  Next household {Reference("alternate")}  ·  Meals issued {V("served")}  ·  Wait pressure {V("pressure")}",
            91=>$"Member plants {V("members")}  ·  Outstanding service {V("pressure")}  ·  Shared batches {V("batches")}  ·  Spare parts {V("spares")}",
            92=>$"Applicants {V("waiting")}  ·  Queue head {Reference("applicant0")}  ·  Next in line {Reference("applicant1")}  ·  Grants issued {V("issued")}",
            93=>$"Entitlements {V("credits")}  ·  First holder {Reference("holder")}  ·  Credits spent {V("used")}  ·  Transfers {V("transfers")}",
            94=>$"Commissioned region {Reference("region")}  ·  Days remaining {V("days")}  ·  Qualifying days {V("met")}  ·  Schedules delivered {V("fulfilled")}",
            95=>$"Proposer {Reference("proposer")}  ·  Seconder {Reference("seconder")}  ·  Target {V("quota")}  ·  Plans fulfilled {V("met")}",
            96=>$"Origin site {Reference("origin")}  ·  Receiving site {Reference("destination")}  ·  Witness {Reference("witness")}  ·  Inspections {V("checks")}",
            97=>$"Bed guarantee {V("guarantee")}  ·  Households placed {V("placements")}  ·  Stable days {V("stable")}  ·  Shortfall days {V("pressure")}",
            98=>$"Volunteer {Reference("helper")}  ·  Patient {Reference("patient")}  ·  Visits left {V("visits")}  ·  Completed aftercare {V("aftercare")}",
            99=>$"Automation {V("automation")}  ·  Open access {V("access")}  ·  Toolkits issued {V("kits")}  ·  Autonomous days {V("autonomous")}",
            100=>$"Donor {Reference("donor")}  ·  Recipient {Reference("needy")}  ·  Payments remaining {V("instalments")}  ·  Gifts completed {V("gifts")}",
            101=>$"First speaker {Reference("left")}  ·  Second speaker {Reference("right")}  ·  Feast closes {When("meeting")}  ·  Family accords {V("accords")}",
            102=>$"First watcher {Reference("watchA")}  ·  Second watcher {Reference("watchB")}  ·  Watch ends {When("watchUntil")}  ·  Boundaries recognised {V("boundaries")}",
            103=>$"Insulated shelters {V("shelters")}  ·  Fuel held {V("fuel")}  ·  Exposure {V("exposed")}  ·  Hot meals {V("hotMeals")}",
            104=>$"Irrigation site {Reference("channel")}  ·  Grower {Reference("grower")}  ·  Delivery due {When("allotment")}  ·  Water stored {V("water")}",
            105=>$"Pledged strength {V("pledge")}  ·  Auxiliaries {V("auxiliaries")}  ·  Muster review {When("musterDay")}  ·  Oaths honoured {V("oathsKept")}",
            106=>$"Elder {Reference("elder")}  ·  Apprentice {Reference("pupil")}  ·  Recorded lessons {V("notes")}  ·  Knowledge transfers {V("transfers")}",
            107=>$"Matriarch {Reference("matriarch")}  ·  Steward {Reference("steward")}  ·  Visit days {V("visits")}  ·  Family repairs {V("repairs")}",
            108=>$"Challenger {Reference("challenger")}  ·  Defender {Reference("defender")}  ·  Champion {Reference("winner")}  ·  Standards awarded {V("awards")}",
            109=>$"Warden {Reference("warden")}  ·  Animals observed {V("observedCount")}  ·  Census closes {When("censusEnd")}  ·  Herd recoveries {V("recoveries")}",
            110=>$"Gatherer {Reference("collector")}  ·  Ground keeper {Reference("restKeeper")}  ·  Fallow until {When("restEnd")}  ·  Successful rotations {V("rotations")}",
            111=>$"Landing {Reference("port")}  ·  Return expected {When("voyage")}  ·  River circuits {V("voyages")}  ·  Missed crossings {V("missed")}",
            112=>$"Record keeper {Reference("custodian")}  ·  Successor {Reference("successor")}  ·  Vow due {When("vow")}  ·  Inherited obligations {V("obligations")}",
            113=>$"Protected grove {Reference("grove")}  ·  Buffer days {V("buffer")}  ·  Damage {V("damage")}  ·  Gatherings {V("gathered")}",
            114=>$"Visiting speaker {Reference("guest")}  ·  Host {Reference("host")}  ·  Bond due {When("pledged")}  ·  Cross-town unions {V("unions")}",
            115=>$"Current speaker {Reference("speaker")}  ·  Programme author {Reference("author")}  ·  Report due {When("programmeEnd")}  ·  Programmes completed {V("programmes")}",
            116=>$"Assembly attendance {V("attendance")}  ·  Quorum {V("quorum")}  ·  Gathering closes {When("date")}  ·  Relief grants {V("reliefGrants")}",
            117=>$"Pass settlement {Reference("passTown")}  ·  Supply packs {V("supplies")}  ·  Crossings {V("crossings")}  ·  Closures {V("closures")}",
            118=>$"First lookout {Reference("lookoutA")}  ·  Second lookout {Reference("lookoutB")}  ·  Closure days {V("closure")}  ·  Rescues {V("rescues")}",
            119=>$"Narrator {Reference("narrator")}  ·  Listener {Reference("listener")}  ·  Verses {V("verses")}  ·  Stories relayed {V("relays")}",
            120=>$"Gift bearer {Reference("envoy")}  ·  Recipient {Reference("recipient")}  ·  Return due {When("due")}  ·  Gifts returned {V("returns")}",
            _=>OfficeBook.For(number)?.Snapshot(s)??""
        };
        var a=s.Census.Members;
        return new(s.Statutes.Count,s.Coalition,s.Coalition<0?0:Math.Max(0,s.CoalitionEnd),
            s.Census.Adults,new(a[0],a[1],a[2],a[3],a[4],a[5],a[6],a[7]),obligations);
    }
}
