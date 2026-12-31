using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class MilitaryCouncil
    {
        private bool Engineer(Citizen c)=>FieldFit(c,n.Id) && c.Unit is UnitKind.Infantry or UnitKind.Archer or UnitKind.Spearman;
        private bool Veteran(Citizen c)=>CanServe(c,n.Id) && c.Unit==null && c.ServiceDays>=3 && !c.Reserved && c.Embarked==0;
        private int Radius=>20+era*3;
        private bool Ranger(Citizen c)=>c.Unit is UnitKind.Scout or UnitKind.Archer or UnitKind.Slinger && Ready(c);
        private int Coverage(out int surveyors)
        {
            int sectors=0;surveyors=0;
            for(int i=0;i<3;i++)
            {
                if(Member(R("ranger"+i)) is not {} c || !Ranger(c))continue;
                surveyors++;
                if(c.Position.DistanceTo(n.Capital)>=18)sectors|=1<<(Sector(c.Position)-1);
            }
            return sectors;
        }
        private static int Count(int mask)=>System.Numerics.BitOperations.PopCount((uint)mask);
        private void ReviewField()
        {
            var force=Force();
            switch(s.Number)
            {
                case 173:
                {
                    Move("field",-1,10);
                    if(R("design")==0)break;
                    var engineer=Member(R("engineer"));
                    if(R("fabricated")>0 && engineer!=null && Quiet(engineer))
                    {Move("work",1,6);engineer.Fatigue=Math.Min(100,engineer.Fatigue+2);}
                    else if(Day-R("begun")>=3)Move("strain",2);
                    break;
                }
                case 174:
                {
                    Move("term",-1);
                    if(R("term")==0)Set("mandate",0);
                    if(R("franchise")>0 && Day-R("session")>=6)Move("strain",1);
                    if(R("mandate")==1)MandateRelation(s,(int)PoliticalInterest.Officers,2);
                    else if(R("mandate")==2)MandateRelation(s,(int)PoliticalInterest.Labour,2);
                    break;
                }
                case 175:
                {
                    int mask=Coverage(out int patrols),spread=Count(mask);
                    Set("sectors",mask);
                    Set("network",R("maps")>0?spread:0);
                    if(spread>=2 && R("maps")>0)
                    {Add("reports",spread);Move("strain",-1);}
                    else if(R("ranger0")+R("ranger1")+R("ranger2")>0)
                        Move("strain",patrols==0?2:1);
                    Move("maps",-1);
                    break;
                }
                case 176 when R("class")>0:
                {
                    var officer=Member(R("student"));
                    if(officer!=null && force!=null && officer.Company==force.Id && Ready(officer))
                    {
                        bool met=PassesCourse(officer,force,R("course"));
                        if(met)Move("practice",1,6);else Move("strain",1);
                    }
                    Move("class",-1);
                    if(R("class")==0)
                    {
                        Set("student",0);Set("practice",0);Move("strain",6);
                        Report("Officer class","The class ended before its practical examination.",-2);
                    }
                    break;
                }
                case 177:
                {
                    int stage=R("stage");
                    if(stage>0)
                    {
                        bool supplies=R("depot")>0 && Majority(force,_=>true);
                        if(!supplies)Move("strain",2);
                        else if(stage==1 && SuppliedAt(force,n.Capital,18))
                        {Set("stage",2);Report("Departure muster","The expedition is supplied and cleared to march.");}
                        else if(stage==2 && Majority(force,c=>c.Position.DistanceTo(n.Capital)>=R("distance")))
                        {
                            Move("remote",1,10);Move("strain",-1);
                            if(R("remote")>=2){Set("stage",3);Report("Outward objective","The force held its distant station. Return the company to the capital.");}
                        }
                        else if(stage==3 && SuppliedAt(force,n.Capital,18))
                        {
                            Add("expeditions");Set("stage",0);Move("strain",-4);
                            foreach(var c in Patrol(force).Where(Ready).Take(16))sim.AddExperience(c,2);
                            Report("Expedition returned",$"{force!.Name} returned with supplies.",4);
                        }
                    }
                    Move("depot",-1);
                    break;
                }
                case 178:
                {
                    if(R("veteran")==0)break;
                    var former=Person("veteran");var t=Town();
                    if(former==null || t==null || !Veteran(former))
                    {
                        Set("veteran",0);Set("rights",0);Set("pension",0);Move("strain",3);
                        Report("Veteran settlement","The former soldier left the programme.");break;
                    }
                    if(sim.HomeTown(former.Home)!=t.Id)
                    {
                        Move("strain",2);Set("rights",0);Set("days",0);break;
                    }
                    Move("days",1,20);
                    if(R("pension")>0)
                    {
                        Move("pension",-1);Move("strain",-1);
                        if(n.Treasury>=s.Reserve+1){n.Spend(Resource.Gold,1);former.Wealth++;Add("paid");}
                        else {Set("pension",0);Move("strain",4);Report("Pension suspended","The treasury reserve protects the remaining funds.",-2);}
                    }
                    if(R("rights")==1)
                    {
                        MandateRelation(s,(int)PoliticalInterest.Officers,3);MandateRelation(s,(int)PoliticalInterest.Labour,-2);
                        if(Day%2==0)Move("strain",1);
                    }
                    if(R("rights")==2)MandateLoyalty(t,1);
                    break;
                }
            }
        }
        private void Siege()
        {
            var engineer=Member(R("engineer"));
            int project=R("design"),price=project==1?4:7;
            Show("Siege guild workshop",$"Design {project} · engineer {engineer?.PersonalName??"none"} · practical days {R("work")}/2 · certificates {R("engineers")}\nPrototype frames use real local timber. To practise, a supplied engineer holds near the capital. Stalled designs add strain after three days. Field accreditation lasts {6+era} days.",
                "A corps of engineers",R("engineers")>=3,"A stalled prototype is draining guild support. Cancel it or complete a certification.");
            Offer("design","Design a mobile ram","Four wood prototype. +10% siege under a certified engineer.",6,project==0 && R("field")==0?6:0,
                ()=>{Set("design",1);Set("begun",Day);},project!=0?"Project in progress.":null);
            Offer("counterweight","Design a counterweight engine","Seven wood prototype. +15% siege, −5% march while deployed.",9,era>=2 && R("field")==0?7:0,
                ()=>{Set("design",2);Set("begun",Day);},project!=0 || era==0?"Needs a free workshop and written plans.":null);
            foreach(var c in Sample().Where(c=>Engineer(c) && Quiet(c)).Take(6))
                Offer("builder-"+c.Id,"Assign · "+c.PersonalName,"Nominate a supplied soldier without changing orders. Replacing the candidate restarts practical work.",0,engineer==null?9:0,
                    ()=>{Set("engineer",c.Id);Set("work",0);},project==0 || engineer==c?"Choose a project and another soldier.":null);
            Offer("frame","Build the prototype",$"Consume {price} wood at the capital. Work begins when the engineer is present.",0,10,
                ()=>{Spend(Resource.Wood,price);Set("fabricated",1);},project==0 || R("fabricated")>0 || !Materials(Resource.Wood,price)?"Needs an unbuilt design and nearby timber.":null);
            Offer("certify","Certify the siege engineer","Record the engineer, award four experience and open field accreditation. Clear six strain.",2,15,
                ()=>{
                    sim.AddExperience(engineer!,4);Set("certified",engineer!.Id);Set("model",project);Set("field",6+era);Set("apprentice",0);Add("engineers");
                    Set("design",0);Set("fabricated",0);Set("work",0);Set("engineer",0);Move("strain",-6);
                },engineer==null || !Quiet(engineer) || R("work")<2?"Need two practical days and an available engineer.":null);
            Offer("scrap","Scrap the prototype","Abandon this project without refund. Clear eight strain.",0,R("strain")>=6?14:0,
                ()=>{Set("design",0);Set("fabricated",0);Set("engineer",0);Set("work",0);Move("strain",-8);},project==0?"No project.":null);
        }
        private void CommandVote()
        {
            int arms=0,civil=0,count=0;
            foreach(var c in Sample())
            {
                if(!(FieldFit(c,n.Id)||Veteran(c)))continue;
                int votes=R("franchise")==1?1+(int)sim.Rank(c):1+Math.Min(4,c.ServiceDays/3);
                if(c.Unit!=null && c.UnpaidServiceDays==0 && c.Happiness>=45)arms+=votes;else civil+=votes;
                count++;
            }
            Show("Service franchise",$"Delegates {count} · service votes {arms} · welfare votes {civil} · mandate {R("mandate")} · days left {R("term")}\nDelegates come from company rolls, local ranks and veteran households. Paid, content troops support military administration. Veterans and unpaid ranks favour welfare.",
                "A settled service franchise",R("resolutions")>=3 && R("strain")==0,"The service electorate is overdue for a vote. Call a session or return powers to civilians.");
            Offer("roll","Convene a rank assembly","Give each delegate one vote plus one per promotion. A vote is expected within six days.",4,
                R("franchise")==0?10:0,()=>{Set("franchise",1);Set("session",Day);},R("franchise")==1?"Rank roll in use.":null);
            Offer("length","Recognise length of service","Give each delegate one vote plus one for every three service days, capped at five votes. Lose two legitimacy.",0,0,
                ()=>{Set("franchise",2);Set("session",Day);Leg(-2);},R("franchise")==2?"Service roll in use.":null);
            Offer("count","Count the service vote",$"Resolve a {5+era}-day mandate. Military wins +10% training and Officer standing, welfare wins +3 happiness and Labour standing. Civilian tie break. Clear six strain.",0,R("term")==0?12:0,
                ()=>{Set("mandate",arms>civil?1:2);Set("term",5+era);Set("session",Day);Set("budget",0);Add("resolutions");Move("strain",-6);},
                count==0 || R("franchise")==0 || R("term")>0?"Needs service delegates, an open assembly and no active mandate.":null);
            Offer("civilian","Restore civilian control","Withdraw the franchise, cancel the mandate and clear all strain for five legitimacy.",0,R("strain")>=6?14:0,
                ()=>{Set("franchise",0);Set("term",0);Set("mandate",0);Set("strain",0);Leg(-5);},R("franchise")==0?"No service franchise.":null);
        }
        private void Patrols()
        {
            int mask=Coverage(out int viable);
            string sectors=string.Join(", ",Enumerable.Range(1,4).Where(i=>(mask&(1<<(i-1)))!=0).Select(i=>Compass[i]));
            Show("Ranger reporting districts",$"Maps {R("maps")} days · fit rangers {viable} · reports {R("reports")} · patrols {sectors}\nDispatch scouts, slingers or archers at least 18 tiles east, south, west or north. Cover two different sectors to relay reports. Each covered mapped district adds 5% scouting.",
                "Eyes on every road",R("reports")>=18 && R("network")>=3,"Isolated patrols have lost contact. Refresh maps or recall the reporting network.");
            // Keep emergency food and payroll ahead of optional map purchases.
            bool needed=R("maps")<=1 && n.MealCoverage>=.95f && n.Amount(Resource.Food)>=sim.Rules.Meal*sim.Population(n.Id)
                && n.MissedPay is not {Count:>0} && (viable>0 || Sample().Any(Ranger));
            Offer("maps","Survey patrol territories",$"Prepare maps for {7+era} days and clear five strain.",R("chart")==1?1:4,needed?12:0,
                ()=>{Set("maps",7+era);Set("chart",0);Move("strain",-5);},R("maps")>3?"Maps current.":null);
            for(int i=0;i<3;i++)
            {
                int slot=i;string key="ranger"+i;
                if(R(key)==0)continue;
                Offer("leave"+slot,"Relieve · "+(Person(key)?.PersonalName??"missing ranger"),"Release the patrol role without changing any movement orders.",0,Member(R(key))==null?10:0,
                    ()=>Set("ranger"+slot,0));
            }
            int vacancy=0;while(vacancy<3 && R("ranger"+vacancy)!=0)vacancy++;
            foreach(var c in Sample().Where(Ranger).Take(9))
                Offer("ranger-"+c.Id,"Enrol · "+c.PersonalName,$"Current sector {Compass[Sector(c.Position)]}. The ranger reports at dawn while fed and paid.",0,
                    c.Position.DistanceTo(n.Capital)>=18?9:0,()=>Set("ranger"+vacancy,c.Id),
                    vacancy>=3 || R("ranger0")==c.Id || R("ranger1")==c.Id || R("ranger2")==c.Id?"Requires a free patrol slot and a fresh ranger.":null);
            Offer("recall","Recall reporting parties","End all reporting obligations, clear strain and surrender two trust.",0,R("strain")>=6?14:0,
                ()=>{for(int i=0;i<3;i++)Set("ranger"+i,0);Set("strain",0);Set("network",0);Trust(-2);},viable==0 && R("strain")==0?"No patrols.":null);
            Offer("dispatch","Send local dispatches","Extend existing maps for two days and clear two strain.",2,0,
                ()=>{Move("maps",2);Move("strain",-2);},R("maps")==0?"First survey the district.":null);
        }
        private void Academy()
        {
            var student=Member(R("student"));
            Show("Field officer class",$"{student?.PersonalName??"No student"} · course {R("course")} · practical days {R("practice")} · class {R("class")} days left\nCommand requires a student already leading a company or wing with its majority within 12 tiles. Logistics requires a majority with sound kit and two field meals or low hunger. Both require paid and healthy troops.",
                "A field faculty",R("graduates")>=3 && R("strain")==0,"An officer class failed its deadline. Extend training or review the curriculum.");
            int duration=6+era+R("texts")*2;
            Offer("class","Open an officer class",$"Fund {duration} days of practical instruction. A missed deadline costs six strain.",5,
                R("class")==0 && Companies().Any(co=>Member(co.Commander) is {} lead&&Ready(lead))?8:0,
                ()=>{Set("class",duration);Set("texts",0);},R("class")>0?"Class in session.":null);
            foreach(var c in Companies().Select(co=>Member(co.Commander)).OfType<Citizen>().Where(Ready).Take(5))
                foreach(int type in new[]{1,2})
                    Offer((type==1?"lead-":"supply-")+c.Id,(type==1?"Command · ":"Logistics · ")+c.PersonalName,
                        "Enter the company commander for three qualifying days. This does not change the chain of command.",0,type==1?8:7,
                        ()=>{Set("student",c.Id);Set("corps",c.Company);Set("course",type);Set("practice",0);},
                        R("class")==0 || student!=null?"Requires an open class without a student.":null);
            Offer("examine","Hold the field examination",$"Graduate the student with {4+era} experience. Clear five strain and end the class.",1,14,
                ()=>{sim.AddExperience(student!,4+era);Set("graduate",student!.Id);Add("graduates");Set("student",0);Set("class",0);Set("practice",0);Move("strain",-5);},
                student==null || Force() is not {} force || !PassesCourse(student,force,R("course")) || R("practice")<3?"Needs three practical days and a serving candidate who still qualifies.":null);
            Offer("review","Review the curriculum","Clear six strain. Close the class and void its practical record.",3,R("strain")>=6?15:0,
                ()=>{Set("student",0);Set("class",0);Set("practice",0);Move("strain",-6);},R("strain")==0 && R("class")==0?"No outstanding curriculum.":null);
            Offer("extend","Extend practical training","Buy three additional class days for two legitimacy.",4,R("class")<=2 && student!=null?10:0,
                ()=>{Move("class",3);Leg(-2);},R("class")==0 || R("class")>9?"Requires a short active class.":null);
        }
        private void Expedition()
        {
            int stage=R("stage"),distance=36+era*6;
            Show("Staged expedition",$"{Force()?.Name??"No expedition"} · stage {stage}/3 · support {R("depot")} days · distant days {R("remote")}/2 · returns {R("expeditions")}\nMuster a supplied majority within 18 tiles. Operate at least {s.Read("distance",distance)} tiles out for two days. Return within 18. Logistics contracts never replace the company’s rations.",
                "There and back",R("expeditions")>=3,"The supply contract has failed. Replenish the company and renew depot support or end the campaign.");
            Offer("depot","Open a forward supply contract",$"Provide {8+era} days of support. Troops still need actual rations. Clear four strain.",6,R("depot")<=2?10:0,
                ()=>{Set("depot",8+era);Move("strain",-4);},R("depot")>3?"Support is active.":null);
            foreach(var c in Companies().Take(8))
                Offer("expedition-"+c.Id,"Commission · "+c.Name,"Begin the assembly stage. Maintain existing movement, supply and combat orders.",0,SuppliedAt(c,n.Capital,18)?8:0,
                ()=>{Set("corps",c.Id);Set("stage",1);Set("distance",distance);Set("remote",0);Set("station",0);},
                    stage!=0 || R("depot")==0 || !Majority(c,_=>true)?"Needs a free, supplied company and depot support.":null);
            Offer("abort","End the expedition","Cancel the obligation without ordering a retreat. Lose three legitimacy and clear six strain.",0,R("strain")>=6?15:0,
                ()=>{Set("corps",0);Set("stage",0);Move("strain",-6);Leg(-3);},stage==0?"No expedition.":null);
            Offer("stores","Requisition pack frames","Spend two nearby wood to add three logistical support days. No food is created.",0,R("depot")<3 && stage>0?11:0,
                ()=>{Spend(Resource.Wood,2);Move("depot",3);},R("depot")==0 || !Materials(Resource.Wood,2) || R("depot")>9?"Needs two available wood and a running depot.":null);
        }
        private void Veterans()
        {
            var former=Person("veteran");var t=Town();
            Show("Veterans’ settlement charter",$"{t?.Name??"Unassigned town"} · {former?.PersonalName??"No delegate"} · service {former?.ServiceDays??0} days · pension {R("pension")} days · paid {R("paid")}\nA discharged veteran qualifies after three service days and must reside in the selected town. Privileged service votes gradually increase civilian discontent.",
                "An honourable retirement",R("settled")>=2 && R("paid")>=6,"The veteran settlement is disputed. Pay arrears or relinquish reserved seats.");
            foreach(var town in sim.VotingTowns(n))
                Offer("town-"+town.Id,"Designate · "+town.Name,"Reserve representation for a discharged resident of this town. No household will be moved.",0,t==null?9:0,
                    ()=>Set("district",town.Id),t==town || former!=null?"Return representation before changing towns.":null);
            var nominee=t==null?null:Sample().Where(c=>Veteran(c) && sim.HomeTown(c.Home)==t.Id &&
                c.Id!=R("last") && c.Id!=n.Leader?.Citizen).MaxBy(c=>c.ServiceDays);
            Offer("grant","Grant veteran settlement rights",$"Recognise {nominee?.PersonalName??"an eligible veteran"} and fund {4+era} pension days. Each pension payment transfers one treasury gold while respecting the reserve.",5,12,
                ()=>{Set("veteran",nominee!.Id);Set("pension",4+era);Set("days",0);Set("partner",0);Add("settled");},former!=null || nominee==null?"Needs a new veteran housed in the selected town.":null);
            foreach(int mode in new[]{1,2})
                Offer("privilege"+mode,mode==1?"Reserve service votes":"Elect a municipal delegate",
                    mode==1?"Officer standing +3 daily. Labour −2 daily. Two days add one strain.":"Improve local loyalty by one daily. No privileged vote.",0,
                    mode==2 && R("strain")>=4?12:mode==1 && R("strain")<2?8:0,
                    ()=>Set("rights",mode),former==null || t==null || sim.HomeTown(former.Home)!=t.Id || R("rights")==mode?"Requires an eligible delegate and a new privilege.":null);
            Offer("pension","Renew veteran pensions","Schedule another four payments. Clear three strain. Payments stop if the treasury reserve is threatened.",0,n.Treasury>=s.Reserve+5?8:0,
                ()=>{Set("pension",4);Move("strain",-3);},former==null || R("pension")>0 || n.Treasury<s.Reserve+4?"Needs a delegate and four gold above reserve.":null);
            Offer("relinquish","Release reserved representation","End future payments and clear six strain. The veteran retains their home and wealth.",0,R("strain")>=6 || R("days")>=10?14:0,
                ()=>{Set("last",R("veteran"));Set("veteran",0);Set("rights",0);Set("pension",0);Move("strain",-6);},former==null && R("strain")==0?"No representative.":null);
        }
    }
}

