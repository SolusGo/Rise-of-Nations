using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void AthleticsBoard(Nation n,SeatBoard b)=>new AthleticsClub(this,n,b).Present();
    private void AthleticsDay(Nation n)=>new AthleticsClub(this,n,null).Review();

    private sealed partial class AthleticsClub
    {
        readonly Simulation sim;
        readonly Nation n;
        readonly SeatState s;
        readonly SeatBoard? b;
        readonly int era,count;
        readonly Citizen?[] team;
        readonly int[] slots;
        static readonly string[] Skills=["power","speed","technique","stamina"];
        int R(string key)=>s.Read(key);
        void Set(string key,int v)=>s.Set(key,v);
        void Add(string key,int v=1)=>s.Add(key,v);
        int Day=>sim.Day;
        int Trouble=>R("pressure");
        int Fans=>s.Read("crowd",45);
        bool Crisis=>Trouble>=6;
        bool Full=>team.All(c=>c!=null);
        int Fatigue(int slot)=>R("tired"+slot);
        int Worst=>slots.Max(Fatigue);
        int Opponent=>45+era+Math.Min(9,R("wins")/2)+sim.RandomInt(s.Number*71+Day*13+n.Id,10);
        public AthleticsClub(Simulation game,Nation owner,SeatBoard? board)
        {
            sim=game;n=owner;s=owner.Seat;b=board;era=game.MandateEra(owner);
            count=SeatAthleticsRules.Places(s.Number);team=new Citizen?[count];slots=Enumerable.Range(0,count).ToArray();
            for(int i=0;i<count;i++)if(sim.Competitor(n,R("athlete"+i)) is {} c&&Willing(c))team[i]=c;
        }
        static bool Willing(Citizen c)=>MandateCivilian(c)&&c.Migration==null&&c.Hunger<20&&c.Health>=60&&c.Happiness>=42;
        void Pressure(int delta)=>Set("pressure",Math.Clamp(Trouble+delta,0,12));
        void Crowd(int delta)=>Set("crowd",Math.Clamp(Fans+delta,0,100));
        string Name(int slot)=>team[slot]?.PersonalName??"vacancy";
        int Ability(int slot,int stat)
        {
            var c=team[slot];if(c==null)return 0;
            int personal=41+sim.RandomInt(c.Id*857+stat*111+s.Number*101,20);
            int aptitude=(int)Disposition(c).Skill%4==stat?5:0;
            int form=(int)((c.Happiness-55)/10-c.Hunger/6-c.Fatigue/8+Math.Min(c.Experience,20)/5);
            return Math.Clamp(personal+aptitude+form+R(Skills[stat]+slot)-Fatigue(slot)/4,1,99);
        }
        int Pair(int i,int a,int b)=>(Ability(i,a)+Ability(i,b))/2;
        int Mean(int stat)=>slots.Sum(i=>Ability(i,stat))/count;
        void Load(int i,int amount)=>Set("tired"+i,Math.Clamp(Fatigue(i)+amount,0,100));
        void Train(int i,int stat,int gain,int effort=16)
        {
            string key=Skills[stat]+i;
            Set(key,Math.Min(32,R(key)+gain+era/2));Load(i,effort);
        }
        void Result(bool win,string subject,string text,params int[] athletes)
        {
            if(athletes.Length==0)athletes=slots;
            foreach(int slot in athletes)
            {
                Load(slot,22);Add("starts"+slot);
                if(win){Add("won"+slot);var c=team[slot]!;c.Happiness=Math.Min(100,c.Happiness+2);}
            }
            Add(win?"wins":"losses");Crowd(win?5:-3);Pressure(win?-2:3);
            sim.Minute(n,subject,text,win?2:-1);
        }
        void Action(string id,string title,string details,int cost,int priority,Action execute,string? block=null,bool requiresTeam=true)=>
            b!.Offer(id,title,details,cost,block??(requiresTeam?(!Full?"Fill all eligible positions.":Worst>=72?"Recover before the next session.":null):null),
                priority,()=>{execute();return details;});
        void Show(string title,string briefing,string goal,bool won,string risk,string[] roles)
        {
            string level=sim.HasAges?era switch{0=>"Village games",1=>"Regional circuits",2=>"National associations",3=>"Professional leagues",_=>"Integrated sports science"}:"Open competition";
            var lines=slots.Select(i=>$"{roles[i]} · {Name(i)}"+(team[i] is {} c?
                $" · {Disposition(c).Name} · {Ability(i,0)}/{Ability(i,1)}/{Ability(i,2)}/{Ability(i,3)} · load {Fatigue(i)} · {R("won"+i)}/{R("starts"+i)}":""));
            b!.Describe(title,$"{level} · support {Fans}/100 · pressure {Trouble}/12 · {R("wins")}–{R("losses")}\n{briefing}\nPower / speed / technique / stamina · load · successes / starts\n"+string.Join("\n",lines));
            b.Badge(goal,won);if(Crisis)b.Warn(risk+" Rest or recover form. Public confidence costs two happiness at six pressure.");
        }
        void Register(int i,Citizen c)
        {
            foreach(string key in Skills)Set(key+i,0);
            Set("athlete"+i,c.Id);Set("tired"+i,0);Set("starts"+i,0);Set("won"+i,0);
            Set("enrolled",1);
        }
        public void Review()
        {
            bool vacancy=false;
            foreach(int i in slots)
            {
                if(R("athlete"+i)!=0&&team[i]==null)
                {
                    int lost=R("athlete"+i);
                    if(R("champion")==lost)Set("champion",0);
                    if(s.Number==364){Set("qualified",0);Set("ticket",0);}
                    if(s.Number==367){Set("round",0);Set("ranking",0);}
                    if(s.Number==365)Set("best"+i,0);
                    if(s.Number==368)Set("sync",0);
                    if(s.Number==369)Set("chemistry",0);
                    Set("athlete"+i,0);vacancy=true;
                }
                Load(i,-(7+era));
            }
            if(vacancy){Pressure(6);sim.Minute(n,"Squad withdrawal","A competitor withdrew. Reopen trials. No work orders changed.",-2);}
            if(Worst>=75)Pressure(2);
            if(s.Number==367&&R("event")!=0&&Day>R("event")&&R("round")>0)
            {Set("round",0);Pressure(6);sim.Minute(n,"Missed fixture","The player missed the scheduled tournament round.",-2);}
            if(s.Number==364&&R("ticket")>0&&Day>R("ticket"))
            {Set("ticket",0);Set("qualified",0);Pressure(6);sim.Minute(n,"Entry expired","The qualification window closed.",-2);}
            if(s.Number==362&&Full&&Day-R("last")>6&&Fans>0)Crowd(-1);
            if(s.Number==366&&R("water")>0&&Day%3==0)Add("water",-1);
        }
        public void Present()
        {
            var pool=sim.Trials(n).Where(c=>Willing(c)&&!team.Contains(c)).ToArray();
            int vacancy=Array.FindIndex(team,c=>c==null);
            Action("trials","Open selection trials",$"Fill up to {count} positions with consenting adults. Vacancies are filled in order. Training leaves existing occupations intact.",0,
                vacancy>=0?100:0,()=>{
                    int p=0;foreach(int i in slots)if(team[i]==null&&p<pool.Length)Register(i,pool[p++]);
                    Pressure(-3);
                },vacancy<0||pool.Length==0?"No vacancy or available volunteers.":null,false);
            if(vacancy>=0)
                foreach(var candidate in pool.Take(6))
                    Action("sign"+candidate.Id,"Select "+candidate.PersonalName,$"Position {vacancy+1} · {Disposition(candidate).Name}. Individual training begins at entry.",0,8,
                        ()=>Register(vacancy,candidate),null,false);
            Action("rest","Schedule recovery","Rest the squad. Remove 38 load and six pressure. Existing competition deadlines still apply.",0,
                Crisis||Worst>=57?95:0,()=>{foreach(int i in slots)Load(i,-38);Pressure(-6);},Worst==0&&Trouble==0?"The squad is rested.":null,false);
            switch(s.Number)
            {
                case 361:Rugby();break;case 362:Wrestling();break;case 364:Lead();break;case 365:Track();break;
                case 366:Swimming();break;case 367:Tennis();break;case 368:Badminton();break;case 369:Volleyball();break;case 370:Table();break;
            }
            AfterFixture();
        }
    }
}

public sealed partial class NationPolicy
{
    internal static void AthleticsEffects(SeatState s,Action<E,float> change)
    {
        if(s.Read("pressure")>=6)change(E.Happiness,-2);
        int wins=s.Read("wins");
        if(wins>0)change(s.Number switch{361=>E.Training,362=>E.Trade,364=>E.Recovery,365=>E.March,366=>E.Sailing,
            367=>E.Influence,368=>E.Research,369=>E.Hauling,_=>E.Scouting},.01f*Math.Min(8,wins));
    }
}
