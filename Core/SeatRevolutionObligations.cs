namespace Sovereign.Core;

// A short, optional public obligation follows a real decision. A saved
// undertaking retains the original site and participants through every review.
internal static partial class SeatCivicObligation
{
    internal static void Validate(SeatState s)
    {
        int d=s.Read("pledgeDays"),a=s.Read("pledgeA"),b=s.Read("pledgeB"),c=s.Read("pledgeC");
        bool invalid=d==0?a!=0 || b!=0 || c!=0:
            d is <1 or >4 || s.Read("pledgeEntry")<=0 || a<=0 || b<0 || c<0 || (s.Number switch
            {
                551 or 554 or 561=>b==0,558=>b==0 || c==0 || c==a,562=>b==0 || c is <1 or >765,
                552=>b==0 || c is <1 or >3,
                553=>a>100 || b!=0,
                555=>a is not (101 or 113 or 141 or 151) || b is <1 or >255,
                556=>b==0 || c==0 || b==c,
                557=>b==0 || c is not (1 or 2),
                559=>a>3 || b is <1 or >3 || c is <3 or >5,
                560=>a>WorldSettings.MaximumNations || b==0,
                563=>b==0 || a==b || c>3,
                564=>b==0 || c>4,
                565=>a>=b || b>8,
                566=>a is not (60 or 70 or 75),
                567 or 570=>b==0 || b==a || s.Number==570 && c==0,
                568=>b is <1 or >WorldSettings.MaximumNations || c==0,
                569 or 574 or 579=>b==0 || b==a,
                571=>a is not (60 or 72 or 84) || b==0 || c>100,
                572=>a>900000,
                573=>b==0 || c>2,
                575=>b is <1 or >WorldSettings.MaximumNations || c>1,
                576=>b==0 || c is <1 or >44,
                577=>b==0 || c==0 || a==c,
                580=>b==0 || a==b || c is <1 or >WorldSettings.MaximumNations,
                581=>a>2 || b==0,582=>b is <1 or >3,
                583=>b==0 || a==b || c==0,584=>a>2,585 or 590 or 594=>b==0 || a==b,
                586=>b==0,588=>a>100,591=>b is <1 or >3,592=>a is <3 or >12 || b!=(int)Resource.Wood && b!=(int)Resource.Stone,
                _=>false
            });
        if(invalid || s.Read("pledgeEntry")<0 || s.Read("pledgeKept")<0 || s.Read("pledgeBroken")<0 ||
           s.Number==554 && s.Read("readiness")>12 || s.Number==557 && s.Read("control")>10)
            throw new InvalidDataException($"Invalid public obligation for #{s.Number}.");
    }
}

