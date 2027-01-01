namespace Sovereign.Core;

public sealed record EraGate(int Common,int Fields,int Foundations,bool Learning,bool Services,bool Supplies,bool Civic,bool Final)
{
    public int Evidence => (Learning?1:0)+(Services?1:0)+(Supplies?1:0)+(Civic?1:0);
    public bool Met => Common>=(Final?10:8)&&Fields>=(Final?5:4)&&Foundations==2&&Evidence>=2;
    public string Summary => $"Foundations {Foundations}/2   ·   Discoveries {Common}/{(Final?10:8)}   ·   Fields {Fields}/{(Final?5:4)}   ·   Evidence {Evidence}/2";
}
public sealed partial class Simulation
{
    public static int NeededTier(int age)=>age switch {<=3=>1,<=6=>2,<=9=>3,<=12=>4,<=15=>5,_=>6};
    public static BuildingKind College(int tier)=>tier switch
    {
        1=>BuildingKind.EldersCircle,2=>BuildingKind.School,3=>BuildingKind.University,
        4=>BuildingKind.ResearchInstitute,5=>BuildingKind.ComputingCentre,_=>BuildingKind.Spaceport
    };
    public int TeachingTier(Building site)
    {
        if(!HasAges)return Facility(site.Kind);
        return site.Kind switch
        {
            BuildingKind.EldersCircle or BuildingKind.TownHall or BuildingKind.MeetingHouse=>1,
            BuildingKind.ResearchInstitute=>4,BuildingKind.ComputingCentre=>5,
            BuildingKind.Spaceport or BuildingKind.Observatory=>6,_=>Facility(site.Kind)
        };
    }
    public string StudySiteName(int tier)=>HasAges? tier==1?"Hearth or Elders’ Circle":Rules.Buildings[College(tier)].Name:FacilityName(tier);
    private void PrepareEra(Nation n,Building seat)
    {
        var k=n.Knowledge!;
        var tier=NeededTier(k.Age);
        if(tier>1)
        {
            var kind=College(tier);
            var place=Enumerable.Range(0,24).Select(i=>n.Capital+Point.Polar(i*MathF.PI/12,12))
                .First(p=>Terrain.Walkable(p)&&FootprintProblem(kind,p,Rules.Buildings[kind].Radius,null)==null);
            seat=AddBuilding(n.Id,kind,place,1);
        }
        if(k.Age>=4)n.Stock[(int)Resource.Iron]+=12;
        if(k.Age>=9)n.Stock[(int)Resource.Steel]+=8;
        if(k.Age>=10){n.Stock[(int)Resource.Tools]+=10;n.Stock[(int)Resource.Fuel]+=24;}
        if(n.Computer||k.Age>1) AppointLearner(n.Id,0,seat.Id);
    }
    public string? AppointLearner(int id,int person=0,int building=0)
    {
        var k=Studies(id);
        var n=State.Nations[id];
        int need=n.Research.Queue.Count>0?Rules.Technologies[n.Research.Queue[0]].Facility:NeededTier(k.Age);
        var site=ReviewSites(id).Where(b=>b.Nation==id&&b.Health>0&&b.Complete&&TeachingTier(b)>0&&
            (building==0||b.Id==building)&&!BlocksMovement(id,BuildingEntrance(b))).OrderByDescending(b=>TeachingTier(b)).ThenBy(b=>b.Id).FirstOrDefault();
        if(site==null||TeachingTier(site)<need&&building==0)
        {
            var blocked=ReviewSites(id).FirstOrDefault(b=>b.Nation==id&&b.Health>0&&b.Complete&&
                (building==0||building==b.Id)&&TeachingTier(b)>=need&&BlocksMovement(id,BuildingEntrance(b)));
            return blocked==null?"Build or reopen "+StudySiteName(need):$"Clear the entrance to {StudySiteName(TeachingTier(blocked))} #{blocked.Id}";
        }
        var c=ReviewRoster(id).Where(c=>c.Nation==id&&(person==0||c.Id==person)&&CanOrder(c,id)&&
            c.Cargo==0&&c.WorkOrder==WorkerOrder.Automatic&&c.Supply==null&&c.Freight==null&&c.Resupply==null&&
            c.Migration==null&&c.Court==null&&c.PendingTasks is not {Count:>0} &&
            (c.Workplace==0||c.Workplace==site.Id||TeachingTier(State.Buildings.GetValueOrDefault(c.Workplace)??site)>0))
            .OrderByDescending(c=>c.Workplace==site.Id).ThenByDescending(c=>c.Id==k.Lead)
            .ThenBy(c=>c.Position.DistanceTo(site.Position)).FirstOrDefault();
        if(c==null)return "Release an adult worker with empty hands";
        if(c.Workplace!=site.Id)
        {
            if(Workers(site.Id)>=StaffingLimit(site))return "Open a teaching position";
            Release(c);Assign(c,site);
        }
        AppointFaculty(id,c,site);
        return null;
    }

