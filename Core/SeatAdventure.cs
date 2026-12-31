namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Never credit the treasury or a port here. The captured ship already owns
    // its cargo. The vote can split dry cargo across two actual holds at sea.
    private void DividePrize(Vessel raider, Vessel prize, Citizen[] sailors,int former=-1)
    {
        var n = State.Nations[raider.Nation];
        var s = n.Seat;
        if (s.Read("ship") != raider.Id || s.Read("charter") < Day) return;
        if (s.Read("captain")>0&&!sailors.Any(c=>c.Id==s.Read("captain")))return;
        float load = prize.Hold.Sum();
        if (load <= .001f) return;
        OpenManifest(n,raider,prize,former);
        float room = Math.Max(0, CargoLimit(raider)-raider.Hold.Sum());
        float moved = 0;
        if (s.Read("split") != 0)
        {
            for (int i=0; i<prize.Hold.Length && room>.001f; i++)
            {
                if ((Resource)i is Resource.Gold or Resource.Food || prize.Hold[i] <= .001f) continue;
                float share = Math.Min(room,prize.Hold[i]/3);
                prize.Hold[i] -= share;
                raider.Hold[i] += share;
                PrizeMovement(s,i,share,false);
                room -= share;
                moved += share;
            }
            if (moved>.001f)
                foreach (var c in sailors) c.Happiness = Math.Min(100,c.Happiness+4);
        }
        else s.Legitimacy = Math.Min(100,s.Legitimacy+2);
        s.Set("prizeShip",prize.Id);s.Set("prizeFlag",raider.Id);s.Set("prizeDay",Day);
        s.Add("prizes",1);
        s.Add("cargo", (int)Math.Round(load*100));
        s.Add("division", (int)Math.Round(moved*100));
        Minute(n,"Prize division",$"Ship #{prize.Id} retained {prize.Hold.Sum():0.##}. Ship #{raider.Id} took {moved:0.##}. Both holds still need unloading.",2);
        Policy(n.Id).UpdateLegislation(s);
    }

    private void PrizeAssembly(Nation n, SeatBoard board)
    {
        var s = n.Seat;
        bool active = s.Read("charter") >= Day;
        var ships = State.Vessels.Values.Where(v => v.Nation==n.Id && v.Kind==VesselKind.Warship && v.Health>0)
            .OrderByDescending(v => v.Id==s.Read("ship")).ThenBy(v=>v.Id).Take(6).ToArray();
        string charter = active ? $"Ship #{s.Read("ship")} · {(s.Read("split")==1?"One third to boarding ship":"Entire hold to prize crew")} · through day {s.Read("charter")}" :
            "No current charter. Commission a crew, then order its warship to intercept hostile traders.";
        board.Describe("Assembly of the crews",$"{charter}\n{s.Read("prizes")} laden prizes · {s.Read("cargo")/100f:0.##} captured · {s.Read("division")/100f:0.##} shared at sea.\n" +
            "A strict crew majority commissions eight days of prize division and enables boarding. Food stays aboard the prize. Unload both ships in Fleet. No shore credit until delivery.");
        board.Badge("A flotilla of prizes",s.Read("prizes")>=3 && s.Read("division")>0);
        if (active && !ships.Any(v=>v.Id==s.Read("ship"))) board.Warn("The commissioned ship was lost. Convene the crews again.");
        if (active && s.Read("commissionWins")==s.Read("prizes") && s.Read("charter")-Day < 2)
            board.Warn("The charter is nearing expiry without a laden prize. Recall or renew it.");
        board.Offer("recall","Recall prize authority","End the commission. Boarding remains under Fleet control.",0,
            active ? null : "No active commission.",active && !ships.Any(v=>v.Id==s.Read("ship")) ? 99 : 0,() =>
            {
                s.Set("charter",0);
                return "Ordinary fleet rules restored.";
            });
        PrizeAppeal(n,board);
        PirateOffices(n,board,ships);
        var candidate=Trials(n).FirstOrDefault(c=>c.Id!=n.Leader?.Citizen && c.Id!=s.Read("quartermaster"));
        var officer=Competitor(n,s.Read("quartermaster"));
        board.Offer("quartermaster","Appoint quartermaster",candidate==null?"Recruit another adult.":$"{candidate.Name} will organise the vote. Gain 5 support per sailor.",2,
            candidate==null?"No other resident is available.":null,officer==null?83:0,()=>
            {
                s.Set("quartermaster",candidate!.Id);
                return $"{candidate.Name} elected quartermaster.";
            });
        board.Offer("slipway","Fund a slipway","Gain 15% shipbuilding speed for six days. A shipyard still needs workers and materials.",5,
            s.Read("slipway")>0?"A grant is active.":null,ships.Length==0?65:0,()=>
            {
                s.Set("slipway",6);
                return "Shipwrights received a six-day grant.";
            });
        foreach (var ship in ships)
        {
            var sailors = LivingCrew(ship);
            int need = Rules.Vessels[VesselKind.CargoShip].Crew + Math.Max(1,(Rules.Vessels[ship.Kind].Crew+1)/2);
            bool opportunity=!n.Computer||!active&&PirateOpportunity(n,ship)!=null;
            foreach (bool split in new[] {true,false})
            {
                int yes = sailors.Count(c=> c.UnpaidServiceDays==0 && c.Happiness + (split ? 20 : s.Trust/4) + (officer!=null?5:0) +
                    (s.Read("charterPolicy")==1?6:0)+RandomInt(c.Id+Day,16) >= 62+s.Read("discontent")*3);
                int mandate = yes*2 > sailors.Length ? 1 : 0;
                board.Offer((split?"divide-":"return-")+ship.Id,$"Ship #{ship.Id} · "+(split?"Split the prize":"Return intact"),
                    $"{yes}/{sailors.Length} in favour. "+(split?"Move up to a third of dry cargo into spare warship space. Crew morale rises on a split." :
                    "All goods remain in the prize hold. Gain 2 legitimacy on capture."),0,
                    sailors.Length < need ? $"Requires {need} living crew." : active ? "Recall the existing charter first." : null,
                    mandate == 1 && opportunity ? split && ship.Hold.Sum()<CargoLimit(ship) ? 75 : 65 : 0,()=>
                    {
                        s.Set("ayes",yes);s.Set("assembly",sailors.Length);
                        if (mandate == 0)
                        {
                            s.Add("rejections",1);
                            s.Trust=Math.Max(0,s.Trust-2);
                            return $"Crew rejected the expedition by {sailors.Length-yes} votes to {yes}.";
                        }
                        ship.TakePrizes=true;
                        if(s.Read("command")!=ship.Id || !sailors.Any(c=>c.Id==s.Read("captain")))
                        {
                            s.Set("captain",sailors.First(c=>c.UnpaidServiceDays==0).Id);
                            s.Set("command",ship.Id);
                            s.Set("votes",yes);s.Set("voters",sailors.Length);
                        }
                        s.Set("charterPledge",s.Read("charterPolicy"));
                        s.Set("ship",ship.Id);
                        s.Set("commissionWins",s.Read("prizes"));
                        s.Set("split",split?1:0);
                        s.Set("charter",Day+7);
                        return $"Crew voted {yes}/{sailors.Length} for boarding under the agreed articles.";
                    });
            }
            board.Offer("pay-"+ship.Id,$"Pay ship #{ship.Id}","Pay one gold to each serving sailor and improve morale.",sailors.Length,
                sailors.Length==0 ? "No crew." : null,sailors.Any(c=>c.Happiness<40)?55:0,()=>
                {
                    foreach(var c in sailors) { c.Wealth+=1; c.Happiness=Math.Min(100,c.Happiness+8); }
                    return $"Paid {sailors.Length} sailors.";
                });
        }
    }

    private static readonly string[] PersonalClaims =
    [
        "Resolve three emergencies", "Reach 60 notoriety and contain opposition", "Reach 85 popularity with no scandal",
        "Predict three developments", "Prepare a designated successor with three lessons", "Fulfil three prophecies",
        "Delegate six successful days", "Learn three trades", "Publish records of three colonies"
    ];
    private static readonly string[] AntHouses = ["Amber Gallery", "Night Orchard", "Cloud Terrace"];
    private static readonly LeadershipSkill[] Lessons = [LeadershipSkill.Diplomacy, LeadershipSkill.Strategy, LeadershipSkill.Administration];

    private void Adventure(Nation n, SeatBoard board)
    {
        var s=n.Seat;
        if(s.Number==518) { PrizeAssembly(n,board); return; }
        var m=n.Ministry;
        var term=m.Current;
        var local=Trials(n);
        int head=n.Leader?.Citizen??0;
        var companion=local.FirstOrDefault(c=>c.Id!=head);
        string goal=PersonalClaims[s.Number-660];
        void Describe(string heading,string details,bool achieved)
        {
            string title=term==null ? "Vacant office" :
                $"{term.Title} {term.Name} · {term.Personality} · {term.Occupation} · in office since day {term.Day}";
            board.Describe(heading,$"{title}\n{details}\nLegacy goal · {goal}");
            board.Badge(goal,achieved);
        }
        switch(s.Number)
        {
            case 660:
            {
                int pending=s.Read("relief");
                string[] issues=["None","Hunger","Homelessness","Injury"];
                int matter=Math.Clamp(pending,0,3);
                Describe("The relief oath",$"{s.Census.Hungry} hungry · {s.Census.Unhoused} unhoused · {s.Read("rescues")} resolutions\n"+
                    (matter==0 ? "Sponsor three successful rescues. Choose an existing hardship and help the resident recover within three days." :
                    $"Case #{s.Read("case")} · {issues[matter]} · due day {s.Read("deadline")}"),s.Read("rescues")>=3);
                if (pending==0 && s.Census.Hungry+s.Census.Unhoused>0) board.Warn("Unresolved hardship threatens confidence.");
                for(int i=1;i<=3;i++)
                {
                    int issue=i;
                    var target=local.FirstOrDefault(c=>ReliefNeeded(c,issue));
                    board.Offer("aid-"+issue,issues[i]+" relief",target==null?"No matching case among the current representatives.":
                        $"{target.Name} · three days of "+(issue==1?"improved harvests. Deliver food.":issue==2?"faster housing. Find a home.":"faster recovery and immediate treatment."),
                        3,pending!=0 ? "Resolve the current case first." : target==null ? "No eligible case." : null,90-i,()=>
                        {
                            s.Set("relief",issue);
                            s.Set("case",target!.Id);
                            s.Set("deadline",Day+3);
                            if(issue==3)
                            {
                                var responder=ScienceFellow(n,s.Read("responder"));
                                bool assisted=responder!=null && responder.Id!=target.Id;
                                if(assisted){responder!.Fatigue=Math.Min(100,responder.Fatigue+12);s.Set("responder",0);}
                                target.Health=Math.Min(100,target.Health+(assisted?20:12));
                            }
                            return $"Sponsored {target.Name}. Review by day {Day+3}.";
                        });
                }
                board.Offer("reserve","Prepare relief fund","Pay for three days of faster recovery and gain two trust.",2,
                    pending!=0||s.Read("reserve")>=Day ? "Already mobilised." : null,s.Trust<50?45:0,()=>
                    {
                        s.Set("reserve",Day+2);
                        s.Trust=Math.Min(100,s.Trust+2);
                        return "Three days of improved recovery across the nation.";
                    });
                break;
            }
            case 661:
            {
                int notoriety=s.Read("infamy"), opposition=s.Read("opposition");
                var other=HasDiplomacy?State.Nations.Where(peer=>peer.Id!=n.Id&&peer.AbsorbedBy==null&&KnowsNation(n.Id,peer.Id))
                    .OrderByDescending(peer=>Attitude(peer.Id,n.Id).Grievance).FirstOrDefault():null;
                Describe("The masked court",$"Notoriety {notoriety}/100 · Opposition {opposition}/100 · Rival {other?.Name??companion?.Name??"the council"}\n"+
                    "Notoriety aids intimidation. Excess opposition depresses commerce.",notoriety>=60 && opposition<30);
                if(opposition>=60)board.Warn("The opposition is organising. Offer reparations.");
                board.Offer("unmask","Reveal the mask","Sacrifice 20 notoriety for three trust. Soften opposition by ten.",0,
                    notoriety < 20?"Earn at least 20 notoriety.":null,opposition>=65?80:0,()=>
                    {
                        s.Add("infamy",-20);s.Set("opposition",Math.Max(0,opposition-10));
                        s.Trust=Math.Min(100,s.Trust+3);
                        return "The court witnessed a public confession.";
                    });
                board.Offer("masque","Stage a public challenge","Gain 18 notoriety and 16 opposition. A known rival loses trust and gains fear.",2,
                    s.Read("peace")>Day?"The public truce remains in force.":notoriety>=100?"Notoriety is already at its limit.":null,opposition<45?85:10,()=>
                    {
                        s.Set("infamy",Math.Min(100,notoriety+18));
                        s.Set("opposition",Math.Min(100,opposition+16));
                        if(other!=null) ChangeRelation(other.Id,n.Id,-4,4,"A public challenge",5);
                        else if(term!=null && companion!=null)term.Rival=companion.Id;
                        return "The court took notice of the masked challenge.";
                    });
                board.Offer("apology","Fund reconciliation","Lose 7 notoriety. Cut opposition by 27 and repair relations.",4,
                    opposition==0?"There is no opposition.":null,opposition>=40?95:25,()=>
                    {
                        s.Set("infamy",Math.Max(0,notoriety-7));
                        s.Set("opposition",Math.Max(0,opposition-27));
                        if(other!=null) ChangeRelation(other.Id,n.Id,3,-4,"Public reconciliation",-2);
                        return "The campaign against the court lost support.";
                    });
                break;
            }
            case 662:
            {
                int fans=s.Read("popularity",40), scandal=s.Read("scandal");
                int credit=(term?.Successes??0)+s.Census.Adults;
                Describe("Public appearances",$"Popularity {fans}/100 · Controversy {scandal}/100 · Audience {s.Census.Adults} adults\n"+
                    "New residents and successful political decisions unlock celebrations. Avoid consecutive appearances.",fans>=85&&scandal==0);
                if(scandal>=45)board.Warn("Overexposure is hurting public confidence. Take a break.");
                board.Offer("appear","Tour the settlements","Gain 14 popularity. Appearing within two days adds 24 controversy.",2,null,scandal<25?70:0,()=>
                {
                    s.Set("popularity",Math.Min(100,fans+14));
                    if(Day-s.Read("appearance",-10)<=2)s.Set("scandal",Math.Min(100,scandal+24));
                    s.Set("appearance",Day);s.Set("host",companion?.Id??0);
                    if(companion!=null)companion.Happiness=Math.Min(100,companion.Happiness+4);
                    return $"Met {companion?.Name??"the public"} on tour.";
                });
                board.Offer("celebrate","Celebrate a milestone","Convert a new population or accomplishment record into 20 popularity.",1,
                    credit<=s.Read("credit")?"Exceed the previous record first.":null,95,()=>
                    {
                        s.Set("credit",credit);s.Set("popularity",Math.Min(100,fans+20));
                        return $"Celebrated {s.Census.Adults} adults and {term?.Successes??0} successes.";
                    });
                board.Offer("break","Step back","Remove 40 controversy and lose 5 popularity.",0,scandal==0?"No active controversy.":null,80,()=>
                {
                    s.Set("scandal",Math.Max(0,scandal-40));s.Set("popularity",Math.Max(0,fans-5));
                    return "The tour paused while the public recovered.";
                });
                break;
            }
            case 663:
            {
                int prediction=s.Read("forecast");
                string[] names=["None","Population rises","Treasury grows by five","All households fed"];
                Describe("Strategic map room",$"{s.Read("correct")} correct · {s.Read("misses")} missed\n"+
                    (prediction>0?$"{names[Math.Clamp(prediction,0,3)]} · check on day {s.Read("deadline")}":s.Read("committed")==1?"Public forecast pending. Failure costs six trust.":"Commit to one three-day forecast. Accurate plans aid research."),s.Read("correct")>=3);
                if(s.Read("streak")>=2)board.Warn("Two or more consecutive misses. Review the evidence.");
                for(int i=1;i<=3;i++)
                {
                    int plan=i;
                    board.Offer("forecast-"+plan,names[i],s.Read("committed")==1?"Four days. A public success earns eight trust. Failure costs six.":"Review in three days. Correct results build foresight. Misses cost two trust.",1,
                        prediction!=0?"Wait for the current forecast.":null,i==3&&n.MealCoverage>=.99f?90:i==2?75:55,()=>
                        {
                            s.Set("forecast",plan);s.Set("deadline",Day+3+s.Read("committed"));
                            s.Set("base",plan==1?s.Census.Adults:Math.Clamp((int)n.Treasury,0,1000000));
                            return $"Recorded prediction · {names[plan]}.";
                        });
                }
                board.Offer("review","Abandon forecast","Clear a failed strategy and reset the run of misses.",2,s.Read("committed")==1?"A public pledge must be honoured.":prediction==0 && s.Read("streak")==0?"Nothing to review.":null,
                    s.Read("streak")>=2?100:0,()=>{s.Set("forecast",0);s.Set("streak",0);return "Fresh briefing prepared.";});
                break;
            }
            case 664:
            {
                int study=s.Read("lessons");
                var pupil=Competitor(n,s.Read("pupil"));
                var mode=Policy(n.Id).Government.Succession;
                bool nominate=mode is SuccessionMode.Appointment or SuccessionMode.Hereditary;
                bool designated=pupil!=null&&pupil.Id!=head&&(nominate?m.CrownHeir:m.Deputy)==pupil.Id;
                // A personal challenge must be attainable during the mentor’s term.
                // Graduation still transfers skills and unlocks the legacy tradition.
                string legacy=s.Honours.Contains("Pass a trained skill to a successor")?" · Previous honour earned":"";
                Describe("School of successors",$"Apprentice {pupil?.Name??"vacant"} · {study}/3 lessons · {s.Read("graduates")} inheritances{legacy}\n"+
                    "Each lesson adds five points to a selected skill when the pupil takes office. Complete the course before retiring to qualify for a personal victory.",study>=3&&designated);
                if(pupil==null && study>0)board.Warn("The apprentice is unavailable. Designate another.");
                foreach(var c in local.Where(c=>c.Id!=head && c!=pupil).Take(3))
                    board.Offer("pupil-"+c.Id,$"Teach {c.Name}",$"Designate {(nominate?"heir":"deputy")}. Replacing a pupil clears their lessons.",1,null,
                        pupil==null?95:0,()=>
                        {
                            string? error=DesignateSuccessor(n.Id,c.Id,!nominate);
                            if(error!=null)return error;
                            s.Set("pupil",c.Id);s.Set("lessons",0);s.Set("practicum",0);
                            foreach(var k in Lessons)s.Set("lesson"+(int)k,0);
                            if(term!=null)term.Ally=c.Id;
                            return $"{c.Name} began their apprenticeship.";
                        });
                foreach(var skill in Lessons)
                    board.Offer("teach-"+(int)skill,"Teach "+skill,"Store five skill points for the successor. Supports current research.",2,
                        pupil==null?"Choose a pupil.":study>=3?"Course complete. Arrange succession in Leadership.":null,
                        70+(term?.Skills[(int)skill]??0)/10,()=>
                        {
                            s.Add("lesson"+(int)skill,5);s.Add("lessons",1);
                            return $"{pupil!.Name} studied {skill}.";
                        });
                if(nominate)board.Offer("handover","Retire in favour of pupil","Use the existing succession rules to transfer authority.",0,
                    study<3||pupil==null||m.CrownHeir!=pupil.Id?"Complete the designated heir’s course first.":
                    n.Leader?.SinceDay>=Day || m.LastElectionCall>0 && Day-m.LastElectionCall<4?"Allow the mandate to settle.":null,90,
                    ()=>RetireLeader(n.Id)??"The school petitions for a peaceful transfer.");
                break;
            }
            case 665:
            {
                int journey=s.Read("fulfilled"), verse=(RandomInt(n.Id*791+journey*41+s.Founded,3)+s.Read("reading"))%3;
                int road=s.Read("path"), threshold=verse+2;
                string[] visions=["A shelter for every wanderer","A table laid for the valley","The treasury of tomorrow"];
                Describe("The oracle",$"{visions[verse]} · {journey} fulfilled\n"+
                    (road==0?"Choose public service or sacrifice to interpret the vision.":$"Serve until day {s.Read("deadline")}."),journey>=3);
                if(s.Read("doubt")>=2)board.Warn("Two missed visions. A sacrifice restores faith.");
                board.Offer("reread","Seek another vision","Change the prophecy at the cost of two trust.",1,
                    road!=0?"A vision is active.":null,0,()=>
                    {
                        s.Set("reading",(s.Read("reading")+1)%3);
                        s.Trust=Math.Max(0,s.Trust-2);
                        return "The oracle has returned with another interpretation.";
                    });
                board.Offer("service","Interpret through service",verse switch
                {
                    0=>"House every adult within two days.",1=>"Keep meal coverage at 99% by the review in two days.",
                    _=>"Grow the treasury by four gold within two days."
                },0,road!=0?"A vision is active.":null,s.Read("doubt")<2?80:25,()=>
                {
                    s.Set("verse",verse);s.Set("path",1);s.Set("deadline",Day+2);
                    s.Set("base",Math.Clamp((int)n.Treasury,0,1000000));
                    return visions[verse];
                });
                board.Offer("sacrifice","Interpret through sacrifice","Give up treasury and three legitimacy to fulfil the vision immediately.",threshold*3,
                    s.Read("pledge")>0?"A public pledge requires service.":s.Legitimacy<10?"The office lacks authority.":null,70,()=>
                    {
                        s.Legitimacy-=3;s.Add("fulfilled",1);s.Set("doubt",0);s.Set("path",0);
                        return $"Sacrifice accepted · {visions[verse]}.";
                    });
                break;
            }
            case 666:
            {
                var chosen=m.Cabinet.Values.FirstOrDefault(v=>v.Citizen==s.Read("delegate"));
                int ambition=s.Read("ambition");
                Describe("The absent ruler",$"Delegated days {s.Read("days")} · Ambition {ambition}/100 · Authority {chosen?.Score??0}\n"+
                    "Competence improves construction. Disloyal ministers build ambition faster.",s.Read("days")>=6);
                if(ambition>=70)board.Warn("The deputy has amassed a rival court. Resume direct rule.");
                board.Offer("audit","Inspect accounts","Keep the deputy in office and reduce ambition by 25.",3,
                    ambition==0?"No rival following has formed.":null,ambition>=45?100:0,()=>
                    {
                        s.Set("ambition",Math.Max(0,ambition-25));
                        return "The deputy submitted the ministry accounts.";
                    });
                if(m.Cabinet.Count==0)
                {
                    var helper=local.FirstOrDefault(c=>AvailableMinister(n,c));
                    board.Offer("office","Appoint a minister","Invite an eligible resident to manage public affairs.",0,
                        helper==null||CabinetCapacity(n)<1?"No eligible cabinet candidate.":null,95,
                        ()=>AssignMinister(n.Id,Portfolio.GovernmentAffairs,helper!.Id)??$"Appointed {helper.Name}.");
                }
                foreach(var v in m.Cabinet.Values.DistinctBy(v=>v.Citizen))
                {
                    if(Competitor(n,v.Citizen) is not {} deputy)continue;
                    board.Offer("delegate-"+v.Citizen,"Entrust "+deputy.Name,$"Competence {v.Score} · Loyalty {v.Loyalty}. Delegate until recalled.",0,
                        chosen?.Citizen==v.Citizen?"Already serving.":null,chosen==null?30+v.Score:0,()=>
                        {
                            s.Set("formerDeputy",0);s.Set("delegate",v.Citizen);s.Set("competence",v.Score);return "Day-to-day administration delegated.";
                        });
                }
                board.Offer("recall","Resume personal rule","Remove the deputy and reduce ambition by 45.",0,
                    chosen==null && ambition==0?"No delegation.":null,ambition>=60?150:0,()=>
                    {
                        s.Set("formerDeputy",s.Read("delegate"));s.Set("delegate",0);s.Set("competence",0);s.Set("ambition",Math.Max(0,ambition-45));
                        return "Ministers return to their own portfolios.";
                    });
                break;
            }
            case 667:
            {
                int done=Enumerable.Range(0,3).Count(i=>s.Read("practice"+i)>=2);
                int observing=s.Read("shadow");
                Describe("Learning by doing",$"Trades mastered {done}/3 · Observe two days each in ordinary work, military service and household life.\n"+
                    $"Work {s.Read("practice0")} · Service {s.Read("practice1")} · Household {s.Read("practice2")}",done==3);
                if(observing!=0 && Competitor(n,observing)==null)board.Warn("The host has left. Arrange another visit.");
                for(int i=0;i<3;i++)
                {
                    int track=i;
                    var worker=track==2 ? local.FirstOrDefault(c=>c.Id!=head && c.Home>0)??companion :
                        local.FirstOrDefault(c=>c.Id!=head && SuitableHost(c,track));
                    string name=i switch {0=>"Workplace",1=>"Service",_=>"Household"};
                    string visit=track==2 && worker is { Home:0 } ?
                        $"Share a day of camp chores with {worker.Name}. Learn how a household manages without shelter." :
                        "Observe "+(worker?.Name??"an eligible resident")+" for one day. Gain practical experience.";
                    board.Offer("visit-"+i,name+" visit",visit,0,
                        worker==null?"No eligible host today.":s.Read("practice"+i)>=2?"Trade mastered.":null,65,()=>
                        {
                            s.Set("shadow",worker!.Id);s.Set("trade",track);return $"Shadowing {worker.Name}.";
                        });
                }
                break;
            }
            case 668: AntArchive(n,board,goal);break;
        }
        PersonalAppeal(n,board);
    }

    private static bool ReliefNeeded(Citizen c,int issue) => issue switch
    {
        1=>c.Hunger>=20||c.ShortMeals>0,2=>c.Home==0,3=>c.Health<85,_=>false
    };

    private static bool SuitableHost(Citizen c,int track) => track switch
    {
        0=>c.Workplace>0||c.Activity is Activity.Building or Activity.Gathering or Activity.Working,
        1=>c.ServiceDays>0||c.Unit!=null,2=>true,_=>false
    };

    private void AntArchive(Nation n,SeatBoard board,string goal)
    {
        var s=n.Seat;
        var record=new System.Text.StringBuilder();
        record.AppendLine($"{n.Leader?.Name} · Field notebook · {s.Read("papers")} publications");
        for(int i=0;i<AntHouses.Length;i++)
        {
            int house=i;
            string name=AntHouses[i];
            int population=s.Read("ants"+i), observations=s.Read("notes"+i);
            bool open=s.Read("founded"+i)>0, filed=s.Read("filed"+i)>0;
            if(open)record.AppendLine($"{name} · day {s.Read("founded"+i)} · {population} workers · {observations} observations"+(filed?" · published":""));
            if(open && Day-s.Read("visit"+i)>5)board.Warn($"{name} has been neglected. Inspect the habitat.");
            if(!open)
                board.Offer("colony-"+i,"Establish "+name,"Open a new exhibit in the national collection.",3,null,50-i,()=>
                {
                    s.Set("founded"+house,Day);s.Set("visit"+house,Day);s.Set("ants"+house,12+house*3);
                    return $"Catalogue {house+1} · {name} opened.";
                });
            else
            {
                board.Offer("observe-"+i,"Observe "+name,"Record a census and restore exhibit condition.",0,null,
                    Day-s.Read("visit"+i)>4?100:!filed?75-i:0,()=>
                    {
                        s.Add("notes"+house,1);s.Set("visit"+house,Day);s.Set("sample"+house,population);
                        return $"{name} · {population} workers · "+(house switch {0=>"A new gallery.",1=>"A night procession.",_=>"A bridge over the terraces."});
                    });
                board.Offer("publish-"+i,"Publish "+name,"Publish two observations for a permanent research gain.",2,
                    filed?"Already published.":observations<2?"Record two observations.":null,90,()=>
                    {
                        s.Add("papers",1);s.Set("filed"+house,Day);
                        return $"{name} entered the archive with {s.Read("sample"+house)} workers in the last census.";
                    });
            }
        }
        record.Append("Legacy goal · "+goal);
        board.Describe("The ant keeper",record.ToString());
        board.Badge(goal,s.Read("papers")>=3);
    }

    private void AdventureDay(Nation n)
    {
        var s=n.Seat;
        var m=n.Ministry;
        switch(s.Number)
        {
            case 518:
                PirateDay(n);
                if(s.Read("slipway")>0)s.Add("slipway",-1);
                if(s.Read("charter")==Day-1 && s.Read("ship")>0)
                {
                    bool laden=s.Read("commissionWins")<s.Read("prizes");
                    Minute(n,"Charter expired",laden?"The expedition completed its prize accounts.":"No captured cargo returned under these articles.",laden?2:-2);
                }
                break;
            case 660:
                if(s.Read("relief")>0)
                {
                    bool resolved=State.Citizens.TryGetValue(s.Read("case"),out var claimant) &&
                        claimant.Nation==n.Id && claimant.Health>0 && !ReliefNeeded(claimant,s.Read("relief"));
                    if(!resolved && Day<s.Read("deadline"))break;
                    if(resolved){s.Add("rescues",1);s.Set("recoveredCase",claimant!.Id);}
                    s.Set("relief",0);
                    Minute(n,"Emergency review",resolved?$"{claimant!.Name} recovered.":"The intervention failed.",resolved?6:-3);
                }
                if(s.Read("reserve")<Day && s.Read("reserve")>0)s.Set("reserve",0);
                break;
            case 661:
                if(Day-s.Acted>=4 && s.Read("infamy")>0)s.Add("infamy",-1);
                if(s.Read("opposition")>=60 && m.Current!=null)
                    m.Current.ForeignStanding=Math.Max(0,m.Current.ForeignStanding-2);
                break;
            case 662:
                if(Day-s.Read("appearance",s.Founded)>3)s.Set("popularity",Math.Max(0,s.Read("popularity",40)-4));
                if(Day-s.Acted>1)s.Set("scandal",Math.Max(0,s.Read("scandal")-3));
                if(m.Current!=null)m.Current.Standing=Math.Clamp(m.Current.Standing+
                    Math.Sign(s.Read("popularity",40)-s.Read("scandal")-50),0,100);
                break;
            case 663:
                if(s.Read("forecast")!=0 && Day>=s.Read("deadline"))
                {
                    bool correct=s.Read("forecast") switch
                    {
                        1=>s.Census.Adults>s.Read("base"),2=>n.Treasury>=s.Read("base")+5,_=>n.MealCoverage>=.99f
                    };
                    s.Add(correct?"correct":"misses",1);
                    s.Set("streak",correct?0:s.Read("streak")+1);
                    s.Set("forecast",0);
                    if(correct && m.Current is {} t)
                        t.Skills[(int)LeadershipSkill.Foresight]=Math.Min(100,t.Skills[(int)LeadershipSkill.Foresight]+3);
                    bool published=s.Read("committed")==1;
                    Minute(n,"Prediction",correct?"Forecast confirmed.":"Forecast missed.",published?(correct?8:-6):correct?3:-2);
                    s.Set("committed",0);
                }
                break;
            case 664:
                if(m.Current is {} heir && s.Read("pupil")==heir.Citizen)
                {
                    foreach(var skill in Lessons)
                        heir.Skills[(int)skill]=Math.Min(100,heir.Skills[(int)skill]+s.Read("lesson"+(int)skill));
                    if(s.Read("lessons")>0)s.Add("graduates",1);
                    Minute(n,"Succession",$"{heir.Name} inherited {s.Read("lessons")} lessons.");
                    s.Set("pupil",0);s.Set("lessons",0);
                }
                break;
            case 665:
                if(s.Read("path")>0 && Day>=s.Read("deadline"))
                {
                    bool kept=s.Read("verse") switch
                    {
                        0=>s.Census.Unhoused==0,1=>n.MealCoverage>=.99f,_=>n.Treasury>=s.Read("base")+4
                    };
                    s.Set("path",0);
                    if(kept){s.Add("fulfilled",1);s.Set("doubt",0);}
                    else s.Add("doubt",s.Read("pledge")==1?3:1);
                    s.Set("pledge",0);
                    Minute(n,"Prophecy",kept?"The promise was fulfilled.":"The promise was broken.",kept?5:-3);
                }
                break;
            case 666:
                if(s.Read("delegate")>0)
                {
                    var deputy=m.Cabinet.Values.FirstOrDefault(v=>v.Citizen==s.Read("delegate"));
                    if(deputy==null)
                    {
                        s.Set("delegate",0);s.Set("competence",0);
                        Minute(n,"Delegation","The delegate left office.",-1);
                        break;
                    }
                    int risk=Math.Max(3,(100-deputy.Loyalty)/6);
                    s.Set("ambition",Math.Min(100,s.Read("ambition")+risk));
                    s.Set("competence",deputy.Score);
                    if(deputy.Score>=30 && s.Read("ambition")<70)s.Add("days",1);
                }
                break;
            case 667:
                if(s.Read("shadow")>0)
                {
                    int trade=s.Read("trade");
                    var worker=Competitor(n,s.Read("shadow"));
                    bool taught=worker!=null && SuitableHost(worker,trade);
                    if(taught)
                    {
                        s.Set("tutor",worker!.Id);s.Add("practice"+trade,1);
                        if(m.Current is {} apprentice)
                        {
                            int skill=(int)(trade switch {0=>LeadershipSkill.Organisation,1=>LeadershipSkill.Command,_=>LeadershipSkill.Compassion});
                            apprentice.Skills[skill]=Math.Min(100,apprentice.Skills[skill]+4);
                            apprentice.Ally=worker!.Id;
                        }
                    }
                    s.Set("shadow",0);
                    Minute(n,"Field visit",taught?$"Learned from {worker!.Name}.":"The host was unavailable.",taught?1:0);
                }
                break;
            case 668:
                for(int i=0;i<AntHouses.Length;i++)
                    if(s.Read("founded"+i)>0)
                        s.Set("ants"+i,Math.Clamp(s.Read("ants"+i)+(Day-s.Read("visit"+i)>5?-2:1+RandomInt(Day*53+i,3)),1,180));
                break;
        }
    }
}

