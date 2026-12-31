using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void RevolutionBoard(Nation n,SeatBoard b)
    {
        new Stewardship(this,n,b).Movements();
        new CivicObligation(this,n,b).Revolution();
    }
    private void RevolutionDay(Nation n)
    {
        new Stewardship(this,n,null).Movements();
        if(n.Seat.Read("pledgeDays")>0 || n.Seat.Number==554)new CivicObligation(this,n,null).Revolution();
    }

    private sealed partial class Stewardship
    {
        void MovementBoard(string name,string detail,string award,bool met,string crisis)
        {
            string age=!sim.HasAges?"Civic movements":era switch{0=>"Village meetings",1=>"Town councils",2=>"Public assemblies",3=>"Broadcast debates",_=>"Connected councils"};
            b!.Describe(name,$"{age} · trust {s.Trust} · legitimacy {s.Legitimacy} · pressure {R("stress")}/12 · deadline {(Booked?R("due").ToString():"none")}\n"+detail);
            b.Badge(award,met);
            if(Crisis)b.Warn(crisis+" At six pressure, national influence falls 8%.");
        }
        void Legitimacy(int change)=>s.Legitimacy=Math.Clamp(s.Legitimacy+change,0,100);
        void TransferCharter(Government target,string? issue)
        {
            var rule=sim.Rules.Nations.Governments[target];
            b!.Offer("adopt","Adopt "+rule.Name,$"Pay {TransitionGold} gold to transfer under normal constitutional rules. Existing laws remain. Incompatible exclusive traits and this movement’s offices end.",0,
                issue??sim.CheckCharter(n.Id,target),0,()=>sim.AdoptCharter(n.Id,target)??"Government transferred to "+rule.Name+".");
        }
        void AssemblyAct(int law,string metric,string? issue)
        {
            var bill=SeatLaw.Book[law];var prediction=sim.PredictAct(n.Id,law);
            b!.Offer("pass","Vote on "+bill.Name,$"The legislature charges {prediction.Gold} gold. "+prediction.Forecast,0,
                issue??(s.Statutes.ContainsKey(law)?"Already in force.":prediction.Block),
                prediction.Replaces==0&&n.Treasury-prediction.Gold>=s.Reserve&&(n.Computer||s.DelegateLaws)?18:0,()=>{
                    if(sim.RatifyAct(n.Id,law,false) is string problem)return problem;
                    Add(metric);Set("due",0);Risk(-4);return "The assembly adopted "+bill.Name+".";
                });
        }

        public void Movements()
        {
            switch(s.Number)
            {
                case 551:Homeland();break;case 552:Representatives();break;case 553:PermanentCharter();break;case 554:Liberation();break;
                case 555:GradualReform();break;case 556:RuralCouncil();break;case 557:WorkersCouncil();break;case 558:StudentSenate();break;
                case 559:Convention();break;case 560:Recognition();break;case 561:Interim();break;case 562:Restoration();break;
                case 563:Auditors();break;case 564:LocalAuthority();break;case 565:Reconciliation();break;
            }
        }
        void Homeland()
        {
            var town=Town();
            if(b==null)
            {
                if(!Booked)return;
                bool seat=town!=null&&town.Residents>0&&sim.State.Buildings.TryGetValue(town.AnchorBuilding,out var home)&&Usable(home);
                Move("recognition",(n.Exile!=null?2:0)+(Meals&&s.Trust>=50?1:-2),20);
                if(seat&&Meals)Add("days");
                if(!Due)return;
                bool ok=seat&&R("days")>=3&&R("recognition")>=8;
                if(ok){MandateLoyalty(town!,6);Legitimacy(5);Set("home",town!.Id);}
                Outcome(ok,"Homeland recognition","Residents confirmed the council’s permanent seat.","The seat or recognition threshold was lost.","homelands");return;
            }
            MovementBoard("Council of displaced residents",$"Candidate {town?.Name??"none"} · recognition {R("recognition")}/8 · occupied days {R("days")}/3\nNominate an inhabited, unoccupied home district. Reliable meals and public trust maintain recognition. A recognised government in exile gains two extra points each day.",
                "A permanent home",R("homelands")>=1,"Reopen the diplomatic register.");
            Choice("petition","Open a homeland petition",$"Seek recognition within {7+era} days.",3,10,
                ()=>{Set("due",Day+7+era);Set("recognition",2);Set("town",0);Set("days",0);},Booked?"A petition is active.":null);
            foreach(var local in sim.VotingTowns(n).Where(x=>x.Id!=R("home")).Take(10))
                Choice("town"+local.Id,"Nominate "+local.Name,"Confirm the council in this district after three inhabited days.",0,13,
                    ()=>Set("town",local.Id),!Booked||town!=null?"Requires an open petition without a nominee.":null);
            Choice("relief","Fund displaced households","Use two surplus food and gain three recognition.",0,R("recognition")<8?12:0,
                ()=>{Pay(Resource.Food,2);Move("recognition",3,20);},!Booked||!Surplus(2)?"Needs a petition and surplus food.":null);
            ResetOffice("review","Reopen the register","Withdraw the present petition.");
        }
        void Representatives()
        {
            if(b==null)
            {
                if(!Booked)return;
                if(Worker("chair")!=null&&s.Census.Adults>=3&&Meals)Add("open");
                if(Due)Outcome(false,"Representation suspended","","The register expired before a representative ballot.","elections");
                return;
            }
            var chair=Willing().FirstOrDefault(c=>c.Id!=n.Leader?.Citizen);
            MovementBoard("Restored representation",$"Registrar {Worker("chair")?.PersonalName??"vacant"} · public sittings {R("open")}/3 · franchise {n.Ministry.Voting}\nReopen representative government by holding three public sittings. Choose a voting procedure and call a real leadership ballot. A new leader takes office on success.",
                "Representation restored",R("elections")>0,"Reconstitute the register.");
            Choice("assembly","Reopen the representative roll","Invite "+chair?.PersonalName+" to supervise registration.",3,11,
                ()=>{Set("chair",chair!.Id);Set("due",Day+7+era);Set("open",0);Set("method",0);},Booked||chair==null?"Needs a registrar and no current sitting.":null);
            foreach(int method in new[]{1,2,3})
                Choice("vote"+method,"Propose "+(SeatVote)method,"Select the procedure for the restoration ballot.",0,R("method")==0?13:0,
                    ()=>Set("method",method),!Booked||R("method")==method?"No change to the register.":null);
            b!.Offer("elect","Call the representative election","End the incumbent’s term and hold a national vote under the selected procedure.",0,
                !Booked||R("method")==0||R("open")<3||Worker("chair")==null||!(UsesLocalBallots(sim.Policy(n.Id).Government.Succession)||sim.Policy(n.Id).Government.Succession==SuccessionMode.Sortition)?
                    "Needs three sittings, an electoral charter, a registrar and a procedure.":null,n.Computer?15:0,()=>{
                        var previous=n.Ministry.Voting;n.Ministry.Voting=(SeatVote)R("method");
                    Set("restoring",1);
                    try{if(sim.RetireLeader(n.Id) is string problem){n.Ministry.Voting=previous;return problem;}}
                    finally{s.Accounts.Remove("restoring");}
                        Add("elections");Set("due",0);Risk(-5);return "Representative government restored by a national vote.";
                    });
            ResetOffice("register","Reconstitute the register","Close the unfinished ballot.");
        }
        void PermanentCharter()
        {
            if(b==null)
            {
                if(!Booked)return;
                Move("energy",Meals?2:-5,100);
                if(Due||R("energy")==0)Outcome(false,"Movement stalled","","The public mandate expired.","charters");
                return;
            }
            MovementBoard("From movement to government",$"Enthusiasm {R("energy")}/100 · public guarantees {R("guarantees")}/2 · charters {R("charters")}\nConvert enthusiasm into a permanent charter before the rally expires. Safeguard civil services twice and retain thirty enthusiasm. The final change of government is a separate decision.",
                "A permanent constitution",R("charters")>0,"Conclude consultations before a fresh rally.");
            Choice("rally","Hold a public rally",$"Start with forty enthusiasm and {8+era} days.",3,10,
                ()=>{Set("energy",40);Set("guarantees",0);Set("due",Day+8+era);},Booked||R("charters")>0?"An active mandate or completed charter exists.":null);
            Choice("guarantee","Guarantee public services","Spend ten enthusiasm and one surplus food. Improve Labour standing by three.",0,13,
                ()=>{Pay(Resource.Food,1);Add("guarantees");Move("energy",-10,100);MandateRelation(s,0,3);},
                !Booked||R("guarantees")>=2||R("energy")<10||!Surplus(1)?"Needs ten enthusiasm, provisions and an unfinished guarantee.":null);
            Choice("debate","Hold civic debates","Three gold fund debate and add twelve enthusiasm.",3,R("energy")<30?14:0,
                ()=>Move("energy",12,100),!Booked||R("energy")>=90?"No open debate.":null);
            Choice("seal","Certify a permanent charter","Secure the movement’s guarantees and raise legitimacy by six.",2,16,()=>{
                Legitimacy(6);Outcome(true,"Charter sealed","The movement accepted a permanent Commonwealth draft.","","charters");
            },!Booked||R("guarantees")<2||R("energy")<30?"Secure two guarantees and thirty enthusiasm.":null);
            TransferCharter(Government.Commonwealth,R("charters")==0?"Certify the charter.":null);
            ResetOffice("consult","Conclude consultations","Relinquish the temporary mandate.");
        }
        void Liberation()
        {
            var town=sim.State.Settlements.GetValueOrDefault(R("district"));
            if(b==null)
            {
                if(!Booked)return;
                if(town!=null&&town.Nation==n.Id&&town.AbandonedDay==null&&town.OccupyingNation==null&&town.Residents>0&&Meals)Add("safe");
                else Set("safe",0);
                if(R("safe")>=2&&R("supplied")==1)
                {
                    MandateLoyalty(town!,8);Legitimacy(4);
                    Outcome(true,"Civil administration restored",town!.Name+" regained local services.","","liberations");
                }
                else if(Due)Outcome(false,"Mandate lost","","No safe return before the relief deadline.","liberations");
                return;
            }
            MovementBoard("Civil restoration mandate",$"District {town?.Name??"none"} · supplied {R("supplied")} · safe days {R("safe")}/2\nNominate an owned district under actual political occupation. Commit civilian supplies. Services resume only after occupation ends through normal campaign play, with two consecutive peaceful and provisioned days.",
                "District restored",R("liberations")>0,"Review a failed civilian mandate.");
            Choice("relief","Open a relief mandate","Register a civil relief team for occupied territory.",4,11,
                ()=>Set("relief",1),R("relief")>0?"Team registered.":null);
            foreach(var t in sim.State.Settlements.Values.Where(t=>t.Nation==n.Id&&sim.Occupant(t)!=null).Take(10))
                Choice("district"+t.Id,"Open relief for "+t.Name,$"Allow {10+era} days for safe civilian access.",0,12,
                    ()=>{Set("district",t.Id);Set("safe",0);Set("supplied",0);Set("due",Day+10+era);},
                    Booked||R("relief")==0?"Requires an available relief team.":null);
            int food=R("readiness")>0?2:3;
            Choice("supply","Commit civilian provisions",$"Spend {food} food above reserve. Prepared relief lasts another {R("readiness")} days.",0,14,
                ()=>{Pay(Resource.Food,food);Set("readiness",0);Set("supplied",1);},!Booked||R("supplied")!=0||!Surplus(food)?"Requires an unsupplied district and spare food.":null);
            ResetOffice("review","Review the relief mandate","Close the relief station.");
        }
    }
}

