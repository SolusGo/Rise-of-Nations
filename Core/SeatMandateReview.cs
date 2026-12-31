namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static void MandateMood(Citizen? person,int amount)
    {
        if(person!=null)person.Happiness=Math.Clamp(person.Happiness+amount,0,100);
    }
    private void MandateCredit(Nation n,Citizen person,string cause)
    {
        MandateMood(person,3);
        Record(HistoricalEventKind.Honour,n.Id,person.Id,person.PersonalName,person.Position,cause);
    }
    private Citizen? MandateDelegate(Nation n,int exclude=0)=>Trials(n).FirstOrDefault(c=>
        c.Id!=n.Leader?.Citizen&&c.Id!=exclude&&MandateCivilian(c)&&c.Hunger<30&&c.Happiness>=40);

    // Only a live decision can bind a signatory or commit supplies. Rebuilding
    // the briefing, including after a reload, cannot itself advance a term.
    private void MandateReviewBoard(Nation n,SeatBoard b,int era)
    {
        var s=n.Seat;
        int R(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Move(string key,int delta,int max)=>Set(key,Math.Clamp(R(key)+delta,0,max));
        void Trust(int delta)=>s.Trust=Math.Clamp(s.Trust+delta,0,100);
        void Leg(int delta)=>s.Legitimacy=Math.Clamp(s.Legitimacy+delta,0,100);
        string Name(int id)=>Competitor(n,id)?.PersonalName??"Vacant";
        void Status(string text)=>b.Describe(b.Title,b.Briefing+"\n"+text);
        void Decision(string id,string label,string detail,int cost,int priority,Action run,string? block=null)=>
            b.Offer(id,label,detail,cost,block,priority,()=>{run();return detail;});
        bool Have(Resource good,int qty)=>CanPayNearby(n.Id,new(){[good]=qty},n.Capital);
        void Spend(Resource good,int qty)=>SpendNear(n.Id,good,qty,n.Capital);
        switch(s.Number)
        {
            case 67:
            {
                int serving=R("mandateFounder"),days=4+era;
                var nominee=serving==0?MandateDelegate(n):null;
                Status($"Citizens’ bureau · {Name(serving)} · term {R("mandateTerm")} days · full terms {R("civicTerms")}");
                Decision("mandate","Entrust a bureau to the councils",$"{nominee?.PersonalName??"A civilian delegate"} answers for one bureau for {days} days. Save one backing per day. Hunger, departure or a military posting costs five backing.",3,
                    R("cadres")>=2?9:4,()=>{
                        Set("mandateFounder",nominee!.Id);Set("mandateTerm",days);MandateRelation(s,(int)PoliticalInterest.Labour,5);
                    },serving>0||nominee==null||R("cadres")==0?"Needs a working bureau and an available civilian.":null);
                Decision("recall","Return the bureau to central control","End the mandate without a full term. Recover two authority but lose four Labour standing.",0,
                    Competitor(n,serving)?.Hunger>=25?16:0,()=>{
                        Set("mandateFounder",0);Set("mandateTerm",0);MandateRelation(s,(int)PoliticalInterest.Labour,-4);Leg(2);
                    },serving==0?"No citizens’ mandate.":null);
                break;
            }
            case 68:
            {
                int chair=R("chair"),next=R("mandateNext"),term=R("tenure");
                var witness=MandateDelegate(n);
                Status($"Signed rotation · {MandateBranches[next]} · witness {Name(R("mandateWitness"))} · honoured transfers {R("pacts")}");
                for(int i=1;i<=3;i++)
                {
                    int incoming=i;
                    Decision("nominate"+i,"Pledge command to the "+MandateBranches[i],
                        $"Bind the branches before {witness?.PersonalName??"a witness"}. Transfer in days 2–4 of the term for +{3+era} trust. A breach adds four exclusion and costs five trust.",2,
                        term<=2?8+R(MandateGrievances[i]):0,()=>{
                            Set("mandateNext",incoming);Set("mandateWitness",witness!.Id);Set("mandateValue",3+era);
                        },chair==0||chair==i||next!=0||term>=4||witness==null?"Needs a different sitting branch, a civilian witness and time before day four.":null);
                }
                break;
            }
            case 69:
            {
                var inspector=MandateDelegate(n);int active=R("mandateOmbud");
                Status($"Independent oversight · {Name(active)} · findings due day {R("reviewDue")} · reports {R("reports")}");
                Decision("oversight","Commission a public oversight report",$"{inspector?.PersonalName??"An independent chair"} reviews aggregate complaints for two days. Freeze expansion and keep warrants active to clear {3+era} protests and regain four trust.",3,
                    R("protests")>0&&R("warrant")>=2?16:0,()=>{
                        Set("mandateOmbud",inspector!.Id);Set("reviewDue",Day+2);
                    },active>0||inspector==null||R("watch")==0||R("warrant")<2||R("protests")==0?"Needs complaints, coverage, independent oversight and two remaining days of warrants.":null);
                break;
            }
            case 70:
            {
                int host=R("mandateHost"),target=R("mandateOutpost");
                var source=Enumerable.Range(0,3).Select(i=>MandateTown(n,R("mandateTown"+i))).Where(t=>t!=null).MaxBy(t=>t!.Loyalty);
                bool Chartered(int id)=>id==R("mandateTown0")||id==R("mandateTown1")||id==R("mandateTown2");
                var outpost=source==null?null:VotingTowns(n).Where(t=>!Chartered(t.Id)).OrderBy(t=>t.CapitalAccess).ThenBy(t=>t.Loyalty).FirstOrDefault();
                Status($"Provincial partnership · {MandateTown(n,host)?.Name??"None"} → {MandateTown(n,target)?.Name??"None"} · support {R("relayDays")} days · completed {R("relays")}");
                Decision("relay","Share an autonomous registry",$"{source?.Name??"A charter town"} gives four loyalty and two wood to support {outpost?.Name??"a directly governed region"} for {3+era} days. Remove its load and gain one loyalty there daily.",2,
                    outpost?.CapitalAccess==false||R("strain")>=3?15:0,()=>{
                        Spend(Resource.Wood,2);MandateLoyalty(source!,-4);
                        Set("mandateHost",source!.Id);Set("mandateOutpost",outpost!.Id);Set("relayDays",3+era);
                    },host!=0||source==null||source.Loyalty<50||outpost==null||!Have(Resource.Wood,2)?"Needs a chartered host with 50 loyalty, a direct jurisdiction and two wood near the capital.":null);
                break;
            }
            case 71:
            {
                int assigned=R("mandateTrustee");var nominee=MandateDelegate(n);var ward=MandateTown(n,R("mandateWard"));
                Status($"Local successor · {Name(assigned)} · handover by day {R("exitDue")} · chaired transitions {R("handoffs")}");
                Decision("handover","Arrange a civilian handover",$"Train {nominee?.PersonalName??"a civilian delegate"} with two food. Return a funded ward within {3+era} days for six extra loyalty and eight Regional standing. A broken undertaking costs five trust.",2,
                    ward?.Loyalty>=55&&Day<R("term")+2?13:0,()=>{
                        Spend(Resource.Food,2);Set("mandateTrustee",nominee!.Id);Set("exitDue",Day+3+era);Move("aid",2,12);
                    },ward==null||assigned!=0||nominee==null||R("aid")==0||!Have(Resource.Food,2)?"Needs a funded ward, a civilian successor and two food.":null);
                break;
            }
            case 72:
            {
                var clerk=MandateDelegate(n);
                int count=Math.Min(2+era,R("delays"));
                Status($"Independent clerk · {Name(R("mandateClerk"))} · files held {R("sealedFiles")} · review day {R("docketDue")} · verified {R("verified")}");
                Decision("docket","Seal a contested docket",$"Move {count} delayed files to {clerk?.PersonalName??"an independent clerk"} for two days. Suspend exceptions. Each verified file clears one graft. A vacancy returns the files and adds three graft.",3,
                    R("graft")>=2?13:6,()=>{
                        Set("sealedFiles",count);Set("mandateClerk",clerk!.Id);Set("docketDue",Day+2);Move("delays",-count,40);
                    },count==0||R("mandateClerk")>0||R("waiver")>0||clerk==null?"Needs overdue files, an independent clerk and no active waiver.":null);
                break;
            }
            case 73:
            {
                int group=R("member")-1;
                var speaker=group<0?null:Competitor(n,s.Census.Speaker[group]);
                var bill=SeatLaw.Book.GetValueOrDefault(R("demand"));
                Status($"Caucus chair · {Name(R("mandateSpeaker"))} · legislative settlements {R("jointLaws")}");
                Decision("cochair","Give the caucus a joint chair",$"{speaker?.PersonalName??"A caucus speaker"} joins the talks. Extend by {1+era} days up to nine. Passing the bill earns six trust. Substituting funding or abandoning it costs four.",2,
                    bill!=null&&s.Legislated<Day&&PredictAct(n.Id,bill.Id).Block==null&&(n.Computer||s.DelegateLaws)?12:0,()=>{
                        Set("mandateSpeaker",speaker!.Id);Move("accord",1+era,9);
                    },speaker==null||R("mandateSpeaker")>0||R("funded")>0||R("accord")<2||bill==null?"Requires a represented caucus with at least two days left.":null);
                if(bill!=null&&R("mandateSpeaker")>0&&group>=0)
                {
                    var quote=PredictAct(n.Id,bill.Id);
                    b.Offer("jointBill","Vote on "+bill.Name,$"The legislature charges {quote.Gold} gold. "+quote.Forecast,0,
                        s.Statutes.ContainsKey(bill.Id)?"Already enacted.":quote.Block,
                        (n.Computer||s.DelegateLaws)&&quote.Replaces==0&&n.Treasury-quote.Gold>=s.Reserve?17:0,
                        ()=>RatifyAct(n.Id,bill.Id,false)??$"The joint committee passed {bill.Name}.");
                }
                break;
            }
            case 74:
            {
                int shift=R("shift");
                var resource=MandateGoods[shift];
                int gap=Math.Max(0,R("goal")-R("output")/100);
                Status($"Reserve consignments · {R("rescues")} shortages avoided · pledged stock {R("reserveUnits")} · units distributed {R("issued")}");
                Decision("reserve","Release local reserves",$"Distribute {gap} {resource} now. Prevent a shortfall penalty if the shift misses quota. Only actual production earns delivery credit. Supplies are spent even on success.",0,
                    R("scarcity")>=3||R("days")==1?14:0,()=>{
                        Spend(resource,gap);Set("reserveUnits",gap);s.Add("issued",gap);
                    },shift==0||R("days")!=1||R("reserveUnits")>0||gap==0||!Have(resource,gap)?"Requires a short shift in its final day and enough local stock to cover the gap.":null);
                break;
            }
            case 75:
            {
                int extra=R("expedited");var clerk=MandateDelegate(n);
                Status($"Executive accountability · {R("scrutinised")} reviewed sittings · reviewer {Name(R("mandateReader"))} · report day {R("reportDay")}");
                Decision("scrutiny","Submit the extra sitting to scrutiny",$"Appoint {clerk?.PersonalName??"a legislative reader"} for two days. Suspend additional sittings, spend one writ and clear {3+era} censure on publication. A vacancy costs two trust.",2,
                    R("censure")>=3&&R("writs")>0?15:0,()=>{
                        Set("mandateReader",clerk!.Id);Set("reportDay",Day+2);Move("writs",-1,6);
                    },extra<=R("scrutinised")||R("writs")==0||clerk==null||R("mandateReader")>0||R("extraDay")>0?"Needs a completed extra vote, an independent reader and one writ.":null);
                break;
            }
            case 76:
            {
                var officer=ServingDirector(n,R("mandateViceroy"));
                var surety=Trials(n).Where(c=>c.Id!=officer?.Id&&c.Id!=n.Leader?.Citizen&&MandateCivilian(c)&&c.Wealth>=2&&c.Happiness>=55)
                    .MaxBy(c=>c.Wealth);
                Status($"Surety · {Name(R("mandateSurety"))} · guarantee remaining {R("bondLeft")} · expires {R("bondDue")} · surety payments {R("covered")}");
                Decision("surety","Seek a provincial guarantor",$"{surety?.PersonalName??"A solvent civilian"} guarantees up to {2+era} missing tribute for four days. Payments come from personal wealth, always protecting one gold. A payment costs two happiness.",2,
                    officer?.Wealth<3&&R("grace")==0?12:0,()=>{
                        Set("mandateSurety",surety!.Id);Set("bondLeft",2+era);Set("bondDue",Day+4);
                    },R("mandateSurety")>0||officer==null||surety==null||MandateTown(n,R("mandateProvince"))==null||R("grace")>0?"Requires a seated commission collecting tribute and an eligible guarantor with two wealth and 55 happiness.":null);
                Decision("discharge","Release the guarantor","Release any unused guarantee. Earlier payments remain in the treasury. Gain two local loyalty.",0,
                    R("grace")>0?7:0,()=>{CloseMandateSurety(s);if(MandateTown(n,R("mandateProvince")) is {} town)MandateLoyalty(town,2);},
                    R("mandateSurety")==0?"No standing guarantee.":null);
                break;
            }
            case 77:
            {
                int ballots=R("ballots"),reported=R("reportedVotes"),open=R("openVotes");
                var observer=MandateDelegate(n,R("mandateRival"));
                var claimant=ServingDirector(n,R("claimant"));
                Status($"Observer · {Name(R("mandateObserver"))} · last division {reported}/{ballots} · open count {(R("witnessed")>0?open.ToString():"unobserved")} · corrections {R("recounts")}");
                Decision("observe","Seat an independent observer",$"{observer?.PersonalName??"A civilian observer"} records a second tally without access restrictions. An accurate result restores {2+era} trust. A distorted one creates pressure for a recount.",3,
                    R("filter")==0?11:7,()=>Set("mandateObserver",observer!.Id),
                    R("election")==0||observer==null||R("mandateObserver")>0?"Needs an active vote and an independent observer.":null);
                Decision("recount","Certify the open count",$"Publish the unobstructed count. If the executive lacked a majority, {claimant?.PersonalName??"the challenger"} becomes deputy. Remove {3+era} pressure for three legitimacy.",1,
                    R("unrest")>=2?19:10,()=>{
                        if(open*2<=ballots)DesignateSuccessor(n.Id,claimant!.Id,true);
                        Set("reportedVotes",open);Set("discrepancy",0);s.Add("recounts",1);
                        Move("unrest",-3-era,15);Leg(-3);MandateCredit(n,claimant!,"Secured publication of the open ballot.");
                    },R("discrepancy")==0||R("election")>0||claimant==null||n.Leader?.Sequence!=R("countTerm")?"Requires a contested result, an eligible challenger and the same sitting executive.":null);
                break;
            }
            case 78:
            {
                int pledge=R("pledge");var witness=MandateDelegate(n);
                Status($"Public inspection · {Name(R("mandateInspector"))} · consecutive days on target {R("streak")}/2 · sustained pledges {R("sustained")}");
                Decision("inspect","Submit to a sustained target",$"{witness?.PersonalName??"A public inspector"} must witness the target met on both final days. Success adds {3+era} trust. Failure counts even if the final figure alone qualifies.",1,
                    pledge>0&&MandateNeed(n,pledge)>=R("target")?10:0,()=>{
                        Set("mandateInspector",witness!.Id);Set("streak",0);
                    },pledge==0||R("deadline")<Day+2||witness==null||R("mandateInspector")>0?"Requires an unwitnessed pledge, an eligible civilian and two days left.":null);
                break;
            }
            case 79:
            {
                var trainee=Competitor(n,R("mandateTrainee"));
                var mentor=Competitor(n,R("mandateVeteran"));
                Status($"Reservist mentor · {Name(R("mandateMentor"))} · paired graduations {R("pairs")}");
                Decision("pair","Pair the previous graduate",$"{mentor?.PersonalName??"The last graduate"} coaches {trainee?.PersonalName??"the trainee"} for {1+era} bonus experience. The mentor takes six fatigue and one extra pressure on completion.",2,
                    R("strain")<=4?10:0,()=>Set("mandateMentor",mentor!.Id),
                    trainee==null||mentor==null||mentor.Id==trainee.Id||!MandateCivilian(mentor)||mentor.Fatigue>75||mentor.Hunger>=30||R("mandateMentor")>0?
                        "Requires two different civilians, an active drill and a fed graduate with at most 75 fatigue.":null);
                break;
            }
            case 80:
            {
                int days=R("civilDays");var clerk=MandateDelegate(n);
                Status($"Civil charter · {Name(R("mandateCustodian"))} · public assent {R("confirmed")} · signed day {R("signedDay")}");
                Decision("ratify","Entrust the constitution to civilians",$"{clerk?.PersonalName??"A civil custodian"} witnesses the transfer after six stable days. Gain {3+era} trust and enable a voluntary change to the Citizen Assembly. Recalling powers voids assent.",3,
                    R("confirmed")==0?12:0,()=>{
                        Set("mandateCustodian",clerk!.Id);Set("signedDay",Day);Set("confirmed",1);Trust(3+era);
                        MandateCredit(n,clerk,"Witnessed the complete transfer of executive powers.");
                    },days<6||R("grants")!=7||R("clerks")!=3||R("vacuum")!=0||R("confirmed")>0||clerk==null?
                        "Requires three functioning institutions, three clerks, six civilian days and an eligible custodian.":null);
                b.Offer("assembly","Adopt the Citizen Assembly",$"Spend {TransitionGold} gold through the constitutional process. Current statutes survive. The old institutions and incompatible exclusive traits end. Manual choice.",0,
                    R("confirmed")==0||R("grants")!=7||R("vacuum")!=0||ServingDirector(n,R("mandateCustodian"))==null?
                        "First obtain public assent with a serving custodian.":CheckCharter(n.Id,Government.SovereignAssembly),
                    0,()=>AdoptCharter(n.Id,Government.SovereignAssembly)??"The Citizen Assembly assumed the powers of the executive.");
                break;
            }
        }
    }
}
