using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;
public sealed partial class Simulation
{
    private sealed partial class Stewardship
    {
        void Giants()
        {
            var site=Site("site");
            if(b==null)
            {
                if(!Booked)return;
                if(site!=null&&Worker("architect")!=null&&Meals&&R("stone")==3&&R("timber")==2)Add("work");
                if(R("work")>=3)
                {
                    Set("last",site!.Id);Thank(Worker("architect"),6);
                    if(sim.SettlementOf(site) is {} t)MandateLoyalty(t,5);
                    Outcome(true,"Great stone arch","A ceremonial arch was dedicated at "+site.Kind+" #"+site.Id+".","","monuments");
                }
                else if(Due)Outcome(false,"Great arch unfinished","","The building season ended before the dedication.","monuments");
                return;
            }
            var master=Willing().MaxBy(c=>c.Age);
            Legend("The great arches",$"Site #{R("site")} · stone deliveries {R("stone")}/3 · timber deliveries {R("timber")}/2 · building days {R("work")}/3\nThe arch consumes three deliveries of twelve stone and two deliveries of ten timber near its civic host. Allow three work days afterward. Previously committed materials are never refunded.",
                "Twin monuments",R("monuments")>=2,"Release the unfinished commission.");
            Choice("monument","Commission a great arch",$"Appoint {master?.PersonalName} for {12+era} construction days.",4,11,
                ()=>{Set("site",0);Set("convoy",0);Set("architect",master!.Id);Set("stone",0);Set("timber",0);Set("work",0);Set("due",Day+12+era);},
                Booked||master==null?"Needs an architect and a free building season.":null);
            foreach(var host in Sites().Where(x=>x.Kind is B.TownHall or B.CivicOffice or B.MeetingHouse).Take(8))
                Choice("site"+host.Id,"Choose "+host.Kind+" #"+host.Id,"Mark the foundation here.",0,12,
                    ()=>Set("site",host.Id),!Booked||R("site")!=0||R("last")==host.Id?"Requires an unassigned commission at a different site.":null);
            foreach(var item in new[]{Resource.Stone,Resource.Wood})
            {
                bool stone=item==Resource.Stone;int amount=stone?12:10;string key=stone?"stone":"timber";
                Choice(key,"Commit "+amount+" "+item,"Use supplies that have reached this district.",0,13,
                    ()=>{Pay(item,amount,site);Add(key);},!Booked||site==null||R(key)>=(stone?3:2)||!Has(item,amount,site)?
                        "Delivery not required or beyond the reach of the site.":null);
            }
            ResetOffice("reset","Release the commission","Write off delivered material.");
        }

        void Fairies()
        {
            string[] names=["No visitor","Liel of Moss","Brindlepetal","Aru of the Foxgloves"];
            if(b==null)
            {
                if(R("favour")>0)Add("favour",-1);
                if(!Booked)return;
                if(R("season")!=SeasonIndex||Due)Outcome(false,"Promise expired","","The woodland visitor withdrew at the season’s end.","bargains");
                return;
            }
            int demand=R("demand");
            Resource item=R("spirit")==1?Resource.Stone:R("spirit")==2?Resource.Wood:Resource.Food;
            Legend("Court of the hedgerow",$"{names[R("spirit")]} · asks {demand} {item} · favour {R("favour")} days\nEach season brings a different offer. An appeal may reduce or raise the price. Conclude the bargain before the season changes. Its harvest benefit lasts as many days as the final offering plus two.",
                "Woodland allies",R("visitors")==7,"Make amends with the woodland court.");
            Choice("parley","Invite a woodland spirit","Discover a seasonal offer once per season.",3,Day%6!=0?12:0,()=>{
                Set("season",SeasonIndex);Set("last",SeasonIndex+1);Set("appeal",0);
                Set("advocate",0);Set("spirit",1+sim.RandomInt(SeasonIndex*617+n.Id,3));Set("demand",3+sim.RandomInt(Day*17+n.Id,4));Set("due",Day+6-Day%6+1);
            },Booked||R("last")==SeasonIndex+1||Day%6==0?"Wait for a fresh season with time to respond.":null);
            Choice("appeal","Appeal to the spirit","An equal chance of adding or subtracting two from the offer.",0,demand>=6?15:0,
                ()=>{Add("demand",sim.RandomInt(Day*19+n.Id,2)==0?-2:2);Set("appeal",1);},!Booked||R("appeal")>0?"One appeal per spirit.":null);
            Choice("offer","Fulfil the promise","Pay the displayed amount for harvest favour.",0,14,()=>{
                Pay(item,demand);Set("favour",demand+(R("advocate")>0?1:2));Set("visitors",R("visitors")|1<<(R("spirit")-1));
                Outcome(true,"Woodland bargain",names[R("spirit")]+" blessed the harvest.","","bargains");
            },!Booked||!Has(item,demand)||item==Resource.Food&&!Surplus(demand)?"Requires a current bargain and surplus resources.":null);
            ResetOffice("reset","Make amends","Decline the remaining offer.");
        }