public sealed partial class Simulation
{
    private sealed partial class CivicObligation(Simulation sim,Nation n,SeatBoard? board)
    {
        SeatState S=>n.Seat;
        int V(string k)=>S.Read(k);
        void Set(string k,int v)=>S.Set(k,v);
        int A=>V("pledgeA");
        int B=>V("pledgeB");
        int C=>V("pledgeC");
        int Grade=>S.Number<=565?sim.MandateEra(n):sim.ScienceGrade(n);
        bool Meals=>n.MealCoverage>=.95f;
        bool Solvent=>n.Treasury>=S.Reserve;
        Citizen? Volunteer(int id)=>sim.CareVolunteer(n,id);
        IEnumerable<Citizen> Volunteers()=>sim.Trials(n).Where(c=>Volunteer(c.Id)!=null);
        Building? Site(int id)=>sim.InstitutionSite(n,id) is {} site && site.Design?.Paused!=true?site:null;
        Settlement? District(int id)=>sim.CollectiveTown(n,id);
        bool Food(int qty)=>Meals && n.Amount(Resource.Food)-qty>=Math.Max(sim.LockedReserve(n.Id),sim.Rules.Meal*4*Math.Max(1,S.Census.Adults)) && Has(Resource.Food,qty);
        bool Has(Resource item,int qty)=>sim.CanPayNearby(n.Id,new(){[item]=qty},n.Capital);
        void Pay(Resource item,int qty)=>sim.SpendNear(n.Id,item,qty,n.Capital);
        static void Mood(Citizen person,int change)=>person.Happiness=Math.Clamp(person.Happiness+change,0,100);
        static void Work(Citizen person,int change)=>person.Fatigue=Math.Clamp(person.Fatigue+change,0,100);
        void Back(PoliticalInterest side,int change)=>MandateRelation(S,(int)side,change);
        void Legitimacy(int by)=>S.Legitimacy=Math.Clamp(S.Legitimacy+by,0,100);
        bool Contact(int id)=>sim.ValidParties(n.Id,id) && sim.State.Nations[id].AbsorbedBy==null && sim.KnowsNation(n.Id,id) &&
            (!sim.HasDiplomacy || sim.KnowsNation(id,n.Id) && !sim.MayFight(n.Id,id));
        bool Last()
        {
            S.Add("pledgeDays",-1);
            return V("pledgeDays")==0;
        }
        void Offer(string id,string name,string note,int gold,int ai,bool ok,string need,int entry,int a,int b=0,int c=0,
            int days=2,Action? pay=null,string[]? avoid=null)
        {
            bool active=V("pledgeDays")>0;
            bool used=entry==V("pledgeEntry");
            string status=active?$"{V("pledgeDays")} days left":entry<=0 || !ok?"awaiting conditions":used?"already considered":"ready";
            board!.Describe(board.Title,board.Briefing+$"\n{name} · {status} · kept {V("pledgeKept")} · missed {V("pledgeBroken")}");
            if(active && avoid!=null)
                for(int i=0;i<board.Choices.Count;i++)
                {
                    var choice=board.Choices[i];
                    if(choice.Priority>0 && Array.Exists(avoid,key=>key.EndsWith('*')?choice.Id.StartsWith(key[..^1],StringComparison.Ordinal):key==choice.Id))
                        board.Choices[i]=choice with {Priority=0};
                }
            string detail=$"{days} daily reviews. {note}";
            board.Offer(id,name,active?S.Log.LastOrDefault(l=>l.Subject==name)?.Text??detail:detail,gold,
                active?"This obligation is already underway.":entry<=0 || !ok?need:used?"That opportunity was already used.":null,ai,()=>
                {
                    pay?.Invoke();Set("pledgeDays",days);Set("pledgeEntry",entry);Set("pledgeA",a);Set("pledgeB",b);Set("pledgeC",c);
                    return detail;
                });
        }
        void Result(bool success,string detail,int trust=2)
        {
            Set("pledgeDays",0);Set("pledgeA",0);Set("pledgeB",0);Set("pledgeC",0);
            S.Add(success?"pledgeKept":"pledgeBroken",1);
            if(S.Number<=565)Set("stress",Math.Clamp(V("stress")+(success?-2:2),0,12));
            sim.Minute(n,success?"Public obligation kept":"Public obligation missed",detail,success?trust:-2);
        }

