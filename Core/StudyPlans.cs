namespace Sovereign.Core;

public sealed class ScholarCareer
{
    public ResearchField Field {get;set;}
    public float Work {get;set;}
    public int Discoveries {get;set;}
    public int Mentor {get;set;}
    public int Rival {get;set;}
    public int ReviewWins {get;set;}
    public int ContractSite {get;set;}
    public int HostCode {get;set;}
    public int VisitEnd {get;set;}
    public int OfferedUntil {get;set;}
    public int AwardDay {get;set;}
    public int TrainedDay {get;set;}
    public int FellowshipUntil {get;set;}
    public bool HigherPay {get;set;}
    public ResearchField? PreviousField {get;set;}
    public string Rank=>Title(Work);
    public static string Title(float work)=>work switch {<40=>"Apprentice",<200=>"Scholar",<600=>"Professor",_=>"Senior scientist"};
}
public sealed partial class Simulation
{
    public static int Aptitude(int citizen)=>(int)((uint)(citizen*1103515245+12345)%21);
    public static int Creativity(int citizen)=>(int)((uint)(citizen*2654435761L+7919)%21);
    private ResearchField Preferred(Nation n)=>Studies(n.Id).Focus switch
    {
        StudyFocus.Farm=>ResearchField.Agriculture,StudyFocus.Military=>ResearchField.Military,StudyFocus.Industry=>ResearchField.Industry,
        StudyFocus.Exploration=>ResearchField.Navigation,StudyFocus.Trade=>ResearchField.Commerce,StudyFocus.Knowledge=>ResearchField.Scholarship,
        _=>n.Profile!.Government switch
        {
            Government.PirateRepublic=>ResearchField.Navigation,Government.MedicalCollege=>ResearchField.Medicine,
            Government.EsportOrganization or Government.GameStudio=>ResearchField.Communications,
            Government.MerchantRepublic=>ResearchField.Commerce,Government.Directorate=>ResearchField.Military,
            Government.Restaurant=>ResearchField.Agriculture,
            _=>Policy(n.Id).Government.Group switch
            {
                GovernmentGroup.Business or GovernmentGroup.Outlaws=>ResearchField.Commerce,
                GovernmentGroup.Food=>ResearchField.Agriculture,GovernmentGroup.Military or GovernmentGroup.Competitive=>ResearchField.Military,
                GovernmentGroup.Frontier or GovernmentGroup.Maritime=>ResearchField.Navigation,GovernmentGroup.Industry=>ResearchField.Industry,
                GovernmentGroup.Arts or GovernmentGroup.Fantasy=>ResearchField.Culture,GovernmentGroup.Science=>ResearchField.Scholarship,
                _=>ResearchField.Administration
            }
        }
    };
    public string StudyRecommendation(int nation)
    {
        var reasons=new List<string>();
        var goal=NextGoal(State.Nations[nation],GateProgress(nation),reasons);
        return goal==null?"No eligible discoveries remaining":goal.Name+" · "+string.Join(" · ",reasons);
    }
    private Discovery? NextGoal(Nation n,EraGate gate,List<string>? reasons=null)
    {
        var k=n.Knowledge!;var done=n.Research.Completed;var book=AgeBook.Current;
        var fields=done.Select(s=>book.ById[s]).Where(d=>d.Common&&d.Age==k.Age).Select(d=>d.Field).ToHashSet();
        var fav=Preferred(n);
        float stores=FoodDays(n.Id,Math.Max(1,Population(n.Id)));
        bool hungry=stores<8;
        // A town paying its wages with outside sales needs the commercial
        // prerequisites before Age V. Select the study, never award it. A
        // later age can also catch up on a missed marketplace unlock.
        if(k.Age>=3&&State.World.Ages!.Ceiling>=5&&!done.Contains("ledger-books")&&
            n.MealCoverage>=.99f&&stores>=4&&(NeedsMarketIncome(n) ||
            k.Age is 5 or 6 && done.Contains("coinage") && FoundingTrade(n,Population(n.Id),false))&&
            (k.Age!=3||done.Contains("writing")))
        {
            string commerce=k.Age switch{3=>"weighed-trade",4=>"coinage",_=>"ledger-books"};
            if(!done.Contains(commerce))
            {
                reasons?.Add(!NeedsMarketIncome(n)?"open the first market before local trading stocks run out":
                    n.MissedPay is {Count:>0}?"prepare marketplace income for unpaid wages":
                    "prepare marketplace income before the next two paydays");
                return book.ById[commerce];
            }
        }
        bool threatened=n.Computer&&FightingWar(n.Id);
        bool local=HasLocalInventories;
        bool coastal=n.Computer&&(State.World.SeparateShores||ReviewSites(n.Id).Any(s=>s.Nation==n.Id&&IsPort(s.Kind)));
        (int Weight,string Reason) Need(Discovery d)
        {
            if(!n.Computer)return default;
            if(!d.Common)return !hungry&&n.MealCoverage>=.95f?(23,"national specialisation"):default;
            if(threatened&&d.Field==ResearchField.Military)return (26,"active war");
            if(coastal&&d.Field==ResearchField.Navigation)return (18,"maritime supply");
            if(local&&d.Field==ResearchField.Transport)return (16,"local deliveries");
            if(d.Id=="ledger-books"&&n.Amount(Resource.Gold)<28)return (54,"low treasury");
            if(d.Id=="charcoal-pits"&&n.Amount(Resource.Fuel)<4)return (16,"fuel shortage");
            if(d.Id is "electricity" or "assembly-lines" or "semiconductors" or "satellites")return (19,"industrial capacity");
            if(d.Id is "robotics" or "aviation" or "orbital-labs"&&n.Amount(Resource.Gold)>45)return (14,"funds for modernisation");
            if(d.Field==ResearchField.Medicine&&n.MealCoverage<.95f)return (12,"missed meals");
            return k.Insights.ContainsKey(d.Id)?(9,"available insight"):default;
        }
        int Score(Discovery d,List<string>? log)
        {
            int total=d.Priority-d.Requires.Count(req=>!done.Contains(req))*2;
            void Add(int value,string reason){total+=value;log?.Add(reason);}
            if(d.Id is "cultivation" or "crop-selection")Add(300,"secure farming");
            if(d.Id is "writing" or "universities" or "steam-engines" or "computing" or "spaceflight")Add(200,"enable the next campus");
            if(d.Foundation)Add(100,"foundation");
            if(d.Field==fav)Add(12,"preferred field");
            if(d.Field==ResearchField.Agriculture&&hungry)Add(15,"food below eight days");
            if(d.Common&&!fields.Contains(d.Field)&&fields.Count<(gate.Final?5:4))Add(35,"new field toward advancement");
            var priority=Need(d);
            if(priority.Weight!=0)Add(priority.Weight,priority.Reason);
            if(d.Common)total+=4;
            if(log is {Count:0})log.Add("research priority and prerequisites");
            return total;
        }
        // Once the ceiling programme is operating, universities can return
        // to missed discoveries in older fields instead of staying idle.
        var options=book.Technologies.Where(d=>(d.Age==k.Age||k.Capstone&&d.Age<k.Age)&&!done.Contains(d.Id)&&Eligible(n.Id,d));
        var best=options.OrderByDescending(d=>Score(d,null))
            .ThenBy(d=>Rules.Technologies[d.Id].Work).ThenBy(d=>d.Id,StringComparer.Ordinal).FirstOrDefault();
        if(best!=null&&reasons!=null)Score(best,reasons);
        return best;
    }
    public List<string> StudyPath(int id,string target)
    {
        var k=Studies(id);var n=State.Nations[id];var book=AgeBook.Current;
        if(!book.ById.TryGetValue(target,out var goal)||!Eligible(id,goal)||goal.Age>State.World.Ages!.Ceiling)return [];
        var included=n.Research.Completed.Concat(n.Research.Queue).ToHashSet();
        List<string> steps=[];
        void Include(string key)
        {
            if(!included.Add(key))return;
            foreach(string dep in book.ById[key].Requires) Include(dep);
            steps.Add(key);
        }
        Include(target);
        for(int age=k.Age;age<goal.Age;age++)
        {
            var common=book.Technologies.Where(d=>d.Age==age&&d.Common).ToArray();
            foreach(var d in common.Where(d=>d.Foundation))Include(d.Id);
            string? enabling=age switch {3=>"writing",6=>"universities",9=>"steam-engines",12=>"computing",15=>"spaceflight",_=>null};
            if(enabling!=null)Include(enabling);
            var fields=common.Where(d=>included.Contains(d.Id)).Select(d=>d.Field).ToHashSet();
            foreach(var d in common.OrderByDescending(d=>d.Field==Preferred(n)))
            {
                if(fields.Count>=4&&common.Count(d=>included.Contains(d.Id))>=8)break;
                if(fields.Count<4 && !fields.Add(d.Field))continue;
                Include(d.Id);
            }
        }
        return steps.OrderBy(key=>book.ById[key].Age).ToList();
    }
    // Use the same eight active slots and saved overflow as a single target.
    // A player can revisit an older age without changing the current programme.
    public (int Technologies, int Prerequisites, string? Problem) PlanAgeResearch(int id, int age, bool preview = false)
    {
        if (!HasAges || (uint)id >= State.Nations.Count || age < 1 || age > State.World.Ages!.Ceiling)
            return (0, 0, "This age is outside the campaign.");
        var n = State.Nations[id];
        var k = Studies(id);
        if (age > k.Age) return (0, 0, $"Enter the {AgeBook.Name(age)} Age first.");

        var book = AgeBook.Current;
        var known = n.Research.Completed.ToHashSet(StringComparer.Ordinal);
        known.UnionWith(n.Research.Queue);
        known.UnionWith(k.Plan);
        List<string> steps = [];
        int count = 0;
        void Include(Discovery d)
        {
            if (!known.Add(d.Id)) return;
            foreach (var key in d.Requires) Include(book.ById[key]);
            if (d.Age == age) count++;
            steps.Add(d.Id);
        }
        foreach (var idea in book.Technologies)
            if (idea.Age == age && Eligible(id, idea)) Include(idea);
        if (count == 0) return (0, 0, "All eligible technologies in this age are known or already planned.");
        if (!preview)
        {
            k.Plan.AddRange(steps);
            k.Goal = steps[^1];
            FillStudyQueue(n);
        }
        return (count, steps.Count - count, null);
    }

