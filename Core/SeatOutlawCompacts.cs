using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class Stewardship
    {
        void RecoveryRights()
        {
            var ruin=sim.State.Ruins.GetValueOrDefault(R("ruin"));
            bool own=ruin!=null&&ruin.Nation==n.Id&&ruin.RestoredBy==0;
            if(b==null)
            {
                if(R("due")==0)return;
                bool reclaimed=own&&ruin!.Salvaged*1000>=R("baseline")+1&&R("award")>0;
                if(reclaimed){Set("last",ruin!.Id);Outcome(true,"Certified recovery","Workers recovered material under a lawful syndicate award.","","claims");}
                else if(!own||Due)Outcome(false,"Claim lapsed","","The site was restored or no material was recovered.","claims");
                return;
            }
            OutlawOffice("Recovery rights",$"Site #{R("ruin")} · rival pledge {R("bid")} · award {R("award")} · claims {R("claims")}\nNominate your own unclaimed ruins. Match the civic cooperative’s public pledge to win certification. Order real salvage after the award. The ledger grants no extra materials.",
                "Heritage recovery",R("claims")>=2,"A claim lapsed. Release the nomination.");
            Choice("licence","Register a recovery syndicate","Open public certification for domestic damaged sites.",3,12,()=>Set("licence",1),
                R("licence")>0?"Already registered.":null);
            foreach(var site in sim.State.Ruins.Values.Reverse().Where(r=>r.Nation==n.Id&&r.Id!=R("last")&&sim.SalvageSource(n.Id,r.Id)!=null).Take(8))
            {
                int rival=2+sim.RandomInt(site.Id*71+n.Id,4);
                Choice("claim"+site.Id,"Nominate "+site.Kind+" #"+site.Id,$"A rival pledges {rival} gold. Recover material before day {Day+8+era}.",0,10,()=>{
                    Set("ruin",site.Id);Set("bid",rival);Set("award",0);Set("due",Day+8+era);
                },R("licence")==0||R("due")>0?"One active award per registered syndicate.":null);
            }
            foreach(bool match in new[]{true,false})
            {
                int cost=match?R("bid"):1;
                Choice(match?"match":"yield",match?"Match the pledge":"Defer to the cooperative",
                    match?"Secure certification for subsequent salvage at this site.":"Close the claim and earn three Labour standing.",cost,
                    match?13:0,()=>{
                        if(!match){Set("due",0);MandateRelation(s,0,3);return;}
                        Set("baseline",(int)MathF.Round(ruin!.Salvaged*1000));Set("award",1);
                    },R("due")==0||R("award")>0||!own||sim.SalvageSource(n.Id,R("ruin"))==null?"Nominate an available domestic ruin first.":null);
            }
            ResetOffice("release","Release recovery rights","Allow a fresh nomination.");
        }

        void DisputedTrade()
        {
            int partner=R("partner")-1;
            bool Known(Nation p)=>p.Id!=n.Id&&p.AbsorbedBy==null&&sim.KnowsNation(n.Id,p.Id)&&(!sim.HasDiplomacy||!sim.MayFight(n.Id,p.Id));
            var host=(uint)partner<sim.State.Nations.Count&&Known(sim.State.Nations[partner])?sim.State.Nations[partner]:null;
            if(b==null)
            {
                if(R("due")==0)return;
                int pressure=R("dispute")+(Meals?1:3)+(host==null&&partner>=0?2:0);
                Set("dispute",Math.Min(12,pressure));
                if(pressure<8&&!Due)return;
                if(host!=null&&sim.HasDiplomacy)sim.ChangeRelation(host.Id,n.Id,-5,6,"Unresolved charter dispute");
                MandateRelation(s,1,-6);Outcome(false,"Trade censure","","Unresolved claims damaged confidence and foreign relations.","settlements");
                return;
            }
            OutlawOffice("Disputed charter court",$"Counterparty {host?.Name??"domestic"} · contest {R("dispute")}/8 · settlements {R("settlements")}\nAn abstract disputed-goods round raises contest daily. Hungry households accelerate it. Resolve claims before eight points or expiry. Foreign censure costs five trust and adds six grievance.",
                "Recognised settlements",R("settlements")>=4&&R("foreign")>0,"A dispute reached censure. Pay restitution.");
            Choice("broker","Appoint a charter broker","Permit the council to arbitrate unresolved market claims.",3,12,()=>Set("broker",1),R("broker")>0?"Already appointed.":null);
            void Start(int id){Set("partner",id+1);Set("dispute",id<0?1:3);Set("opened",Day);Set("due",Day+6+era);}
            string? block=R("broker")==0||R("due")>0||R("arbitration")>0||Crisis?"Requires an appointed broker and a clear docket.":null;
            Choice("domestic","Hear a local dispute","Begin with one point of trade pressure.",0,9,()=>Start(-1),block);
            if(sim.HasDiplomacy)foreach(var p in sim.State.Nations.Where(Known).Take(8))
                Choice("case"+p.Id,"Review claims from "+p.Name,"Begin with three pressure. A negotiated resolution improves foreign trust.",0,Meals?11:0,()=>Start(p.Id),block);
            Choice("settle","Negotiate a settlement","After two days close the dispute, improve Commerce and restore two trust with any named partner.",1+R("dispute")/2,15,()=>{
                if(host!=null&&sim.HasDiplomacy){sim.ChangeRelation(host.Id,n.Id,2,-1,"Settled trade dispute");Add("foreign");}
                Set("foreignCase",R("partner"));MandateRelation(s,1,4);Set("dispute",0);Outcome(true,"Charter settlement","The market accepted a negotiated settlement.","","settlements");
            },R("due")==0||Day<R("opened")+2||partner>=0&&host==null?"Needs two days of talks and a valid counterparty.":null);
            ResetOffice("restore","Pay public restitution","Close the contested round.",()=>Set("dispute",0));
        }

        void GuildOaths()
        {
            int job=R("job");
            string[] names=["No assignment","Amber seal","Lantern circle","Mirror oath"];
            var envoy=Worker("envoy");
            var patron=Worker("patron");
            if(b==null)
            {
                if(R("due")==0)return;
                if(envoy!=null&&patron!=null&&Meals)
                {
                    bool met=job switch{1=>envoy.Happiness>=50,2=>envoy.Position.DistanceTo(patron.Position)<15+era,_=>s.Trust>=50};
                    if(met)Add("marks");
                }
                if(Due){Move("standing",-3,10);Outcome(false,"Oath expired","","The guild withdrew its fictional assignment.","tasks");}
                return;
            }
            var members=Willing().ToArray();
            OutlawOffice("Guild of masks",$"Emissary {envoy?.PersonalName??"vacant"} · patron {patron?.PersonalName??"vacant"} · {names[job]} · marks {R("marks")}/3 · standing {R("standing")}/10\nAccept an abstract guild commission. A suitable mood, nearby sponsor or public trust earns a daily mark. Three marks secure standing. No resident loses property.",
                "Keeper of three seals",R("seals")==7,"The guild withdrew its support. Reconcile the membership.");
            Choice("oath","Admit two guild members","Choose a willing emissary and patron.",3,12,
                ()=>{Set("envoy",members[0].Id);Set("patron",members[1].Id);},members.Length<2||R("due")>0||envoy!=null&&patron!=null?"Requires two available residents and an open position.":null);
            foreach(int kind in new[]{1,2,3})
                Choice("seal"+kind,names[kind],kind==1?"Emissary happiness must reach fifty.":kind==2?"Both members should remain nearby.":"Public trust must reach fifty.",
                    kind==3?0:1,(R("seals")&1<<(kind-1))==0?13:8,()=>{
                        Set("job",kind);Set("marks",0);Set("due",Day+5+era);
                    },R("due")>0||envoy==null||patron==null?"Admit both members and clear the previous assignment.":null);
            Choice("submit","Submit the guild marks","Receive three standing and record the completed mask.",0,15,()=>{
                Move("standing",3,10);Set("seals",R("seals")|1<<(job-1));Thank(envoy);Outcome(true,"Guild assignment",names[job]+" completed.","","tasks");
            },R("due")==0||R("marks")<3||envoy==null||patron==null?"Needs both participants and three daily marks.":null);
            ResetOffice("reconcile","Reconcile the guild","Release the commission.");
        }

        void Truces()
        {
            int left=R("pine"),right=R("river");var mediator=Worker("mediator");
            if(b==null)
            {
                if(R("due")==0)return;
                if(mediator==null||!Meals){Move("pine",-2,10);Move("river",-2,10);}
                if(Due)Outcome(false,"Truce failed","","The two councils left without an agreement.","truces");
                return;
            }
            var candidate=Willing().MaxBy(c=>c.Happiness);
            OutlawOffice("Confederate parley",$"Mediator {mediator?.PersonalName??"none"} · Pine Council {left}/10 · River League {right}/10 · concessions {R("terms")}\nMeet both parties at six support each with a gap no larger than two. Each unilateral concession costs opposing support. Food insecurity weakens both delegations.",
                "Peace across the valleys",R("truces")>=3,"A summit failed. Invite a fresh mediator.");
            Choice("summit","Open a truce summit",$"Seat {candidate?.PersonalName} for {7+era} days and ask each council to table demands.",4,10,()=>{
                Set("mediator",candidate!.Id);Set("pine",R("truces")%2==0?3:5);Set("river",R("truces")%2==0?5:3);
                Set("terms",0);Set("due",Day+7+era);
            },candidate==null||R("due")>0||R("peaceDays")>0?"Requires a mediator and no prior talks or observation.":null);
            string? inactive=R("due")==0||mediator==null?"Open a mediated summit.":null;
            foreach(bool pine in new[]{true,false})
                Choice(pine?"pine":"river",pine?"Recognise Pine claims":"Recognise River claims","Add four support but lose one on the opposite side.",1,
                    pine&&left<right||!pine&&right<left?12:0,()=>{
                        Move(pine?"pine":"river",4,10);Move(pine?"river":"pine",-1,10);Add("terms");
                    },inactive);
            Choice("shared","Fund a shared table","Consume two surplus food and raise both parties by two.",0,Math.Abs(left-right)<=2?13:9,
                ()=>{Pay(Resource.Food,2);Move("pine",2,10);Move("river",2,10);Add("terms");},
                inactive??(!Surplus(2)?"Needs two surplus food.":null));
            Choice("sign","Ratify a mutual truce","Reward the mediator. Regional and Labour standing rise by four.",0,16,()=>{
                Thank(mediator,5);MandateRelation(s,6,4);MandateRelation(s,0,4);Outcome(true,"Council truce","Pine and River ratified the shared terms.","","truces");
            },inactive??(Math.Min(left,right)<6||Math.Abs(left-right)>2?"Bring support above five with a gap of two or less.":null));
            ResetOffice("mediate","Reconstitute the summit","Release the current mediator.");
        }

        void InformalMarket()
        {
            int volume=R("volume");
            bool inflation=n.Money.PricePressure>1.12f||n.Money.UnpaidInterest>0;
            if(b==null)
            {
                if(R("due")==0)return;
                Move("strain",volume-1+(inflation?2:0)+(Meals?0:3),12);
                if(R("strain")>=8){Outcome(false,"Market instability","","An unstable session damaged household confidence.","sessions");return;}
                if(!Due)return;
                sim.EarnMarketIncome(n,2+R("trade"));Move("strain",-3,12);
                Outcome(true,"Informal market","The monitored session concluded without a price shock.","","sessions");return;
            }
            OutlawOffice("Unofficial exchange",$"Volume {volume}/3 · strain {R("strain")}/8 · national price pressure {n.Money.PricePressure:P0} · unpaid interest {n.Money.UnpaidInterest:0.#}\nHigh volume, food shortages or monetary distress add instability daily. At five household happiness falls. At eight the session closes. Price controls sacrifice turnover.",
                "Stable exchange",R("sessions")>=4,"The market closed under pressure. Finance an orderly reset.");
            Choice("permit","Open an informal exchange","Authorise monitored trading sessions.",3,10,()=>Set("permit",1),R("permit")>0?"Exchange established.":null);
            foreach(int level in new[]{1,2,3})
                Choice("volume"+level,"Set turnover "+level,$"Open a four-day session with {level*2+2} potential market income. Basic daily strain {level-1}.",0,
                    level==(inflation?1:2)?12:5,()=>{Set("volume",level);Set("trade",level*2);Set("due",Day+4);},
                    R("permit")==0||R("due")>0||Crisis?"Requires a permit and a stable open market.":null);
            Choice("control","Introduce a price ceiling","Reduce volume by one, strain by three and potential income by two.",1,R("strain")>=4?16:0,
                ()=>{Move("volume",-1,3);Move("strain",-3,12);Move("trade",-2,6);},
                R("due")==0||volume<=1?"Cannot lower volume further.":null);
            ResetOffice("reset","Restore official trading","Close the exchange without income and reset instability.",()=>Set("strain",0));
        }
    }
}
