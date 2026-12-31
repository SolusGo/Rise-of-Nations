using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

internal static class SeatExamRules
{
    internal static void Validate(SeatState s)
    {
        int V(string k)=>s.Read(k);
        void Check(bool valid){if(!valid)throw new InvalidDataException("Invalid civil service ranking.");}
        Check(s.Accounts.Values.All(x=>x>=0) && V("subject")<=Simulation.Portfolios.Length && V("papers")<=3 &&
            V("appeal")<=1 && V("practical")<=1 && V("unfilled")<=12 && V("tutorial")<=12 && V("tied")<=1);
        Check(V("auditRole")<=Simulation.Portfolios.Length && V("entryMark")<=100 && V("service")<=3 && V("supervised")<=1 &&
            (V("auditRole")==0 || V("commissioner")>0 && V("appointed")>0 && V("auditEnd")>V("appointed")&&V("entryMark")>0));
        var people=new HashSet<int>();
        int last=101;
        for(int i=0;i<3;i++)
        {
            int id=V("candidate"+i),score=V("mark"+i);
            Check(score<=100 && score<=last && (id==0)==(score==0));
            if(id!=0)Check(people.Add(id) && V("subject")>0 && V("expires")>0);
            last=score;
        }
        Check((V("expires")==0)==(people.Count==0) && (V("subject")==0)==(people.Count==0));
        if(V("tied")!=0)Check(people.Count>=2 && V("mark0")==V("mark1"));
    }
}

public sealed partial class Simulation
{
    private static void CloseExam(SeatState s)
    {
        s.Set("subject",0);s.Set("expires",0);s.Set("tied",0);s.Set("appeal",0);
        for(int i=0;i<3;i++){s.Set("candidate"+i,0);s.Set("mark"+i,0);}
    }

    public int ExamMark(Nation n,Portfolio p,int citizen)
    {
        var s=n.Seat;
        if(s.Number!=266 || citizen<=0 || s.Read("subject")!=1+(int)p || Day>=s.Read("expires") || s.Read("tied")!=0)return 0;
        for(int i=0;i<3;i++)if(s.Read("candidate"+i)==citizen)return s.Read("mark"+i);
        return 0;
    }

    private static bool CanSit(Nation n,Portfolio p,Citizen c)=>AvailableMinister(n,c) &&
        n.Ministry.Cabinet.Count(entry=>entry.Key!=p && entry.Value.Citizen==c.Id)<3 &&
        (n.Ministry.Cabinet.GetValueOrDefault(p) is not {} incumbent || incumbent.Citizen!=c.Id || incumbent.InterimUntil>0);

    private void ConfirmExamination(Nation n,Portfolio p,Citizen c)
    {
        var s=n.Seat;
        int mark=ExamMark(n,p,c.Id);
        s.Add("appointments",1);s.Set("unfilled",0);s.Set("vacancy",0);
        if(mark>=80)s.Add("distinctions",1);
        if(mark>0)
        {
            s.Set("auditRole",(int)p+1);s.Set("entryMark",mark);s.Set("commissioner",c.Id);
            s.Set("appointed",Day);s.Set("auditEnd",Day+6+ScienceGrade(n));s.Set("service",0);s.Set("supervised",0);
        }
        Minute(n,"Civil service commission",$"{c.PersonalName} entered {SeatPersonalities.Label(p)} with {mark}/100.",2);
        CloseExam(s);
        Policy(n.Id).UpdateLegislation(s);
    }

    private void ExamDay(Nation n)
    {
        ProbationReview(n);
        var s=n.Seat;
        int subject=s.Read("subject");
        if(subject!=0)
        {
            bool expired=Day>=s.Read("expires");
            bool present=false;
            if(!expired)
                for(int i=0;i<3;i++)
                    if(State.Citizens.TryGetValue(s.Read("candidate"+i),out var c) && CanSit(n,(Portfolio)(subject-1),c)){present=true;break;}
            if(expired || !present)
            {
                CloseExam(s);s.Add("lapses",1);
                Minute(n,"List closed",expired?"The civil service list expired before appointment.":"No qualified candidate remains available.",-3);
            }
        }
        bool vacant=n.Ministry.Cabinet.Count<CabinetCapacity(n);
        s.Set("unfilled",vacant?Math.Min(12,s.Read("unfilled")+1):0);
        if(vacant && s.Read("unfilled")==7)Minute(n,"Vacancy backlog","An empty portfolio is delaying public works.",-3);
    }

