namespace Sovereign.Core;

// Evidence dossiers are small and independent of project ownership. They
// cannot recruit a substitute automatically or discover hidden sites.
internal static class SeatScienceEvidence
{
    internal static void Validate(SeatState s)
    {
        int d=s.Read("proofDays"),a=s.Read("proofA"),b=s.Read("proofB"),mark=s.Read("proofMark");
        bool valid=d==0 ? a==0 && b==0 && mark==0 : s.Number switch
        {
            241 or 247 or 248 or 262 or 264 or 265=>d<=2 && a>0 && b>0 && a!=b,
            242 or 243 or 244 or 249 or 254 or 258 or 260 or 261=>d<=2 && a>0 && b>0,
            245=>d<=2 && a is >=1 and <=WorldSettings.MaximumNations && b>0,
            246=>d<=2 && a is >=1 and <=3 && b>0,
            250=>d<=2 && a>0 && b is 1 or 2,
            251=>d<=6 && a>0 && b>0,
            252=>d<=2 && a>0 && b is 1 or 2,
            253=>d<=3 && a>0 && b is >=1 and <=3,
            255=>d<=3 && a>0 && b>0,
            256=>d<=2 && a>0 && b is 1 or 2,
            257=>d<=2 && a>0 && b>0 && a!=b,
            259=>d<=6 && a>0 && b is >=1 and <=60,
            263=>d<=3 && a>0 && b>0,
            _=>false
        };
        if(d>0)valid&=s.Number switch
        {
            243=>mark<=12,248 or 254 or 262=>mark is 1 or 2,251=>mark<=1,257=>mark<=200000,
            261=>mark is >=1 and <=6,263=>mark>0,265=>mark>0 && mark!=a && mark!=b,_=>true
        };
        if(!valid || d<0 || mark<0 || s.Read("proofWins")<0 || s.Read("proofLast")<0 ||
            s.Number==245 && s.Read("atlasPartner")>WorldSettings.MaximumNations)
            throw new InvalidDataException($"Invalid field evidence #{s.Number}.");
    }
}

public sealed partial class Simulation
{
    private sealed partial class FieldEvidence
    {
        private readonly Simulation game;
        private readonly Nation n;
        private readonly SeatState s;
        private readonly int grade;
        private readonly SeatBoard? board;
        internal FieldEvidence(Simulation sim,Nation nation,int era,SeatBoard? options=null)
        {game=sim;n=nation;s=n.Seat;grade=era;board=options;}
        int V(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        int Day=>game.Day;
        bool Fresh(int token)=>token>0 && token!=V("proofLast");
        bool Stock(Resource item,int count)=>game.CanPayNearby(n.Id,new(){[item]=count},n.Capital);
        void Use(Resource item,int count)=>game.SpendNear(n.Id,item,count,n.Capital);
        Citizen? Person(int id)=>game.ScienceFellow(n,id);
        Building? Site(int id)=>game.InstitutionSite(n,id);
        void Offer(string id,string name,string detail,int price,int priority,string? block,int days,int a,int b,
            int token=0,int mark=0,Action? begin=null)
        {
            bool open=V("proofDays")>0;
            string phase=open?$"{V("proofDays")} days remaining":block==null?"ready":"requirements pending";
            board!.Describe(board.Title,board.Briefing+$"\n{name} · {phase} · completed {V("proofWins")}");
            board.Offer(id,name,open?s.Log.LastOrDefault(x=>x.Subject==name)?.Text??detail:detail,price,
                open?"Field work in progress.":block,priority,()=>
            {
                begin?.Invoke();
                Set("proofDays",days);Set("proofA",a);Set("proofB",b);Set("proofMark",mark);
                if(token!=0)Set("proofLast",token);
                return detail;
            });
        }
        void Result(bool success,string report,int trust=0)
        {
            Set("proofDays",0);Set("proofA",0);Set("proofB",0);Set("proofMark",0);
            if(success)s.Add("proofWins",1);
            game.Minute(n,success?"Evidence accepted":"Review interrupted",report,trust);
        }
        void Support(PoliticalInterest group,int amount)=>MandateRelation(s,(int)group,amount);
        static void Encourage(Citizen c,int amount)=>c.Happiness=Math.Min(100,c.Happiness+amount);
        bool ResearchPartner(int id)=>game.HasDiplomacy && game.ValidParties(n.Id,id) && game.KnowsNation(n.Id,id) &&
            game.KnowsNation(id,n.Id) && !game.MayFight(n.Id,id) && !game.TradeRestricted(n.Id,id) &&
            game.LiveTreaties(n.Id,id,TreatyKind.ResearchPact).Any();
        bool MapPartner(int id)=>ResearchPartner(id) && game.KnownCapital(n.Id,id)!=null && game.KnownCapital(id,n.Id)!=null;
        internal void Cancel()=>Result(false,"The underlying commitment was withdrawn.");
        internal void Review()
        {
            s.Add("proofDays",-1);
            if(s.Number<=253)ReviewScience(V("proofA"),V("proofB"),V("proofMark"),V("proofDays")==0);
            else ReviewLaboratory(V("proofA"),V("proofB"),V("proofMark"),V("proofDays")==0);
        }
    }
}
