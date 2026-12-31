using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    // A deed that reached the daily archive is not lost just because later
    // campaign news displaced it while the court was saving the inscription fee.
    private HistoricalEvent? ImperialWork(Nation n)
    {
        if(n.Leader is not {} ruler)return null;
        var history=State.History;
        for(int i=history.Count-1;i>=Math.Max(0,history.Count-96);i--)
        {
            var h=history[i];
            if(h.Day<ruler.SinceDay)break;
            if(h.Nation!=n.Id)continue;
            if(h.Kind==HistoricalEventKind.Office&&h.Subject==ruler.Citizen)break;
            // If a same-day accession has scrolled off the list, older events
            // on that day are also outside the window.
            if(h.Kind is HistoricalEventKind.StructureCompleted or HistoricalEventKind.Technology or
                HistoricalEventKind.Monument or HistoricalEventKind.SettlementFounded)return h;
        }
        return null;
    }

    private void CourtDay(Nation n)
    {
        var s=n.Seat;
        var m=n.Ministry;
        if(s.Read("reign")!=n.Leader?.Sequence && n.Leader!=null)
        {
            if(s.Read("reign")>0)
            {
                if(s.Number==1)RoyalReignChanged(n);
                if(s.Number==9)
                {
                    s.Add("generations",1);
                    int inherited=s.Read("forged")>0?0:Math.Min(12,s.Read("legacy"));
                    if(inherited>0)Minute(n,"Imperial inheritance",$"{n.Leader.Name} received the previous reign's documented legacy.",inherited);
                    s.Set("legacy",0);
                }
                if(s.Number is 14 or 15)HouseAccession(n);
                if(s.Number==22)ReopenInheritance(n,"The new prince must settle the inheritance.");
            }
            s.Set("reign",n.Leader.Sequence);
        }
        switch(s.Number)
        {
            case 1: DynastyReview(n);break;
            case 9 when n.Leader is {} ruler&&n.Ministry.RegentFor==0&&!LegacyProof(n):
                if((s.Read("workRuler")!=ruler.Citizen||s.Read("workTerm")!=ruler.Sequence)&&ImperialWork(n) is {} work)
                {
                    s.Set("workRuler",ruler.Citizen);s.Set("workTerm",ruler.Sequence);
                    s.Set("workDay",work.Day);s.Set("workKind",(int)work.Kind);
                    Minute(n,"Archive deposit",$"{work.Name} · day {work.Day}. A verified work is available for {ruler.Name}’s annals.");
                }
                break;
            case 2: ElectiveDay(n);break;
            case 3: DuchyDay(n);break;
            case 4: PatricianDay(n);break;
            case 5 or 6: PrerogativeDay(n);break;
            case 7 or 8: RegencyDay(n);break;
            case 10 when s.Read("until")>0 && Day>=s.Read("until"):
                s.Set("until",0);s.Set("charters",0);s.Set("factor",0);Minute(n,"Open market","The last monopoly charter expired.");break;
            case 11: StandardDay(n);break;
            case 12 or 13: VotiveDay(n);break;
            case 14 or 15: HouseDay(n);break;
            case 16:
                if(m.Cabinet.Count>s.Read("places")){s.Set("places",m.Cabinet.Count);s.Add("rivalry",1);}
                if(s.Read("client")>0&&!m.Cabinet.Values.Any(a=>a.Citizen==s.Read("client")))
                {
                    s.Set("client",0);s.Set("patrons",Math.Max(0,s.Read("patrons")-1));s.Add("rivalry",3);
                    Minute(n,"Loss of access","The favourite left office and allies withdrew their support.",-3);
                }
                break;
            case 17 when s.Reformed>0 && s.Reformed==Day-1:s.Add("reaction",2);break;
            case 18 when s.Read("levies")>0 && Day%4==0:s.Add("levies",-1);break;
            case 19 when n.SeatLostDay>0:s.Add("displaced",1);break;
            case 20 when s.Read("inspection")>0 && Day>=s.Read("inspection"):
                JudgeProtector(n);
                break;
            case 21 when s.Read("vow")>0 && s.Read("breach")==0:
                if(s.Read("vow")==1&&n.Tax>.2f || s.Read("duty")>0&&(Day>s.Read("duty")||
                    MissionStop(n,s.Read("chapter"))==null||Competitor(n,s.Read("prior"))==null))
                {
                    s.Set("breach",1);RoyalMood(Competitor(n,s.Read("prior")),-5);
                    Minute(n,"Vow broken","The order withdrew its service.",-4);
                }
                break;
            case 22 when s.Read("principal")>0&&CrownCitizen(n,s.Read("principal"))==null:
                ReopenInheritance(n,"The principal heir is unavailable.");s.Add("junior",1);break;
            case 24 when Day-s.Read("appearance",s.Founded)>4 && s.Read("crowd")>0:s.Add("crowd",-1);break;
            case 25 when s.Read("pendingTitle")>0&&s.Read("disputed")==0:
                var subject=State.Settlements.GetValueOrDefault(s.Read("pendingTitle"));
                if(subject==null||Day>s.Read("petitionDay")||Occupant(subject)!=n.Id&&MissionStop(n,subject.Id)==null)
                {
                    s.Set("disputed",1);s.Add("burden",2);
                    Minute(n,"Disputed title","The hearing window closed or the district left royal administration.",-5);
                }
                break;
        }
        if(s.Number is 9 or 10)DynasticDay(n);
        if(s.Number is 16 or 17)PalaceDay(n);
        if(s.Number is >=18 and <=25)CrownDistrictDay(n);
    }

    private void Court(Nation n,SeatBoard b)
    {
        var s=n.Seat;var m=n.Ministry;
        int age=CurrentAge(n.Id),era=age/4,stage=RoyalStage(n);
        var ruler=State.Citizens.GetValueOrDefault(n.Leader?.Citizen??0);
        int V(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Add(string key,int delta=1)=>s.Add(key,delta);
        void Leg(int delta)=>s.Legitimacy=Math.Clamp(s.Legitimacy+delta,0,100);
        void Trust(int delta)=>s.Trust=Math.Clamp(s.Trust+delta,0,100);
        void Gold(int delta)=>n.Store(Resource.Gold,delta,Storage(n.Id,Resource.Gold));
        Citizen? Officer(string key)=>Competitor(n,V(key));
        Citizen? Candidate(int except=0)=>Trials(n).FirstOrDefault(c=>c.Id!=ruler?.Id && c.Id!=except);
        Settlement? Province()=>VotingTowns(n).MinBy(t=>t.Loyalty);
        void Honour(Citizen? c,string reason)=>RoyalHonour(n,c,reason);
        void Decision(string id,string name,string effect,int price,int priority,Action apply,string? block=null)=>
            b.Offer(id,name,effect,price,block,priority,()=>{apply();return effect;});
        void CourtTitle(string title,string display,string achievement,bool earned,string? warning=null)
        {
            string period=stage switch{0=>"Early",1=>"Middle",2=>HasAges?"Industrial":"Timeless",3=>"Modern",_=>"Future"};
            string details=s.Number==1?$"Age {age}":$"{period} · {Policy(n.Id).Government.Succession}";
            b.Describe(title,display+$"\nAuthority {s.Legitimacy}   ·   Trust {s.Trust}   ·   {n.Leader?.Name??"Vacant"}   ·   {details}");
            b.Badge(achievement,earned);
            if(warning!=null)b.Warn(warning);
        }
        if(s.Number is 22 or 23&&s.Read("reign")>0&&n.Leader is {} successor&&s.Read("reign")!=successor.Sequence)
        {
            CourtTitle(s.Number==22?"Partition of the fiefs":"Royal examinations",
                "The court must record the new ruler before any personal claims or qualifications can be used.",
                s.Number==22?"No disputed estates":"Scholar sovereign",false);
            return;
        }
        switch(s.Number)
        {
            case 1:
            {
                // A resignation from the ministry can precede the daily court review.
                // Never let the incoming ruler spend the outgoing ruler's estate rights.
                if(n.Leader is {} incoming&&V("reign")>0&&V("reign")!=incoming.Sequence)
                {
                    CourtTitle("The royal household","Accession pending. The court will transfer marriage and estate records at the next national review.",
                        "An undisputed line",false);
                    break;
                }
                var partner=State.Citizens.GetValueOrDefault(V("consort"));
                var foreign=ruler==null?null:ForeignConsort(n,ruler.Id);
                if(foreign!=null)partner=foreign;
                bool married=foreign!=null || partner!=null && partner.Nation==n.Id && partner.Health>0;
                int estates=V("estates"),loyalty=s.Read("nobles",50),active=estates-V("sequestered");
                var heir=State.Citizens.GetValueOrDefault(m.CrownHeir);
                var claim=m.DisputeUntil>Day||DynastyContested(s);
                var petition=DynastyBoard(n,b);
                CourtTitle("The royal household",$"House {ruler?.Family}   ·   Consort { (married ? partner!.PersonalName : "None")}   ·   Heir {heir?.PersonalName??"By lineage"}\nEstates in service {active}/{estates}   ·   Noble loyalty {loyalty}   ·   {m.History.Count} past reigns\n"+petition,
                    "An undisputed line",married && m.CrownHeir>0 && loyalty>=70 && !claim,
                    claim?"Rival claimants. Settle the petition or convene the peers.":loyalty<30?"Nobles withhold service. Grant an estate or convene the peers.":V("mourning")>0?"The court awaits a royal commemoration.":active<estates?"Disputed deeds. Confirm the estates or release them to the districts.":null);
                var candidates=Trials(n).Where(c=>c.Id!=ruler?.Id).ToArray();
                RoyalHouseBoard(n,b,candidates);
                // The first four speakers need not include a willing partner.
                // Keep their existing choices and bring the household's
                // six-day recommendation to court too. Recheck consent now.
                var match=CrownCitizen(n,V("courtMatch"));
                foreach(var c in candidates.Take(4).Concat(match==null?[]:new[]{match}).Distinct())
                {
                    if(!married && ruler!=null && m.RegentFor==0 && !Lineage(c.Id).Intersect(Lineage(ruler.Id)).Any())
                        Decision("wed"+c.Id,"Offer marriage · "+c.PersonalName,$"Both partners must freely consent. Bind House {c.Family}. Noble loyalty +12, authority +6.",12,11,()=>{
                            Set("consort",c.Id);Set("nobles",Math.Min(100,loyalty+12));Leg(6);c.Happiness=Math.Min(100,c.Happiness+3);
                            RoyalUnion(n,ruler,c);
                            Add("unions");},RoyalMarriageProblem(n,ruler,c));
                    if(m.RegentFor==0 && m.CrownHeir!=c.Id && Policy(n.Id).Government.Succession is SuccessionMode.Appointment or SuccessionMode.Hereditary)
                        b.Offer("heir"+c.Id,"Name "+c.PersonalName,"A rival to the natural heir risks eight days of dispute.",0,null,
                            m.CrownHeir==0&&WillSign(c)&&Policy(n.Id).Government.Succession==SuccessionMode.Appointment?6:0,
                            ()=>DesignateSuccessor(n.Id,c.Id)??"The heir was proclaimed.");
                }
                Decision("grant","Endow a royal estate","Noble loyalty +14. Each estate increases harvest by 3%.",15,loyalty<50?15:active<2?10:n.Treasury>=s.Reserve+45?3:0,
                    ()=>{Add("estates");Set("nobles",Math.Min(100,loyalty+14));},estates>=5?"Five estates endowed.":null);
                Decision("rent","Collect feudal dues",$"Receive {active*(3+era)} gold in estate rents at the cost of 15 noble loyalty.",0,
                    loyalty>=65&&n.Treasury<s.Reserve+15&&V("lastDues")+12<=Day?5:0,
                    ()=>{Set("nobles",loyalty-15);Gold(active*(3+era));Set("lastDues",Day);},active==0 || loyalty<15?"Requires a working estate and 15 loyalty.":null);
                Decision("peers","Convene the peers","Resolve the rival claim and restore 10 noble loyalty.",9,claim?20:loyalty<55?9:loyalty<70&&V("lastDues")==0?1:0,
                    ()=>{m.DisputeUntil=0;Set("nobles",Math.Min(100,loyalty+10));DynastyPeers(n);},!claim && loyalty>=90?"The peers are content.":null);
                bool bereaved=State.CitizenArchive.ContainsKey(V("departedCrown"));
                Decision("funeral",bereaved?"Hold the royal funeral":"Commemorate the previous reign","Honour the former ruler and recover 12 authority.",6,25,
                    ()=>{Leg(12);Set("mourning",0);RoyalRecord(n,bereaved?"Royal funeral":"Royal commemoration",V("departedCrown"));},V("mourning")==0?"No recent succession.":null);
                break;
            }
            case 2: ElectiveCourt(n,b);break;
            case 3: DuchyCourt(n,b);break;
            case 4: PatricianCourt(n,b);break;
            case 5 or 6: PrerogativeBoard(n,b);break;
            case 7 or 8: RegencyBoard(n,b);break;
            case 9:
            {
                var chronicler=Candidate();int breadth=2+stage;
                bool recorded=V("record")==n.Leader?.Sequence&&(V("recordedBy")==0||V("recordedBy")==n.Leader?.Citizen);
                bool deposited=V("workRuler")==ruler?.Id&&V("workTerm")==n.Leader?.Sequence&&V("workDay")>=n.Leader?.SinceDay&&
                    V("workDay")<=Day&&(HistoricalEventKind)V("workKind") is HistoricalEventKind.StructureCompleted or
                    HistoricalEventKind.Technology or HistoricalEventKind.Monument or HistoricalEventKind.SettlementFounded;
                string? evidence=deposited?$"Archive deposit · {(HistoricalEventKind)V("workKind")} · day {V("workDay")}":ImperialWork(n)?.Name;
                int ally=RoyalAlly(n);
                void Document()
                {
                    Set("documentedBy",ruler!.Id);Set("documentedTerm",n.Leader!.Sequence);
                    Add("evidence");Add("legacy",breadth);
                }
                CourtTitle("Imperial annals",$"Recorded reigns {V("annals")}   ·   Successions {V("generations")}   ·   Disputed {V("forged")}\nEvidence {evidence??"No recent works"}   ·   Documented achievements {V("evidence")}   ·   Legacy {V("legacy")}",
                    "Three reigns remembered",V("annals")>=3&&V("generations")>=2&&V("forged")==0,V("forged")>0?"Archivists contest the record. Retract the embellishments.":null);
                Decision("annals","Record a reign",$"Inscribe {n.Leader?.Name} once for +4% influence. A documented work adds {breadth} legacy for the next ruler.",8,7,()=>{
                    Add("annals");Set("record",n.Leader!.Sequence);Set("reign",n.Leader.Sequence);
                    Set("recordedBy",ruler!.Id);if(evidence!=null)Document();
                    Honour(chronicler??ruler,$"Entered {n.Leader.Name} in the annals · {evidence??"accession only"}.");
                },recorded||V("forged")>0?"Already recorded or entries disputed.":null);
                Decision("annotate","Add a verified work",$"Append {evidence??"a completed work"} to an earlier accession entry. Preserve {breadth} legacy. Once per reign.",4,9,()=>{
                    Document();Honour(chronicler??ruler,$"Verified {evidence} in the imperial annals.");
                },!recorded||evidence==null||V("forged")>0||V("documentedBy")==ruler?.Id&&V("documentedTerm")==n.Leader?.Sequence?
                    "Needs an undisputed accession entry and a recent work from this reign that has yet to be recorded.":null);
                Decision("glorify","Rewrite the early chronicles","Gain 12 authority at the risk of an archival dispute.",0,0,()=>{Add("forged");Leg(12);RoyalMood(chronicler,-3);},V("forged")>0?"The record is contested.":null);
                Decision("review","Commission a critical edition","Resolve contested entries. Lose 8 authority and recover 4 trust.",7,10,()=>{Set("forged",0);Leg(-8);Trust(4);RoyalMood(chronicler,3);},V("forged")==0?"No contested entries.":null);
                Decision("copy","Exchange copies of the annals",$"Send an authenticated account to {(ally<0?"a treaty partner":State.Nations[ally].Name)} once per reign. Gain 4 diplomatic trust and preserve 2 legacy.",4,5,()=>{
                    ChangeRelation(ally,n.Id,4,-1,"Authenticated imperial chronicle");Set("shared",V("record"));Add("legacy",2);
                },!recorded||ally<0||V("shared")==V("record")||V("forged")>0?"Needs a recorded reign and a peaceful, unrestricted treaty partner.":null);
                break;
            }
            case 10:
            {
                int period=10-stage;
                var bidder=Trials(n).Where(c=>c.Id!=ruler?.Id&&c.Wealth>=6).MaxBy(c=>c.Wealth);
                int ally=RoyalAlly(n);
                CourtTitle("Royal monopolies",$"Exclusive charters {V("charters")}   ·   Expiration day {V("until")}   ·   Auction receipts {V("receipts")}\nHousehold bidder {bidder?.PersonalName??"None"}   ·   Terms {period} days   ·   Exports {V("exports")}",
                    "Crown without debt",V("receipts")>=45&&V("charters")==0,V("charters")>=3?"Merchants boycott the court. End a franchise.":null);
                void Charter(int value){n.SetTreasury(n.Treasury+value);Add("receipts",value);Add("charters");Set("until",Day+period);}
                Decision("patent","Auction a monopoly",$"Receive 14 gold. Ordinary trade −5% for {period} days, renewing existing charters.",3,5-V("charters"),()=>Charter(14),V("charters")>=3?"All concessions sold.":null);
                Decision("house","License a local merchant",$"{bidder?.PersonalName} pays 6 personal wealth for a household franchise and gains 5 happiness. Trade −5%.",0,6,()=>{
                    bidder!.Wealth-=6;RoyalMood(bidder,5);Charter(6);Set("factor",bidder.Id);Honour(bidder,"Purchased a merchant franchise.");
                },V("charters")>=3||bidder==null||V("factor")!=0?"Requires an open concession, a household slot and a bidder with six wealth.":null);
                Decision("export","Exclude foreign rivals",$"Sell an export concession for 18 gold. Trade −5%. {(ally<0?"A treaty partner":State.Nations[ally].Name)} loses 5 diplomatic trust.",3,0,()=>{
                    Charter(18);Add("exports");ChangeRelation(ally,n.Id,-5,3,"Market closed to foreign competition");
                },ally<0||V("charters")>=3?"Requires an open concession and a peaceful treaty partner.":null);
                Decision("buyout","Redeem a franchise","Restore 5% trade early and gain 2 trust.",9,V("charters")>=3?9:0,()=>{Add("charters",-1);Trust(2);if(V("charters")==0){Set("until",0);Set("factor",0);}},V("charters")==0?"No concessions.":null);
                Decision("cancel","Revoke all monopolies","Restore free trade but lose 14 authority and upset any household licensee.",0,0,()=>{
                    RoyalMood(Officer("factor"),-5);Set("factor",0);Set("charters",0);Set("until",0);Leg(-14);},V("charters")==0?"No monopolies.":null);
                break;
            }
            case 11:
            {
                int service=ruler?.ServiceDays??0;var victory=RoyalVictory(n,ruler);
                var veteran=Trials(n).FirstOrDefault(c=>c.ServiceDays>0&&c.Unit==null);
                bool absent=V("standard")>0&&(ruler?.Unit==null||V("champion")>0&&V("champion")!=ruler.Id);
                CourtTitle("Royal standard",$"Ruler's service {service} days   ·   Honours {V("honours")}   ·   Victories {V("victories")}\nEligible dispatch {victory?.Name??"None"}   ·   Triumph value {7+stage} authority",
                    "Commander in person",V("honours")>=3&&V("victories")>0,absent?"The sovereign left the field. Recall the standard.":null);
                Decision("banner","Raise the royal standard","Pledge to take the field. A fresh day of service enables review. Personally fight in a new victory to claim a triumph.",5,ruler?.Unit!=null?6:0,()=>{
                    Set("standard",1);Set("champion",ruler!.Id);Set("last",service);Set("campaignFrom",State.NextBattleId);Set("dispatch",0);
                },V("standard")!=0?"The banner is already in the field.":V("inquest")!=0?"Resolve the prior defeat first.":null);
                Decision("honours","Review the guard","Award an honour after a fresh day of personal service. Damage +3% up to six honours.",3,9,()=>{
                    Set("last",service);Add("honours");Leg(2);},service<=V("last")||V("standard")==0||absent||V("honours")>=6||V("inquest")>0?"Requires the banner, no inquiry and fresh personal service. Six review honours maximum.":null);
                Decision("triumph","Receive a field triumph",$"Recognise the serving sovereign's latest recorded victory. Authority +{7+stage}, damage +3% up to the six-honour limit.",2,14,()=>{
                    Set("lastVictory",victory!.Id);Add("victories");Add("honours");Leg(7+stage);Honour(ruler,"Royal triumph · "+victory.Name);
                },victory==null||absent||V("inquest")!=0?"Resolve any inquiry and personally fight in a new victory under the standard.":null);
                Decision("recall","Recall the standard","End field obligations. Lose 3 authority.",0,absent?12:0,()=>{Set("standard",0);Set("dispatch",0);Leg(-3);},V("standard")==0?"The sovereign remains at home.":null);
                Decision("veterans","Grant a veteran audience","A retired soldier gains 4 happiness. Gain 4 trust.",6,s.Trust<70?3:0,()=>{Trust(4);RoyalMood(veteran,4);},veteran==null?"No former soldiers in the delegation.":null);
                StandardBoard(n,b,ruler);
                break;
            }
            case 12 or 13: VotiveBoard(n,b);break;
            case 14 or 15: HouseBoard(n,b);break;
            case 16:
            {
                var minister=m.Cabinet.Values.Select(a=>Competitor(n,a.Citizen)).FirstOrDefault(c=>c!=null&&c.Id!=V("client"));
                var rival=Candidate(V("client"));int peace=2+stage;
                CourtTitle("Palace factions",$"Appointments {m.Cabinet.Count}   ·   Sponsored seats {V("patrons")}   ·   Rivalry {V("rivalry")}\nFavourite {Officer("client")?.PersonalName??"None"}   ·   Opposition {rival?.PersonalName??"None"}   ·   Audience relief {peace}",
                    "Court of equals",V("patrons")>=3&&V("rivalry")==0,V("rivalry")>=4?"A faction blocks access to the ruler. Mediate.":null);
                Decision("patron","Sponsor a cabinet seat",$"Back {minister?.PersonalName}. Civic building +4%, rivalry +2. The favourite must stay in office.",5,6,()=>{
                    Add("patrons");Add("rivalry",2);RoyalMood(minister,4);Set("client",minister!.Id);Honour(minister,"Received patronage at the palace.");
                },V("patrons")>=m.Cabinet.Count||minister==null||V("rivalry")>=4?"Appoint another minister or mediate.":null);
                Decision("mediate","Hold an open audience",$"Reduce rivalry by {peace}. {rival?.PersonalName} gains 3 happiness.",6,8,()=>{
                    Set("rivalry",Math.Max(0,V("rivalry")-peace));RoyalMood(rival,3);},V("rivalry")==0?"No court dispute.":null);
                Decision("purge","End a patronage contract","Lose a sponsored seat, clear rivalry and lose 5 trust.",0,2,()=>{
                    RoyalMood(Officer("client"),-4);Set("client",0);Add("patrons",-1);Set("rivalry",0);Trust(-5);},V("patrons")==0?"No patrons.":null);
                Decision("staff","Invite independent advisers","Appoint qualified citizens to vacant portfolios.",9,5,()=>FillCabinet(n,false),m.Cabinet.Count>0?"Cabinet already occupied.":null);
                Decision("petition","Give the opposition precedence","Hear the excluded faction. Sacrifice four authority to end the deadlock.",0,1,()=>{
                    Set("rivalry",0);Leg(-4);RoyalMood(rival,4);},V("rivalry")<4?"No deadlock.":null);
                break;
            }
            case 17:
            {
                int reach=3+stage;
                var scholar=Trials(n).Where(c=>c.Id!=ruler?.Id).OrderByDescending(c=>c.CareerStudy!=null).FirstOrDefault();
                var law=s.Statutes.Keys.FirstOrDefault(k=>k!=V("studied"));
                var peer=RoyalAlly(n);
                CourtTitle("Reform salons",$"Academies {V("academies")}   ·   Elite resistance {V("reaction")}   ·   Studies {V("studies")}\nReview { (law==0?"No new statute":SeatLaw.Book[law].Name)}   ·   Fellow {scholar?.PersonalName??"None"}   ·   Consultation {reach}",
                    "Enlightened settlement",V("academies")>=3&&V("reaction")==0,V("reaction")>4?"The estates blockade reform. Offer consultations.":null);
                Decision("academy","Charter a royal academy","Research +5%, resistance +3. Constitutional amendments also provoke resistance.",12,7,()=>{
                    Add("academies");Add("reaction",3);Set("author",scholar?.Id??0);RoyalMood(scholar,3);
                },V("academies")>=4||V("reaction")>4?"Academies fully funded or blocked by resistance.":null);
                Decision("study","Publish a statutory review",$"Assess one enacted statute. Lower resistance by {reach}, gain 5 trust and recognise the scholar.",3,12,()=>{
                    Set("studied",law);Set("reaction",Math.Max(0,V("reaction")-reach));Trust(5);Add("studies");
                    Honour(scholar,"Reviewed "+SeatLaw.Book[law].Name+" before the estates.");
                },law==0||scholar==null||V("academies")==0||V("studies")>=V("academies")?"Needs a new statute and an academy with an unused fellowship.":null);
                Decision("dispatch","Send a reform delegation",$"Share a published study with {(peer<0?"a treaty partner":State.Nations[peer].Name)}. Diplomatic trust +4, resistance +1.",4,5,()=>{
                    ChangeRelation(peer,n.Id,4,-2,"Exchange of public reform studies");Add("sent");Add("reaction");
                },peer<0||V("sent")>=V("studies")?"Requires a peaceful treaty partner and an unpublished foreign edition.":null);
                Decision("consult","Consult established interests","Remove two resistance by spending court time.",5,9,()=>Set("reaction",Math.Max(0,V("reaction")-2)),V("reaction")==0?"No resistance.":null);
                Decision("exempt","Guarantee old privileges","End resistance immediately but lose eight authority.",0,4,()=>{Set("reaction",0);Leg(-8);},V("reaction")<3?"The estates require no guarantee.":null);
                break;
            }
            case 18:
            {
                var regions=VotingTowns(n).Where(t=>!t.Capital&&t.Residents>0).Take(8).ToArray();
                int regional=regions.Length,quota=2+stage;
                var source=regional==0?null:regions.SelectMany(t=>DistrictDelegates(n,t,24))
                    .Concat(Trials(n)).Where(c=>c.Id!=ruler?.Id&&c.Wealth>=quota&&regions.Any(t=>t.Id==HomeTown(c.Home)))
                    .OrderByDescending(c=>c.Wealth).ThenBy(c=>c.Id).FirstOrDefault();
                var contributor=source==null?null:MissionStop(n,State.Buildings[source.Home].Settlement);
                CourtTitle("The federal compact",$"Regional crowns {regional}   ·   Levy shares {V("levies")}   ·   Unpaid grants {V("arrears")}\nRegional tax {quota}   ·   Delegate {source?.PersonalName??"None"}   ·   Remittances {V("taxes")}",
                    "United muster",V("levies")>=3&&V("arrears")==0,V("arrears")>2?"Regional crowns refuse calls. Pay the grants.":null);
                Decision("muster","Call regional contingents","One training share from each of up to eight inhabited regions. Loyalty −3 in each. One share expires every fourth day.",6,8,()=>{
                    Set("levies",Math.Min(8,V("levies")+regional));Add("arrears");foreach(var t in regions)MandateLoyalty(t,-3);
                },regional==0||V("arrears")>=3||V("levies")>=8?"Needs an inhabited region, free levy capacity and no strike.":null);
                Decision("quota","Collect the crown assessment",$"Transfer {quota} from {source?.PersonalName??"a regional delegate"} to the treasury. Local loyalty −5. Creates another grant claim.",0,n.Treasury<20?7:0,()=>{
                    source!.Wealth-=quota;n.SetTreasury(n.Treasury+quota);MandateLoyalty(contributor!,-5);RoyalMood(source,-3);Add("taxes",quota);Add("arrears");
                },source==null||contributor==null||V("arrears")>=3?"Needs a regional delegate with sufficient wealth and no strike.":null);
                Decision("grant","Settle regional grants","Clear the grants account and restore four trust and three loyalty in each participating region.",4+V("arrears")*3,10,()=>{
                    Set("arrears",0);Trust(4);foreach(var t in regions)MandateLoyalty(t,3);
                },V("arrears")==0?"All grants paid.":null);
                Decision("fund","Equip the capital contingent","Fund one levy share directly without a regional debt.",10,regional==0&&V("levies")<3?3:0,()=>{
                    Add("levies");RoyalMood(ruler,1);},V("levies")>=8?"Eight levy shares are already funded.":null);
                Decision("standdown","Release all contingents","End the levy and any unsigned pledge. Relinquish 10 authority to forgive grant arrears.",0,1,()=>{
                    Set("levies",0);Set("arrears",0);EndFederalOffer(s);Leg(-10);},V("arrears")==0?"No arrears.":null);
                FederalBoard(n,b,regions,stage);
                break;
            }
            case 19:
            {
                var exile=EstateApplicant(n);
                var household=Officer("claimant");int stipend=2+stage;
                CourtTitle("The exile treasury",$"Confiscated estates {s.Read("lost",3)}   ·   Restored estates {V("homes")}   ·   Days displaced {V("displaced")}\nApplicant {household?.PersonalName??"None"}   ·   Settled families {V("settled")}   ·   Grant {stipend}",
                    "The long return",V("homes")>=3&&n.SeatLostDay==0&&V("settled")>0,V("displaced")>4?"Displaced families demand a relief fund.":null);
                Decision("return","Repurchase an estate","Recover a confiscated property for +5% housebuilding. Open a tenancy for a displaced or low-wealth family.",14,8,()=>{
                    Set("lost",s.Read("lost",3)-1);Add("homes");if(household==null)Set("claimant",exile?.Id??0);
                },s.Read("lost",3)==0?"All property recovered.":null);
                Decision("settle","Place a household on the estate",$"Transfer a grant of {stipend} to the named household. Happiness +7, authority +4 and displacement −3.",stipend+1,12,()=>{
                    household!.Wealth+=stipend;RoyalMood(household,7);RecordTenant(n,household);Set("claimant",0);Leg(4);
                    Set("displaced",Math.Max(0,V("displaced")-3));Honour(household,"Received the tenancy of a restored estate.");
                },household==null||!EligibleTenant(n,household)||V("homes")<=V("settled")?"Needs an unsettled estate and an available applicant.":null);
                Decision("invite","Reopen tenancy applications","Invite the most vulnerable household in the delegation to claim a vacant tenancy.",0,9,()=>Set("claimant",exile!.Id),
                    (household!=null&&EligibleTenant(n,household))||exile==null||V("settled")>=V("homes")?"No vacancy or eligible applicant.":null);
                Decision("relief","Issue resettlement grants","Clear displacement distress and raise legitimacy by six.",7,V("displaced")>3?15:2,()=>{Set("displaced",0);Leg(6);},V("displaced")==0?"No current distress.":null);
                Decision("petition","Petition former retainers","Sell a vacant property for 12 gold and eight trust.",0,s.Trust<40?9:0,()=>{
                    Add("homes",-1);Add("lost");Set("claimant",0);n.SetTreasury(n.Treasury+12);Trust(8);
                },V("homes")<=V("settled")?"Only a vacant property may be sold.":null);
                EstateBoard(n,b,household,stage);
                break;
            }
            case 20:
            {
                var border=Province();var district=MissionStop(n,V("district"));var warden=Officer("warden");
                var volunteer=m.Cabinet.Values.Select(p=>Noble(n,p.Citizen)).FirstOrDefault(c=>c!=null)??Candidate();
                int term=7-stage;
                CourtTitle("Protector commissions",$"Least loyal dependency {border?.Name}   ·   Protector {warden?.PersonalName??"Vacant"}   ·   Marches {V("marches")}\nAssigned {district?.Name??"None"}   ·   Review day {V("inspection")}   ·   Completed {V("inspections")}",
                    "An accepted protector",district?.Loyalty>=80&&V("marches")>0&&V("inspections")>0,V("rejected")>0?"The commission failed. Recall the protector.":border?.Loyalty<40?"A dependency rejects its protector. Extend local rights.":null);
                Decision("protector","Commission a royal protector",$"{volunteer?.PersonalName} will inspect {border?.Name} for {term} days. Keep local loyalty at least 50 for a 7-point bonus.",6,6,()=>{
                    Set("warden",volunteer!.Id);Set("district",border!.Id);Set("inspection",Day+term);Set("mandate",0);Set("pledgedBy",0);
                },border==null||volunteer==null||V("inspection")!=0||V("rejected")!=0?"Needs a free district, a representative and no pending review.":null);
                Decision("march","Fortify the march","Fortification +4%, assigned district loyalty −8. A garrison review reserves the march.",7,district?.Loyalty>=65?8:0,()=>{
                    Add("marches");MandateLoyalty(district!,-8);
                },district==null||warden==null||V("marches")>=4||V("mandate")==2||V("rejected")>0?"Requires a live protector and an open march.":null);
                Decision("rights","Concede local rights","Raise the least loyal settlement's loyalty by 8 at a cost of 3 authority.",4,border?.Loyalty<60?12:0,()=>{
                    MandateLoyalty(border!,8);Leg(-3);},border==null?"No free settlement.":null);
                Decision("recall","Recall the protector","End a failed or active commission. Lose 5 authority and offer an apology worth 4 loyalty.",0,V("rejected")>0?15:0,()=>{
                    Set("inspection",0);Set("rejected",0);Set("mandate",0);Set("pledgedBy",0);Set("warden",0);Set("district",0);Leg(-5);if(district!=null)MandateLoyalty(district,4);
                },V("warden")==0&&V("rejected")==0?"No protector to recall.":null);
                ProtectorBoard(n,b,district,warden,stage);
                break;
            }
            case 21:
            {
                var ward=MissionStop(n,V("chapter"));var border=Province();var prior=Officer("prior");var nominee=Candidate()??ruler;
                int term=4+stage;
                CourtTitle("Vows of knighthood",$"Order {new[]{"Unsworn","Shield","Hospice"}[Math.Clamp(V("vow"),0,2)]}   ·   Absolutions {V("absolutions")}\nChapter {ward?.Name??"None"}   ·   Prior {prior?.PersonalName??"None"}   ·   Service due {V("duty")}   ·   Duties {V("services")}",
                    "Two orders united",V("shield")>0&&V("hospice")>0&&V("services")>0&&V("breach")==0,V("breach")>0?"The order broke its oath. Seek absolution.":null);
                void Swear(int code)
                {
                    Set("vow",code);Set(code==1?"shield":"hospice",1);Set("chapter",border!.Id);Set("prior",nominee!.Id);
                    Set("duty",Day+term);Set("served",0);Set("witnessed",0);
                }
                string? closed=V("breach")>0||border==null||nominee==null||V("duty")>0&&V("served")==0?"Needs a free settlement and no outstanding penance or initial duty.":null;
                Decision("vow","Swear the Shield oath",$"Infantry +12% at tax ≤20%. Deliver two wood for the local watch within {term} days.",9,n.Tax<=.2f?8:0,()=>Swear(1),
                    closed??(V("vow")==1?"Shield already sworn.":null));
                Decision("hospice","Found the Hospice order",$"Recovery +12%. Deliver two local food to the chapter within {term} days.",10,n.Tax>.2f?7:0,()=>Swear(2),
                    closed??(V("vow")==2?"Hospice already active.":null));
                Resource material=V("vow")==1?Resource.Wood:Resource.Food;
                Decision("service","Fulfil the territorial duty",$"Spend 2 {material} for +6 local loyalty and +4 happiness for the prior. Renew the obligation for {term} days.",1,V("duty")<=Day+1?16:0,()=>{
                    SpendNear(n.Id,material,2,ward!.Center);MandateLoyalty(ward,6);RoyalMood(prior,4);Add("services");Set("served",1);Set("duty",Day+term);
                    Honour(prior,"Fulfilled the chapter's vow at "+ward!.Name+".");
                },V("vow")==0||V("breach")>0||prior==null||ward==null||!CanPayNearby(n.Id,new(){[material]=2},ward.Center)?"Needs a functioning chapter and its supplies.":null);
                Decision("absolve","Seek absolution","Release the order and end any broken oath.",3,V("breach")>0?15:0,()=>{
                    Set("vow",0);Set("breach",0);Set("chapter",0);Set("prior",0);Set("duty",0);Set("witnessed",0);Add("absolutions");
                },V("vow")==0?"No active order.":null);
                ChapterBoard(n,b,ward,prior,stage);
                break;
            }
            case 22:
            {
                var heirs=Trials(n).Where(c=>c.Id!=ruler?.Id).OrderByDescending(c=>c.Parent==ruler?.Id).ThenByDescending(c=>c.Age).ThenBy(c=>c.Id).Take(6).ToArray();
                var eldest=heirs.FirstOrDefault();int relief=1+stage;
                var junior=Noble(n,V("claimant"))??heirs.Skip(1).FirstOrDefault(c=>c.Id!=V("principal"));var principal=Officer("principal");
                CourtTitle("Partition of the fiefs",$"Entailed properties {V("fiefs")}   ·   Undivided {V("unassigned")}   ·   Junior claims {V("junior")}\nSenior heir {eldest?.PersonalName??"None"}   ·   Junior {junior?.PersonalName??"None"}   ·   Beneficiary {principal?.PersonalName??"None"}   ·   Mediation {relief}",
                    "No disputed estates",V("fiefs")>=4&&V("unassigned")==0&&V("junior")==0,V("junior")>=3?"Disinherited heirs demand partition.":null);
                Decision("fief","Endow a new fief","Increase storage by 3%, pending allocation.",7,5,()=>{
                    Add("fiefs");Add("unassigned");Set("reign",n.Leader!.Sequence);},V("fiefs")>=6?"No unused land.":null);
                Decision("eldest","Concentrate the inheritance","Settle undivided fiefs on the eldest available descendant or courtier. Each triggers a junior claim and +4 authority.",1,7,()=>{
                    Add("junior",V("unassigned"));Leg(4*V("unassigned"));Set("principal",eldest!.Id);
                    Set("claimant",heirs.Skip(1).FirstOrDefault()?.Id??0);AllocateInheritance(n,heirs,true);
                    RoyalMood(eldest,5);RoyalMood(junior,-4);Honour(eldest,"Inherited the concentrated fiefs.");
                },V("unassigned")==0||eldest==null?"Needs undivided holdings and an eligible heir.":null);
                Decision("divide","Partition equally","Clear claims and share the holdings. Lose four authority. Each participating heir gains 4 happiness.",4,V("junior")>=2?9:3,()=>{
                    Set("junior",0);Set("claimant",0);Set("principal",0);AllocateInheritance(n,heirs,false);Leg(-4);
                    foreach(var heir in heirs.Take(V("fiefs")))RoyalMood(heir,4);Honour(eldest,"Agreed to partition the family estates.");
                },V("junior")+V("unassigned")==0||heirs.Length<2?"Requires a disputed or unallocated estate and at least two eligible heirs.":null);
                Decision("dower","Settle a cadet claim",$"Pay {junior?.PersonalName??"a junior heir"} 3 wealth to withdraw up to {relief} claims. Preserve the principal holding.",5,8,()=>{
                    junior!.Wealth+=3;RoyalMood(junior,3);Set("junior",Math.Max(0,V("junior")-relief));if(V("junior")==0)Set("claimant",0);
                },junior==null||V("junior")==0?"Needs an eligible junior claimant.":null);
                Decision("surrender","Surrender the contested estate","Dissolve claims, release one property and lose 7 authority.",0,1,()=>{
                    Set("junior",0);Set("claimant",0);s.Accounts.Remove("holder"+V("fiefs"));Add("fiefs",-1);
                    Set("unassigned",Enumerable.Range(1,V("fiefs")).Count(i=>V("holder"+i)==0));if(V("fiefs")==0)Set("principal",0);Leg(-7);},V("junior")==0||V("fiefs")==0?"No contested fief.":null);
                InheritanceBoard(n,b,heirs,stage);
                break;
            }
            case 23:
            {
                int skill=m.Current?.Skills[(int)LeadershipSkill.Intelligence]??30,score=skill+V("tuition")*8;
                int pass=55+stage*4;var tutor=Candidate();var examiner=Officer("examiner")??tutor;
                CourtTitle("Royal examinations",$"Predicted score {score} / {pass} required   ·   Chairs {V("chairs")}   ·   Diplomas {V("passes")}\nTutor {examiner?.PersonalName??"None"}   ·   Intelligence {skill}   ·   Defences {V("defences")}",
                    "Scholar sovereign",V("chairs")>=3,V("failed")>0?"The ruler failed the examination. Study and resit.":null);
                Decision("study","Retain a tutor","Add eight points to the next examination. The tutor earns two personal wealth.",4,score<pass?10:0,()=>{
                    Add("tuition");Set("reign",n.Leader!.Sequence);Set("examTerm",n.Leader!.Sequence);Set("examiner",tutor!.Id);tutor.Wealth+=2;},tutor==null||V("tuition")>=10?"Requires a tutor and space for another lesson.":null);
                Decision("exam","Sit the state examination","A pass awards a diploma. Failure costs seven authority. Tutoring expires.",0,score>=pass&&V("chairs")<6?7:0,()=>{
                    Set("lastScore",score);Set("examTerm",n.Leader!.Sequence);Set("reign",n.Leader!.Sequence);Set("tuition",0);Set("failed",score>=pass?0:1);
                    if(score>=pass){Add("passes");RoyalMood(examiner,2);Honour(ruler,$"Passed the royal examination with {score} against {pass}.");}
                    else{Leg(-7);RoyalMood(ruler,-3);}
                });
                Decision("chair","Endow a teaching chair","Use a diploma for 4% research. Seats are limited to six.",9,12,()=>{
                    Add("passes",-1);Add("chairs");RoyalMood(examiner,4);Honour(examiner,"Awarded a royal teaching chair.");
                },V("passes")==0||V("chairs")>=6?"Pass an examination and find an open chair.":null);
                Decision("defend","Defend a thesis","Spend a diploma to increase this ruler's intelligence by 3 and set a precedent for the academy.",5,5,()=>{
                    Add("passes",-1);Add("defences");m.Current!.Skills[(int)LeadershipSkill.Intelligence]=Math.Min(100,skill+3);
                    Honour(ruler,"Defended a thesis at the imperial academy.");
                },m.Current==null||V("passes")==0||V("chairs")==0||skill>=100?"Requires a diploma, a teaching chair and room to learn.":null);
                Decision("resit","Request a public resit","Self-study adds eight points to the next examination. Lose 2 trust.",0,1,()=>{Add("tuition");Trust(-2);},
                    V("failed")==0||V("tuition")>=10?"Requires an outstanding failure.":null);
                ScholarBoard(n,b,stage);
                break;
            }
            case 24:
            {
                int rest=Day-V("appearance"),reach=3+stage;
                var town=Province();var deputy=Competitor(n,m.Deputy);
                CourtTitle("The royal itinerary",$"Public enthusiasm {V("crowd")}   ·   Last appearance day {V("appearance")}   ·   Exhaustion {V("strain")}\nNext stop {town?.Name??"None"}   ·   Local loyalty +{reach}   ·   Deputy {deputy?.PersonalName??"None"}",
                    "Beloved in every ward",V("crowd")>=5&&V("strain")==0,V("strain")>3?"The ruler is exhausted. Cancel the tour.":null);
                void Visit(Citizen host,int gain)
                {
                    Set("crowd",Math.Min(8,V("crowd")+gain));Set("appearance",Day);Set("visit",town!.Id);
                    MandateLoyalty(town,reach);host.Fatigue=Math.Min(100,host.Fatigue+4);
                    Honour(host,"Received the public at "+town.Name+".");
                }
                Decision("tour","Make a public appearance",$"Enthusiasm +2, local loyalty +{reach}, fatigue +4 and strain +{(rest<3?3:2)}.",5,V("crowd")<8?8:0,()=>{
                    Visit(ruler!,2);Add("strain",rest<3?3:2);
                },V("strain")>3||town==null||ruler==null?"Rest first or wait for a free settlement.":null);
                Decision("proxy","Send a ceremonial deputy","One enthusiasm without straining the ruler. The deputy gains 4 fatigue.",8,V("crowd")<8?5:0,()=>Visit(deputy!,1),deputy==null||town==null?"Name an eligible deputy and find a free settlement.":null);
                Decision("rest","Cancel the tour","Clear strain and surrender one enthusiasm. Remove up to 4 tour fatigue.",0,V("strain")>=3?10:0,()=>{
                    if(V("procession")!=0)EndProcession(n,false);Set("strain",0);Set("crowd",Math.Max(0,V("crowd")-1));if(ruler!=null)ruler.Fatigue=Math.Max(0,ruler.Fatigue-4);
                },V("strain")==0?"The ruler is rested.":null);
                Decision("patronage","Endow a local celebration","The least loyal settlement holds a festival. Enthusiasm +1 and loyalty +4. No royal appearance needed.",6,2,()=>{
                    Set("crowd",Math.Min(8,V("crowd")+1));MandateLoyalty(town!,4);RoyalMood(Candidate(),3);
                },town==null||V("crowd")>=8?"Needs an eligible district and room for enthusiasm.":null);
                ItineraryBoard(n,b,ruler,stage);
                break;
            }
            case 25:
            {
                var town=State.Settlements.Values.FirstOrDefault(t=>t.OccupyingNation==n.Id&&t.Nation!=n.Id&&Occupant(t)==n.Id&&V("title"+t.Id)==0);
                var magistrate=Candidate();int efficiency=1+stage;
                var petition=State.Settlements.GetValueOrDefault(V("pendingTitle"));
                bool active=petition!=null&&(Occupant(petition)==n.Id||MissionStop(n,petition.Id)!=null);
                CourtTitle("Conquered titles",$"Available title {town?.Name??"None"}   ·   Registered {V("titles")}   ·   Administrative strain {V("burden")}\nWrits {V("writ")}   ·   Petition {(active?petition?.Name:"None")}   ·   Clerk capacity {efficiency}   ·   Hearings {V("hearings")}",
                    "Three realms reconciled",V("titles")>=3&&V("burden")==0&&V("hearings")>=3,V("burden")>=4?"The chancery is overwhelmed. Recruit clerks.":V("disputed")>0?"The dependency rejected its title. Withdraw the registration.":null);
                Decision("integrate","Register the occupied title","Spend one writ. Influence +4% and strain +2. Hear local petitions within five days. The title does not change actual ownership.",9,8,()=>{
                    Set("title"+town!.Id,1);Set("pendingTitle",town.Id);Set("petitionDay",Day+5);Add("titles");Add("burden",2);Add("writ",-1);
                },town==null||V("writ")==0||V("burden")>=4||V("pendingTitle")!=0||V("titles")>=24?"Needs a confirmed occupation, one writ and an open docket. Limit 24 titles.":null);
                Decision("writ","Prepare a territorial writ","Prepare legal instruments for one occupied settlement.",3,V("writ")==0?7:0,()=>Add("writ"),V("writ")>=3?"Three writs ready.":null);
                Decision("hearing","Hear the title petition",$"Send {magistrate?.PersonalName}. Clear the petition and three grievance points with the original government. Retain normal occupation and peace rules.",4,16,()=>{
                    if(petition!.Nation==n.Id)MandateLoyalty(petition,5);
                    else if(HasDiplomacy&&KnowsNation(petition.Nation,n.Id))ChangeRelation(petition.Nation,n.Id,1,-3,"Local title hearing");
                    Set("pendingTitle",0);Set("petitionDay",0);Add("hearings");Honour(magistrate,"Recorded local petitions from "+petition.Name+".");
                },!active||V("disputed")>0||magistrate==null?"Requires a valid outstanding title and an available magistrate.":null);
                Decision("clerk","Expand the chancery",$"Remove up to {efficiency} strain. The clerk gains 2 happiness.",6,12,()=>{
                    Set("burden",Math.Max(0,V("burden")-efficiency));RoyalMood(magistrate,2);
                },magistrate==null||V("burden")==0?"Needs a clerk and outstanding filings.":null);
                Decision("withdraw","Withdraw a disputed title","Remove the registration, lose four authority and clear four strain.",0,V("disputed")>0?15:0,()=>{
                    s.Accounts.Remove("title"+V("pendingTitle"));Add("titles",-1);Set("pendingTitle",0);Set("petitionDay",0);Set("disputed",0);
                    Set("burden",Math.Max(0,V("burden")-4));Leg(-4);
                },V("pendingTitle")==0?"No pending title.":null);
                ConquestBoard(n,b,stage);
                break;
            }
        }
        if(s.Number is 9 or 10)DynasticBoard(n,b);
        if(s.Number is 16 or 17)PalaceBoard(n,b);
    }
}