    // A direct workplace command may add faculty without displacing the lead.
    private void AppointFaculty(int id, Citizen scholar, Building site, bool retainLead = false)
    {
        var k = Studies(id);
        if (retainLead && k.Lead != 0 && k.Lead != scholar.Id &&
            State.Citizens.TryGetValue(k.Lead, out var lead) && lead.Nation == id && lead.Health > 0 &&
            lead.Workplace == k.Site && State.Buildings.TryGetValue(lead.Workplace, out var oldCampus) &&
            oldCampus.Health > 0 && oldCampus.Nation == id && oldCampus.Complete && TeachingTier(oldCampus) > 0)
            return;
        k.Lead = scholar.Id;
        k.Site = site.Id;
    }
    public string? AddAssistant(int id)
    {
        var lead=Studies(id).Lead;
        var site=ReviewSites(id).Where(b=>b.Complete&&b.Health>0&&b.Nation==id&&TeachingTier(b)>0&&
            Workers(b.Id)<StaffingLimit(b)&&!b.BlockAutomaticCrew).OrderByDescending(b=>TeachingTier(b)).FirstOrDefault();
        if(site==null)return "Open a teaching vacancy at a school or circle.";
        foreach(var c in IdleWorkers(id).OrderByDescending(c=>Aptitude(c.Id)))
        {
            if(c.Id==lead||c.WorkOrder!=WorkerOrder.Automatic||AppointLearner(id,c.Id,site.Id)!=null)continue;
            if(lead>0)Studies(id).Lead=lead;
            return null;
        }
        return "Release a free worker to join the faculty.";
    }
    // The catalogue is immutable. Completed studies, services and residents
    // below are read live for each review, including after a staffing change.
    private static class GateStudies
    {
        internal static readonly ILookup<int,Discovery> Common=
            AgeBook.Current.Technologies.Where(d=>d.Common).ToLookup(d=>d.Age);
    }
    public EraGate GateProgress(int id)
    {
        var n=State.Nations[id];var k=Studies(id);
        int completed=0,foundations=0;
        uint fields=0;
        foreach(var d in GateStudies.Common[k.Age])
            if(n.Research.Completed.Contains(d.Id))
            {
                completed++;
                if(d.Foundation)foundations++;
                fields|=1u<<(int)d.Field;
            }
        int pop=Population(id);
        bool seat=false;int services=0;
        foreach(var b in NationalSites(id))
        {
            if(!b.Complete||b.Health<=0)continue;
            if(b.Kind==BuildingKind.TownHall||b.Id==n.SeatBuilding)seat=true;
            if(services<2 && (b.Kind==BuildingKind.House&&Residents(b.Id)>0 || Workers(b.Id)>0 && OnDuty(b))) services++;
            if(seat&&services>=2)break;
        }
        return new(completed,System.Numerics.BitOperations.PopCount(fields),foundations,
            k.DaysLearning>=2 && (pop<5||ReviewRoster(id).Where(c=>c.Nation==id&&c.Home!=0).Take(5).Count()==5),
            services>=2 || k.ImprovedDay>=k.Entered[k.Age],
            FoodDays(id,Math.Max(1,pop))>=3&&k.MaterialDay>=k.Entered[k.Age],seat&&k.CivicDays>=2,
            k.Age==State.World.Ages!.Ceiling);
    }
    public string CourseTitle(int id)
    {
        var k=Studies(id);
        return k.Course switch
        {
            AppliedCourse.Food=>k.Age switch{<3=>"Seed reserves",<10=>"Irrigation methods",<15=>"Food preservation",_=>"Closed agriculture"},
            AppliedCourse.Construction=>k.Age switch{<5=>"Stronger joints",<9=>"Masons’ apprenticeships",<14=>"Standard components",_=>"Adaptive buildings"},
            AppliedCourse.Recovery=>k.Age switch{<5=>"Care circles",<10=>"Community nursing",_=>"Preventive care"},
            AppliedCourse.Research=>k.Age switch{<4=>"Oral histories",<10=>"Archival methods",_=>"Research exchanges"},
            _=>k.Age switch{<4=>"Winter stores",<10=>"Stocktaking",_=>"Distribution reliability"}
        };
    }
    public int CourseCount(int id,AppliedCourse course)
    {
        var k=Studies(id);
        return k.Refinements?[(int)course]??(course==AppliedCourse.Storage?k.Repeat:0);
    }
    public static float CourseBonus(int count)=>Math.Min(8,count)*.01f+Math.Min(8,Math.Max(0,count-8))*.005f;
    public bool ChooseCourse(int id,AppliedCourse course)
    {
        if(!HasAges||!Enum.IsDefined(course)||Studies(id) is not {Capstone:true,Commissioned:false} k)return false;
        k.Course=course;
        return true;
    }
    public string ProjectTitle(int id)
    {
        var k=Studies(id);
        if(k.Age<State.World.Ages!.Ceiling)return AgeBook.Current.Ages[k.Age-1].Project;
        if(k.Capstone)return $"{CourseTitle(id)} · {CourseCount(id,k.Course)+1}";
        return k.Age switch{1=>"Oral knowledge gathering",6=>"Grand compendium",16=>"Planetary observatory programme",
            _=>AgeBook.Name(k.Age)+" public exhibition"};
    }
    public float ProjectWork(int id)
    {
        var k=Studies(id);
        return State.World.Ages!.Scale(AgeBook.Current.Ages[k.Age-1].Work*(k.Capstone?1+Math.Min(12,k.Repeat)*.25f:1))*
            (k.LabourProject?2:1)*(k.Capstone&&k.Synthesis?.5f:1);
    }
    public string? CommissionAge(int id)
    {
        var n=State.Nations[id];var k=Studies(id);
        if(k.Commissioned||k.Ready)return "Already commissioned";
        if(k.Advancement==AdvancementPolicy.Hold)return "Advancement is on hold";
        var gate=GateProgress(id);
        if(!gate.Met)return gate.Summary;
        if(n.Research.Paused)return "Resume research first";
        int tier=NeededTier(k.Age);
        if(ResearchStaff(id,tier)==0)return "Staff "+StudySiteName(tier);
        var at=ResearchLocation(id,tier);
        var cost=ProjectCost(id);
        k.LabourProject=k.Endowment==0&&!CanPayNearby(id,cost,at);
        if(k.Endowment>0)k.Endowment--;
        else if(!k.LabourProject)foreach(var (r,v) in cost)SpendNear(id,r,v,at);
        k.Commissioned=true;k.Transition=0;
        return null;
    }
    public Dictionary<Resource,float> ProjectCost(int id)=>new(){[Resource.Wood]=2+CurrentAge(id)/4,[Resource.Gold]=2+CurrentAge(id)};
    public (int Ready,int Required,int Deadline) FrontierQuorum()
    {
        var f=State.Frontier!;
        var nations=State.Nations.Where(n=>ProtectionOf(n.Id)==null&&Population(n.Id)>0).ToArray();
        int days=(int)Math.Ceiling(AgeBook.Current.Ages[f.Open-1].Deadline*State.World.Ages!.Cost);
        return (nations.Count(n=>n.Knowledge!.Age==f.Open&&n.Knowledge.Ready),Math.Max(1,(nations.Length+1)/2),
            f.FirstReady==0?0:f.FirstReady+days);
    }
    private void ResolveFrontier()
    {
        var settings=State.World.Ages!;var f=State.Frontier!;
        if(!settings.Independent&&f.Open<settings.Ceiling&&State.Nations.Any(n=>Studies(n.Id).Ready&&CurrentAge(n.Id)==f.Open&&Population(n.Id)>0))
        {
            if(f.FirstReady==0)f.FirstReady=Day;
            var vote=FrontierQuorum();
            if(vote.Ready>=vote.Required||Day>=vote.Deadline){f.Open++;f.FirstReady=0;}
        }
        foreach(var n in State.Nations)
        {
            var k=n.Knowledge!;
            if(!k.Ready||k.Age>=settings.Ceiling||!settings.Independent&&k.Age>=f.Open||Population(n.Id)==0)continue;
            k.Age++;k.Entered[k.Age]=Day;k.Ready=false;k.Transition=0;k.DaysLearning=k.CivicDays=0;
            var title=AgeBook.Name(k.Age)+" Age";
            var next=AgeBook.Current.Technologies.First(d=>d.Age==k.Age&&d.Foundation);
            k.Chronicle.Add(new(){Day=Day,Id="entry",Era=k.Age,Lead=k.Lead,Site=k.Site,Source=next.Name});
            Record(HistoricalEventKind.Technology,n.Id,k.Lead,title,n.Capital,"Age entered");
            Sound?.Invoke(GameCue.NewAge,n.Capital,n.Id);
            Tell(n.Id,$"{n.Name} entered the {title} on day {Day}. Next · {next.Name} — {next.Outcome}.");
            FillStudyQueue(n);
        }
    }
    private void AgePriorities(Nation n, Building[] buildings, int people, List<BuildingKind> priority)
    {
        int tier=NeededTier(CurrentAge(n.Id));
        bool Has(BuildingKind kind)=>buildings.Any(s=>s.Kind==kind&&s.Health>0);
        if(people>=16&&n.MealCoverage>=.99f&&n.Amount(Resource.Wood)>60&&n.Amount(Resource.Stone)>35)
        {
            foreach(var facility in new[]{BuildingKind.Forge,BuildingKind.Clinic,BuildingKind.PrintingHouse,BuildingKind.Hospital,BuildingKind.PowerStation,BuildingKind.VehiclePlant,BuildingKind.Airfield,BuildingKind.RoboticsWorks})
                if(!Has(facility)&&BuildLock(n.Id,facility)==null)
                {priority.Add(facility);break;}
        }
        if(!buildings.Any(s=>TeachingTier(s)>=tier&&s.Health>0))
            priority.Insert(0,College(tier));
        // A learner on leave, a held Age or a long work multiplier can
        // keep cultivation out of reach for a generation. Size gathering
        // crews to the current population before the food reserve runs dry.
        int camps=buildings.Count(s=>s.Health>0&&s.Kind==BuildingKind.GatheringCamp);
        bool vulnerable=FoodDays(n.Id,people)<8||n.MealCoverage<.98f;
        int target=Math.Max(1,(people+3)/4);
        if(!Has(BuildingKind.Farm)&&(camps==0||vulnerable&&camps<target)&&
            !buildings.Any(s=>s.Kind==BuildingKind.GatheringCamp&&!s.Complete))
            priority.Insert(0,BuildingKind.GatheringCamp);
        if(n.Amount(Resource.Stone)<32&&!Has(BuildingKind.Quarry))priority.Insert(0,BuildingKind.Quarry);
        if(n.Amount(Resource.Wood)<50&&!Has(BuildingKind.LumberCamp))priority.Insert(0,BuildingKind.LumberCamp);
        if(people>=8&&tier<=2&&n.SeatLostDay==0&&n.MealCoverage>=.99f&&(NeedsMarketIncome(n)||EarlySupplyGap(n))&&
            !FoodPressure(n,people)&&buildings.Any(b=>b.Complete&&FoodWork(b)))
        {
            void First(BuildingKind kind)
            {
                if(Has(kind))return;
                priority.Remove(kind);
                priority.Insert(0,kind);
            }
            // Build up a saleable surplus while waiting for commercial study.
            // The ordinary technology, payment and site checks still apply.
            if(n.Amount(Resource.Stone)<100)First(BuildingKind.Quarry);
            if(n.Amount(Resource.Wood)<140)First(BuildingKind.LumberCamp);
            if(people>=12)First(BuildingKind.Marketplace);
        }
        if(n.SeatLostDay==0 && n.MealCoverage>=.99f &&
            (people>=12 && LateMarketGap(n) || FoundingTrade(n,people,false)) &&
            !Has(BuildingKind.Marketplace) && !FoodPressure(n,people) && buildings.Any(b=>b.Complete && b.Health>0 && FoodWork(b)))
        {
            priority.Remove(BuildingKind.Marketplace);
            priority.Insert(0,BuildingKind.Marketplace);
        }
        // When cultivation is finally available, do not put another
        // foraging camp ahead of the first field during a food emergency.
        if(n.Computer && n.ConstructionAutomation && !n.Administration.Paused && HasFood &&
            FoodPlan(n.Id) is { Automation:true, Farm:true, Build:true } && n.SeatLostDay==0 &&
            vulnerable && camps>0 && !Has(BuildingKind.Farm) && FoodDays(n.Id,people)<5 &&
            BuildLock(n.Id,BuildingKind.Farm)==null)
        {
            priority.Remove(BuildingKind.Farm);
            priority.Insert(0,BuildingKind.Farm);
        }
        priority.RemoveAll(kind=>BuildLock(n.Id,kind)!=null);
    }
    private void ReviewProgression(Nation n)
    {
        var k=n.Knowledge!;var r=n.Research;
        if(n.Administration.Paused||r.Paused)return;
        FillStudyQueue(n);
        bool auto=n.Computer||k.Management==StudyManagement.Automatic;
        if(auto&&r.Queue.Count==0&&k.Plan.Count==0&&!k.Commissioned&&!k.Ready)
        {
            var g=GateProgress(n.Id);
            if(!g.Met || k.Capstone&&(!k.RepeatOn||k.Repeat>=2))
            {
                var best=NextGoal(n,g);
                if(best!=null)PlanStudy(n.Id,best.Id);
            }
        }
        if(!k.Commissioned&&!k.Ready&&k.Advancement==AdvancementPolicy.Automatic&&
            (!k.Capstone||k.RepeatOn&&(k.Repeat<2||r.Queue.Count==0||Day%24==n.Id%24)))
        {
            if(n.Computer&&k.Capstone)ChooseCourse(n.Id,FoodDays(n.Id,Math.Max(1,Population(n.Id)))<6?AppliedCourse.Food:(AppliedCourse)(k.Repeat%5));
            CommissionAge(n.Id);
        }
        if(auto && ResearchStaff(n.Id,NeededTier(k.Age))==0)AppointLearner(n.Id);
    }
    public string? StartForaging(int id,int seat)
    {
        if(!HasAges||!State.Buildings.TryGetValue(seat,out var hearth)||hearth.Kind!=BuildingKind.TownHall||
            hearth.Health<=0||!hearth.Complete||hearth.Nation!=id)return "Select a functioning Hearth";
        var k=Studies(id);
        if(k.ReliefSeat!=0)return "Already foraging";
        if(k.Age!=1||k.ReliefDays>=3)return "No emergency shifts left";
        var n=State.Nations[id];
        if(n.Amount(Resource.Wood)>=10&&FoodDays(id,Math.Max(1,Population(id)))>=2)
            return "Only for a shortage of food or wood";
        if(hearth.Design!.Order!="")return "Finish the current order";
        if(Workers(seat)==0&&AppointLearner(id,0,seat) is string why)return why;
        k.ReliefSeat=seat;
        return null;
    }