public sealed partial class NationPolicy
{
    internal static void LegionEffects(SeatState s,Action<E,float> change)
    {
        int R(string key)=>s.Read(key);
        if(R("strain")>=6)change(E.Happiness,-2);
        switch(s.Number)
        {
            case 166:change(E.Archery,.02f*Math.Min(5,R("qualified")));break;
            case 167:if(R("days")>0 && R("strain")<6)change(E.Fortification,.1f);break;
            case 168:
                if(R("focus")==1){change(E.TowerDamage,.03f*R("readiness"));change(E.Repairs,-.05f);}
                if(R("focus")==2){change(E.Repairs,.03f*R("readiness"));change(E.Training,-.04f);}
                break;
            case 169:change(E.Recovery,.02f*Math.Min(4,R("honours")));break;
            case 170:if(R("term")>0)change(E.Training,-.05f);break;
            case 171:if(R("corps")>0)change(E.Fortification,.06f);break;
            case 172:if(R("elite")>=5)change(E.Influence,.07f);break;
            case 173 when R("field")>0:
                change(E.Siege,R("model")==2?.15f:.1f);if(R("model")==2)change(E.March,-.05f);break;
            case 174:
                if(R("mandate")==1)change(E.Training,.10f);
                if(R("mandate")==2)change(E.Happiness,3);break;
            case 175:change(E.Scouting,.05f*R("network"));break;
            case 176:change(E.Training,.02f*Math.Min(5,R("graduates")));break;
            case 177:if(R("stage")>0 && R("depot")>0)change(E.March,.08f);break;
            case 178:if(R("rights")==2)change(E.Housebuilding,.08f);break;
        }
    }
}