        int Reps(int mask)=>Enumerable.Range(0,8).Count(i=>(mask&(1<<i))!=0 && S.Census.Members[i]>0);
        int Delegates()=>Enumerable.Range(0,V("members")).Count(i=>Volunteer(V("delegate"+i))!=null);
        bool Recognition(int other)=>Contact(other) && (!sim.HasDiplomacy || sim.Attitude(other,n.Id).Trust>=8 || sim.Agreements(n.Id,other).Any());
        internal void Revolution()
        {
            if(board==null)
            {
                if(S.Number==554 && V("readiness")>0)S.Add("readiness",-1);
                if(V("pledgeDays")>0)ReviewMovement(Last());
                return;
            }
            bool free=V("due")==0;
            switch(S.Number)
            {
                case 551:
                    var home=District(V("home"));
                    Offer("household","Help a displaced family","Commit two surplus food. Retain the recognised homeland, its original seat and residents. Improve district loyalty and household morale.",1,16,
                        home is {Residents:>0} && Site(home.AnchorBuilding)!=null && Food(2),"Win recognition and retain an inhabited homeland with spare food.",
                        V("homelands"),home?.Id??0,home?.AnchorBuilding??0,pay:()=>Pay(Resource.Food,2));
                    break;
                case 552:
                    Offer("certify","Certify the election roll","Keep the elected leader, registrar and voting procedure in office. The registrar receives two gold and publishes the count.",2,16,
                        free && n.Leader!=null && Volunteer(V("chair"))!=null && V("method")>0 && (int)n.Ministry.Voting==V("method"),
                        "Restore the representative assembly by election.",V("elections"),V("chair"),n.Leader?.Sequence??0,V("method"),avoid:["assembly"]);
                    break;
                case 553:
                    Offer("pledge","Honour the service guarantees","Dedicate ten remaining enthusiasm and two surplus food to the guarantees. Reliable meals turn this into Labour support before a separate charter choice.",1,15,
                        free && V("guarantees")==2 && V("energy")>=10 && Food(2),"Seal a charter and retain enthusiasm and surplus food.",
                        V("charters"),V("energy"),pay:()=>{Pay(Resource.Food,2);S.Add("energy",-10);});
                    break;
                case 554:
                    var relief=Volunteers().FirstOrDefault();
                    Offer("readiness","Prepare a civilian relief depot","Use a timber to keep a relief organiser ready. Complete preparation before the next commitment to save one food on supplies within twelve days. No occupation is required.",1,13,
                        V("relief")==1 && V("supplied")==0 && V("readiness")==0 && relief!=null && Has(Resource.Wood,1) && Meals,
                        "Register the team with a volunteer and spare timber before supplying a district.",V("liberations")+1,relief?.Id??0,V("relief"),pay:()=>Pay(Resource.Wood,1),avoid:["supply"]);
                    break;
                case 555:
                    Offer("impact","Audit the enacted reform","Retain the statute and at least one consulted constituency. Improve standing only among represented caucuses that took part.",2,17,
                        free && S.Statutes.ContainsKey(V("bill")) && Reps(V("heard"))>0,"Adopt a law after consulting a represented caucus.",
                        V("reforms"),V("bill"),V("heard"));
                    break;
                case 556:
                    Offer("rotationplan","Test the shared planting plan","Keep both stewards and the farm available. Produce two food per day to restore soil and reduce both stewards’ fatigue.",1,15,
                        free && Site(V("field"))!=null && Volunteer(V("steward"))!=null && Volunteer(V("deputy"))!=null && n.Production[(int)Resource.Food]>=2,
                        "Finish the rota with both stewards and two daily food.",V("rotations"),V("field"),V("steward"),V("deputy"));
                    break;
                case 557:
                    Offer("shopfloor","Extend the workforce mandate","Keep the elected speaker employed and supplied. Extend worker control by two days. Safety relieves ten fatigue. Production trades six fatigue for experience.",1,17,
                        V("control")>=3 && Volunteer(V("speaker"))?.Workplace==V("works") && Meals,"Transfer control and retain three working days.",
                        V("transfers"),V("speaker"),V("works"),V("policy"));
                    break;
                case 558:
                    var pupil=Volunteers().Where(c=>c.Id!=V("student")).MinBy(c=>c.Age);
                    Offer("peerclass","Fund peer tuition",$"Retain the campus and senate representative to teach {pupil?.PersonalName}. Pay the pupil two gold to attend. Universities offer more experience.",2,16,
                        free && Site(V("school"))!=null && Volunteer(V("student"))!=null && pupil!=null,"Complete an education term with a willing student and a campus.",
                        V("terms"),V("student"),V("school"),pupil?.Id??0);
                    break;
                case 559:
                    Offer("reading","Hold a constitutional reading","Keep two-thirds of the appointed delegates and the ratified ballot rule. Earn support for the chosen charter without transferring office.",1,16,
                        free && V("members")>=3 && Delegates()*3>=V("members")*2 && (int)n.Ministry.Voting==V("vote"),
                        "Ratify a draft and retain two-thirds of the delegates.",V("drafts"),V("draft"),V("vote"),V("members"));
                    break;
                case 560:
                    var seat=sim.CourtSeat(n);
                    Offer("embassy","Confirm the recognition mission","Maintain the original civil seat, its reserve and the peaceful witness. Gain legitimacy and, with diplomacy, mutual trust.",2,17,
                        free && seat!=null && Recognition(V("partner")-1) && Solvent && Meals,"Complete a recognition mission with continuing support.",
                        V("recognitions"),V("partner"),seat?.Id??0,days:3);
                    break;
                case 561:
                    Offer("handover","Oversee the incoming cabinet","Keep the scheduled successor in office and maintain meals and reserves for the new administration. Earn legitimacy.",1,17,
                        free && n.Leader?.Citizen==V("successor") && Solvent && Meals,"Complete an approved handover and retain the successor.",
                        V("handoffs"),V("successor"),n.Leader?.Sequence??0,days:3);
                    break;
                case 562:
                    Offer("deposition","Archive the witness testimony","Spend a timber to preserve the endorsed restoration model with the surviving archive and witness. Earn Scholarship support and a historical record.",1,16,
                        free && Has(Resource.Wood,1) && Site(V("archive"))!=null && Volunteer(V("witness"))!=null,
                        "Endorse a restoration and retain its archive and witness.",V("restorations"),V("archive"),V("witness"),V("former"),pay:()=>Pay(Resource.Wood,1));
                    break;
                case 563:
                    Offer("report","Publish an independent grant report","Retain both signatories and the original grant receipts. A full account earns legitimacy. Shortfalls trigger stronger public oversight. The hearing remains the only repayment.",1,16,
                        free && V("paid")==3 && Volunteer(V("auditor"))!=null && Volunteer(V("agent"))!=null,
                        "Resolve a grant hearing with the auditor and contractor.",V("cases"),V("auditor"),V("agent"),V("receipts"),avoid:["audit"]);
                    break;
                case 564:
                    Offer("matching","Match a local priority","Keep the same governor, district priority and local authority. A two-gold administrative grant goes to the governor for local planning.",2,16,
                        free && District(V("previous"))?.Governor?.Citizen==V("governor") && Volunteer(V("governor"))!=null,
                        "Finish a devolved term with the elected governor.",V("councils"),V("previous"),V("governor"),V("priority"));
                    break;
                case 565:
                    Offer("truce","Monitor the signed accord","Both constituencies need representation, meals and non-negative standing. The less supported side gains four standing and the other gains two.",2,16,
                        free && V("left")>0 && V("right")>0 && V("heard")==3 && Meals,"Reach a signed settlement with both parties present.",
                        V("accords"),V("left"),V("right"),days:3);
                    break;
            }
        }
        void ReviewMovement(bool last)
        {
            switch(S.Number)
            {
                case 551:
                    if(District(A) is not {Residents:>0} town || town.AnchorBuilding!=B || Site(B)==null || !Meals)
                        Result(false,"The recognised seat lost its residents, meals or anchor.");
                    else if(last)
                    {
                        MandateLoyalty(town,4);
                        foreach(var person in sim.CareNeighbours(n,town.Center,24+Grade*4).Where(c=>sim.AtHomeIn(c,town)).Take(4))Mood(person,4);
                        Result(true,"Households settled under the permanent council.");
                    }
                    break;
                case 552:
                    if(Volunteer(A) is not {} registrar || n.Leader?.Sequence!=B || (int)n.Ministry.Voting!=C || S.Census.Adults<3)
                        Result(false,"The register could no longer certify the same election.");
                    else if(last)
                    {
                        registrar.Wealth+=2;Legitimacy(3);
                        if(V("pledgeKept")<20)sim.Record(HistoricalEventKind.Community,n.Id,A,"Certified election roll",n.Capital,$"{registrar.PersonalName} verified the {(SeatVote)C} ballot.");
                        Result(true,"The registrar received two gold on certification.");
                    }
                    break;
                case 553:
                    if(!Meals || V("guarantees")<2)Result(false,"The new charter missed its household guarantee.");
                    else if(last){Back(PoliticalInterest.Labour,Math.Clamp(A/8,3,8));Result(true,"Public guarantees survived the transition debate.",4);}
                    break;
                case 554:
                    if(Volunteer(A)==null || V("supplied")>0 || !Meals)Result(false,"The team dispersed or provisions were already dispatched.");
                    else if(last){Set("readiness",12);Result(true,"Civilian stores are ready for twelve days. The next supply commitment needs two food.");}
                    break;
                case 555:
                    if(!S.Statutes.ContainsKey(A) || Reps(B)==0)Result(false,"The law or the consulted constituency disappeared.");
                    else if(last)
                    {
                        for(int i=0;i<8;i++)if((B&(1<<i))!=0 && S.Census.Members[i]>0)MandateRelation(S,i,2);
                        Legitimacy(Reps(B));Result(true,$"{Reps(B)} represented caucuses checked the adopted law.");
                    }
                    break;
                case 556:
                    if(Site(A) is not {} field || Volunteer(B) is not {} first || Volunteer(C) is not {} second || n.Production[(int)Resource.Food]<2)
                        Result(false,"The farm or national food output could no longer sustain the shared plan.");
                    else if(last)
                    {
                        if(sim.HasFood && sim.Food.Fields.TryGetValue(field.Id,out var plot) && plot.Nation==n.Id)plot.Soil=Math.Min(1,plot.Soil+.05f);
                        Work(first,-10);Work(second,-10);Back(PoliticalInterest.Labour,2);Result(true,"Both stewards earned rest after the productive rota.");
                    }
                    break;
                case 557:
                    if(Site(B)==null || Volunteer(A) is not {} worker || worker.Workplace!=B || V("control")==0 || !Meals)
                        Result(false,"The elected control arrangement lapsed.");
                    else if(last)
                    {
                        Set("control",Math.Min(10,V("control")+2));Work(worker,C==1?6:-10);
                        if(C==1)worker.Experience=Math.Min(100,worker.Experience+1);
                        Result(true,"The existing workforce policy received two more days.");
                    }
                    break;
                case 558:
                    if(Volunteer(A) is not {} teacher || Volunteer(C) is not {} pupil || Site(B) is not {} campus || !Meals)
                        Result(false,"The peer class lost a participant, campus or reliable meals.");
                    else if(last)
                    {
                        pupil.Wealth+=2;pupil.Experience=Math.Min(100,pupil.Experience+(campus.Kind==BuildingKind.University?3:2));
                        Work(teacher,5);Result(true,"The pupil completed the course and received the stipend.");
                    }
                    break;
                case 559:
                    if((int)n.Ministry.Voting!=B || Delegates()*3<C*2)Result(false,"The electoral clause changed or the convention lost its quorum.");
                    else if(last)
                    {
                        Back(A switch{1=>PoliticalInterest.Labour,2=>PoliticalInterest.Regional,_=>PoliticalInterest.Property},5);
                        Legitimacy(3);Result(true,"Delegates reaffirmed the draft. Constitutional transfer remains voluntary.");
                    }
                    break;
                case 560:
                    if(!Recognition(A-1) || !Meals || !Solvent || S.Census.Adults<3 || n.SeatLostDay!=0 || Site(B)==null)
                        Result(false,"The witness withdrew support or the civil seat could not meet its obligations.");
                    else if(last)
                    {
                        if(sim.HasDiplomacy)
                        {
                            sim.ChangeRelation(A-1,n.Id,2,0,"Civic mission confirmed");
                            sim.ChangeRelation(n.Id,A-1,2,0,"Civic mission confirmed");
                        }
                        Legitimacy(3);Result(true,"The original witness confirmed the independent services.");
                    }
                    break;
                case 561:
                    if(n.Leader?.Citizen!=A || n.Leader?.Sequence!=B || !Solvent || !Meals)
                        Result(false,"A cabinet change or shortages interrupted the handover.");
                    else if(last){Legitimacy(4);Result(true,"The incoming government maintained services for three days.",3);}
                    break;
                case 562:
                    if(Site(A) is not {} archive || Volunteer(B) is not {} witness || V("former")!=C)
                        Result(false,"The historical claim lost its witness or archive.");
                    else if(last)
                    {
                        if(V("pledgeKept")<20)sim.Record(HistoricalEventKind.Community,n.Id,B,"Restoration testimony",archive.Position,$"{witness.PersonalName} endorsed charter #{C}.");
                        Back(PoliticalInterest.Scholarship,4);Result(true,"Testimony preserved. The transfer still requires approval.");
                    }
                    break;
                case 563:
                    if(Volunteer(A)==null || Volunteer(B)==null || V("receipts")!=C || V("due")!=0)
                        Result(false,"A signatory withdrew or the panel opened another account.");
                    else if(last)
                    {
                        if(C==3)Legitimacy(4);else Back(PoliticalInterest.Property,2*(3-C));
                        Result(true,$"The report documents {C} of three expenses. The grant was settled at the hearing.");
                    }
                    break;
                case 564:
                    if(District(A) is not {} host || host.Governor?.Citizen!=B || Volunteer(B) is not {} official || (int)host.Priority!=C)
                        Result(false,"The governor or district mandate changed.");
                    else if(last){official.Wealth+=2;MandateLoyalty(host,4);Back(PoliticalInterest.Regional,3);Result(true,"The local priority survived the matching grant.");}
                    break;
                case 565:
                    int x=A-1,y=B-1;
                    if(S.Census.Members[x]==0 || S.Census.Members[y]==0 || S.Relations[x]<0 || S.Relations[y]<0 || !Meals)
                        Result(false,"The accord lost its majority, provisions or caucus representation.");
                    else if(last)
                    {
                        bool left=S.Relations[x]<=S.Relations[y];
                        MandateRelation(S,x,left?4:2);MandateRelation(S,y,left?2:4);Result(true,"Both signatories kept the agreement.");
                    }
                    break;
            }
        }
    }
}
