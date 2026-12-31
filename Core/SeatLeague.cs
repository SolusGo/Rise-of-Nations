namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void LeagueBoard(Nation n,SeatBoard b)=>new LeagueOffice(this,n,b).Open();
    private void LeagueDay(Nation n)=>new LeagueOffice(this,n,null).Open();

    // Sports participation is voluntary and independent of work and military orders.
    // Only the signed roster is visited daily. Recruitment uses the bounded trials pool.
    private sealed partial class LeagueOffice(Simulation sim,Nation n,SeatBoard? board)
    {
        SeatState S=>n.Seat;
        int V(string k,int initial=0)=>S.Read(k,initial);
        void Set(string k,int v)=>S.Set(k,v);
        void Add(string k,int d=1)=>S.Add(k,d);
        int Grade=>sim.CollectiveEra(n);
        bool Review=>board==null;
        int Slots=>S.Number switch{351 or 353 or 355 or 356=>3,352=>6,354 or 358=>4,357=>5,_=>1};
        int Dice(int salt,int max)=>sim.RandomInt(unchecked(311*n.Id+S.Number*977+V("played")*3853+salt*331),max);
        Citizen? Athlete(int id)=>sim.CareVolunteer(n,id) is {Age:>=18} c?c:null;
        Citizen? Member(int slot)=>Athlete(V("member"+slot));
        int Load(int slot)=>V("load"+slot);
        int Ability(int slot,int stat)=>Member(slot) is {} c?
            Math.Clamp(39+sim.RandomInt(c.Id*931+stat*19+S.Number*121,27)+Math.Min(5,(int)c.Experience/7)+
                V("practice"+slot)-Load(slot)/4-(int)c.Fatigue/6,5,95):0;
        void Fatigue(int slot,int amount)
        {
            Set("load"+slot,Math.Clamp(Load(slot)+amount,0,100));
            if(Member(slot) is {} c)c.Fatigue=Math.Clamp(c.Fatigue+amount*.18f,0,100);
        }
        void Train(int slot,int amount)=>Set("practice"+slot,Math.Min(24,V("practice"+slot)+amount));
        void Sign(int slot,Citizen c)
        {
            Set("member"+slot,c.Id);Set("practice"+slot,0);Set("load"+slot,0);Set("record"+slot,0);
            if(S.Number==357 && slot<4)Set("homegrown"+slot,0);
            if(S.Number==353){Set("division"+slot,1+sim.RandomInt(c.Id*701,3));Set("footwork"+slot,0);Set("guard"+slot,0);Set("rest"+slot,0);}
            if(S.Number==354)Set("rating"+slot,1000);
        }
        void Swap(int a,int b)
        {
            foreach(string key in new[]{"member","practice","load","record"})
            {
                int x=V(key+a);Set(key+a,V(key+b));Set(key+b,x);
            }
        }
        bool Ready(int count,int limit=75)
        {
            for(int i=0;i<count;i++)if(Member(i)==null || Load(i)>=limit)return false;
            return true;
        }
        bool Signed(Citizen c)
        {
            for(int i=0;i<Slots;i++)if(V("member"+i)==c.Id)return true;
            return false;
        }
        IEnumerable<Citizen> Candidates()=>sim.Trials(n).Where(c=>Athlete(c.Id)!=null && !Signed(c));
        string Names(params string[] roles)=>string.Join(" · ",roles.Select((role,i)=>
            $"{role} {Member(i)?.PersonalName??"vacant"} {Load(i)}%"));
        void Show(string title,string status,string goal,bool won,string? crisis=null)
        {
            string era=Grade switch{0=>"Village games",1=>"Regional leagues",2=>"Professional clubs",3=>"National broadcasts",_=>"Global circuits"};
            board!.Describe(title,$"{n.Leader?.Name??"Vacancy"} · {era} · Roster shows exertion\n{status}\nGoal · {goal}");
            board.Badge(goal,won);if(crisis!=null)board.Warn(crisis);
        }
        void Offer(string id,string name,string text,int cost,string? problem,int ai,Func<string> apply)=>
            board!.Offer(id,name,text,cost,problem,ai,apply);
        void Found(string id,string name,string text,int cost,int count)
        {
            var candidates=Candidates().Take(count).ToArray();
            if(S.Number==357)
            {
                var willing=Candidates().OrderBy(c=>c.Age).ToArray();
                var youth=willing.FirstOrDefault(c=>c.Age<=25);
                candidates=willing.Where(c=>c!=youth).Take(4).ToArray();
                if(candidates.Length==4 && youth!=null)candidates=[..candidates,youth];
            }
            Offer(id,name,text,cost,V("founded")>0?"Already established.":candidates.Length==0?"Need a willing adult participant.":null,95,()=>
            {
                Set("founded",1);
                for(int i=0;i<candidates.Length;i++)Sign(i,candidates[i]);
                return $"The first roster includes {string.Join(", ",candidates.Select(x=>x.PersonalName))}.";
            });
        }
        void Recruit(string noun,int slots,bool locked=false)
        {
            int vacancy=Enumerable.Range(0,slots).FirstOrDefault(i=>Member(i)==null,-1);
            var prospects=Candidates().Take(3).ToArray();
            foreach(var candidate in prospects)
                Offer("join-"+candidate.Id,$"Invite {candidate.PersonalName}",$"Sign a willing {noun} for the next vacant place.",1,
                    V("founded")==0 || locked || vacancy<0?"Open the club and make a place available between fixtures.":null,88,()=>
                {Sign(vacancy,candidate);return $"{candidate.PersonalName} joined the roster.";});
        }
        void Result(bool win,string detail)
        {
            Add("played");Add(win?"wins":"losses");
            sim.Minute(n,win?"Sporting victory":"Competition result",detail,win?2:-1);
        }
        bool AnyTired(int count,int threshold=75)
        {
            for(int i=0;i<count;i++)if(Member(i)!=null && Load(i)>=threshold)return true;
            return false;
        }
        void Rest(string id,string name,int count,int remove,int priority=0)
        {
            Offer(id,name,$"Reduce team exertion by {remove} points without changing work assignments.",0,
                !AnyTired(count,1)?"No exertion to clear.":null,AnyTired(count,55)?94:priority,()=>
            {
                for(int i=0;i<count;i++)Fatigue(i,-Math.Min(Load(i),remove));
                return "The team took a scheduled break.";
            });
        }
        public void Open()
        {
            if(Review)
            {
                if(V("founded")==0)return;
                for(int i=0;i<Slots;i++)
                {
                    int id=V("member"+i);
                    if(id!=0 && sim.Competitor(n,id)==null)
                    {Set("member"+i,0);sim.Minute(n,"Roster vacancy",$"Participant #{id} is no longer available.");}
                    Set("load"+i,Math.Max(0,Load(i)-6-Grade));
                }
            }
            switch(S.Number)
            {
                case 351:Baseball();break;case 352:Basketball();break;case 353:Boxing();break;
                case 354:Chess();break;case 355:Cricket();break;case 356:Cycling();break;
                case 357:Football();break;case 358:Hockey();break;case 359:Motorsport();break;case 360:Stable();break;
            }
            if(!Review && V("founded")>0)LeagueHearing();
        }

        void Baseball()
        {
            int pitch=V("pitcher");
            if(Review){if(V("arm")>0)Add("arm",-1);return;}
            var order=Enumerable.Range(0,3).Select(i=>(V("lead")+i)%3).ToArray();
            Show("The three-inning league",$"Batting order · {string.Join(" → ",order.Select(i=>Member(i)?.PersonalName??"vacant"))}\n"+
                $"Pitcher {Member(pitch)?.PersonalName??"vacant"} · Arm strain {V("arm")}/6 · Schedule {V("fixtures")}/5 · Victories {V("points")} · Pennants {V("titles")}\n"+
                "A shortened local season has five games. Stack strong hitters behind a runner and rotate the pitcher to avoid a club shutdown.",
                "Win two pennants",V("titles")>=2,V("arm")>=5?"Pitcher overworked. Rotate the arm or rest.":null);
            Found("rotation","Set up a pitching rotation","Recruit three willing adults for the batting order and rotation.",3,3);
            Recruit("ballplayer",3);
            Offer("order","Change the lead batter","Move the first batter to the end. Each inning begins with the new lead.",0,!Ready(3,101)?"Fill three places.":null,0,()=>
            {Set("lead",(V("lead")+1)%3);return "Batting order changed.";});
            Offer("rotate","Rotate the pitcher","Give the current pitcher a break. A new pitcher resets arm strain.",0,Member((pitch+1)%3)==null?"Recruit another pitcher.":null,V("arm")>=3?89:0,()=>
            {Set("pitcher",(pitch+1)%3);Set("arm",0);return "A fresh arm takes the mound.";});
            Offer("inning","Play the next game","Three innings. Four advances score a run. Pitching skill limits opposition scoring.",0,
                !Ready(3) || V("arm")>=5?"Rest the team or rotate the pitcher.":null,74,()=>
            {
                int ours=0,theirs=0;
                for(int inning=0;inning<3;inning++)
                {
                    int bases=0;
                    foreach(int slot in order)
                    {
                        if(Dice(10*inning+slot,100)<Ability(slot,1))bases+=1+Dice(40+10*inning+slot,2);
                        else if(bases>0)bases--;
                        if(bases>=4){ours++;bases-=4;}
                    }
                    if(Dice(71+inning,100)>=Ability(pitch,2)-V("arm")*4)theirs++;
                }
                if(ours==theirs){if(Dice(77,100)<Ability(order[0],1))ours++;else theirs++;}
                for(int i=0;i<3;i++)Fatigue(i,i==pitch?27:13);
                Add("arm",3);Add("fixtures");if(ours>theirs)Add("points");
                string result=$"Final score {ours}–{theirs}.";
                if(V("fixtures")==5)
                {
                    if(V("points")>=3){Add("titles");result+=" League pennant won.";}
                    Add("seasons");Set("fixtures",0);Set("points",0);
                }
                Result(ours>theirs,result);return result;
            });
            Rest("rest","Rest the batting order",3,45);
        }

        void Basketball()
        {
            if(Review){if(V("chemistry")>0 && sim.Day%4==0)Add("chemistry",-1);return;}
            int play=V("play");
            string[] plans=["Screen and roll","Perimeter shooting","Fast break"];
            Show("The starting five",$"{Names("Point","Guard","Wing","Forward","Centre","Bench")}\nPlay · {plans[play]} · Cohesion {V("chemistry")}/12 · Games {V("games")} · Wins {V("wins")}\n"+
                "The screen pairs point and centre. Perimeter shooting rewards skilled guards. Fast breaks reward fresh legs. Substitutions disrupt cohesion.",
                "Win after three substitutions",V("benchWin")>0,AnyTired(5)?"Starting five exhausted. Substitute or take a rest.":null);
            Found("plays","Install the team playbook","Recruit up to five starters and a reserve.",3,6);
            Recruit("basketball player",6);
            Offer("play","Change the tactical play","Advance to "+plans[(play+1)%3]+".",0,V("founded")==0?"Install the playbook.":null,0,()=>
            {Set("play",(play+1)%3);return "The tactical play changed.";});
            for(int i=0;i<5;i++)
            {
                int slot=i;
                Offer("sub-"+i,$"Substitute {Member(i)?.PersonalName??"starter"}","Swap with the bench and lose two cohesion.",0,
                    Member(5)==null || Member(i)==null?"Need a reserve and an active starter.":null,Load(i)>55 && Load(5)<35?98:0,()=>
                {Swap(slot,5);Add("subs");Set("chemistry",Math.Max(0,V("chemistry")-2));return "Substitution made.";});
            }
            Offer("practice","Run a coordinated drill","Raise cohesion by four. All starters gain ten exertion.",1,
                !Ready(5) || V("chemistry")>=12?"Need a rested five and room for improvement.":null,V("chemistry")<4?80:0,()=>
            {Set("chemistry",Math.Min(12,V("chemistry")+4));for(int i=0;i<5;i++)Fatigue(i,10);return "Team chemistry improved.";});
            Offer("game","Play four quarters","Each quarter uses the selected tactical play. A fast break costs extra exertion.",0,!Ready(5)?"Need five rested starters.":null,71,()=>
            {
                int edge=play switch{0=>(Ability(0,1)+Ability(4,2))/2,1=>(Ability(1,1)+Ability(2,1))/2,_=>65-Enumerable.Range(0,5).Sum(Load)/12};
                int ours=0,theirs=0;
                for(int i=0;i<4;i++)
                {ours+=9+Dice(11+i,13)+(edge+V("chemistry"))/10;theirs+=15+Dice(18+i,13);}
                if(ours==theirs)ours+=Dice(25,2)==1?2:-1;
                for(int i=0;i<5;i++)Fatigue(i,play==2?31:22);
                Add("games");if(ours>theirs && V("subs")>=3)Set("benchWin",1);
                var result=$"{plans[play]} · {ours}–{theirs}.";Result(ours>theirs,result);return result;
            });
            Rest("break","Rest the five",5,45);
        }
    }
}