public sealed partial class NationPolicy
{
    internal static void AdventureEffects(SeatState s,Action<NationEffect,float> change)
    {
        switch(s.Number)
        {
            case 518:
                change(NationEffect.Sailing,.02f*Math.Min(4,s.Read("prizes")));
                if(s.Read("watch")>0)change(NationEffect.Sailing,.06f);
                if(s.Read("discontent")>=7)change(NationEffect.Sailing,-.1f);
                if(s.Read("slipway")>0)change(NationEffect.Shipbuilding,.15f);
                break;
            case 660:
                if(s.Read("reserve")>0)change(NationEffect.Recovery,.06f);
                if(s.Read("relief")>0)change(s.Read("relief") switch
                    {1=>NationEffect.Harvest,2=>NationEffect.Housebuilding,_=>NationEffect.Recovery},.2f);
                break;
            case 661:
                change(NationEffect.Influence,s.Read("infamy")*.0015f);
                change(NationEffect.Trade,-s.Read("opposition")*.002f);break;
            case 662:change(NationEffect.Trade,(s.Read("popularity",40)-40-s.Read("scandal"))*.002f);break;
            case 663:change(NationEffect.Research,.025f*Math.Min(5,s.Read("correct")));break;
            case 664:change(NationEffect.Research,.02f*Math.Min(5,s.Read("lessons")+s.Read("graduates")));break;
            case 665:change(NationEffect.Happiness,Math.Clamp(s.Read("fulfilled")*2-s.Read("doubt"),-5,6));break;
            case 666:
                change(NationEffect.Construction,s.Read("competence")*.0015f);
                change(NationEffect.TaxDiscontent,s.Read("ambition")*.001f);break;
            case 667:
                change(NationEffect.Construction,.03f*s.Read("practice0"));
                change(NationEffect.Training,.03f*s.Read("practice1"));
                change(NationEffect.Happiness,s.Read("practice2"));break;
            case 668:change(NationEffect.Research,.04f*s.Read("papers"));break;
        }
    }
}