        void ArcaneLaw()
        {
            var keeper=Worker("keeper");
            if(b==null)
            {
                if(R("permit")>0)
                {
                    if(keeper==null||s.Trust<40){Set("permit",0);Risk(6);Report("Licence suspended","The council lost its supervisor or public mandate.",-2);}
                    else Add("permit",-1);
                }
                if(Booked&&Due)Outcome(false,"Deliberations ended","","No authorised licence was issued.","licences");
                return;
            }
            var chair=Willing().FirstOrDefault(c=>c.Id!=n.Leader?.Citizen);
            int approval=(s.Trust+n.Ministry.Approval)/2+R("hearings")*6;
            Legend("Arcane licensing chamber",$"Supervisor {keeper?.PersonalName??"vacant"} · support {approval}% · hearings {R("hearings")} · licence {R("permit")} days\nChoose a framework for fictional healing or carrying charms. Require at least 60% support, a separate supervisor and one public hearing. Trust below forty suspends a licence.",
                "Both schools licensed",R("codes")==3,"Restore public supervision.");
            Choice("assembly","Convene the arcane assembly",$"Nominate {chair?.PersonalName} as supervisor for {7+era} days.",3,11,()=>{
                Set("keeper",chair!.Id);Set("statute",0);Set("hearings",0);Set("due",Day+7+era);
            },Booked||chair==null||R("permit")>0?"Requires a free assembly and a civilian supervisor.":null);
            foreach(int rule in new[]{1,2})
                Choice("code"+rule,rule==1?"Regulate healing charms":"Regulate carrying charms","Select the proposed scope of a time-limited licence.",0,
                    (R("codes")&1<<(rule-1))==0?12:8,()=>Set("statute",rule),!Booked||R("statute")>0?"Choose the scope once per assembly.":null);
            Choice("hearing","Hold a public hearing","Raise support by six points, to a maximum of four hearings.",1,13,
                ()=>Add("hearings"),!Booked||R("statute")==0||R("hearings")>=4?"Choose a scope and reserve time for hearings.":null);
            Choice("license","Issue the licence","Authorise the chosen charm under supervision.",1,16,()=>{
                Set("rotated",0);Set("permit",5+era);Set("codes",R("codes")|1<<(R("statute")-1));Outcome(true,"Arcane licence","Public oversight established.","","licences");
            },!Booked||keeper==null||approval<60||R("hearings")==0||s.Trust<40?"Requires adequate support and public trust.":null);
            ResetOffice("reset","Restore supervision","Close the present assembly.");
        }

        void Enchantment()
        {
            int harvest=(int)Math.Clamp(n.Production[(int)Resource.Wood],0,100);
            int threshold=R("limit");
            if(b==null)
            {
                if(!Booked)return;
                if(harvest>threshold)
                {
                    var watcher=Worker("warden");
                    if(R("guard")>0&&watcher!=null&&watcher.Fatigue<65&&watcher.Position.DistanceTo(n.Capital)<=22+era*5&&
                        sim.SameShore(watcher.Position,n.Capital))
                    {Add("guard",-1);watcher.Fatigue+=8;Move("bonding",-1);Add("interventions");}
                    else Move("bonding",-3);
                }
                else Move("bonding",Winter?0:1);
                if(R("bonding")==0||Due)Outcome(R("bonding")>=7,"Forest covenant","The living woodland renewed its covenant.","The woodland withdrew its blessing.","cycles");
                return;
            }
            Legend("The listening woodland",$"Timber today {harvest} · tolerance {threshold} · affinity {R("bonding")}/12\nA generated woodland mood sets a local timber ceiling. Actual harvesting above it costs three affinity each day. Quiet days restore one outside winter. Finish with seven affinity for a renewed covenant. Affinity improves foraging.",
                "Guardians of the glade",R("cycles")>=3,"Restore the woodland boundary.");
            Choice("listen","Listen to the woodland","Begin a six-day observation cycle. Forested capital districts receive a higher tolerance.",3,12,()=>{
                Set("limit",2+sim.RandomInt(Day*71+n.Id,6)+(sim.Terrain.NearDeposit(n.Capital,DepositKind.Forest,25)?3:0));
                Set("warden",0);Set("guard",0);Set("bonding",Math.Max(R("bonding"),6));Set("due",Day+6);
            },Booked?"The forest is still speaking.":null);
            Choice("care","Tend a woodland garden","Commit two surplus food and recover two affinity.",0,R("bonding")<7?15:0,
                ()=>{Pay(Resource.Food,2);Move("bonding",2);},!Booked||R("bonding")>10||!Surplus(2)?"Needs surplus provisions and an open cycle.":null);
            Choice("boundary","Expand the woodland boundary","Commit three stone to increase tolerance by two this cycle.",1,harvest>threshold?14:0,
                ()=>{Pay(Resource.Stone,3);Add("limit",2);},!Booked||threshold>=14||!Has(Resource.Stone,3)?"Requires three stone and an unfilled boundary.":null);
            ResetOffice("reset","Restore the woodland boundary","End the present cycle.");
        }

