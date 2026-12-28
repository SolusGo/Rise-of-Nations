using Sovereign.Core;
using System.Text.Json;
internal static partial class AgesChecks
{
    private static void Identity(Balance rules,int seed)
    {
        var known=rules.Nations.Defaults;
        var book=AgeBook.Current;
        var start=Simulation.New(rules,seed,known,new(Ages:new(16,16)));
        for(int i=0;i<known.Length;i++)
        {
            var code=AgeBook.Origins[i];
            var speciality=book.Technologies.Single(d=>d.Eligibility=="origin/"+code);
            Check(start.Eligible(i,speciality),"Missing origin");
            var n=start.State.Nations[i];
            n.Profile=n.Profile! with {Name="Another name"};
            Check(start.Eligible(i,speciality),"Rename lost origin");
            n.Profile=known[i] with {OriginId=null};
            Check(!start.Eligible(i,speciality),"Lookalike acquired origin");
        }

        foreach(var d in book.Technologies.Where(d=>d.Eligibility.StartsWith("government/")))
        {
            var n=start.State.Nations[0];var g=Enum.Parse<Government>(d.Eligibility[11..]);
            n.Profile=n.Profile! with {Government=g};
            Check(start.Eligible(0,d),"Missing speciality "+d.Id);
            n.Research.Completed.Add(d.Id);
            var field=d.Effects.Keys.First();float enabled=start.ResearchFactor(0,field);
            n.Profile=n.Profile with {Government=rules.Nations.Governments.Keys.First(other=>other!=g)};
            Check(start.ResearchFactor(0,field)<enabled&&!start.Eligible(0,d)&&n.Research.Completed.Contains(d.Id),"Government effect still active "+d.Id);
            n.Research.Completed.Remove(d.Id);
        }
        Console.WriteLine("Origin identity, lookalikes, historical credit and eight government transitions passed.");
        var civic=rules.Nations.Governments.First(pair=>pair.Value.Group==GovernmentGroup.Civic);
        var w=Simulation.New(rules,seed,[known[0] with {Government=civic.Key,Traits=civic.Value.Traits.Take(2).ToArray()}],
            new(Nations:1,Ages:new(6)));
        var gov=w.State.Nations[0];var institution=gov.Profile!;
        var campus=w.State.Buildings.Values.Single(b=>b.Kind==BuildingKind.School);
        var lecture=Simulation.Works.Single(o=>o.Study=="public-lectures");
        Check(w.OrderWorks(0,campus,lecture)!=null,"Offered unlearned lecture");
        gov.Research.Completed.Add(lecture.Study);
        Check(w.OrderWorks(0,campus,lecture)==null,"Public class");
        gov.Profile=institution with {Government=rules.Nations.Governments.First(p=>p.Value.Group!=GovernmentGroup.Civic).Key};
        Until(w,()=>w.Day>2,3,"Ineligible government");
        Check(campus.Design!.Order==lecture.Study&&campus.Design.Steps==0,"Ineligible class continued");
        gov.Profile=institution;
        Until(w,()=>campus.Design.Order=="",8,"Restore class");
        Check(w.State.Citizens.Values.Count(c=>c.CareerStudy?.TrainedDay>0)==1,"Pupil was not trained");
        Console.WriteLine("Government change suspended a prepaid lecture and the restored government trained one pupil.");
    }
    private static void Frontier(Balance rules,int seed)
    {
        foreach(bool independent in new[]{true,false})
        {
            var w=Simulation.New(rules,seed,world:new(Nations:3,Ages:new(1,3,independent,.25f)),allComputer:true);
            w.PauseResearch(1,true);w.PauseResearch(2,true);
            Until(w,()=>w.Studies(0).Ready||w.CurrentAge(0)>1,45,"First ready");
            if(!independent)
            {
                var vote=w.FrontierQuorum();
                Check(vote.Required==2&&vote.Ready==1&&vote.Deadline>w.Day&&w.CurrentAge(0)==1,"Shared threshold");
                int deadline=vote.Deadline;
                var restored=Simulation.Load(rules,w.Save());
                Until(w,()=>w.CurrentAge(0)==2,12,"Frontier deadline");
                while(restored.Tick<w.Tick)restored.Advance();
                Check(w.Day==deadline&&restored.Save()==w.Save(),"Deadline replay");
            }
            Check(w.CurrentAge(0)==2&&w.CurrentAge(1)==1&&w.State.Nations[1].Research.Completed.Count==0&&
                w.State.Frontier!.Open==(independent?1:2),"Progress gifted to laggard");
        }
        var observer=Simulation.New(rules,seed,world:new(Nations:3,Reconnaissance:true,Spectator:true,
            Ages:new(1,4,true,.25f,false)),allComputer:true);
        observer.PauseResearch(1,true);
        observer.PauseResearch(2,true);
        Until(observer,()=>observer.CurrentAge(0)>=3,80,"Observer pioneer");
        observer.PauseResearch(1,false);
        int until=observer.Day+60;
        while(observer.Day<until&&observer.CurrentAge(1)<2)observer.Advance();
        if(observer.CurrentAge(1)<2)
        {
            Evidence(observer,"delayed");
            var n=observer.State.Nations[1];
            throw new InvalidOperationException($"Follower day {observer.Day} population {observer.Population(1)} AI {n.Computer} · {observer.StudySummary(1)} · {observer.GateProgress(1).Summary} · {n.Research.Completed.Count} ideas");
        }
        Check(observer.Population(2)>=5&&observer.CurrentAge(2)==1&&observer.CurrentAge(1)==2&&observer.CurrentAge(0)>2,"No independent histories");
        var state=observer.Save();
        observer.SetObservationNation(2);
        Check(observer.VisibilityAt(2,observer.State.Nations[0].Capital)!=Sight.Visible,"Restricted observer saw hidden capital");
        observer.SetObservationNation(-1);
        Check(observer.Save()==state,"Viewer changed simulation");
        Evidence(observer,"frontiers");
        while(observer.Day<93)observer.Advance();
        Check(observer.Population(1)>=5&&observer.Population(2)>=5&&observer.CurrentAge(2)==1&&observer.State.Nations[2].Research.Completed.Count==0,
            "Isolated primitive recovery failed");
        Console.WriteLine($"Day 93 with study held, {observer.Population(2)} residents and {observer.FoodDays(2,observer.Population(2)):0.#} days of food.");
        Console.WriteLine("Independent and synchronised AI, hold, deadline, mixed observer and reload passed.");
    }
    private static void Exchange(Balance rules,int seed)
    {
        foreach(bool enabled in new[]{false,true})
        {
            var w=Simulation.New(rules,seed,world:new(Nations:2,Diplomacy:true,Ages:new(Cost:8,Diffusion:enabled)));
            var donor=w.State.Nations[1];donor.Knowledge!.Management=StudyManagement.Manual;
            donor.Computer=false;
            donor.Research.Completed.Add("stone-tools");
            donor.Research.Completed.Add("oral-tradition");
            var pact=new Treaty{Id=500,Proposer=0,Receiver=1,Kind=TreatyKind.ResearchPact,Since=1,Expires=28};
            w.State.Treaties.Add(pact.Id,pact);
            w.AppointLearner(1);w.AppointLearner(0);
            Check(w.PlanStudy(0,"stone-tools"),"Pact study");
            Until(w,()=>pact.ResearchShared>0,7,"Explicit pact");
            float prior=pact.ResearchShared;
            w.State.Organisations[801]=new DiplomaticOrganization{Id=801,Members=[0],Sanctions=new(){{1,w.Day+10}}};
            for(int tick=0;tick<w.Rules.TickRate*3;tick++)w.Advance();
            Check(pact.ResearchShared==prior,"Sanctioned donor contributed");
            w.State.Organisations.Remove(801);
            w.PauseResearch(1,true);
            for(int tick=0;tick<w.Rules.TickRate*3;tick++)w.Advance();
            Check(pact.ResearchShared==prior,"Paused donor contributed");
            w.PauseResearch(1,false);
            Until(w,()=>w.Day>=13,15,"Publication");
            Check(w.Studies(0).Donations.GetValueOrDefault("stone-tools")>0&&w.Studies(0).Donations["stone-tools"]<=w.Rules.Technologies["stone-tools"].Work*.45f,"Donation limit");
            Check((w.Studies(0).Sources.Values.Any(s=>s.StartsWith("Published")))==enabled,"Diffusion setting");
            pact.Ended=w.Day;
            float last=pact.ResearchShared;
            for(int i=0;i<100;i++)w.Advance();
            Check(pact.ResearchShared==last,"Expired partner donation");
        }
        Console.WriteLine("Pacts, diffusion switch, publication and withdrawal passed.");
    }
    private static void Mentors(Balance rules,int seed)
    {
        var w=Simulation.New(rules,seed,world:new(Nations:1,Ages:new(Cost:4)));
        var circle=Build(w,BuildingKind.EldersCircle);
        w.ResumeHeldWorkers(0,w.State.Citizens.Keys.ToArray());
        Check(w.AppointLearner(0,0,circle.Id)==null,"Lead post");
        Check(w.AddAssistant(0)==null,"Assistant post");
        w.PlanStudy(0,"stone-tools");w.PlanStudy(0,"oral-tradition");
        Until(w,()=>w.State.Citizens.Values.Count(c=>c.CareerStudy?.Work>10)>=2,20,"Mentors");
        Until(w,()=>w.Studies(0).LastReviewDay>0||w.AcademicReview(0)==null,4,"Review");
        var learner=w.State.Citizens.Values.First(c=>c.CareerStudy is {Mentor:>0});
        var rivals=w.State.Citizens.Values.Where(c=>c.CareerStudy?.Rival>0).ToArray();
        Check(rivals.Length==2&&rivals.Sum(c=>c.CareerStudy!.ReviewWins)==1&&rivals.All(c=>rivals.Any(b=>b!=c&&b.Id==c.CareerStudy!.Rival)),"Review has no real rivalry");
        Check(w.AcademicReview(0)!=null&&w.Fellowship(0,learner.Id,ResearchField.Engineering)&&
            !w.Fellowship(0,learner.Id,ResearchField.Agriculture),"Review or fellowship cooldown");
        var copy=Simulation.Load(rules,w.Save());
        Check(copy.State.Citizens[learner.Id].CareerStudy!.Field==ResearchField.Engineering,"Career save");
        Evidence(w,"scholars");
        var record=AcademicRecord.From(learner.CareerStudy);
        learner.Health=0;
        Until(w,()=>w.State.CitizenArchive.ContainsKey(learner.Id),1,"Scholar burial");
        var memorial=CampaignSnapshot.Capture(w.State).CitizenArchive[learner.Id];
        Check(ReferenceEquals(memorial,w.State.CitizenArchive[learner.Id])&&memorial.Academic==record,
            "A completed academic biography was copied instead of shared");
        var archive=Simulation.Load(rules,w.Save()).KnownArchive(0,learner.Id);
        Check(archive?.Academic==record && record is {Mentor:>0,Work:>10},"Lost scholar memorial");
        // Allow the daily ageing step to retire the mentor during a paid
        // project. The apprentice must retain earlier collaborative work.
        var succession=copy;
        var original=succession.State.Citizens[learner.CareerStudy!.Mentor];
        original.Age=rules.RetirementAge-.01f;
        var apprentice=succession.State.Citizens[learner.Id];
        succession.Studies(0).Lead=original.Id;
        succession.Studies(0).Site=original.Workplace;
        int previousDay=succession.Day;
        float previousWork=apprentice.CareerStudy!.Work;
        Until(succession,()=>succession.Day>previousDay&&original.Workplace==0&&
            succession.Studies(0).Lead==apprentice.Id&&apprentice.CareerStudy.Work>previousWork,6,"Retirement handover");
        Check(original.Age>=rules.RetirementAge,$"Premature retirement {original.Age} / {rules.RetirementAge}");
        Check(apprentice.CareerStudy.Mentor==original.Id,$"Mentor changed from {original.Id} to {apprentice.CareerStudy.Mentor}");
        var restored=Simulation.Load(rules,succession.Save());
        Check(restored.Studies(0).Lead==apprentice.Id&&restored.State.Citizens[apprentice.Id].CareerStudy!.Mentor==original.Id,
            $"Lost teaching history on reload {restored.Studies(0).Lead} / {apprentice.Id}");
        Simulation.CheckRecruitment(rules,seed);
        Console.WriteLine("Named scholars, shared credit, mentors, review cooldown and fellowship reload passed.");
    }
    private static void Archives(Balance rules,int seed)
    {
        var w=Era(rules,seed,3);
        w.PlanStudy(0,"synthesis");var before=w.Save();
        var frozen=CampaignSnapshot.CaptureForWrite(w.State).Value;
        w.CancelStudyPlan(0);w.Studies(0).Directions[0]=2;
        w.State.Buildings.Values.First().Design!.Protected=true;
        Check(JsonSerializer.Serialize(frozen,Balance.Json)==before,"Snapshot aliasing");
        var root=Path.Combine(Path.GetTempPath(),"sovereign-ages-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            foreach(bool zip in new[]{false,true})
            {
                var file=Path.Combine(root,zip?"world.json.gz":"world.json");
                CheckpointFile.Write(file,frozen,zip);
                Check(Simulation.LoadCheckpoint(rules,file).Save()==before,"Checkpoint changed");
                File.Delete(file);
            }
        }
        finally{if(!Directory.EnumerateFileSystemEntries(root).Any())Directory.Delete(root);}
        void Reject(string data)
        {
            try{Simulation.Load(rules,data);}
            catch(InvalidDataException){return;}
            throw new InvalidOperationException("Malformed Ages save accepted");
        }
        frozen.Version=Simulation.SaveVersion+1;Reject(JsonSerializer.Serialize(frozen,Balance.Json));
        frozen.Version=Simulation.SaveVersion;
        var knowledge=frozen.Nations[0].Knowledge!;
        var research=frozen.Nations[0].Research;
        var originalQueue=research.Queue;
        research.Queue=[];
        Check(research.Completed.Contains("oral-tradition")&&!research.Funded.Contains("oral-tradition"),"Archive fixture setup");
        research.Queue.Add("oral-tradition");Reject(JsonSerializer.Serialize(frozen,Balance.Json));
        research.Queue[0]=null!;Reject(JsonSerializer.Serialize(frozen,Balance.Json));
        research.Queue=originalQueue;
        research.Progress["oral-tradition"]=1;Reject(JsonSerializer.Serialize(frozen,Balance.Json));
        research.Funded.Add("oral-tradition");
        research.Progress["oral-tradition"]=float.MaxValue;Reject(JsonSerializer.Serialize(frozen,Balance.Json));
        research.Progress.Clear();research.Funded.Clear();
        var teacher=frozen.Citizens.Values.First();
        var previous=teacher.CareerStudy;
        teacher.CareerStudy=new(){Mentor=teacher.Id};Reject(JsonSerializer.Serialize(frozen,Balance.Json));
        teacher.CareerStudy=previous;
        // A later rejection must not pass just because a previous case left bad data behind.
        Simulation.Load(rules,JsonSerializer.Serialize(frozen,Balance.Json));
        knowledge.Aviation.Add(new(){Base=1,Fuel=7});Reject(JsonSerializer.Serialize(frozen,Balance.Json));
        knowledge.Aviation.Clear();
        knowledge.Trips.Add(new(){From=1,To=1,Service="invalid"});Reject(JsonSerializer.Serialize(frozen,Balance.Json));
        knowledge.Trips.Clear();
        knowledge.Booked=new(){Site=1,Shifts=3};Reject(JsonSerializer.Serialize(frozen,Balance.Json));
        knowledge.Booked=null;
        var first=frozen.Buildings.Values.First();
        var design=first.Design!;
        first.Design=null;Reject(JsonSerializer.Serialize(frozen,Balance.Json));first.Design=design;
        design.Steps=9;Reject(JsonSerializer.Serialize(frozen,Balance.Json));design.Steps=0;
        design.CargoUntil=10;Reject(JsonSerializer.Serialize(frozen,Balance.Json));design.CargoUntil=0;
        knowledge.Entered[knowledge.Age]=0;Reject(JsonSerializer.Serialize(frozen,Balance.Json));knowledge.Entered[knowledge.Age]=1;
        knowledge.Age=17;Reject(JsonSerializer.Serialize(frozen,Balance.Json));
        Console.WriteLine("Detached mutable progress, plain and compressed checkpoints, invalid Age and future version passed.");
    }
}