    // One national ranking pass per paid sitting. The dashboard and daily review only read
    // the three retained results. No campaign randomness or identity-dependent sort order.
    private void SitExam(Nation n,Portfolio role,int days)
    {
        var s=n.Seat;
        bool practical=s.Read("practical")==1;
        int threshold=practical?60:50;
        int entrants=0;
        var top=new List<(Citizen Person,int Mark)>(4);
        foreach(var c in ReviewRoster(n.Id))
        {
            if(!CanSit(n,role,c))continue;
            entrants++;
            int expertise=Interest(c)==Expertise(role)?10:0;
            int academic=Math.Min(12,(int)((c.CareerStudy?.Work??0)/8));
            int experience=(c.Workplace!=0?7:0)+Math.Min(10,c.ServiceDays);
            int mark=Math.Clamp(20+2*MinistryScore(n,role,c)/5+expertise+s.Read("tutorial")+
                (practical?experience+Creativity(c.Id)/2:Aptitude(c.Id)+academic),1,100);
            if(mark<threshold)continue;
            int pos=top.FindIndex(p=>p.Mark<mark || p.Mark==mark && p.Person.Id>c.Id);
            if(pos<0)pos=top.Count;
            if(pos>=3)continue;
            top.Insert(pos,(c,mark));
            if(top.Count>3)top.RemoveAt(3);
        }
        CloseExam(s);s.Add("papers",-1);s.Set("tutorial",0);s.Set("entrants",entrants);
        if(top.Count==0)
        {
            s.Set("vacancy",1);
            Minute(n,"Unsuccessful examination",entrants==0?"No eligible applicants. Recruit adults or free existing officials.":"No candidate passed. Offer preparatory tuition before trying again.",-2);
            return;
        }
        s.Set("vacancy",0);s.Set("subject",1+(int)role);s.Set("expires",Day+days);
        for(int i=0;i<top.Count;i++){s.Set("candidate"+i,top[i].Person.Id);s.Set("mark"+i,top[i].Mark);}
        if(top.Count>1 && top[0].Mark==top[1].Mark)s.Set("tied",1);
        Minute(n,"National examination",$"{SeatPersonalities.Label(role)} · {entrants} sat · {string.Join(", ",top.Select(p=>$"{p.Person.PersonalName} {p.Mark}"))}");
    }

