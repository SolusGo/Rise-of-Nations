namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class FeudalCourt
    {
        private void Levy()
        {
            int slot=R("lord0")==0?0:1;
            string Roll(int i)=>Lord("lord"+i) is {} lord?$"{lord.PersonalName} · {Town("land"+i)?.Name??"disputed"} · next muster in {3-(Day-R("start"+i))%3} days":"Unassigned";
            Show("Territorial levy roll",$"{Roll(0)}\n{Roll(1)} · duties met {R("levies")} · defaults {R("default")}/12 · exemptions {R("excused")} days\nEach territory owes a distinct fit soldier within {16+3*era} tiles every third day. A muster gives one experience and two loyalty. A missed levy costs four loyalty.",
                "Two faithful vassals",R("levies")>=6 && R("lord0")>0 && R("lord1")>0 && R("default")==0,
                R("default")>=6?"Unmet obligations have suspended training support. Grant scutage or return a territory.":null);
            var candidate=Peers().Where(p=>p.Id!=R("lord0") && p.Id!=R("lord1") &&
                p.Id!=R("retainer0") && p.Id!=R("retainer1")).MaxBy(p=>p.ServiceDays);
            foreach(var t in Towns())
            {
                int held=t.Id==R("land0")?0:t.Id==R("land1")?1:-1;
                if(held<0)
                    Offer("grant-"+t.Id,"Enfeoff · "+t.Name,$"Name {candidate?.PersonalName??"a peer"} as vassal. The first levy falls due in three days.",0,8,
                        ()=>{Set("lord"+slot,candidate!.Id);Set("land"+slot,t.Id);Set("start"+slot,Day);Set("liege"+slot,n.Leader!.Sequence);},
                        candidate==null || R("lord"+slot)!=0?"Needs a distinct vassal and an open seat.":null);
                else Offer("release-"+t.Id,"Return · "+t.Name,"End this levy and forgive three defaults at a cost of four legitimacy.",0,R("default")>=8?12:0,
                    ()=>{ClearFief(held);Move("default",-3);Leg(-4);});
            }
            VassalHearings();
            Offer("scutage","Accept scutage",$"Clear six defaults and one arrear per fief. Excuse absent soldiers for {4+era} days.",6,R("default")>=3?15:0,
                ()=>{Set("excused",4+era);Move("default",-6);for(int i=0;i<2;i++)Move("arrearsF"+i,-1);},R("lord0")==0 && R("lord1")==0 && R("default")==0?"No outstanding service.":null);
            Offer("fealty","Renew fealty","Restore two loyalty in each granted territory. Transfer two standing to Officers.",3,0,
                ()=>{for(int i=0;i<2;i++)if(Town("land"+i) is {} land)MandateLoyalty(land,2);MandateRelation(s,(int)PoliticalInterest.Officers,2);},
                R("lord0")+R("lord1")==0?"No vassal.":null);
        }
        private void Contract()
        {
            var lord=Lord();var next=Peers().MaxBy(p=>p.Age);
            int contract=R("contract");
            Show("Indenture of service",$"{lord?.PersonalName??"Unbound house"} · {(contract==1?"Arms":contract==2?"Works":"Uncommitted")} · {R("days")} days remaining · service {R("earned")}/3 · breaches {R("breach")}/12\nThe eldest eligible child inherits unfinished terms. Performance earns four legitimacy. A failed term adds four breach.",
                "Service across generations",R("inheritances")>0 && R("fulfilled")>=2,R("breach")>=4?"The house contests its service. Arbitrate or fulfil a new contract.":null);
            Offer("indenture","Negotiate a hereditary indenture",$"Bind the line of {next?.PersonalName??"an available lord"}. Select duties tomorrow.",4,10,
                ()=>Set("lord",next!.Id),next==null || lord!=null?"Requires an available peer and a vacant title.":null);
            foreach(int mode in new[]{1,2})
                Offer("service"+mode,mode==1?"Service at arms":"Civil service",
                    $"Provide three days of {(mode==1?"a fit lord or soldier at the capital":"employment or food or timber output")} within {4+era} days. Gain 9% {(mode==1?"training":"construction")} during the term.",mode==1?2:3,
                    mode==1 && SoldierNear(n.Capital)!=null?12:mode==2?8:2,
                    ()=>{Set("contract",mode);Set("days",4+era);Set("earned",0);},lord==null || contract!=0?"Needs an uncommitted lord.":null);
            Offer("arbitrate","Arbitrate the family claim","Forgive six breach at a cost of three legitimacy.",0,13,
                ()=>{Move("breach",-6);Leg(-3);},R("breach")==0?"No disputed service.":null);
        }
        private void March()
        {
            var t=Town();
            var frontier=Towns().OrderBy(t=>t.Capital).ThenByDescending(t=>t.Center.DistanceTo(n.Capital)).FirstOrDefault();
            var candidate=sim.PrincipalCommander(n,out _)??Peers().MaxBy(c=>c.ServiceDays);
            int strain=R("overreach");
            Show("Frontier commission",$"{Lord()?.PersonalName??"No commander"} · {t?.Name??frontier?.Name??"no frontier"} · peak {R("peak")} residents · exceptional powers {R("powers")} · overreach {strain}/15\nEach additional resident restores three loyalty and reduces overreach. Isolation worsens abuse. Survey days remaining {R("survey")}.",
                "Beyond the frontier",R("grown")>=5 && t is {Capital:false} && strain<5,
                strain>=8?"Residents resist permanent command and lose three loyalty each day. Withdraw exceptional powers.":null);
            Offer("survey","Survey the frontier",$"Map access and clear five overreach. Authorise a commission for {6+era} days.",3,t==null && R("survey")==0 || strain>=5?11:0,
                ()=>{Set("survey",6+era);Move("overreach",-5,15);});
            Offer("commission","Commission the march",$"Place {candidate?.PersonalName??"a commander"} over {frontier?.Name??"the frontier"}. The farthest outpost replaces the capital when available.",0,10,
                ()=>{Set("land",frontier!.Id);Set("peak",frontier!.Residents);Set("lord",candidate!.Id);Set("powers",0);},
                candidate==null || frontier==null || frontier.Id==t?.Id || R("survey")==0?"Needs a survey and an uncommissioned frontier.":null);
            foreach(int power in new[]{1,2})
                Offer("march"+power,power==1?"Delegate settlement rights":"Grant defensive command",
                    power==1?"Housebuilding +12%. Add one overreach a day.":"Fortification +15%. Add two overreach a day.",0,power==2 && War()?9:power==1 && !War()?8:0,
                    ()=>{Set("powers",power);sim.SetLocalPriority(n.Id,t!.Id,power==1?LocalPriority.PublicWorks:LocalPriority.Defence);},
                    t==null || power==R("powers")?"Needs a new commission or change of powers.":null);
            Offer("limit","Limit the frontier commander","End exceptional powers and clear seven overreach at a cost of three legitimacy. Governors keep their last priorities.",0,strain>=7?16:0,
                ()=>{Set("powers",0);Move("overreach",-7,15);Leg(-3);},R("powers")==0 && strain==0?"No exceptional jurisdiction.":null);
        }
        private void Knight()
        {
            var holder=Lord();var land=Town();
            var recruit=sim.PrincipalCommander(n,out _)??Peers().OrderByDescending(Soldier).ThenByDescending(c=>c.ServiceDays).FirstOrDefault();
            var estate=Towns().OrderByDescending(t=>t.Loyalty).FirstOrDefault();
            bool duty=holder!=null && Soldier(holder) && (R("kit")>0 || Equipped(holder));
            Show("Knight’s service inspection",$"{holder?.PersonalName??"Vacant fief"} · {land?.Name??"unassigned land"} · {(duty?"equipped":"awaiting armed service")} · equipment fund {R("kit")} days · lapses {R("lapse")}/12\nEnlist the holder using the barracks. Pass review with a specialist weapon, Ages armament or field allowance. Three successful days earn experience. Fief income costs 4% harvest.",
                "A knight in good standing",R("retainer")>=6,R("lapse")>=5?"Land revenue is going to an unequipped household. Reassign or resume service.":null);
            Offer("squire","Endow a squire",$"Grant {estate?.Name??"a fief"} to {recruit?.PersonalName??"a candidate"}. Serving commanders have priority.",5,recruit!=null && Soldier(recruit)?12:4,
                ()=>{Set("lord",recruit!.Id);Set("land",estate!.Id);},holder!=null || recruit==null || estate==null?"Needs a free fief and a candidate.":null);
            Offer("harness","Fund the field allowance",$"Spend three nearby wood on maintenance for {6+era} days. The holder still needs to serve in the army.",2,
                holder!=null && Soldier(holder) && !Equipped(holder)?11:0,
                ()=>{sim.SpendNear(n.Id,Resource.Wood,3,land!.Center);Set("kit",6+era);},
                land==null || R("kit")>0 || !sim.CanPayNearby(n.Id,new(){[Resource.Wood]=3},land.Center)?"Requires the estate, three local wood and an expired allowance.":null);
            Offer("redeem","Redeem the vacant service","Release the fief and clear all lapses. Lose four legitimacy and the field allowance.",0,R("lapse")>=5?14:0,
                ()=>{Set("lord",0);Set("land",0);Set("lapse",0);Set("kit",0);Set("retainer",0);Set("page",0);Leg(-4);},holder==null && R("lapse")==0?"No service to redeem.":null);
            Offer("review","Record armed attendance","Clear four lapses on a successful inspection.",1,R("lapse")>=2?12:0,
                ()=>Move("lapse",-4),!duty || R("lapse")==0?"Needs an equipped serving knight and overdue service.":null);
        }
        private void Manor()
        {
            var elder=Lord()??Peers().Where(MandateCivilian).OrderByDescending(Occupied).FirstOrDefault();
            Show("Manorial labour fair",$"{Lord()?.PersonalName??"No steward"} · fair {R("fair")} days · daily shares {R("load")} · rotation {R("labour")}/6 · completed {R("harvests")} · refusal {R("refusal")}/12\nEmployment or food production fulfils shares. Each share improves harvest by 4%. Completing six costs household happiness equal to the daily load. Hunger and excessive demands provoke refusal.",
                "Terms both sides can keep",R("harvests")>=4 && R("refusal")==0,
                R("refusal")>=6?"The estate has stopped work. Offer better terms or release the household.":null);
            Offer("fair","Hold a labour fair",$"Recognise {elder?.PersonalName??"an available household"} for {5+era} days and reduce refusal by five.",5,R("fair")==0 || R("refusal")>=5?12:0,
                ()=>{Set("lord",elder!.Id);Set("fair",5+era);Move("refusal",-5);},elder==null?"No working household.":null);
            foreach(int load in new[]{1,2,3})
                Offer("shares"+load,"Agree "+load+" daily share"+(load==1?"":"s"),load==1?"Light duties ease refusal.":load==2?"Balanced service uses two shares.":"Intensive service adds two refusal after the fair closes.",0,
                    load==1 && R("refusal")>=2?11:load==2 && R("refusal")==0?9:0,
                    ()=>Set("load",load),R("fair")==0 || load==R("load")?"Needs a current fair and a change of duties.":null);
            Offer("rest","Suspend manor duties","End work and clear six refusal. Lose unfinished shares.",0,R("refusal")>=6?15:0,
                ()=>{Set("load",0);Set("labour",0);Move("refusal",-6);},R("load")==0 && R("refusal")==0?"No labour obligation.":null);
        }
        private void Lease()
        {
            var t=Town();var district=Towns().OrderByDescending(x=>x.Residents).FirstOrDefault();
            var sponsor=Peers().MaxBy(x=>x.Wealth);int term=R("lease"),bond=sponsor==null?0:(int)Math.Min(4,Math.Max(0,sponsor.Wealth-1));
            Show("Merchant infrastructure concession",$"{Lord()?.PersonalName??"No lessee"} · {t?.Name??district?.Name??"no district"} · days {term} · bond {R("escrow")} gold · new works {(t==null?0:Works(t)-R("baseline"))}/{R("scope")}\nComplete roads, markets, docks, civic offices or freight stations during the lease. Success returns the bond. On default the treasury takes it, trust falls and trade suffers.",
                "The merchant’s causeway",R("works")>=4 && R("default")==0,
                R("default")>=5?"The merchant guild is withholding trade after a default. Arrange restitution.":null);
            foreach(int scope in new[]{1,2})
                Offer(scope==1?"concession":"corridor",scope==1?"Lease district trading rights":"Tender a freight corridor",
                    $"{sponsor?.PersonalName??"A merchant"} pledges {bond} gold to deliver {scope} works in {6+era+scope} days. Trade +{scope*6}% while active.",scope==1?4:6,
                    scope==1 && R("default")==0 && district!=null && sim.ReviewSites(n.Id).Any(x=>x.Nation==n.Id && !x.Complete)?8:0,
                    ()=>{
                        sponsor!.Wealth-=bond;Set("escrow",bond);Set("lord",sponsor.Id);Set("land",district!.Id);
                        Set("lease",6+era+scope);Set("baseline",Works(district));Set("scope",scope);Set("extension",0);
                    },term>0 || sponsor==null || district==null?"Requires an unleased town and a living merchant.":null);
            Offer("extend","Purchase a construction extension","Extend by two days, up to 14. Lose two legitimacy.",3,term<=2?10:0,
                ()=>{Move("lease",2,14);Set("extension",1);Leg(-2);},term==0 || term>=14 || R("extension")>0?"One extension per lease.":null);
            Offer("restitute","Settle with the guild","Clear six default pressure and restore four Commerce standing.",4,R("default")>=5?12:0,
                ()=>{Move("default",-6);MandateRelation(s,(int)PoliticalInterest.Commerce,4);},R("default")==0?"No outstanding claims.":null);
        }
        private void Chapter()
        {
            var delegates=Peers().Take(2).ToArray();
            int chapter=R("chapter"),town=R("commons");
            Show("Chapter and commons",$"{Lord("prior")?.PersonalName??"Vacant chapter"} · {Lord("reeve")?.PersonalName??"Vacant commons"}\nChapter objections {chapter} · secular objections {town} · term {R("term")} days. Exclusive control lasts three days. The excluded council gains two objections daily.",
                "A shared benefice",R("benefices")>=3 && chapter+town==0,
                Math.Max(chapter,town)>=6?"A council has withheld assent. Share the next estate income or call a synod.":null);
            foreach(int side in new[]{1,2,3})
                Offer("deed"+side,side==1?"Chapter stewardship":side==2?"Secular administration":"Joint benefice",
                    side==1?"Recovery +14%. Clergy standing +6.":side==2?"Housing construction +14%. Property standing +6.":"Recovery and housing construction +6%. Both councils lose one objection daily.",side==3?6:0,
                    side==3 && chapter+town>=4?12:side==1 && chapter>=town?9:8,()=>{
                        Set("prior",delegates[0].Id);Set("reeve",delegates[1].Id);Set("term",3);Set("deed",side);
                        if(side!=3)MandateRelation(s,(int)(side==1?PoliticalInterest.Clergy:PoliticalInterest.Property),6);
                    },delegates.Length<2 || R("term")>0?"Needs two representatives and a vacant estate.":null);
            Offer("synod","Mediate the competing councils",$"Clear {4+era} objections on both sides. Lose two legitimacy.",4,Math.Max(chapter,town)>=6?15:0,
                ()=>{Move("chapter",-4-era);Move("commons",-4-era);Leg(-2);},chapter+town==0?"No pending objections.":null);
        }
    }
}