    public bool PlanStudy(int id,string target)
    {
        var k=Studies(id); var steps=StudyPath(id,target);
        if(steps.Count==0)return false;
        foreach(string step in steps)if(!k.Plan.Contains(step))k.Plan.Add(step);
        k.Goal=target;
        FillStudyQueue(State.Nations[id]);return true;
    }
    public void CancelStudyPlan(int id)
    {
        var k=Studies(id);k.Plan.Clear();k.Goal="";k.Management=StudyManagement.Manual;
        State.Nations[id].Research.Queue.Clear();
    }
    private void FillStudyQueue(Nation n)
    {
        var k=n.Knowledge!;var p=n.Research;
        // An abolished office suspends its exclusive programmes. Retain paid
        // work and history so a later restoration can resume them.
        p.Queue.RemoveAll(key=>!Eligible(n.Id,AgeBook.Current.ById[key]));
        k.Plan.RemoveAll(key=>p.Completed.Contains(key)||p.Queue.Contains(key)||!Eligible(n.Id,AgeBook.Current.ById[key]));
        for(int i=0;i<k.Plan.Count&&p.Queue.Count<8;)
        {
            string id=k.Plan[i];
            if(QueueTechnology(n.Id,id)==null)k.Plan.RemoveAt(i);
            else i++;
        }
    }
    public bool MoveStudy(int id,int at,int offset)
    {
        var p=State.Nations[id].Research;int to=at+offset;
        if((uint)at>=p.Queue.Count||(uint)to>=p.Queue.Count)return false;
        var list=p.Queue.ToList();(list[at],list[to])=(list[to],list[at]);
        var known=p.Completed.ToHashSet();
        foreach(var key in list)
        {
            if(!Rules.Technologies[key].Requires.All(known.Contains))return false;
            known.Add(key);
        }
        p.Queue=list;return true;
    }
    public bool ChooseDirection(int id,int branch,int side)
    {
        var k=Studies(id);int[] first=[2,5,9,13];var n=State.Nations[id];
        if((uint)branch>=4||side is <1 or >2||k.Age<first[branch]||Day<k.ChangeDay[branch]||
            k.Directions[branch]==side||n.Amount(Resource.Gold)<5)return false;
        if(branch==2&&side==1)
        {
            var price=new Dictionary<Resource,float>{{Resource.Steel,2}};
            if(!CanPayNearby(id,price,n.Capital))return false;
            SpendNear(id,Resource.Steel,2,n.Capital);
        }
        n.Spend(Resource.Gold,5);k.Directions[branch]=side;k.ChangeDay[branch]=Day+12;return true;
    }
    public bool Fellowship(int nation,int person,ResearchField field)
    {
        var n=State.Nations[nation];
        if(!Enum.IsDefined(field)||!State.Citizens.TryGetValue(person,out var c)||c.Nation!=nation||
           c.CareerStudy is not {} career||career.FellowshipUntil>Day||n.Amount(Resource.Gold)<6)return false;
        n.Spend(Resource.Gold,6);career.PreviousField=career.Field;career.Field=field;career.FellowshipUntil=Day+12;
        Record(HistoricalEventKind.Employment,nation,c.Id,c.PersonalName,c.Position,$"Awarded a 12-day {field} fellowship",c.Workplace);
        return true;
    }
    private float ScholarOutput(int id,int staff)
    {
        var n=State.Nations[id];var k=Studies(id);
        if(staff<=0)return 0;
        float rate=1+MathF.Log2(staff)*.68f;
        var key=n.Research.Queue.FirstOrDefault();
        if(key!=null)
        {
            var field=Rules.Technologies[key].Field;
            if(k.GrantUntil>Day&&k.Grant==field)rate*=1.18f;
            if(k.Focus!=StudyFocus.Balanced)rate*=Preferred(n)==field?1.2f:.92f;
            if(n.Research.Funded.Contains(key)&&k.Bartered.Contains(key)||!n.Research.Funded.Contains(key)&&Hardship(n,key))rate*=.5f;
            if(State.Citizens.TryGetValue(k.Lead,out var lead)&&lead.Nation==id&&StaffedTier(lead)>=Rules.Technologies[key].Facility)
            {
                rate*=1+Aptitude(lead.Id)*.004f;
                if(lead.CareerStudy is {} career)
                    rate*=1+Math.Min(.18f,career.Work/3000)+(career.Field==field?.10f:0)+(career.FellowshipUntil>Day?.15f:0)+(career.VisitEnd>Day&&HasService(n,"visiting-fellows")?.05f:0);
            }
        }
        if(k.ReviewUntil>Day)rate*=1.12f;
        if(k.ComputeUntil>Day)rate*=1.2f;
        if(k.LabUntil>Day)rate*=1.25f;
        if(k.Age>=13&&State.Buildings.TryGetValue(k.Site,out var campus))
        {
            if(k.Directions[3]==1)rate*=Connected(campus)?1.35f:.90f;
            if(k.Directions[3]==2&&k.StudyLink>=Day)rate*=1.17f;
        }
        if(k.Directions[1]==1&&staff>1&&n.Amount(Resource.Gold)>=1)rate*=1.15f;
        if(k.Directions[1]==2)rate*=staff==1?1.2f:.94f;
        return Math.Min(5,rate*Math.Min(1.35f,ResearchFactor(id,NationEffect.Research)));
    }
    private bool Hardship(Nation n,string id)=>HasAges && n.Amount(Resource.Gold)<Rules.Technologies[id].Cost.GetValueOrDefault(Resource.Gold)+
        Math.Max(2,Population(n.Id)*Rules.DailyWage);
    private void ReviewFacultyLead(Nation nation)
    {
        var k=nation.Knowledge!;
        if(k.Lead!=0&&State.Citizens.TryGetValue(k.Lead,out var current)&&current.Health>0&&
            current.Nation==nation.Id&&current.Unit==null&&current.Embarked==0&&current.Workplace==k.Site&&
            State.Buildings.TryGetValue(k.Site,out var site)&&site.Nation==nation.Id&&site.Health>0&&
            site.Complete&&TeachingTier(site)>0)return;
        // Promote only staff who are already teaching. A manual government
        // never pulls a replacement off another order.
        int tier=nation.Research.Queue.Count>0&&!k.Commissioned
            ?Rules.Technologies[nation.Research.Queue[0]].Facility:NeededTier(k.Age);
        var next=ReviewRoster(nation.Id).Where(c=>c.Nation==nation.Id&&StaffedTier(c)>=tier)
            .OrderByDescending(c=>k.Lead!=0&&c.CareerStudy?.Mentor==k.Lead)
            .ThenByDescending(c=>c.CareerStudy?.Work??0).ThenBy(c=>c.Id).FirstOrDefault();
        if(next!=null&&k.Lead!=0&&next.Id!=k.Lead)
            Record(HistoricalEventKind.Employment,nation.Id,next.Id,next.PersonalName,next.Position,
                "Took over leadership of the faculty",next.Workplace);
        k.Lead=next?.Id??0;k.Site=next?.Workplace??0;
    }
    public float StudyAdministrationCost(int owner)
    {
        var n=State.Nations[owner];
        float standard=Studies(owner).Directions[1]==1&&n.Amount(Resource.Gold)>=1?.5f:.25f;
        // An audit cuts a real expense. It never grants cash or reduces
        // the lecturer's salary, and does not depend on monetary economy.
        return HasService(n,"public-accounts")&&ReviewSites(owner).Any(b=>b.Nation==owner&&
            b.Kind==BuildingKind.CivicOffice&&b.Complete&&b.Health>0&&b.Design?.Paused!=true&&OnDuty(b))
            ?standard*.8f:standard;
    }