    private void ForageShift(Nation n,Knowledge k)
    {
        if(k.ReliefSeat==0)return;
        if(k.ReliefDays>=3||k.Age!=1||!State.Buildings.TryGetValue(k.ReliefSeat,out var seat)||
            seat.Nation!=n.Id||seat.Health<=0||seat.Kind!=BuildingKind.TownHall)
        {
            k.ReliefSeat=0;k.ReliefSeconds=0;
            return;
        }
        if(!OnDuty(seat)||seat.Design!.Paused||seat.Design.Order!="")return;
        if(++k.ReliefSeconds<Rules.SecondsPerDay)return;
        k.ReliefSeat=0;k.ReliefSeconds=0;k.ReliefDays++;
        // A full teaching shift is spent gathering. The three shifts belong to
        // the nation and cannot be refreshed by rebuilding its seat.
        float Add(Resource material,float amount)
        {
            amount=Math.Clamp(FactoryFreeSpace(seat,material),0,amount);
            if(!HasLocalInventories)return n.Store(material,amount,Storage(n.Id,material));
            seat.Inventory??=new float[Nation.ResourceCount];
            seat.Inventory[(int)material]+=amount;n.Stock[(int)material]+=amount;
            n.ProducedToday[(int)material]+=amount;
            return amount;
        }
        float food=HasFood ? EmergencyHarvest(n,seat) : Add(Resource.Food,5),wood=Add(Resource.Wood,10);
        Tell(n.Id,$"Foragers brought home {food:0.#} food and {wood:0.#} wood. {3-k.ReliefDays} shifts remain.");
    }
    private IEnumerable<byte> StudyProjects()
    {
        foreach(var n in State.Nations)
        {
            if (SliceDue) yield return 0;
            var k=Studies(n.Id);
            ForageShift(n,k);
            if(k.Lead!=0||k.Commissioned)ReviewFacultyLead(n);
            if(Day!=k.LastReview)
            {
                k.LastReview=Day;
                using (ProfileTicks?.Track("Age.ReviewHeritage")) ReviewHeritage(n);
                using (ProfileTicks?.Track("Age.ReviewLearning")) ReviewLearning(n);
                if(n.Computer&&!n.Administration.Paused&&k.Age==1&&k.ReliefDays<3&&k.ReliefSeat==0&&
                    (n.Amount(Resource.Wood)<8||FoodDays(n.Id,Math.Max(1,Population(n.Id)))<1.5f))
                {
                    var hearth=ReviewSites(n.Id).FirstOrDefault(b=>b.Nation==n.Id&&b.Kind==BuildingKind.TownHall&&b.Complete&&b.Health>0);
                    if(hearth!=null)StartForaging(n.Id,hearth.Id);
                }
                if(SliceDue)yield return 0;
                using (ProfileTicks?.Track("Age.ServiceDay")) ServiceDay(n);
                if(SliceDue)yield return 0;
                using (ProfileTicks?.Track("Age.ModerniseForce")) ModerniseForce(n);
                using (ProfileTicks?.Track("Age.ReviewProgression")) ReviewProgression(n);
            }
            if(k.Capstone&&k.LastAttendance!=Day&&ResearchStaff(n.Id,NeededTier(k.Age))>0&&n.MealCoverage>=.9f)
            {
                k.OperatingDays=k.LastAttendance==Day-1?k.OperatingDays+1:1;
                k.LastAttendance=Day;
            }
            if(n.Research.Paused||!k.Commissioned||k.Advancement==AdvancementPolicy.Hold)continue;
            int staff=ResearchStaff(n.Id,NeededTier(k.Age));if(staff==0)continue;
            k.Transition+=ResearchOutput(n.Id,staff);
            if(k.Transition<ProjectWork(n.Id))continue;
            k.Commissioned=false;
            if(k.Age==State.World.Ages!.Ceiling)
            {
                string title=ProjectTitle(n.Id);
                if(k.Capstone)
                {
                    k.Refinements??=[k.Repeat,0,0,0,0];
                    k.Refinements[(int)k.Course]++;
                    k.Repeat++;
                    k.PublicBenefitUntil=Math.Max(k.PublicBenefitUntil,Day+12);k.Synthesis=false;
                }
                else
                {
                    k.Capstone=true;
                    Sound?.Invoke(GameCue.NewAge,n.Capital,n.Id);
                }
                _researchFactors.Clear();
                if(k.Repeat>1)k.Chronicle.RemoveAll(e=>e.Id=="refinement");
                k.Chronicle.Add(new(){Id=k.Repeat>0?"refinement":"exhibition",Era=k.Age,Day=Day,Lead=k.Lead,Site=k.Site,Source=title});
                if(k.Repeat<=1)Record(HistoricalEventKind.Technology,n.Id,k.Lead,title,n.Capital,"Commissioned");
                k.Transition=0;Tell(n.Id,title+" completed.");
            }
            else k.Ready=true;
        }
        ResolveFrontier();
    }
}
