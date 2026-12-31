namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class CivicObligation
    {
        Citizen? Applicant(int id)=>sim.ScienceFellow(n,id);
        internal void Dystopia()
        {
            if(board==null){ReviewAdministration(Last());return;}
            switch(S.Number)
            {
                case 581:
                    Offer("bargain","Invite the minority ministry","Preserve the current cabinet and reserve. A compromise eases one feud. The losing department earns support at the cost of a two-gold grant.",2,12,
                        V("votes")==0 && V("office")!=0 && n.Leader!=null && n.Treasury>=S.Reserve+2,
                        "Finish allocating a budget under a leader with a reserve.",V("budgets"),V("office"),n.Leader?.Sequence??0,avoid:["departments"]);
                    break;
                case 582:
                    var clerk=Volunteers().FirstOrDefault(p=>p.Fatigue<55);
                    Offer("triage","Open a relief counter",$"Keep {clerk?.PersonalName} on the desk with at most two forms per case. Resolve up to {2+Grade} waiting cases and pay the relief clerk two gold.",2,12,
                        clerk!=null && V("queue")>0 && V("staff")>0 && V("forms")<=2,
                        "Process a batch, recruit a clerk and limit forms to two.",V("cleared"),clerk?.Id??0,V("staff"),avoid:["process"]);
                    break;
                case 583:
                    Offer("tenant","Check a housing award","Keep the allowance recipient and a developed home available. Pay the original recipient two gold if their wealth remains below the founding investor’s.",2,12,
                        Applicant(V("owner")) is {} founder && Applicant(V("tenant")) is {} tenant && tenant.Wealth<founder.Wealth && Site(V("parcel"))!=null && V("supported")==V("projects"),
                        "Fund the current block and its worker allowance.",V("projects"),V("tenant"),V("owner"),V("parcel"));
                    break;
                case 584:
                    Offer("holdout","Check an independent sample","Test the last forecast on two new days of the same output. Success corrects one previous model error. A failure records a new error.",1,12,
                        V("observe")==0 && V("predicted")>0,
                        "Complete a model trial.",V("forecasts"),V("predicted"),avoid:["model"]);
                    break;
                case 585:
                    var witness=Volunteers().FirstOrDefault(c=>c.Id!=V("last"));
                    Offer("receipt","Verify the serving ledger","Keep the previous cardholder fed and retain a second reader. Success adds one blank card within the four-card limit. Every serving still requires actual food.",1,12,
                        V("stock")<4 && V("holder")==0 && Applicant(V("last"))!=null && witness!=null,"Redeem a card and retain the fed applicant and an independent reader.",
                        V("redemptions"),V("last"),witness?.Id??0,avoid:["cards","stamp"]);
                    break;
                case 586:
                    Offer("shade","Shade an inner courtyard","Commit two timber while concrete is curing. The courtyard must retain its home in the inner district. A shaded court improves morale for up to eight neighbours.",1,11,
                        V("parks")>0 && V("concrete")>=2 && Site(V("parcel"))!=null && Has(Resource.Wood,2),
                        "Build a courtyard while an inner block is curing, with two timber available.",V("parks"),V("parcel"),V("blocks"),pay:()=>Pay(Resource.Wood,2));
                    break;
                case 587:
                    Offer("sunset","Audit emergency powers","Retain ordinary law and the leader who allowed the emergency to expire. Clear fatigue and restore legitimacy. Another declaration interrupts the hearings.",1,12,
                        V("duration")==0 && n.Leader!=null,"Let an emergency mandate expire without renewal.",V("terms"),n.Leader?.Sequence??0,days:3,avoid:["order"]);
                    break;
                case 588:
                    Offer("survey","Conduct an independent poll","Use a fresh sample and compare with the corrected report. A gap within five points repairs one reporting error. A larger discrepancy damages trust.",2,11,
                        V("valid")==0 && V("released")>0 && V("reported")>0,"Publish and audit a poll before rechecking it.",V("audits"),V("reported"),avoid:["poll"]);
                    break;
                case 589:
                    Offer("flex","Allow flexible attendance","Leave the assigned resident off the regulated roster. Successful rest removes two resistance and ten fatigue. Existing work orders remain intact.",1,12,
                        V("time")==0 && Applicant(V("worker"))!=null,"Finish a shift and retain the enrolled worker.",V("shifts"),V("worker"),avoid:["shift*"]);
                    break;
                case 590:
                    Offer("apprentice","Share occupational experience","Keep the promoted worker and the original runner-up available in recorded trades. Move two days of privilege into experience for the runner-up.",1,12,
                        V("term")>=4 && Applicant(V("top"))?.LastTrade!=null && Applicant(V("runner"))?.LastTrade!=null,
                        "Promote the top of a two-person or larger roll and keep four days of privilege.",V("promotions"),V("top"),V("runner"));
                    break;
                case 591:
                    Offer("brace","Inspect a maintained tier","Dedicate one stone to the current tier. Retain the undamaged home during inspection. The next tier on that home costs two fewer stone.",1,11,
                        V("tiers") is >=1 and <4 && V("build")==0 && V("debt")==0 && Site(V("house"))!=null && Has(Resource.Stone,1),
                        "Finish and maintain a tier at a surviving home, with another tier available and spare stone.",
                        V("layers"),V("house"),V("tiers"),pay:()=>Pay(Resource.Stone,1),avoid:["tier"]);
                    break;
                case 592:
                    var good=V("sales")%2==0?Resource.Wood:Resource.Stone;
                    Offer("durable","Demonstrate durable goods",$"Keep the current {good} order in local stock without selling. Reduce its size by two, to a minimum of two, and ease pressure without breaking the streak.",1,11,
                        V("need")>2 && Has(good,V("need")),"Complete a sale and retain enough stock for the next order.",V("sales"),V("need"),(int)good,avoid:["sell","reset"]);
                    break;
                case 593:
                    Offer("savings","Review the borrower’s savings","Leave the former borrower free of new debt with two household gold protected. Pay two gold from the fee into their savings.",2,12,
                        Applicant(V("settledBy")) is {Wealth:>=2} && V("principal")==0,
                        "Settle an advance and keep two household gold.",V("settlements"),V("settledBy"),days:3,avoid:["lend"]);
                    break;
                case 594:
                    Offer("ombudsman","Request an independent hearing","Keep the former petitioner and a second volunteer available. Older delays bring larger trust recovery. The original award cannot be paid twice.",1,12,
                        Applicant(V("heard"))!=null && Volunteers().Any(c=>c.Id!=V("heard")),
                        "Hear an appeal and retain an independent volunteer.",V("exceptions"),V("heard"),
                        Volunteers().FirstOrDefault(c=>c.Id!=V("heard"))?.Id??0,V("waited"),avoid:["appeal"]);
                    break;
                case 595:
                    Offer("reserve","Fund a materials buffer","Store one timber and one stone as planning samples. Retain the reserve and a willing foreman. Earn one extra day at every stage of the next plan.",1,11,
                        V("stage")==0 && V("buffer")==0 && Has(Resource.Wood,1) && Has(Resource.Stone,1) && Volunteers().Any(),
                        "Complete a plan with a foreman and both materials available.",V("plans"),Volunteers().FirstOrDefault()?.Id??0,
                        pay:()=>{Pay(Resource.Wood,1);Pay(Resource.Stone,1);},avoid:["plan"]);
                    break;
            }
        }
        void ReviewAdministration(bool last)
        {
            switch(S.Number)
            {
                case 581:
                    if(n.Leader?.Sequence!=B || !Solvent || V("votes")!=0)Result(false,"The cabinet changed or could not support the compromise.");
                    else if(last){Back(A==1?PoliticalInterest.Regional:PoliticalInterest.Industry,4);Set("feuds",Math.Max(0,V("feuds")-1));Result(true,"The minority ministry joined the budget settlement.");}
                    break;
                case 582:
                    if(Volunteer(A) is not {} clerk || clerk.Fatigue>=65 || V("forms")>2 || V("staff")<B)
                    {Result(false,"The relief clerk lacked time or simple forms.");break;}
                    Work(clerk,5);
                    if(last)
                    {
                        int done=Math.Min(V("queue"),2+Grade);
                        if(done>0){S.Add("queue",-done);S.Add("cleared",done);clerk.Wealth+=2;Set("pledgeEntry",V("cleared"));}
                        Result(done>0,$"The relief desk cleared {done} cases.");
                    }
                    break;
                case 583:
                    if(Applicant(A) is not {} resident || Applicant(B) is not {} investor || resident.Wealth>=investor.Wealth || Site(C)==null)
                        Result(false,"The housing need or the developed property changed.");
                    else if(last){resident.Wealth+=2;Mood(resident,4);Result(true,"The original recipient received two more gold for housing.");}
                    break;
                case 584:
                    if(n.Production[(int)(A==1?Resource.Food:Resource.Wood)]<=0)
                    {S.Add("errors",1);Result(false,"The additional observations contradicted the model.");}
                    else if(last){Set("errors",Math.Max(0,V("errors")-1));Back(PoliticalInterest.Scholarship,2);Result(true,"Fresh outputs confirmed the sector forecast.");}
                    break;
                case 585:
                    if(Applicant(A) is not {Hunger:<15} || Volunteer(B)==null || V("stock")>=4)
                        Result(false,"The original household still needs food or the register changed.");
                    else if(last){S.Add("stock",1);Result(true,"One blank ration card was recovered. No meal was issued.");}
                    break;
                case 586:
                    if(Site(A) is not {} home || home.Position.DistanceTo(n.Capital)>=26 || V("blocks")!=B)
                        Result(false,"Redevelopment interrupted courtyard work.");
                    else if(last)
                    {
                        var neighbours=sim.CareNeighbours(n,home.Position,22+Grade*2).Take(8).ToArray();
                        foreach(var neighbour in neighbours)Mood(neighbour,4);
                        Result(neighbours.Length>0,$"{neighbours.Length} neighbours visited the shaded courtyard.");
                    }
                    break;
                case 587:
                    if(V("duration")>0 || n.Leader?.Sequence!=A)Result(false,"Emergency powers resumed or the cabinet changed.");
                    else if(last){Set("fatigue",0);Legitimacy(4);Result(true,"Public hearings closed under ordinary law.");}
                    break;
                case 588:
                    if(!last)break;
                    var sample=sim.Trials(n).Where(ScienceWilling).Select(c=>c.Happiness).ToList();
                    bool accurate=sample.Count>0 && Math.Abs((int)sample.Average()-A)<=5;
                    if(accurate)Set("errors",Math.Max(0,V("errors")-1));
                    Result(accurate,accurate?"An independent sample confirmed the corrected figures.":"The sample no longer supports the published report.");
                    break;
                case 589:
                    if(Applicant(A) is not {} worker || V("time")>0)Result(false,"The regulated schedule resumed or the worker left.");
                    else if(last){Work(worker,-10);Set("resistance",Math.Max(0,V("resistance")-2));Result(true,"Flexible attendance relieved schedule pressure.");}
                    break;
                case 590:
                    if(Applicant(A) is not {LastTrade:not null} leader || Applicant(B) is not {LastTrade:not null} pupil || V("term")<2)
                        Result(false,"The occupational pairing or the remaining privilege was lost.");
                    else if(last){S.Add("term",-2);Work(leader,5);pupil.Experience=Math.Min(100,pupil.Experience+2+Grade);Result(true,"Two privilege days funded instruction.");}
                    break;
                case 591:
                    if(Site(A) is not {} house || house.Health<sim.MaxStructureHealth(house)-.01f || V("build")!=0 || V("tiers")!=B || V("debt")>0)
                        Result(false,"Damage or redevelopment invalidated the inspection.");
                    else if(last){Set("braced",A);Result(true,"The next tier may reuse the inspected supports.");}
                    break;
                case 592:
                    if(V("need")!=A || V("sales")!=V("pledgeEntry") || !Has((Resource)B,A))Result(false,"Sales or stock changes interrupted the demonstration.");
                    else if(last){Set("need",Math.Max(2,A-2));Set("pressure",Math.Max(0,V("pressure")-2));Result(true,"The revised order preserves the sales streak.");}
                    break;
                case 593:
                    if(Applicant(A) is not {Wealth:>=2} borrower || V("principal")!=0)Result(false,"The savings floor or debt-free period did not hold.");
                    else if(last){borrower.Wealth+=2;Result(true,"The former borrower received two gold for savings.");}
                    break;
                case 594:
                    if(Applicant(A)==null || Volunteer(B)==null || V("petitioner")!=0)Result(false,"The hearing lost a participant or a new appeal took precedence.");
                    else if(last){Back(PoliticalInterest.Labour,2);Result(true,$"The independent review documented {C} days of delay.",Math.Clamp(C,1,5));}
                    break;
                case 595:
                    if(Volunteer(A)==null || !Solvent || V("stage")!=0)Result(false,"Planning staff or the budget changed before inspection.");
                    else if(last){Set("buffer",1);Result(true,"A four-day window is available for each stage of the next plan.");}
                    break;
            }
        }
    }
}