    private void Credit(Nation n,string id,float amount,List<(Citizen Person,int Tier)> faculty)
    {
        var k=Studies(n.Id);var d=AgeBook.Current.ById[id];
        if(k.LastStudied!=Day)
        {
            k.DaysLearning++;k.LastStudied=Day;
            float fee=StudyAdministrationCost(n.Id);
            if(n.Amount(Resource.Gold)>=fee)
            {
                n.Spend(Resource.Gold,fee);k.CivicDays++;
            }
        }
        // Credit the current chair first, then everyone else in census
        // order. The order determines mentor links and the six named slots.
        Citizen? lead = null;
        int count = 0;
        foreach (var (person,tier) in faculty)
        {
            if (tier < d.Facility) continue;
            count++;
            if (lead == null || person.Id == k.Lead) lead = person;
        }
        if(lead==null)return;
        k.Lead=lead.Id;k.Site=lead.Workplace;
        if(!k.Credits.TryGetValue(id,out var ledger))k.Credits[id]=ledger=[];
        float share = amount/count;
        Award(lead);
        foreach (var (person,tier) in faculty)
            if (tier >= d.Facility && person.Id != lead.Id) Award(person);

        void Award(Citizen c)
        {
            var career=c.CareerStudy??=new(){Field=d.Field};
            career.Work+=share;
            // Mentor is a permanent biographical link. Rotating chairs and
            // temporary cover must not rewrite an apprenticeship.
            if(c.Id!=k.Lead&&career.Mentor==0&&lead.CareerStudy?.Mentor!=c.Id)
                career.Mentor=k.Lead;
            int contributor=ledger.Count<6||ledger.ContainsKey(c.Id)?c.Id:0;
            ledger[contributor]=ledger.GetValueOrDefault(contributor)+share;
        }
    }
    private void Recognise(Nation n,Discovery d)
    {
        var k=Studies(n.Id);
        var c=State.Citizens.GetValueOrDefault(k.Lead);
        if(c?.CareerStudy!=null)
        {
            c.CareerStudy.Discoveries++;
            if(c.CareerStudy.Work>=80&&c.CareerStudy.Discoveries%4==0&&Creativity(c.Id)>=7&&Day-c.CareerStudy.AwardDay>=10)
            {
                var insight=Inspire(n.Id,$"Fieldwork by {c.PersonalName} #{c.Id} / {c.CareerStudy.Discoveries}",.18f,
                    AgeBook.Current.Technologies.Where(t=>t.Common&&t.Field==d.Field&&t.Age<=k.Age+1).Select(t=>t.Id).ToArray());
                if(insight!=null)
                {
                    c.CareerStudy.AwardDay=Day;
                    string report=$"{d.Name} inspired {Rules.Technologies[insight].Name}";
                    k.Chronicle.Add(new(){Id="breakthrough",Day=Day,Lead=c.Id,Name=c.PersonalName,Site=k.Site,Era=k.Age,Source=report});
                    Record(HistoricalEventKind.Employment,n.Id,c.Id,c.PersonalName,c.Position,report,k.Site);
                }
            }
        }
        k.Chronicle.Add(new(){Id=d.Id,Name=c?.PersonalName??"",Day=Day,Lead=k.Lead,Site=k.Site,Era=k.Age,Source=k.Sources.GetValueOrDefault(d.Id,"Domestic study")});
        k.Insights.Remove(d.Id);
        if(d.Foundation||!d.Common||k.Sources.ContainsKey(d.Id))Sound?.Invoke(GameCue.Discovery,c?.Position??n.Capital,n.Id);
        Tell(n.Id,$"Day {Day} · {c?.PersonalName} completed {d.Name}. {d.Outcome}.");
        FillStudyQueue(n);
    }
}
