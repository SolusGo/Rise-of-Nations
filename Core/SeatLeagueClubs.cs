namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class LeagueOffice
    {
        void Boxing()
        {
            int slot=V("corner"),level=V("level"),division=V("division"+slot);
            string[] classes=["Unclassified","Lightweight","Middleweight","Heavyweight"];
            string[] cards=["No booking","Local exhibition","Regional eliminator","National title","International title"];
            string[] rivals=["South Quay","The Bluffs","Westgate","Granite Square","Lantern Hill","East River"];
            var fighter=Member(slot);
            int wins=V("record"+slot),rest=V("rest"+slot);
            if(Review)
            {
                for(int i=0;i<3;i++)if(V("rest"+i)>0)Add("rest"+i,-1);
                if(level==0)return;
                if(fighter==null || V("window")==1)
                {
                    Set("level",0);Set("risk",1);Set("window",0);
                    sim.Minute(n,"Bout cancelled","The agreement expired or the fighter withdrew. Reopen the gym after review.",-2);
                }
                else Add("window",-1);
                return;
            }
            string roster=string.Join("\n",Enumerable.Range(0,3).Where(i=>Member(i)!=null).Select(i=>
                $"{(i==slot?"Selected · ":"")}{Member(i)!.PersonalName} · {classes[V("division"+i)]} · {V("record"+i)} wins · Footwork {V("footwork"+i)} · Defence {V("guard"+i)} · Exertion {Load(i)}% · Recovery {V("rest"+i)}"));
            Show("The boxing matchmaker",$"{roster}\nOffer · {cards[level]} · {(level==0?"No opponent":rivals[V("rival")])} · Rounds {V("rounds")} · Window {V("window")} days · Prestige {V("prestige")}\n"+
                "Each boxer stays in their own weight division. Negotiate the opponent and distance, train between bouts and respect mandatory recovery. A cancelled booking triggers review.",
                "Win an international title",V("world")>0,V("risk")>0?"A booking collapsed. Resolve the dispute before signing again.":null);
            Found("camp","Open a boxing camp","Invite up to three adult fighters. Each keeps an individual record and division.",4,3);
            Recruit("fighter",3,level>0);
            for(int i=0;i<3;i++)
            {
                int index=i;var other=Member(index);if(other==null || index==slot)continue;
                Offer("corner-"+i,$"Select {other.PersonalName}",$"Match in the {classes[V("division"+index)]} division. Existing recovery periods continue.",0,
                    level>0?"Resolve the signed bout first.":null,(fighter==null || rest>0) && V("rest"+index)==0?82:0,()=>
                {Set("corner",index);return $"{other.PersonalName} entered the corner.";});
            }
            foreach(string skill in new[]{"footwork","guard"})
            {
                int stat=V(skill+slot);
                Offer(skill,skill=="guard"?"Drill defence":"Drill footwork","Add four skill and 17 exertion. Defence helps over a longer contest. Footwork helps the opening round.",1,
                    fighter==null || rest>0 || Load(slot)>55 || stat>=20?"Select a rested fighter below 20 skill.":null,level==0 && stat<8?78:0,()=>
                {Set(skill+slot,Math.Min(20,stat+4));Fatigue(slot,17);return $"{fighter!.PersonalName} trained {skill}.";});
            }
            for(int i=1;i<=4;i++)
            {
                int tier=i,required=(tier-1)*2;
                Offer("book-"+tier,$"Negotiate · {cards[tier]}",$"Need {required} individual wins. The opponent competes at the same weight. Default distance three rounds.",tier,
                    V("risk")>0 || level>0 || fighter==null || rest>0 || wins<required?"Check eligibility, recovery and existing agreements.":null,63+tier,()=>
                {
                    Set("level",tier);Set("rival",Dice(81+tier+division,rivals.Length));Set("rounds",3);Set("window",5+Grade);
                    return $"{fighter!.PersonalName} signed a {classes[division]} bout against {rivals[V("rival")]}.";
                });
            }
            Offer("terms","Renegotiate the distance","Alternate between three and five rounds. Longer bouts reward defence and prestige but need more recovery.",1,
                level==0 || V("window")<=1?"Need a live booking and time to renegotiate.":null,0,()=>
            {Set("rounds",8-V("rounds"));return $"The opponent agreed to {V("rounds")} rounds.";});
            Offer("bout","Hold the scheduled bout","Judges score each round. A majority wins. Both outcomes impose recovery and exertion.",0,
                level==0 || fighter==null || rest>0 || Load(slot)>=65?"Need a signed bout and a recovered fighter.":null,96,()=>
            {
                int rounds=V("rounds"),score=0;
                for(int r=0;r<rounds;r++)
                {
                    int self=Ability(slot,division)+Dice(r,26)+(r==0?V("footwork"+slot):V("guard"+slot))+V("footwork"+slot)/2;
                    int rival=32+level*8+Dice(11+r,26);
                    if(self>rival)score++;
                }
                bool win=score>rounds/2;
                if(win){Add("record"+slot);Add("prestige",level+(rounds>3?2:0));if(level==4)Add("world");}
                Set("rest"+slot,rounds==5?4:3);Fatigue(slot,rounds*10);Train(slot,1);
                Set("level",0);Set("window",0);Set("rounds",0);
                string result=$"{classes[division]} · {fighter!.PersonalName} against {rivals[V("rival")]} · {score}–{rounds-score} rounds.";
                Result(win,result);return result;
            });
            Offer("recover","Rest the selected boxer","Remove up to 45 exertion. Mandatory time off still applies.",0,
                fighter==null || Load(slot)==0?"Choose a tired fighter.":null,Load(slot)>=50?89:0,()=>
            {Fatigue(slot,-Math.Min(45,Load(slot)));return "Recovery day recorded.";});
            Offer("review","Review a missed agreement","Clear the dispute. The fighter keeps their record and recovery period.",1,
                V("risk")==0?"No dispute.":null,99,()=>{Set("risk",0);return "The gym may negotiate again.";});
        }

        bool GuestNation(int other)=>sim.HasDiplomacy && (uint)other<sim.State.Nations.Count && sim.ValidParties(n.Id,other) &&
            sim.KnowsNation(n.Id,other) && sim.KnowsNation(other,n.Id) && !sim.MayFight(n.Id,other) &&
            (sim.LiveTreaties(n.Id,other,TreatyKind.ResearchPact).Any() || sim.LiveTreaties(n.Id,other,TreatyKind.DefensiveAlliance).Any());
        Citizen? GuestPlayer()
        {
            int partner=V("guestClub")-1;
            return V("loan")>0 && GuestNation(partner) && sim.CareVolunteer(sim.State.Nations[partner],V("guest")) is {Age:>=18} guest &&
                sim.CanSeeCitizen(n.Id,guest)?guest:null;
        }

        void Football()
        {
            int fans=V("fans",55),tactic=V("tactic"),budget=V("budget");
            var prospect=Member(4);var guest=GuestPlayer();
            bool second=V("leg")==1;
            int booked=V("drawn")-1;
            void EndTie(){Set("leg",0);Set("drawn",0);Set("legDue",0);Set("homeGoals",0);Set("awayGoals",0);}
            string[] tactics=["Possession","High press","Counterattack"];
            if(Review)
            {
                if(second && (sim.Day>V("legDue")||!GuestNation(booked)))
                {
                    EndTie();Add("abandoned");sim.Minute(n,"Cup tie closed","The return date passed or the partner agreement ended.",-1);
                }
                if(V("loan")>0)
                {
                    Add("loan",-1);
                    if(guest==null || V("loan")==0){Set("loan",0);Set("guest",0);Set("guestClub",0);sim.Minute(n,"Loan ended","The guest registration expired. Club finances are settled.");}
                }
                if(prospect!=null && V("credit")<6 && Load(4)<50)
                {Add("credit",Grade>=3?2:1);Set("credit",Math.Min(6,V("credit")));Train(4,2);Fatigue(4,8);}
                if(V("match")>0 && sim.Day>V("match")+7 && fans>25)
                    Set("fans",fans-1);
                return;
            }
            var partners=sim.State.Nations.Where(x=>x.Id!=n.Id && GuestNation(x.Id)).Take(4).ToArray();
            var partner=second?sim.State.Nations.FirstOrDefault(x=>x.Id==booked&&GuestNation(x.Id)):
                partners.Length==0?null:partners[V("ties")%partners.Length];
            bool lean=n.Treasury<S.Reserve+12 || n.MissedPay is {Count:>0};
            string cupLine=second?$"Return leg · {partner?.Name??"unavailable"} · aggregate {V("homeGoals")}–{V("awayGoals")} · due {new CampaignDate(V("legDue"))}.":
                $"Two-leg cup · {partner?.Name??"awaiting a treaty partner"} · ties {V("ties")} · missed returns {V("abandoned")}.";
            var transfer=Candidates().OrderBy(c=>c.Age).FirstOrDefault();
            var youth=Candidates().Where(c=>c.Age<=25 && !Enumerable.Range(0,8).Any(i=>V("alumnus"+i)==c.Id))
                .OrderBy(c=>c.Age).ThenBy(c=>c.Id).FirstOrDefault();
            var signing=partners.SelectMany(x=>sim.Trials(x)).FirstOrDefault(c=>c.Age>=18 && sim.CareVolunteer(sim.State.Nations[c.Nation],c.Id)!=null &&
                sim.CanSeeCitizen(n.Id,c) && sim.RandomInt(c.Id+n.Id*733,4)!=0);
            string objective=V("graduates")==0?"Graduate one academy player":V("league")==0?"Win the national league":
                V("cups")==0?"Win the international cup":"Defend the league and develop the academy";
            Show("Club president and supporters",$"{Names("Keeper","Defender","Midfield","Striker")}\nAcademy {prospect?.PersonalName??"vacant"} · Credits {V("credit")}/6 · Graduates {V("graduates")} · Loan {guest?.PersonalName??"none"} · Transfer budget {budget} gold\n"+
                $"System · {tactics[tactic]} · Supporter confidence {fans}/100 · Points {V("points")} after {V("fixtures")}/4 · Domestic titles {V("league")} · International cups {V("cups")}\n"+
                cupLine+"\n"+$"Supporters expect · {objective}. Win the league with seven points in four games. International fixtures need a willing treaty partner.",
                "Win domestic and international competitions with homegrown talent",V("league")>0 && V("cups")>0 && V("graduates")>0,
                fans<30?"Supporter revolt. Meet the supporters before returning to competition.":null);
            Found("academy","Open a youth academy","Register four senior roles and a young adult prospect where available. Training does not remove citizens from their jobs.",4,5);
            Recruit("senior player",4);
            Offer("prospect","Register the youngest available prospect",$"Invite {youth?.PersonalName??"a willing trainee aged 18–25"} to study for six credits before promotion.",1,
                youth==null || prospect!=null || V("founded")==0?"Need a vacancy and a willing prospect aged 18–25 outside the last eight graduates.":null,V("graduates")<2?83:47,()=>
            {Sign(4,youth!);Set("credit",0);return $"{youth!.PersonalName} entered the academy.";});
            for(int i=0;i<4;i++)
            {
                int slot=i;
                Offer("promote-"+slot,$"Promote into {new[]{"goal","defence","midfield","attack"}[i]}","Graduate the academy player, releasing the incumbent from the sporting roster only. Gain eight supporter confidence.",0,
                    prospect==null || V("credit")<6?"Complete six academy credits first.":null,Member(slot)==null?98:78+Load(slot)/10+(V("homegrown"+slot)==0?4:0),()=>
                {
                    Set("alumnus"+V("graduates")%8,prospect!.Id);
                    Swap(slot,4);Set("member4",0);Set("credit",0);Set("load4",0);Set("homegrown"+slot,1);Add("graduates");
                    Set("fans",Math.Min(100,fans+8));return $"{prospect!.PersonalName} graduated into the first team.";
                });
            }
            Offer("budget","Earmark a transfer budget","Reserve six treasury gold for signing fees. Each registration pays the actual player. Unused funds remain committed.",6,
                budget>2 || V("founded")==0?"Use the existing budget first.":null,!lean&&signing!=null && guest==null&&V("league")==0?71:0,()=>{Add("budget",6);return "Six gold committed to transfers.";});
            Offer("domestic","Sign a domestic striker",$"Pay three earmarked gold to {transfer?.PersonalName??"an available striker"}. Replace the striker without changing either citizen's job.",0,
                budget<3 || transfer==null?"Need three committed gold and a free player.":null,Member(3)==null?83:0,()=>
            {Add("budget",-3);transfer!.Wealth+=3;Sign(3,transfer);Set("homegrown3",0);return $"{transfer.PersonalName} signed for three gold.";});
            Offer("loan","Negotiate an international loan",$"Pay {signing?.PersonalName??"a willing player"} six earmarked gold for eight days of guest appearances. The player keeps their citizenship and occupation.",0,
                budget<6 || guest!=null || signing==null?"Need six committed gold and a visible volunteer from an allied or research partner.":null,69,()=>
            {
                Add("budget",-6);signing!.Wealth+=6;Set("loan",8);Set("guest",signing.Id);Set("guestClub",signing.Nation+1);
                return $"Loan registration confirmed with {sim.State.Nations[signing.Nation].Name}.";
            });
            Offer("tactics","Change the tactical system","Possession favours midfield, pressing rewards fitness and counterattack rewards defence.",0,
                V("founded")==0?"Open the club first.":null,0,()=>{Set("tactic",(tactic+1)%3);return tactics[(tactic+1)%3]+" selected.";});
            foreach(bool cup in new[]{false,true})
                Offer(cup?"cup":"fixture",cup?second?"Play the cup return leg":"Play a cup first leg":"Play a league fixture",cup?
                    $"{cupLine} Win on aggregate. Ties after both legs go to penalties.":"Three points for a win, one for a draw. Failed seasons cost confidence.",cup?1:0,
                    !Ready(4) || fans<30?"Need four rested players and supporter confidence.":cup && (V("league")==0 || partner==null)?
                    "Win the league and secure a research pact or defensive alliance.":null,cup?second?93:!lean&&V("cups")==0?77:0:69,()=>
                {
                    int attack=(Ability(2,1)+Ability(3,2))/2+(tactic==0?6:tactic==1?9:3)+(guest!=null?6:0);
                    int defence=(Ability(0,3)+Ability(1,4))/2+(tactic==2?10:tactic==1?-4:1);
                    int us=0,them=0;
                    for(int phase=0;phase<5;phase++)
                    {
                        if(Dice(32+phase,100)<attack-21-(cup?5:0))us++;
                        if(Dice(51+phase,100)>defence+20-(cup?7:0))them++;
                    }
                    int totalUs=us+V("homeGoals"),totalThem=them+V("awayGoals");
                    bool penalties=cup&&second&&totalUs==totalThem;
                    bool trophy=totalUs>totalThem||penalties&&Dice(70,100)<Ability(0,3);
                    SeatClubRecord.Result(S,sim.Day,cup?SeatClubRecord.Stage.Cup:SeatClubRecord.Stage.League,cup?partner!.Id+1:0,us,them);
                    for(int i=0;i<4;i++){Fatigue(i,tactic==1?31:20);Train(i,1);}
                    Set("match",sim.Day);
                    string result=$"{(cup?(second?"Return against ":"First leg against ")+partner!.Name:"League match")} · {us}–{them}.";
                    int change=us>them?7:us==them?0:-9;
                    if(cup)
                    {
                        if(second)
                        {
                            if(trophy){Add("cups");change+=10;}
                            result+=$" Aggregate {totalUs}–{totalThem} · {(trophy?"cup won":"eliminated")}{(penalties?" on penalties":"")}.";
                            EndTie();
                        }
                        else
                        {
                            Set("homeGoals",us);Set("awayGoals",them);Set("leg",1);Set("drawn",partner!.Id+1);
                            Set("legDue",sim.Day+6+Grade);Add("ties");result+=" A return leg will settle the cup.";
                        }
                    }
                    else
                    {
                        Add("fixtures");Add("points",us>them?3:us==them?1:0);
                        if(V("fixtures")==4)
                        {
                            if(V("points")>=7){Add("league");result+=" League champions.";change+=12;}
                            else {change-=10;result+=" Supporters expected seven points.";}
                            Set("fixtures",0);Set("points",0);Add("seasons");
                        }
                    }
                    Set("fans",Math.Clamp(fans+change,0,100));
                    if(us==them){Add("draws");Add("played");}else Result(us>them,result);
                    return result;
                });
            Rest("rest","Rest the senior squad",4,49);
            Offer("assembly","Hold a supporters’ assembly","Hear supporters’ demands and restore confidence to 45.",0,
                fans>=45?"No confidence dispute.":null,fans<30?99:0,()=>{Set("fans",45);return "The president accepted the supporters’ programme.";});
        }
    }
}