    private void ExamBoard(Nation n,SeatBoard b)
    {
        var s=n.Seat;int V(string k)=>s.Read(k);
        int grade=CurrentAge(n.Id) switch {0=>2,<=3=>0,<=6=>1,<=10=>2,<=13=>3,_=>4};
        string method=grade switch {0=>"Oral defence",1=>"Written papers",2=>"Standardised tests",3=>"Case interviews",_=>"Adaptive simulations"};
        bool practical=V("practical")!=0;
        bool results=V("subject")>0;
        var subject=(Portfolio)Math.Max(0,V("subject")-1);
        bool backlog=V("unfilled")>=7;
        string list=results?$"{SeatPersonalities.Label(subject)} · {V("entrants")} applicants · expires day {V("expires")}":"No current shortlist";
        b.Describe("National civil service examinations",$"{method} · papers {V("papers")} · tuition +{V("tutorial")} · appointments {V("appointments")}\n{list}\n"+
            (practical?"Practical route · 60 pass mark. Work, service and creativity count.":"Academic route · 50 pass mark. Aptitude and study count.")+
            " Both use portfolio experience. A commission closes the list. Current officials retain their seats until replaced.");
        b.Badge("First-class civil service",V("appointments")>=3 && V("distinctions")>0);
        if(V("tied")>0)b.Warn("Equal first marks. Hold an independent oral review or cancel this sitting.");
        else if(V("vacancy")>0)b.Warn("No successful applicants. Recruit eligible adults or fund tuition.");
        else if(backlog)b.Warn("Vacancy backlog reduces civic construction by 12%. Appoint an eligible finalist.");
        void Act(string id,string title,string detail,int price,int weight,string? reason,Action apply)=>
            b.Offer(id,title,detail,price,reason,weight,()=>{apply();return detail;});
        Act("papers","Draft examination papers","Prepare three sittings. Each national examination consumes one.",4,results?0:13,
            V("papers")>0?"Unused papers available.":null,()=>s.Set("papers",3));
        Act("tuition","Provide preparatory tuition","Give every candidate twelve extra points on the next sitting.",3,V("vacancy")>0?16:0,
            results || V("tutorial")>0?"Only before a new sitting.":null,()=>s.Set("tutorial",12));
        Act("route",practical?"Use academic papers":"Use practical assessments","Change the evidence and threshold for future applicants.",0,0,
            results?"Complete the current appointment first.":null,()=>s.Set("practical",practical?0:1));
        ProbationBoard(n,b);
        if(!results)
        {
            bool full=n.Ministry.Cabinet.Count>=CabinetCapacity(n);
            foreach(var role in Portfolios.OrderBy(p=>p!=Portfolio.GovernmentAffairs).ThenBy(p=>n.Ministry.Cabinet.ContainsKey(p)))
            {
                bool filled=n.Ministry.Cabinet.ContainsKey(role);
                int demand=role==Portfolio.Agriculture && n.MealCoverage<.95f?20:role==Portfolio.Housing && n.CrowdedDays>2?18:
                    role==Portfolio.GovernmentAffairs?14:role==Portfolio.Education?13:10;
                Act("sit-"+(int)role,"Examine · "+SeatPersonalities.Label(role),$"Rank eligible adults. The best three passing scores remain valid for {5+grade} days.",0,
                    filled?0:demand,V("papers")==0?"Draft examination papers.":full && !filled?"Dismiss a minister or increase capacity.":null,
                    ()=>SitExam(n,role,5+grade));
            }
            return;
        }
        for(int i=0;i<3;i++)
        {
            int id=V("candidate"+i);
            if(id==0)continue;
            var candidate=State.Citizens.GetValueOrDefault(id);
            int mark=V("mark"+i);
            string? reason=V("tied")!=0?"Resolve the tie.":Day>=V("expires")?"List expired.":
                candidate==null || !CanSit(n,subject,candidate)?"Candidate no longer eligible.":
                n.Ministry.Cabinet.Count>=CabinetCapacity(n) && !n.Ministry.Cabinet.ContainsKey(subject)?"Release a portfolio first.":null;
            b.Offer("appoint-"+id,$"Commission {candidate?.PersonalName??"vacant"} · {mark}/100",
                $"Install the finalist as {SeatPersonalities.Label(subject)}. Replaces any previous minister.",0,reason,20-i,
                ()=>AssignMinister(n.Id,subject,id)??$"{candidate!.PersonalName} took office.");
        }
        Act("appeal","Hold an independent oral review","Resolve equal first marks by service, then seniority. All passing finalists remain eligible.",1,24,
            V("tied")==0?"No contested result.":null,()=>{
                int winner=Enumerable.Range(0,3).Where(i=>V("mark"+i)==V("mark0"))
                    .OrderByDescending(i=>State.Citizens.GetValueOrDefault(V("candidate"+i))?.ServiceDays)
                    .ThenByDescending(i=>State.Citizens.GetValueOrDefault(V("candidate"+i))?.Age).First();
                int first=V("candidate0");s.Set("candidate0",V("candidate"+winner));s.Set("candidate"+winner,first);
                s.Set("tied",0);s.Set("appeal",1);s.Add("reviews",1);
            });
        Act("extend","Extend certification","One extension of three days. An oral review uses this opportunity.",2,0,
            V("appeal")>0 || Day>=V("expires")?"An extension is unavailable.":null,()=>{s.Add("expires",3);s.Set("appeal",1);});
        Act("cancel","Withdraw the list","Forfeit the sitting and two trust. Keep all incumbents.",0,0,null,
            ()=>{CloseExam(s);s.Trust=Math.Max(0,s.Trust-2);});
    }
}

public sealed partial class NationPolicy
{
    private static void ExamEffects(SeatState s,Action<E,float> change)
    {
        if(s.Read("unfilled")>=7)change(E.CivicBuilding,-.12f);
        change(E.Influence,.025f*Math.Min(5,s.Read("distinctions")));
    }
}