        void Heroes()
        {
            var champion=Worker("hero");int task=R("task");
            if(b==null)
            {
                if(!Booked)return;
                bool service=task==1?Meals:task==2?Production>0:n.Ministry.Approval>=50;
                if(champion!=null&&service)Add("progress",1+R("level"));
                if(R("progress")>=6)
                {
                    Move("level",1,4);Set("deedsMask",R("deedsMask")|1<<(task-1));Thank(champion,4);
                    Outcome(true,"Guild deed",champion!.PersonalName+" completed a public service.","","deeds");
                }
                else if(Due)Outcome(false,"Deed unfinished","","The champion or the necessary public service was unavailable.","deeds");
                return;
            }
            Legend("Hall of champions",$"{champion?.PersonalName??"No champion"} · level {R("level")}/4 · deed {R("progress")}/6\nRecruit a willing champion. Assign a service supported by current national conditions. Experience accelerates future assignments for that individual. Changing champions resets training.",
                "Champion of three causes",R("deedsMask")==7,"Release the unfinished assignment.");
            Choice("guild","Register the guild of heroes","Open nominations for named champions.",3,11,()=>Set("guild",1),R("guild")>0?"Guild already registered.":null);
            foreach(var person in Willing().OrderByDescending(c=>c.ServiceDays).Take(8))
                Choice("hero"+person.Id,"Recruit "+person.PersonalName,"Veterans enter with one experience level.",1,champion==null?12:0,
                    ()=>{Set("hero",person.Id);Set("level",person.ServiceDays>0?1:0);Set("deedsMask",0);},
                    R("guild")==0||Booked||person==champion?"Nominate a new champion between deeds.":null);
            foreach(int cause in new[]{1,2,3})
                Choice("deed"+cause,cause==1?"Steward of provisions":cause==2?"Fields of plenty":"Voice of the realm",
                    cause==1?"Maintain reliable meal coverage.":cause==2?"Maintain positive food output.":"Maintain at least fifty approval.",1,
                    (R("deedsMask")&1<<(cause-1))==0?12:8,()=>{Set("task",cause);Set("progress",0);Set("due",Day+8+era);},
                    Booked||champion==null?"Select an available champion first.":null);
            ResetOffice("reset","Release the champion","End the assignment.");
        }

        void Bargains()
        {
            int price=R("price");
            if(b==null)
            {
                if(!Due)return;
                bool paid=R("paid")==price;
                if(!paid){Legitimacy(-8);MandateRelation(s,1,-6);}
                Outcome(paid,"Infernal agreement","The court honoured the sealed terms.","Default cost eight legitimacy and six Commerce standing.","settled");
                return;
            }
            Legend("Court of ember contracts",$"Payment {R("paid")}/{price} gold · maturity {R("due")}\nA signed contract gives 20% construction or research for its stated term. Pay voluntarily before maturity. Default costs eight legitimacy, six Commerce standing, three public trust and six pressure. No automatic treasury withdrawals.",
                "Keeper of promises",R("settled")>=3,"Repair the court’s standing.");
            Choice("ledger","Open the ember register","Allow one fictional contract at a time.",3,12,()=>Set("ledger",1),R("ledger")>0?"Register already open.":null);
            foreach(int pact in new[]{1,2})
            {
                int fee=pact==1?6:9;
                Choice("pact"+pact,pact==1?"Pact of the Red Arch":"Pact of the Ash Library",
                    $"Gain 20% {(pact==1?"construction":"research")} until day {Day+5+era}. Pay {fee} gold before then or suffer the displayed default penalties.",0,
                    n.Treasury>=s.Reserve+fee?12:0,()=>{Set("price",fee);Set("paid",0);Set("pact",pact);Set("due",Day+5+era);},
                    Booked||Crisis||R("ledger")==0?"Requires an open, reputable court.":null);
            }
            Choice("pay","Pay before maturity","Settle the entire amount and retain the benefit until maturity.",price,16,
                ()=>Set("paid",price),!Booked||R("paid")>0?"No outstanding payment.":null);
            Choice("reset","Repair public standing","Spend four gold to clear six pressure. Lost legitimacy remains lost.",4,Crisis?16:0,()=>Risk(-6),!Crisis?"No unresolved default.":null);
        }
    }
}
