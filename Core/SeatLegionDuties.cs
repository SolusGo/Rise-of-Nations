using B=Sovereign.Core.BuildingKind;
using M=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class MilitaryCouncil
    {
        private void Challenge()
        {
            var marksman=Member(R("marksman"));
            bool ReadyBow(Citizen c)=>Quiet(c)&&FreeRank(c)&&c.Unit==UnitKind.Archer&&!RangedKit(c)&&Arrows(c)>=2;
            var rival=Sample().Where(c=>c!=marksman&&ReadyBow(c)).MaxBy(c=>c.Experience);
            int Score(Citizen c)=>(int)(c.Experience/4)+(int)(c.Field?.Drill??0)-(int)c.Fatigue/3+sim.RandomInt(c.Id+Day*397,10);
            Detail($"School matches {R("matches")} · defending archer {Person("champion")?.PersonalName??"none"}.");
            Offer("match","Challenge a second archer",
                $"{marksman?.PersonalName} faces {rival?.PersonalName} after two practice points. Each uses two arrows and gains five fatigue. Practice, experience and drill decide the winner. The winner earns {3+era} experience.",2,
                R("matches")==0?11:0,()=>{
                    var winner=Score(marksman!)+2*R("practice")>=Score(rival!)?marksman!:rival!;
                    foreach(var c in new[]{marksman!,rival!}){c.ShotsUsed+=2;c.Fatigue+=5;}
                    Set("champion",winner.Id);Add("matches");Set("practice",0);Set("lastTrial",Day);Move("strain",-4);
                    sim.AddExperience(winner,3+era);Record(winner,"School match","Won the archery school's competitive round.",2);
                },marksman==null||!ReadyBow(marksman)||rival==null?"Enter two rested archers with bows and arrows at the range.":
                    R("practice")<2?"Coach the entrant to two practice points.":null);
        }

        private void FrontierOffice()
        {
            var clerk=Clerk();
            int sector=R("sector");
            var atRisk=World.Settlements.Values.FirstOrDefault(t=>t.Nation==n.Id&&sim.UnderSiege(t));
            Detail($"Survey cover {R("survey")} days · current district alert {(atRisk==null?"none":Compass[Sector(atRisk.Center)]+" · "+atRisk.Name)}. A surveyed siege sector permits relief after one duty day.");
            Offer("survey","Survey relief approaches",
                $"Pay {clerk?.PersonalName??"a local civilian"} one gold for {6+era} days of advance notice. A new posting allows four deployment days. A surveyed watch may rotate earlier during a local siege.",1,
                SoundBudget&&(R("surveys")==0||atRisk!=null||Force()!=null&&R("strain")>0)?9:0,()=>{
                    clerk!.Wealth++;Set("surveyor",clerk.Id);Set("survey",6+era);Add("surveys");
                    if(sector>0)Move("watch",2,10);
                },clerk==null?"No willing civilian near the capital.":R("survey")>0?"Approaches already surveyed.":null);
            var unit=Force();
            if(unit==null||sector==0||R("survey")==0)return;
            foreach(int target in Enumerable.Range(1,4).Where(i=>i!=sector&&OnWatch(unit,i)))
            {
                Offer("redeploy"+target,"Recognise "+Compass[target]+" deployment",
                    $"Reassign the survey to {unit.Name}’s actual location. Restart service days. A quiet sector costs two authority. A besieged sector restores two trust.",0,
                    Threatened(target)?16:R("strain")>=4?13:0,()=>{
                        Set("sector",target);Set("days",0);Set("watch",2);Move("strain",-3);
                        if(Threatened(target))Trust(2);else Leg(-2);
                    },!Seasoned(unit)?"Needs experienced ranks in position.":null);
            }
        }

        private bool DefendedGate(Building site,Settlement town)=>site.Nation==n.Id&&site.Kind==B.Gate&&sim.SiteOpen(site)&&
            site.Health>=sim.MaxStructureHealth(site)*.65f&&site.Position.DistanceTo(town.Center)<=20+era*3;
        private bool AtGate(Citizen c,Building gate)=>FreeRank(c)&&c.Position.DistanceTo(gate.Position)<=8+era&&
            sim.SameShore(c.Position,gate.Position);
        private void GatePost()
        {
            if(Town() is not {} town)return;
            var gate=sim.ReviewSites(n.Id).Where(b=>DefendedGate(b,town)).MinBy(b=>b.Id);
            var sentry=gate==null?null:sim._people.Around(gate.Position,12).Where(c=>AtGate(c,gate)).MaxBy(c=>c.Experience);
            Detail($"Gate #{R("gate")} · {Person("sentry")?.PersonalName??"vacant"} · {R("gateDays")} reviews left · watches {R("watches")}.");
            Offer("gatePost","Appoint a gate watch",
                $"Spend two local wood on a post for {sentry?.PersonalName??"a sentry"} at gate #{gate?.Id}. Each of {3+era} successful reviews restores one loyalty and reduces strain. Absence closes the post.",0,
                R("readiness")>=2&&n.Amount(M.Wood)>=10?9:0,()=>{
                    sim.SpendNear(n.Id,M.Wood,2,gate!.Position);Set("gate",gate.Id);Set("sentry",sentry!.Id);Set("gateDays",3+era);
                },R("gateDays")>0?"The watch is already active.":gate==null||sentry==null?"Halt a fit, supplied soldier near a sound gate.":
                !sim.CanPayNearby(n.Id,new(){[M.Wood]=2},gate.Position)?"Bring two unreserved wood to the gate.":null);
        }

        private void VowRoll()
        {
            int mask=R("duties");
            Detail($"Chapter distinctions · hearth {((mask&1)>0?"✓":"–")} · stewardship {((mask&2)>0?"✓":"–")} · road {((mask&4)>0?"✓":"–")} · investitures {R("banners")}.");
            var company=Force();
            var junior=Patrol(company).Where(FreeRank).MinBy(c=>c.Experience);
            Offer("standard","Bestow a chapter standard",
                $"Exchange two or three different fulfilled duties by the same company for a standard. {junior?.PersonalName??"Its junior member"} earns {Count(mask)*3+era} experience. The company gains morale.",3,
                Count(mask)>=2?13:0,()=>{
                    foreach(var c in Patrol(company).Where(FreeRank).Take(12))c.Happiness=Math.Min(100,c.Happiness+4);
                    sim.AddExperience(junior!,Count(mask)*3+era);Set("duties",0);Add("banners");
                    Record(junior!,"Chapter standard",company!.Name+" recognised its junior ranks.",2);
                },R("vow")>0||company==null||company.Id!=R("chapterForce")||Count(mask)<2?"Complete two different duties with the same company.":
                junior==null||!Majority(company,FreeRank)?"Assemble a rested majority outside combat.":null);
        }

        private void Patronage()
        {
            var clerk=Clerk();
            var client=Person("client");
            var force=Force();
            if(R("licence")==1)Detail("A locally witnessed rate card reduces the next brokerage charge to one gold.");
            Offer("rateCard","Register a public rate card",
                $"Pay {clerk?.PersonalName??"a local witness"} one gold to publish service prices. The next broker costs one gold. A funded client and supplied guard company are still required.",1,
                SoundBudget&&(R("rates")==0||force!=null)?10:0,()=>{
                    clerk!.Wealth++;Set("licence",1);Set("witness",clerk.Id);Add("rates");
                },R("term")>0||R("licence")>0||client!=null&&Patron(client)&&client.Wealth>=R("price")+1?"Finish existing negotiations first.":clerk==null?"No willing witness.":null);
            var chief=force==null?null:Member(force.Commander);
            Offer("premium","Negotiate a senior commission",
                $"A veteran detail serves four days for six personal gold. On full payment {chief?.PersonalName??"the commander"} receives one of those gold if present and fit. The client retains one gold.",0,
                client!=null&&SuppliedAt(force,client.Position,15+era)?11:0,()=>{
                    Set("premium",1);Set("price",6);Set("target",4);
                },R("term")>0||R("premium")>0||client==null||!Patron(client)||client.Wealth<7?"A willing client must have at least seven gold before signing.":
                force==null||!Seasoned(force)||chief==null||!Ready(chief)||!Majority(force,_=>true)?"An experienced detail with an available commander must agree.":null);
            if(R("premium")>0&&R("term")==0)
                Offer("reprice","Return to the standard rate","Reduce the service obligation to two days and the agreed fee to two gold. No advance was collected.",0,
                    client?.Wealth<7?14:0,()=>{Set("premium",0);Set("price",2);Set("target",2);});
        }

        private void FamilyAllowance()
        {
            if(R("corps")==0)return;
            var volunteer=Enumerable.Range(0,3).Select(i=>Member(R("levy"+i))).OfType<Citizen>()
                .FirstOrDefault(c=>c.Company==R("corps")&&c.Unit==UnitKind.Militia);
            var relative=volunteer==null?null:sim.Trials(n).Where(c=>Civic(c)&&HouseholdAccount(c)==HouseholdAccount(volunteer)).MinBy(c=>c.Wealth);
            var recipient=relative??volunteer;
            Offer("allowance","Pay a call-up allowance",
                $"Transfer two treasury gold to {recipient?.PersonalName??"a serving volunteer"} for lost household income. Once per call. This does not shorten service or cancel orders.",2,
                SoundBudget?8:0,()=>{
                    recipient!.Wealth+=2;recipient.Happiness=Math.Min(100,recipient.Happiness+6);
                    Set("paidCall",R("corps"));Add("allowances");Move("strain",-2);
                },R("paidCall")==R("corps")?"Already paid for this call.":recipient==null?"A living volunteer is required.":
                n.Treasury<s.Reserve+2?"Protect the treasury reserve.":null);
        }

        private void Escort()
        {
            if(R("detail")==0)return;
            var ward=Person("ward");
            int radius=R("screen")==1?8:18;
            var force=Force();
            bool Close(Citizen c)=>c.Id!=ward?.Id&&FreeRank(c)&&ward!=null&&c.Position.DistanceTo(ward.Position)<=radius;
            var guard=Patrol(force).Where(c=>Close(c)&&c.Id!=force?.Commander).MinBy(c=>c.Experience);
            Offer("commend","Commend a close escort",
                $"Recognise {guard?.PersonalName??"a junior escort"} after four drill points. A rested majority must attend the ward. Grant {4+era} experience for two drill points.",2,
                R("elite")>=5?11:0,()=>{
                    sim.AddExperience(guard!,4+era);Move("elite",-2,5);Set("decorated",guard!.Id);Add("commendations");
                    Record(guard,"Household commendation","Recognised for protection of "+ward!.PersonalName+".",2);
                },ward==null||ward.Embarked!=0||ward.Id!=n.Leader?.Citizen&&ward.Id!=n.Ministry.Deputy?"Choose a current national officer.":
                R("decorated")>0||R("elite")<4?"Requires four drill and an unspent commendation.":guard==null||!Majority(force,Close)?"Needs a junior escort and a rested majority in the screen.":null);
        }
    }
}
