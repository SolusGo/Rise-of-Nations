namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Use actual institution decisions on both sides of in-flight saves.
    // Daily totals and elector composition are controlled independently.
    private static void CheckMandateReviews(Balance rules)
    {
        RuralTrial Start(int id,int age=0)
        {
            var g=new RuralTrial(RuralStart(rules,id,age:age));
            foreach(var c in g.Sim.Trials(g.N)){c.Happiness=80;c.Hunger=0;c.Fatigue=0;c.Wealth=10;}
            var town=g.Sim.VotingTowns(g.N).Single(t=>t.Capital);town.Loyalty=65;town.Residents=5;
            g.N.Stock[(int)Resource.Food]=20;g.N.Stock[(int)Resource.Wood]=20;
            return g;
        }
        static void Play(RuralTrial g,params string[] choices)
        {
            foreach(var choice in choices){if(choice.EndsWith('-'))g.First(choice);else g.Act(choice);g.Next();}
        }
        static void Reject(RuralTrial g,string choice)
        {
            var state=g.S.Accounts.ToArray();double treasury=g.N.Treasury;int day=g.S.Acted;
            g.Need(g.Sim.DecideSeat(0,choice)!=null&&g.N.Treasury==treasury&&g.S.Acted==day&&g.S.Accounts.SequenceEqual(state),
                choice+" bypassed an eligibility check.");
        }
        void Replay(RuralTrial original,Action<RuralTrial> finish)
        {
            var copy=new RuralTrial(Load(rules,original.Sim.Save()));
            foreach(var g in new[]{original,copy})finish(g);
            original.Need(original.S.Accounts.SequenceEqual(copy.S.Accounts)&&original.S.Log.SequenceEqual(copy.S.Log)&&
                original.S.Relations.SequenceEqual(copy.S.Relations)&&original.N.Treasury==copy.N.Treasury&&
                original.S.Trust==copy.S.Trust&&original.S.Legitimacy==copy.S.Legitimacy&&
                original.Sim.SeatOptions(0).Briefing==copy.Sim.SeatOptions(0).Briefing,"Mandate continuation diverged.");
        }

        void Fork(RuralTrial original,Action<RuralTrial> alternative)
            =>Replay(new RuralTrial(Load(rules,original.Sim.Save())),alternative);

        var bureau=Start(67);Reject(bureau,"mandate");Play(bureau,"cadres");bureau.Act("mandate");
        Fork(bureau,g=>{
            g.Next();var member=g.Sim.State.Citizens[g.R("mandateFounder")];member.Hunger=27;
            float stock=g.N.Amount(Resource.Food);g.Act("bureau-meal");
            g.Need(member.Hunger==12&&g.N.Amount(Resource.Food)==stock-2,"Special ration failed.");
        });
        Replay(bureau,g=>{
            int member=g.R("mandateFounder");g.Next(6);
            g.Need(g.R("civicTerms")==1&&g.R("mandateFounder")==0&&
                g.Sim.State.History.Any(e=>e.Kind==HistoricalEventKind.Honour&&e.Subject==member),"No recognised delegate.");
            g.Act("mandate");g.Sim.State.Citizens[g.R("mandateFounder")].Hunger=40;g.Next();
            g.Need(g.R("mandateFounder")==0&&g.R("civicTerms")==1,"Hungry delegate served a full term.");
        });
        var junta=Start(68);Play(junta,"chair1");junta.Act("nominate2");
        Fork(junta,g=>{
            g.Next();int navy=g.R("navy");g.Act("void-pact");
            g.Need(g.R("mandateNext")==0&&g.R("navy")==navy+2&&g.R("pacts")==0,"Release counted as a transfer.");
        });
        Replay(junta,g=>{
            g.Next();g.S.DelegateActions=true;g.Sim.RunDelegation(g.N,g.Sim.SeatOptions(0));
            g.Need(g.R("pacts")==1&&g.R("chair")==2&&g.R("rotations")==1,"Delegate ignored the command compact.");
            g.Next();Play(g,"nominate1");int prior=g.R("army");g.Act("chair3");
            g.Need(g.R("pacts")==1&&g.R("army")>prior&&g.R("mandateNext")==0,"Broken handover had no consequence.");
        });
        var watch=Start(69);Play(watch,"watch","watch","watch","watch","warrants");watch.Act("oversight");
        Fork(watch,g=>{
            g.Next();g.S.Set("protests",6);int days=g.R("warrant");g.Act("disclose");
            g.Need(g.R("protests")==4&&g.R("warrant")==days-2,"Disclosure failed to debit the review.");
            g.Next();g.Need(g.R("reports")==1,"Disclosure prevented publication.");
        });
        Replay(watch,g=>{
            g.Next();Reject(g,"watch");int protests=g.R("protests");g.Next();
            g.Need(g.R("reports")==1&&g.R("protests")<protests,"Independent report did not resolve complaints.");
        });
        var hearing=Start(70);
        for(int i=0;i<CampaignDate.DaysPerYear/4;i++)hearing.Next();
        hearing.N.Computer=true;hearing.S.Legitimacy=60;hearing.S.Set("strain",0);
        hearing.S.Relations[(int)PoliticalInterest.Regional]=0;
        hearing.N.MealCoverage=1;hearing.N.SetTreasury(100);
        hearing.Sim.RunDelegation(hearing.N,hearing.Sim.SeatOptions(0));
        hearing.Need(hearing.R("heardRegions")==1 && hearing.R("autonomy")==0 && hearing.S.Legitimacy==58 &&
            hearing.S.Relations[(int)PoliticalInterest.Regional]==6 && hearing.N.Treasury==98,"Failed provincial consultation.");
        hearing.S.Legitimacy=60;hearing.S.Relations[(int)PoliticalInterest.Regional]=0;
        hearing.Need(hearing.Sim.SeatOptions(0).Choices.Single(o=>o.Id=="delegation").Priority==0,"Repeating provincial fee.");
        var office=Start(70);Play(office,"charter-");
        var province=new Settlement{Id=office.Sim.State.NextSettlementId++,Nation=0,Name="Western office",Center=office.N.Capital+new Point(30,0),
            Loyalty=40,Residents=3,CapitalAccess=false,Tier=SettlementTier.Megacity};
        office.Sim.State.Settlements.Add(province.Id,province);
        var trigger=Start(70);
        var capital=trigger.Sim.VotingTowns(trigger.N).Single(t=>t.Capital);
        SeatOption? Suggest()=>trigger.Sim.RecommendDecision(trigger.N,trigger.Sim.SeatOptions(0),out _);
        trigger.Need(Suggest()==null,"Healthy town prompted an unwarranted intervention.");
        capital.Loyalty=49;trigger.Need(Suggest()?.Id=="charter-"+capital.Id,"Low loyalty ignored.");
        capital.Loyalty=70;capital.CapitalAccess=false;trigger.Need(Suggest()?.Id=="charter-"+capital.Id,"Disconnected town ignored.");
        capital.CapitalAccess=true;trigger.S.Set("strain",4);trigger.Need(Suggest()?.Id=="charter-"+capital.Id,"Administrative strain ignored.");
        office.Act("relay");
        Fork(office,g=>{
            g.Next();int host=g.R("mandateHost");float support=g.Sim.State.Settlements[host].Loyalty;
            g.Act("end-relay");g.Need(g.R("relayDays")==0&&g.R("relays")==0&&
                g.Sim.State.Settlements[host].Loyalty==support+2&&g.N.Amount(Resource.Wood)==18,"Early recall refunded supplies or received credit.");
        });
        office.Next(5);
        office.Need(province.Loyalty==45&&office.R("relays")==1&&office.R("strain")==0&&office.N.Amount(Resource.Wood)==18,
            "Provincial support gave no local benefit or did not use supplies.");
        office.Act("relay");province.OccupyingNation=1;office.Next();
        office.Need(office.R("mandateOutpost")==0&&office.R("relays")==1,"An occupied office retained registry support.");
        var protector=Start(71);Play(protector,"ward-");protector.Act("handover");
        Fork(protector,g=>{
            g.Next();var ward=g.Sim.State.Settlements[g.R("mandateWard")];ward.Loyalty=51;
            int supply=g.R("aid"),end=g.R("exitDue");g.Act("ward-meeting");
            g.Need(ward.Loyalty==57&&g.R("aid")==supply-1&&g.R("exitDue")==end,"Ward hearing reset the clock.");
        });
        Replay(protector,g=>{
            g.Next();g.Act("return");
            g.Need(g.R("handoffs")==1&&g.R("returns")==1&&g.R("mandateTrustee")==0&&g.N.Amount(Resource.Food)==18,"Civilian handover did not discharge the guarantee.");
        });
        var code=Start(72);code.Next(4);code.Act("docket");
        Fork(code,g=>{
            g.Next();int prior=g.R("delays");g.Act("recall-file");
            g.Need(g.R("delays")==prior+1&&g.R("sealedFiles")==3,"Sealed file vanished.");
            g.Next();g.Need(g.R("verified")==3,"Reopened case still counted as verified.");
        });
        Replay(code,g=>{
            g.Next();Reject(g,"waive");g.Next();
            g.Need(g.R("verified")==4&&g.R("sealedFiles")==0&&g.R("graft")<4,"Verification did not remove graft or clear held files.");
        });
        var unity=Start(73);unity.N.Ministry.Approval=100;unity.S.Trust=100;Array.Fill(unity.S.Relations,30);
        Play(unity,"convention");unity.Act("cochair");
        Fork(unity,g=>{
            g.Next();Reject(g,"extend-accord");g.Next();int days=g.R("accord"),bill=g.R("demand");g.Act("extend-accord");g.Next();
            Reject(g,"extend-accord");g.Need(g.R("accord")==days+1&&g.R("demand")==bill,"Minority terms changed.");
        });
        Replay(unity,g=>{
            g.Next();int bill=g.R("demand");double money=g.N.Treasury;
            int cost=g.Sim.PredictAct(0,bill).Gold;
            g.Act("jointBill");g.Need(g.S.Log.Last(x=>x.Decision!=null).Decision is {Fee:0} billReceipt&&Math.Abs(billReceipt.NetGold+cost)<.001,"Bill charge not recorded.");
            g.Need(g.S.Legislated==g.Sim.Day&&g.S.Statutes.ContainsKey(bill)&&g.N.Treasury==money-cost,"Joint bill bypassed voting or price.");
            g.Next();g.Need(g.R("jointLaws")==1&&g.R("unions")==1&&g.R("mandateSpeaker")==0,"Speaker's settlement omitted.");
        });
        var order=Start(74);Play(order,"ration","lumber");
        Replay(order,g=>{
            int goal=g.R("goal");g.Act("drop-next");
            g.Need(g.R("nextShift")==0&&g.R("shift")==1&&g.R("goal")==goal,"Cancelling the later shift released the active quota.");
            g.Next();g.Need(g.R("shift")==0,"Cancelled production resumed.");
        });
        var shift=Start(74);shift.Output(0);Play(shift,"ration");Reject(shift,"reserve");shift.Next();shift.N.Stock[(int)Resource.Food]=0;
        Reject(shift,"reserve");shift.N.Stock[(int)Resource.Food]=8;shift.Act("reserve");
        Replay(shift,g=>{
            g.Next();g.Need(g.N.Amount(Resource.Food)==7&&g.R("rescues")==1&&g.R("deliveries")==0&&g.R("scarcity")==0,
                "Reserve debit was duplicated or counted as production.");
        });
        var president=Start(75);president.Act("consult");president.Next(3);
        president.N.Ministry.Approval=100;president.S.Trust=100;Array.Fill(president.S.Relations,30);
        static void Pass(RuralTrial g)
        {
            int bill=SeatLaw.Book.Keys.First(k=>k<=100&&!g.S.Statutes.ContainsKey(k)&&g.Sim.PredictAct(0,k) is {Block:null,Replaces:0});
            g.Need(g.Sim.RatifyAct(0,bill,false)==null,"Second vote fixture failed.");
        }
        Pass(president);president.Act("sitting");Pass(president);president.Next();president.Act("scrutiny");
        Fork(president,g=>{
            g.Next();g.S.Set("writs",2);g.S.Trust=56;g.Act("yield-writs");
            g.Need(g.R("writs")==0&&g.S.Trust==60,"Unused writs survived.");g.Next();
            g.Need(g.R("scrutinised")==1,"Returning authority cancelled scrutiny.");
        });
        Replay(president,g=>{
            g.Next();Pass(g);Reject(g,"sitting");g.Next();
            g.Need(g.R("scrutinised")==1&&g.R("censure")==0&&g.R("mandateReader")==0,"The legislative report did not resolve.");
            Reject(g,"scrutiny");
        });
        var viceroy=Start(76);viceroy.First("install-");viceroy.Sim.State.Citizens[viceroy.R("mandateViceroy")].Wealth=1;
        viceroy.Next();viceroy.Act("surety");
        Fork(viceroy,g=>{
            g.Next();var guarantor=g.Sim.State.Citizens[g.R("mandateSurety")];float before=guarantor.Wealth;
            double cash=g.N.Treasury;int bond=g.R("bondLeft");g.Act("settle-arrears");
            g.Need(g.R("bondLeft")==bond-1&&g.R("arrears")==0&&g.N.Treasury==cash+1&&guarantor.Wealth==before-1,"Arrears settlement created gold.");
        });
        Replay(viceroy,g=>{
            var signer=g.Sim.State.Citizens[g.R("mandateSurety")];float wealth=signer.Wealth;double money=g.N.Treasury;
            g.Next(4);g.Need(g.R("covered")==4&&g.R("receipts")==4&&g.R("arrears")==1&&g.R("mandateSurety")==0&&
                g.N.Treasury==money+4&&signer.Wealth==wealth-4,"Guarantee counted as free money or erased earlier debts.");
        });
        var channel=Start(77);Play(channel,"ballot","narrow","observe");
        Replay(channel,g=>{
            int witness=g.R("mandateObserver");g.Act("reopen-poll");
            g.Need(g.R("filter")==0&&g.R("election")==2&&g.R("mandateObserver")==witness,"Reopening lost the observer.");
            g.Next();Reject(g,"reopen-poll");g.Next();g.Need(g.R("witnessed")==1,"No independent result.");
        });
        var ballot=Start(77);Play(ballot,"ballot","narrow","narrow");ballot.Act("observe");
        Replay(ballot,g=>{
            int candidate=g.R("mandateRival"),group=(int)g.Sim.Interest(g.Sim.State.Citizens[candidate]);
            var census=g.S.Census;Array.Clear(census.Members);Array.Clear(census.Mood);census.Adults=5;
            census.Members[group]=5;census.Mood[group]=275;g.N.Ministry.Approval=50;Array.Clear(g.S.Relations);
            g.Next();g.Need(g.R("discrepancy")==1&&g.R("reportedVotes")==3&&g.R("openVotes")==2,"Dual count was not retained.");
            g.Act("recount");g.Need(g.N.Ministry.Deputy==candidate&&g.R("recounts")==1,"Corrected majority did not change the deputyship.");
            g.Next();Reject(g,"recount");
        });
        var pledge=Start(78);pledge.N.MealCoverage=1;Play(pledge,"pledge1");pledge.Act("inspect");
        Fork(pledge,g=>{
            g.Next();g.N.MealCoverage=.1f;g.Act("concede");g.Next(3);
            g.Need(g.R("stigma")==2&&g.R("kept")==0&&g.R("pledge")==0&&g.R("mandateInspector")==0,"Retracted pledge was counted twice.");
        });
        Replay(pledge,g=>{
            g.N.MealCoverage=1;g.Next();g.N.MealCoverage=0;g.Next();g.N.MealCoverage=1;g.Next();
            g.Need(g.R("sustained")==0&&g.R("kept")==0&&g.R("stigma")>=4,"A late rebound qualified as sustained delivery.");
            Play(g,"own","pledge1","inspect");g.Next(2);
            g.Need(g.R("sustained")==1&&g.R("kept")==1&&g.R("mandateInspector")==0,"Sustained pledge not recognised.");
        });
        var drill=Start(79);drill.Act("drill");drill.Next(2);Play(drill,"drill");drill.Act("pair");
        Fork(drill,g=>{
            g.Next();var veteran=g.Sim.State.Citizens[g.R("mandateVeteran")];veteran.Fatigue=80;
            g.Act("mentor-rest");g.Next();Reject(g,"drill");
            g.Need(veteran.Fatigue==68&&g.R("leave")==1&&g.R("mandateVeteran")==veteran.Id,"Mentor lost seniority on leave.");
        });
        Replay(drill,g=>{
            var mentor=g.Sim.State.Citizens[g.R("mandateMentor")];float fatigue=mentor.Fatigue;
            var student=g.Sim.State.Citizens[g.R("mandateTrainee")];float before=student.Experience;
            g.Next();g.Need(g.R("pairs")==1&&mentor.Fatigue==fatigue+6&&student.Experience>before&&student.Unit==null&&mentor.Unit==null,
                "Mentor received no fatigue or the pair changed employment.");
        });
        var charter=Start(80);Reject(charter,"ratify");Play(charter,"school","power1","school","power2","school","power4");
        charter.Next(5);charter.Act("ratify");
        Fork(charter,g=>{
            g.Next();int prior=g.R("mandateCustodian"),date=g.R("signedDay");g.Act("change-custodian");
            g.Need(g.R("confirmed")==1&&g.R("signedDay")==date&&g.R("mandateCustodian")!=prior,"Assent was regenerated.");
        });
        Replay(charter,g=>{
            g.Next();double balance=g.N.Treasury;g.N.Ministry.Approval=75;g.Act("assembly");
            g.Need(g.S.Log.Last(x=>x.Decision!=null).Decision is {Government:80,Fee:0} transition&&Math.Abs(transition.NetGold+TransitionGold)<.001,"Transfer lost its authorising charter.");
            g.Need(g.S.Number==28&&g.N.Profile!.Government==Government.SovereignAssembly&&g.N.Treasury==balance-TransitionGold&&
                g.R("mandateCustodian")==0,"Constitutional handover failed or charged twice.");
        });
        foreach(int age in new[]{1,5,9,11,14})
        {
            var g=Start(67,age);Play(g,"cadres");g.Act("mandate");
            g.Need(g.R("mandateTerm")==4+g.Sim.MandateEra(g.N),"Incorrect civilian term in age "+age);
        }
        var damaged=Start(68);damaged.S.Set("mandateNext",4);bool rejected=false;
        try{damaged.Validate();}catch(InvalidDataException){rejected=true;}
        damaged.Need(rejected,"Invalid military command reference accepted.");
        Console.WriteLine("Mandate extensions · 14 charters, live votes and offices, stock debits, witness eligibility, interrupted terms, delegation, save replay and voluntary transition passed.");
    }
}
