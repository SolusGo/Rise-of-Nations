using M=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class MilitaryCouncil
    {
        private void SiegeInspection()
        {
            if(R("field")==0)return;
            var engineer=Member(R("certified"));
            var apprentice=Sample().Where(c=>Engineer(c)&&c!=engineer&&Quiet(c)&&FreeRank(c)).MinBy(c=>c.Experience);
            Detail($"Accredited instructor {engineer?.PersonalName??"absent"} · {R("field")} field days · apprentices {R("apprentices")}.");
            Offer("practicum","Run a prototype demonstration",
                $"Spend two days of accreditation and two timber at the workshop. {apprentice?.PersonalName??"A junior soldier"} earns {3+era+R("model")} experience. Both participants take four fatigue.",0,
                R("field")>=4&&n.Amount(M.Wood)>=10?8:0,()=>{
                    Spend(M.Wood,2);Move("field",-2,10);Set("apprentice",apprentice!.Id);Add("apprentices");
                    sim.AddExperience(apprentice,3+era+R("model"));engineer!.Fatigue+=4;apprentice.Fatigue+=4;
                    Record(apprentice,"Siege demonstration","Trained under "+engineer.PersonalName+".");
                },R("field")<2||R("apprentice")!=0?"Requires two accreditation days and an unused demonstration.":
                engineer==null||!Quiet(engineer)||!FreeRank(engineer)||apprentice==null?"Instructor and apprentice must both be available near the capital.":
                !Materials(M.Wood,2)?"Needs two local timber.":null);
        }

        private void MandateBudget()
        {
            if(R("mandate")==0||R("term")==0)return;
            bool military=R("mandate")==1;
            var candidate=military?Sample().Where(c=>Quiet(c)&&FreeRank(c)).MinBy(c=>c.Experience):
                Sample().Where(c=>Veteran(c)&&Civic(c)||FieldFit(c,n.Id)&&c.UnpaidServiceDays>0).MinBy(c=>c.Wealth);
            string recipient=candidate?.PersonalName??"an eligible delegate";
            Offer("appropriation",military?"Fund junior instruction":"Fund a service household",
                (military?$"Provide {4+era} experience and six fatigue to {recipient}.":$"Give {recipient} three treasury gold in relief. Regular pay claims are unchanged.")+
                " Shortens the mandate by one day. The opposing interest loses three standing.",3,
                R("budget")==0&&SoundBudget?11:0,()=>{
                    if(military){sim.AddExperience(candidate!,4+era);candidate!.Fatigue+=6;}
                    else {candidate!.Wealth+=3;candidate.Happiness=Math.Min(100,candidate.Happiness+5);}
                    Move("term",-1);Set("budget",candidate.Id);Add("appropriations");
                    MandateRelation(s,(int)(military?PoliticalInterest.Labour:PoliticalInterest.Officers),-3);
                    Record(candidate,"Service appropriation",military?"Received junior instruction.":"Received household relief.",2);
                },R("term")<2||R("budget")>0?"Requires a fresh mandate and two days remaining.":candidate==null?"No eligible recipient.":
                n.Treasury<s.Reserve+3?"Restore funds above reserve.":null);
        }

        private void Surveyors()
        {
            var surveyor=Clerk();
            var district=sim.VotingTowns(n).FirstOrDefault(t=>surveyor!=null&&surveyor.Position.DistanceTo(t.Center)<=16+era*3);
            if(R("chart")>0)Detail("A surveyed chart lowers the next map purchase to one gold.");
            if(R("surveyDays")>0)Detail($"Cartographer {Person("cartographer")?.PersonalName??"absent"} · {R("surveyDays")} district visits left.");
            Offer("sketch","Commission a local route sketch",
                $"{surveyor?.PersonalName??"A resident"} must remain near {district?.Name??"a free district"} for two dawns. Pay one gold for a discount on the next map set. Local work produces no patrol reports.",1,
                SoundBudget&&R("maps")<=2?7:0,()=>{
                    surveyor!.Wealth++;Set("cartographer",surveyor.Id);Set("surveyDays",2);Set("district",district!.Id);
                },R("surveyDays")>0||R("chart")>0?"Complete the survey and use its chart.":district==null?"No local surveyor available.":null);
            int coverage=Coverage(out _);
            var alert=World.Settlements.Values.FirstOrDefault(t=>t.Nation==n.Id&&sim.UnderSiege(t)&&(coverage&(1<<(Sector(t.Center)-1)))!=0);
            Offer("relay","Relay a district warning",
                $"Use two map days to restore six loyalty at {alert?.Name??"an occupied district"}. A ranger must be reporting in its sector and another must cover a different sector.",0,
                16,()=>{Move("maps",-2);MandateLoyalty(alert!,6);Move("strain",-2);Add("warnings");},
                R("maps")<2||alert==null||Count(coverage)<2?"Requires two covered sectors, two map days and a local siege.":null);
        }

        private void Lectures()
        {
            var author=Clerk();
            if(R("writing")>0)Detail($"Course notes · {Person("author")?.PersonalName??"missing instructor"} · {R("writing")} days remaining.");
            if(R("texts")>0)Detail("Prepared course notes add two days to the next class.");
            Offer("lectures","Prepare a command syllabus",
                $"Pay {author?.PersonalName??"an available resident"} two gold for two days near the capital. Gain two extra days for a future class. No practical credit or commission is granted.",2,
                SoundBudget&&R("class")==0?7:0,()=>{
                    author!.Wealth+=2;Set("author",author.Id);Set("writing",2);
                },R("texts")>0||R("writing")>0?"Use the syllabus already in preparation.":author==null?"No willing instructor near the seat.":null);
            var student=Member(R("student"));
            var force=Force();
            if(student==null||R("class")==0)return;
            int other=3-R("course");
            Offer("changeCourse","Switch to "+(other==1?"command":"logistics"),
                "Discard existing practical credit. Keep the same student and expiry date. The new practical conditions must be met on three separate days.",0,
                R("practice")==0&&force!=null&&!PassesCourse(student,force,R("course"))&&PassesCourse(student,force,other)?11:0,
                ()=>{Set("practice",0);Set("course",other);Move("strain",-1);},
                R("class")<=3?"Allow at least four remaining days.":force==null||student.Company!=force.Id||!Ready(student)?"Return the serving student first.":null);
        }
        private bool PassesCourse(Citizen c,Company force,int course)=>c.Company==force.Id&&Ready(c)&&
            (course==1?(force.Commander==c.Id||sim.InWing(c)?.Officer==c.Id)&&Majority(force,p=>p.Position.DistanceTo(c.Position)<=12):
            Majority(force,p=>p.EquipmentWear<40&&(!sim.HasLocalInventories?p.Hunger<10:sim.FieldDays(p)>=2)));

        private void FieldStation()
        {
            if(R("stage")!=2)return;
            var force=Force();
            var assembly=force==null?null:Patrol(force).Where(c=>FreeRank(c)&&c.Position.DistanceTo(n.Capital)>=R("distance"))
                .OrderBy(c=>c.Id).FirstOrDefault();
            Offer("camp","Open a field repair camp",
                $"Consume one tool near {assembly?.PersonalName??"the outward station"} to reduce wear by 20 and fatigue by eight for up to {3+era} halted ranks. Use two depot days.",0,
                R("depot")>=5&&assembly!=null&&Patrol(force).Any(c=>c.EquipmentWear>=20)?12:0,()=>{
                    sim.SpendNear(n.Id,M.Tools,1,assembly!.Position);Move("depot",-2);Set("station",assembly.Id);
                    foreach(var c in Patrol(force).Where(c=>FreeRank(c)&&c.Position.DistanceTo(assembly.Position)<=10&&
                        sim.SameShore(c.Position,assembly.Position)).OrderByDescending(c=>c.EquipmentWear).Take(3+era))
                    {
                        c.EquipmentWear=Math.Max(0,c.EquipmentWear-20);c.Fatigue=Math.Max(0,c.Fatigue-8);Add("serviced");
                    }
                },R("depot")<3||R("station")!=0?"Requires three depot days and an unused camp.":
                assembly==null||!Majority(force,c=>FreeRank(c)&&c.Position.DistanceTo(assembly.Position)<=10&&sim.SameShore(c.Position,assembly.Position))?
                "Halt a supplied majority together at the distant station.":
                !sim.CanPayNearby(n.Id,new(){[M.Tools]=1},assembly.Position)?"Deliver a tool to this outpost.":null);
        }

        private void SettlementBond()
        {
            var delegateNow=Person("veteran");var town=Town();
            if(town==null||delegateNow==null)return;
            var second=Sample().Where(c=>c!=delegateNow&&Veteran(c)&&Civic(c)&&c.Id!=n.Leader?.Citizen&&
                HouseholdAccount(c)!=HouseholdAccount(delegateNow)&&sim.HomeTown(c.Home)==town.Id).MinBy(c=>c.Wealth);
            Offer("cohort","Invite a second veteran household",
                $"Pay {second?.PersonalName??"a discharged veteran"} two gold to share the municipal delegation at {town.Name}. Improve local loyalty by {3+era} and ease four strain. Relinquish reserved service votes.",2,
                R("strain")>=3?14:8,()=>{
                    second!.Wealth+=2;Set("partner",second.Id);Set("rights",2);MandateLoyalty(town,3+era);
                    Move("strain",-4);Add("cohorts");Record(second,"Veteran delegation","Joined "+delegateNow.PersonalName+" at "+town.Name+".",2);
                },R("days")<2||R("rights")!=1||R("partner")!=0||sim.HomeTown(delegateNow.Home)!=town.Id||!Veteran(delegateNow)?
                "The current service delegate must reside here for two reviews with an unused invitation.":
                second==null?"No second resident veteran household.":n.Treasury<s.Reserve+2?"Protect the treasury reserve.":null);
        }

        public void ReviewOperations()
        {
            switch(s.Number)
            {
                case 167:
                    if(R("survey")>0)
                    {
                        if(Person("surveyor") is {} c&&Civic(c))Move("survey",-1);
                        else {Set("survey",0);Report("Survey closed","The district lost its civilian surveyor.");}
                    }
                    break;
                case 168 when R("gateDays")>0:
                    if(Town() is {} town&&World.Buildings.TryGetValue(R("gate"),out var gate)&&DefendedGate(gate,town)&&
                        Member(R("sentry")) is {} sentry&&AtGate(sentry,gate))
                    {
                        Move("gateDays",-1);Move("strain",-1);MandateLoyalty(town,1);Add("watches");
                        if(R("gateDays")==0)Record(sentry,"Gate watch","Completed a watch at "+town.Name+".",2);
                    }
                    else {Set("gateDays",0);Move("strain",2);Report("Gate watch lost","The gate or defender became unavailable.",-1);}
                    break;
                case 170 when R("licence")>0:
                    if(Person("witness") is not {} witness||!Patron(witness))
                    {Set("licence",0);Report("Rate card withdrawn","The witness is no longer available.");}
                    break;
                case 173 when R("field")>0:
                    if(Member(R("certified")) is not {} trainer||!Engineer(trainer))
                    {Set("field",0);Move("strain",2);Report("Accreditation ended","The certified engineer left the corps.",-1);}
                    break;
                case 175 when R("surveyDays")>0:
                    if(Person("cartographer") is {} mapper&&Civic(mapper)&&Town() is {} district&&mapper.Position.DistanceTo(district.Center)<=16+3*era)
                    {
                        Move("surveyDays",-1);
                        if(R("surveyDays")==0){Set("chart",1);Add("charts");Record(mapper,"District sketch","Completed the local route chart at "+district.Name+".");}
                    }
                    else{Set("surveyDays",0);Report("Survey interrupted","The cartographer left the district.");}
                    break;
                case 176 when R("writing")>0:
                    if(Person("author") is {} author&&Civic(author)&&author.Position.DistanceTo(n.Capital)<=24)
                    {
                        Move("writing",-1);
                        if(R("writing")==0){Set("texts",1);Add("courses");Record(author,"Class syllabus","Completed a command syllabus.");}
                    }
                    else {Set("writing",0);Report("Syllabus interrupted","The instructor is no longer at the seat.");}
                    break;
                case 178 when R("partner")>0:
                    if(Person("partner") is not {} partner||Town() is not {} districtTown||!Veteran(partner)||
                        !Civic(partner)||sim.HomeTown(partner.Home)!=districtTown.Id||R("veteran")==0)
                    {Set("partner",0);Report("Veteran delegation","The second household left the delegation.");}
                    break;
            }
        }
    }
}