public sealed partial class NationPolicy
{
    internal static void RevolutionEffects(SeatState s,Action<E,float> change)
    {
        int R(string key)=>s.Read(key);
        if(R("stress")>=6)change(E.Influence,-.08f);
        switch(s.Number)
        {
            case 551:change(E.Housebuilding,.04f*Math.Min(3,R("homelands")));break;
            case 552:change(E.Influence,.03f*Math.Min(3,R("elections")));break;
            case 553:if(R("charters")>0)change(E.CivicBuilding,.12f);break;
            case 554:change(E.Recovery,.04f*Math.Min(3,R("liberations")));break;
            case 555:change(E.Influence,.03f*Math.Min(4,R("reforms")));break;
            case 556:change(E.Harvest,.03f*Math.Min(4,R("rotations")));break;
            case 557:if(R("control")>0)change(R("policy")==1?E.Industry:E.Recovery,.11f);break;
            case 558:change(E.Research,.03f*Math.Min(4,R("terms")));break;
            case 559:change(E.Influence,.04f*Math.Min(3,R("drafts")));break;
            case 560:change(E.Trade,.04f*Math.Min(3,R("recognitions")));break;
            case 561:change(E.CivicBuilding,.03f*Math.Min(4,R("handoffs")));break;
            case 562:if(R("restorations")>0)change(E.Influence,.1f);break;
            case 563:change(E.TaxDiscontent,-.02f*Math.Min(5,R("cases")));break;
            case 564:change(E.Construction,.02f*Math.Min(5,R("councils")));break;
            case 565:change(E.Happiness,Math.Min(5,R("accords")));break;
        }
    }
}
