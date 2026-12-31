using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
using H=Sovereign.Core.HistoricalEventKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class MaritimeOffice
    {
        // Keep the proof of service independent of the next assignment.
        // Ship orders, holds and trade tallies remain in the campaign model.
        void Receipt()
        {
            Add("receipts");Set("grace",8+Grade);
            Set("moor",S.Number switch{520=>V("last"),526 when V("direction")==1=>V("lower"),528=>V("to"),530=>V("landing"),_=>V("port")});
            Set("hull",S.Number is 516 or 524?V("delivered"):V("ship"));
            Set("signer",S.Number switch{522=>V("member"),530=>V("survivor"),533=>V("scientist"),_=>V("sailor")});
            switch(S.Number)
            {
                case 517 or 521:
                    Set("contract",V("sale"));Set("second",V("partnerPort"));
                    Set("counted",W.Treaties.GetValueOrDefault(V("sale"))?.SeaDeliveries??0);break;
                case 522 or 535:Set("district",V("island"));break;
                case 527:Set("marine",V("converted"));break;
                case 528:Set("item",V("goods"));Set("amount",V("units"));break;
                case 529:Set("plotX",V("x"));Set("plotY",V("y"));break;
                case 532:Set("ground",V("shoal"));break;
                case 533:
                    for(int i=0;i<3;i++){Set("plotX"+i,V("sx"+i));Set("plotY"+i,V("sy"+i));}break;
            }
        }
        void ReviewReceipt()
        {
            if(Review)
            {
                if(V("grace")>0)Add("grace",-1);
                if(V("charterDays")>0)Add("charterDays",-1);
                if(V("pause")>0)Add("pause",-1);
                return;
            }
            int duration=3+Grade;
            var benefit=SeatMaritimeReceipt.Benefit(S.Number);
            board!.Describe(board.Title,board.Briefing+$"\nLast service · {V("grace")} days to act · {benefit} +8% for {V("charterDays")} days."+
                (V("pause")>0?$" Watch suspended for {V("pause")} days.":""));
            var pier=Port("moor");
            Vessel? hull=W.Vessels.TryGetValue(V("hull"),out var found)&&InService(found)?found:null;
            var officer=sim.DefenceCaptain(n,V("hull"),V("signer"));
            bool moored=hull!=null&&pier!=null&&Clear(pier)&&At(hull,pier);
            bool Timber()=>pier!=null&&sim.CanPayNearby(Id,new(){[R.Wood]=2},pier.Position);
            void UseTimber()=>sim.SpendNear(Id,R.Wood,2,pier!.Position);
            void Publish(Citizen c,string note)=>sim.Record(H.Community,Id,c.Id,c.PersonalName,c.Position,note);
            void Act(string key,string title,string details,int cost,string? reason,Action apply)
            {
                Offer(key,title,details+$" {benefit} +8% for {duration} days.",cost,
                    V("grace")==0||V("receipts")<=V("claimed")?"Finish another service and act within the review window.":
                    Blocked||Busy&&S.Number!=520?"Resolve the current assignment.":reason,92,()=>{
                        Set("claimed",V("receipts"));Set("grace",0);Set("charterDays",duration);
                        apply();return details;
                    });
            }
            switch(S.Number)
            {
                case 516:
                {
                    var skipper=hull==null?null:Captain(hull);
                    Act("trials","Certify the delivered hull","Inspect the new hull at its home yard for two timber. The skipper gains two experience.",1,
                        !moored||skipper==null||hull!.HomePort!=pier!.Id||!Timber()?"Bring the delivered hull back to its staffed yard with two timber available.":null,()=>{
                            UseTimber();sim.AddExperience(skipper!,2);
                            Publish(skipper!,"Certified "+Label(hull)+" at its home yard.");
                        });break;
                }
                case 517:
                case 521:
                {
                    bool league=S.Number==521;
                    var contract=W.Treaties.GetValueOrDefault(V("contract"));
                    int other=contract==null?-1:contract.Receiver==Id?contract.Proposer:contract.Receiver;
                    var second=Port("second");
                    bool valid=contract!=null&&Trade(contract)&&pier!=null&&Clear(pier)&&
                        (league?second!=null&&Clear(second)&&V("benefit")>=2:contract.SeaDeliveries>V("counted"));
                    Act(league?"dividend":"repeat",league?"Share the league dividend":"Recognise a repeat importer",
                        league?"Trade two days of shared benefits for merchant support and partner trust.":"Confirm a second delivery on the same contract for two trust. No cargo changes hands.",
                        1,!valid?league?"Keep both member ports and the trade pact open with two benefit days.":"Require another seaborne delivery on the original agreement and a clear port.":null,()=>{
                            if(league){Add("benefit",-2);MandateRelation(S,(int)PoliticalInterest.Commerce,4);}
                            sim.ChangeRelation(other,Id,2,-1,"Merchant service recognised");
                        });break;
                }
                case 519:
                    Act("citation","Issue a theatre citation","Record the promotion under continuing duty. The officer regains six fatigue.",1,
                        officer==null||hull==null||pier==null||hull.Position.DistanceTo(pier.Position)>45+9*Grade||
                        !hull.Patrolling&&hull.Escort==null&&hull.DefendingPort!=pier.Id?"Retain the officer on duty in the same theatre.":null,()=>{
                            officer!.Fatigue=Math.Max(0,officer.Fatigue-6);MandateRelation(S,(int)PoliticalInterest.Officers,3);
                            Publish(officer,"Theatre duty on "+Label(hull)+".");
                        });break;
                case 520:
                    Act("minutes","Ratify harbour minutes","Spend two council days to record local petitions. Legitimacy +2.",1,
                        !moored||officer==null||Sailor!=officer||Ship!=hull||V("last")!=V("moor")||V("days")<=2?
                            "Keep the chamber and its clerk at the last meeting with at least three session days.":null,()=>{
                                Add("days",-2);S.Legitimacy=Math.Min(100,S.Legitimacy+2);
                                Publish(officer!,"Harbour petitions ratified at #"+V("moor")+".");
                            });break;
                case 522:
                {
                    var island=sim.CollectiveTown(n,V("district"));var member=sim.CareVolunteer(n,V("signer"));
                    Act("mandate","Answer the island delegation","Spend two benefit days to hear the original representative. Loyalty +4.",1,
                        island==null||!IsIsland(island)||member==null||!sim.AtHomeIn(member,island)||V("benefit")<2?
                            "Require the same seated resident on the island and two policy days.":null,()=>{
                            Add("benefit",-2);MandateLoyalty(island!,4);Publish(member!,"Island delegation · "+island!.Name);
                        });break;
                }
                case 523:
                    Act("drill","Run a harbour light drill","Use two oil to train the arriving bridge crew. Every crew member gains one experience.",0,
                        !moored||V("oil")<2||Storm(pier!.Position)?"Require two oil, calm weather and the guided ship at the light.":null,()=>{
                            Add("oil",-2);
                            foreach(int member in hull!.Crew)if(sim.DefenceCaptain(n,hull.Id,member) is {} sailor)sim.AddExperience(sailor,1);
                        });break;
                case 524:
                    Act("proof","Test the reserve fitting","Use one remaining kit at the original yard. Improve industry support by four.",0,
                        !moored||hull!.HomePort!=V("moor")||V("reserve")==0?"Keep one reserve kit and the new launch at its yard.":null,()=>{
                            Add("reserve",-1);MandateRelation(S,(int)PoliticalInterest.Industry,4);
                        });break;
                case 525:
                    Act("display","Dedicate a pearl collection","Give up one collection after recovery. A civic exhibition raises legitimacy by two.",1,
                        pier==null||V("port")!=V("moor")||V("pearls")==0||V("closed")>0||V("bed",100)<50?
                            "Keep a collection until the licensed bed recovers to half health and reopens.":null,()=>{
                                Add("pearls",-1);Add("exhibits");S.Legitimacy=Math.Min(100,S.Legitimacy+2);
                            });break;
                case 526:
                    Act("manifest","Verify the cargo manifest","Record a laden arrival at the correct terminal. Two timber supply the terminal desk. Leave cargo aboard.",0,
                        !moored||!Timber()||!hull!.Hold.Any(x=>x>0)?"Require the same loaded vessel, two timber and the arrival berth.":null,()=>{
                            UseTimber();MandateRelation(S,(int)PoliticalInterest.Commerce,3);
                            sim.Minute(n,"Cargo register",Label(hull)+" at terminal #"+V("moor")+".",2);
                        });break;
                case 527:
                    Act("publish","Publish a conservation survey","Use the converted crew’s journal to remove one pressure and award the observer two experience.",2,
                        V("marine")==0||!moored||officer==null||V("pressure")==0?"Complete a converted voyage with the same crew and outstanding pressure.":null,()=>{
                            Add("pressure",-1);sim.AddExperience(officer!,2);
                            Publish(officer!,"Converted fleet survey from "+Label(hull)+".");
                        });break;
                case 528:
                {
                    var person=hull==null?null:Captain(hull);
                    Act("invoice","Reconcile a delivery note",$"Publish the last receipt for {V("amount")} {(R)V("item")}. No further transfer.",1,
                        !moored||person==null||V("amount")==0?"The crewed merchant ship must remain at its delivery berth.":null,()=>{
                            Publish(person!,$"Landed {V("amount")} {(R)V("item")} at #{V("moor")}.");
                            MandateRelation(S,(int)PoliticalInterest.Commerce,4);
                        });break;
                }
                case 529:
                {
                    var plot=new Point((V("plotX")-100000)/100f,(V("plotY")-100000)/100f);
                    Act("atlas","Bind the expedition chart","Spend two timber to preserve the visited point. The returning navigator gains two experience.",1,
                        !moored||officer==null||!Timber()||sim.HasReconnaissance&&sim.VisibilityAt(Id,plot)==Sight.Unexplored?
                            "Require the returning officer, explored point, timber and home berth.":null,()=>{
                                UseTimber();sim.AddExperience(officer!,2);
                                Publish(officer!,"Charted "+ScienceLocation(plot)+".");
                            });break;
                }
                case 530:
                {
                    var survivor=W.Citizens.GetValueOrDefault(V("signer"));
                    Act("reception","Fund survivor reception","Provide shore support for the landed resident. Fatigue −12 and happiness +5.",2,
                        pier==null||survivor==null||survivor.Nation!=Id||survivor.Health<=0||survivor.Embarked!=0||survivor.Position.DistanceTo(pier.Position)>25?
                            "Require a rescued national ashore near the landing port.":null,()=>{
                                survivor!.Fatigue=Math.Max(0,survivor.Fatigue-12);survivor.Happiness=Math.Min(100,survivor.Happiness+5);
                            });break;
                }
                case 531:
                    Act("turn","Coordinate berth turnover","Use two timber at the staffed berth. Reduce congestion by two and support the next class of traffic.",0,
                        !moored||!Timber()||pier!.VesselWork!=null||W.Vessels.Values.Any(v=>v.Repair?.Port==V("moor"))?
                            "Keep the serving vessel present, slipway free and two timber on hand.":null,()=>{
                                UseTimber();Set("queue",Math.Max(0,V("queue")-2));Set("navy",1-V("navy"));
                            });break;
                case 532:
                {
                    var group=sim.HasFood?sim.Food.Wildlife.FirstOrDefault(g=>g.Id==V("ground")&&g.Role==WildRole.Fish&&sim.VisibilityAt(Id,g.Position)==Sight.Visible):null;
                    Act("rest","Suspend the licence watch","Pause new government watches for three days. Monitor the shoal without changing fishing orders or catches.",1,
                        group==null||group.Count<=0||pier==null||hull==null||hull.Position.DistanceTo(group.Position)>42?
                            "The original tender needs a visible living shoal in range and an open base.":null,()=>{
                                Set("pause",3);MandateRelation(S,(int)PoliticalInterest.Scholarship,3);
                            });break;
                }
                case 533:
                {
                    var writer=sim.CareVolunteer(n,V("signer"));
                    Point Position(int i)=>new((V("plotX"+i)-100000)/100f,(V("plotY"+i)-100000)/100f);
                    int span=(int)(Position(0).DistanceTo(Position(1))+Position(1).DistanceTo(Position(2)));
                    Act("transect","Publish the coastal transect",$"Bind {span} m of observations with two timber. Observer gains two experience.",1,
                        writer==null||pier==null||writer.Workplace!=pier.Id||span<31||!Timber()?"Keep the original observer and three separate samples with two timber at the station.":null,()=>{
                            UseTimber();sim.AddExperience(writer!,2);Publish(writer!,$"Coastal transect · {span} m.");
                        });break;
                }
                case 534:
                    Act("teach","Commission a dock instructor","The graduate records a sea trial for the next class. Scholarship support +4.",1,
                        !moored||officer==null||officer.Id!=V("last")||hull!.Repair!=null?"Require the graduate on the original training ship at the academy.":null,()=>{
                            Publish(officer!,"Engineering trial on "+Label(hull)+".");
                            MandateRelation(S,(int)PoliticalInterest.Scholarship,4);
                        });break;
                case 535:
                {
                    var town=sim.CollectiveTown(n,V("district"));
                    var locals=town==null?[]:Residents(town).Take(8).ToArray();
                    bool available=town!=null&&IsIsland(town)&&pier!=null&&pier.Settlement==town.Id&&sim.OnDuty(pier)&&Clear(pier)&&
                        sim.CommerceHosts(n).Any(x=>x.Settlement==town.Id&&x.Kind is B.School or B.MeetingHouse or B.Clinic or B.Hospital);
                    Act("rotation","Hold a district review","Hear up to eight residents while services remain staffed. Residents recover eight fatigue.",2,
                        !available||locals.Length==0?"The original district needs a staffed harbour, open service building and residents.":null,()=>{
                            foreach(var person in locals)person.Fatigue=Math.Max(0,person.Fatigue-8);
                            MandateLoyalty(town!,4);
                        });break;
                }
            }
        }
    }
}

