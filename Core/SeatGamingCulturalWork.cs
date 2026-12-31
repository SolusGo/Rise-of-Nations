namespace Sovereign.Core;

// Short commitments follow the ordinary institution review. All references
// are IDs from the original engagement. A replacement cannot inherit credit.
internal static class SeatCulturalWork
{
    internal static void Validate(SeatState s)
    {
        int d=s.Read("encoreDays"),a=s.Read("encoreA"),b=s.Read("encoreB"),c=s.Read("encoreC");
        bool valid=d==0?a==0 && b==0 && c==0:d is >=1 and <=3 && (s.Number switch
        {
            382 or 383 or 384 or 386 or 391 or 393 or 394 or 395 or 399 or 400=>a>0 && b>0 && a!=b,
            385=>a is >=4 and <=8 && b==0,
            387=>a is >=1 and <=3 && b>0,
            388 or 390 or 396 or 397 or 398=>a>0 && b>0,
            389 or 392=>a is 1 or 2 && b>0,
            >=401 and <=425=>a>0 && b>0,
            _=>false
        });
        if(!valid || d>0 && s.Read("encoreSource")<=0 || c<0 ||
            d>0 && (s.Number switch
            {
                382=>c==0,385=>c>a,386=>c is not (2 or 3),390=>c is not (2 or 4),
                393=>c is not (1 or 2),394=>c>WorldSettings.MaximumNations,396=>c is <1 or >40,
                401 or 410=>c is <1 or >3,403=>c>3,408=>c is not (1 or 2),
                411 or 415 or 423=>c==0 || a==b || a==c || b==c,412=>c is <1 or >6,
                413=>!Enum.IsDefined((ArchitectureTheme)c),417=>c is <1 or >40,418=>b>3 || c is not (0 or 4),
                421=>c>=Nation.ResourceCount || b is not (1 or 4),424=>c is <1 or >3,425=>b>WorldSettings.MaximumNations,
                _=>false
            }) || s.Read("encoreCount")<0 || s.Read("encoreSource")<0 ||
            s.Number==394 && s.Read("visitingTeam")>WorldSettings.MaximumNations ||
            s.Number==408 && s.Read("scenery")>2 || s.Number==393 && (s.Read("reserveCounters")>2 || s.Read("lastRules")>2) || s.Number==390 && s.Read("imprint")>2 ||
            s.Number==391 && d>0 && c==0 || s.Number==399 && d>0 && c is not (1 or 2))
            throw new InvalidDataException($"Invalid follow-up in cultural charter #{s.Number}.");
    }
}

public sealed partial class Simulation
{
    private sealed partial class CulturalWork(Simulation sim,Nation n,SeatBoard? board)
    {
        SeatState S=>n.Seat;
        int V(string key)=>S.Read(key);
        void Set(string key,int value)=>S.Set(key,value);
        int A=>V("encoreA");
        int B=>V("encoreB");
        int C=>V("encoreC");
        int Day=>sim.Day;
        int Grade=>S.Number switch
        {
            <=390=>sim.HasAges?sim.ScienceGrade(n):2,<=400=>sim.ScienceGrade(n),
            <=412=>sim.MandateEra(n),_=>sim.CollectiveEra(n)
        };
        Citizen? Citizen(int id)
        {
            if(S.Number<=400)return sim.ScienceFellow(n,id);
            if(S.Number>=413)return sim.CareVolunteer(n,id);
            var person=sim.Competitor(n,id);
            return person!=null && MandateCivilian(person) && person.Hunger<20 && person.Happiness>=43 &&
                person.Migration==null && person.Health>=55?person:null;
        }
        IEnumerable<Citizen> People()=>sim.Trials(n).Where(x=>Citizen(x.Id)!=null);
        Building? Site(int id)=>sim.InstitutionSite(n,id) is {} site && site.Design?.Paused!=true?site:null;
        Settlement? Town(int id)=>sim.CollectiveTown(n,id);
        bool Nearby(Resource item,int qty)=>sim.CanPayNearby(n.Id,new(){[item]=qty},n.Capital);
        void Spend(Resource item,int qty)=>sim.SpendNear(n.Id,item,qty,n.Capital);
        bool Partner(int id)=>sim.HasDiplomacy && sim.ValidParties(n.Id,id) && sim.State.Nations[id].AbsorbedBy==null &&
            sim.KnowsNation(n.Id,id) && sim.KnowsNation(id,n.Id) && !sim.MayFight(n.Id,id) && !sim.TradeRestricted(n.Id,id);
        static void Cheer(Citizen c,int amount)=>c.Happiness=Math.Clamp(c.Happiness+amount,0,100);
        static void Exert(Citizen c,int amount)=>c.Fatigue=Math.Clamp(c.Fatigue+amount,0,100);
        void Support(PoliticalInterest group,int points)=>MandateRelation(S,(int)group,points);
        void Publish(string name,string text,Point location,int subject)
        {
            if(V("encoreCount")<32)sim.Record(HistoricalEventKind.Community,n.Id,subject,name,location,text);
        }
        void Propose(string id,string name,string detail,int gold,int priority,bool eligible,string requirement,
            int days,int a,int b,int token,int c=0,Action? commit=null,string[]? incompatible=null)
        {
            int remaining=V("encoreDays");
            bool fresh=token>0 && token!=V("encoreSource");
            string phase=remaining>0?$"{remaining} days remaining":eligible && fresh?"ready":"awaiting work";
            board!.Describe(board.Title,board.Briefing+$"\n{name} · {phase} · finished {V("encoreCount")}");
            if(remaining>0 && incompatible!=null)
            {
                for(int i=0;i<board.Choices.Count;i++)
                {
                    var item=board.Choices[i];
                    if(item.Priority>0 && Array.Exists(incompatible,other=>other.EndsWith('*')
                        ?item.Id.StartsWith(other[..^1],StringComparison.Ordinal):item.Id==other))
                        board.Choices[i]=item with {Priority=0};
                }
            }
            board.Offer(id,name,remaining>0?S.Log.LastOrDefault(x=>x.Subject==name)?.Text??detail:detail,gold,
                remaining>0?"Already in progress.":!eligible || token<=0?requirement:!fresh?"This opportunity was already used.":null,
                priority,()=>
                {
                    commit?.Invoke();Set("encoreDays",days);Set("encoreA",a);Set("encoreB",b);Set("encoreC",c);Set("encoreSource",token);
                    return detail;
                });
        }
        bool FinalReview()
        {
            S.Add("encoreDays",-1);
            return V("encoreDays")==0;
        }
        void End(bool delivered,string reason,int trust=0)
        {
            Set("encoreDays",0);Set("encoreA",0);Set("encoreB",0);Set("encoreC",0);
            if(delivered)S.Add("encoreCount",1);
            sim.Minute(n,delivered?"Follow-up completed":"Follow-up interrupted",reason,trust);
        }
    }
}