public sealed partial class NationPolicy
{
    private static void CourtEffects(SeatState s, Action<E,float> change)
    {
        int V(string k)=>s.Read(k);
        switch(s.Number)
        {
            case 1:
                change(E.Harvest,.03f*(V("estates")-V("sequestered")));
                if(V("claimPhase") is 4 or 5)change(E.Influence,-.06f);
                break;
            case 2: change(E.Influence,.02f*(V("votes")-V("pendingSeats")));break;
            case 3: change(E.Hauling,.025f*(V("duchies")-V("suspended")));change(E.TaxDiscontent,.04f*V("privileges"));break;
            case 4: change(E.Trade,.03f*V("silk"));change(E.Industry,.03f*V("iron"));break;
            case 5 or 6: PrerogativeEffects(s,change);break;
            case 7 or 8: RegencyEffects(s,change);break;
            case 9: change(E.Influence,.04f*V("annals"));break;
            case 10: change(E.Trade,-.05f*V("charters"));break;
            case 11:
                change(E.Damage,.03f*Math.Min(6,V("honours")));
                if(V("inquest")>0&&V("inquestDue")==0)change(E.Training,-.12f);
                break;
            case 12 or 13: VotiveEffects(s,change);break;
            case 14 or 15: HouseEffects(s,change);break;
            case 16: change(E.CivicBuilding,.04f*V("patrons"));break;
            case 17: change(E.Research,.05f*V("academies"));break;
            case 18: change(E.Training,.04f*V("levies"));break;
            case 19: change(E.Housebuilding,.05f*V("homes"));break;
            case 20: change(E.Fortification,.04f*V("marches"));break;
            case 21:
                if(V("vow")>0 && V("breach")==0)
                {
                    if(V("concord")==0)change(V("vow")==1?E.Infantry:E.Recovery,.12f);
                    else{change(E.Infantry,.06f);change(E.Recovery,.06f);}
                }
                break;
            case 22: change(E.Storage,.03f*V("fiefs"));break;
            case 23: change(E.Research,.04f*V("chairs"));break;
            case 24: change(E.Happiness,V("crowd"));break;
            case 25: change(E.Influence,.04f*Math.Max(0,V("titles")-V("suspendedTitles")));break;
        }
        if(s.Number is 9 or 10)DynasticEffects(s,change);
        if(s.Number is 16 or 17)PalaceEffects(s,change);
    }
}