internal static class SeatMaritimeReceipt
{
    internal static E Benefit(int number)=>number switch
    {
        516 or 524=>E.Repairs,517 or 521=>E.Influence,519 or 523=>E.Sailing,520 or 522=>E.CivicBuilding,
        525 or 527 or 532=>E.Research,526 or 528=>E.Hauling,529 or 533=>E.Scouting,530 or 535=>E.Recovery,
        531=>E.Trade,534=>E.Shipbuilding,_=>E.Influence
    };
    internal static bool Valid(SeatState s)
    {
        int V(string key)=>s.Read(key);
        if(V("grace")>12||V("charterDays")>7||V("pause")>3||V("claimed")>V("receipts")||
            V("grace")>0&&V("claimed")==V("receipts")||V("charterDays")>0&&V("claimed")==0)return false;
        if(V("receipts")==0)return V("pause")==0;
        if(s.Number!=522&&V("moor")==0)return false;
        if(s.Number is not (517 or 521 or 522 or 525 or 535)&&V("hull")==0)return false;
        if(s.Number is 519 or 520 or 522 or 527 or 529 or 530 or 533 or 534&&V("signer")==0)return false;
        return s.Number switch
        {
            517 or 521=>V("contract")>0,522 or 535=>V("district")>0,527=>V("marine")<=1,
            528=>V("item")<Nation.ResourceCount&&V("item")!=(int)Resource.Gold&&V("amount") is >0 and <=8,
            529=>V("plotX") is >0 and <=200000&&V("plotY") is >0 and <=200000,
            532=>V("ground")>0,
            533=>Enumerable.Range(0,3).All(i=>V("plotX"+i) is >0 and <=200000&&V("plotY"+i) is >0 and <=200000),
            _=>true
        };
    }
}
