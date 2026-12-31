using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
using H=Sovereign.Core.HistoricalEventKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void EntertainmentBoard(Nation n,SeatBoard b)
    {
        new CulturalOffice(this,n,b).Open();
        new CulturalWork(this,n,b).Entertainment();
    }
    private void EntertainmentDay(Nation n)
    {
        new CulturalOffice(this,n,null).Open();
        if(n.Seat.Read("encoreDays")>0)new CulturalWork(this,n,null).Entertainment();
    }

    private sealed partial class CulturalOffice(Simulation sim,Nation n,SeatBoard? board)
    {
        SeatState S=>n.Seat;
        int V(string k,int d=0)=>S.Read(k,d);
        void Set(string k,int v)=>S.Set(k,v);
        void Add(string k,int d=1)=>S.Add(k,d);
        int Grade=>sim.CollectiveEra(n);
        int Id=>n.Id;
        int Day=>sim.Day;
        bool Review=>board==null;
        bool Busy=>V("days")>0;
        bool Last=>V("days")==1;
        bool Blocked=>V("risk")>0;
        Citizen? Member(string key)=>sim.CareVolunteer(n,V(key));
        IEnumerable<Citizen> Talent()=>sim.Trials(n).Where(c=>sim.CareVolunteer(n,c.Id)!=null);
        Building? Site(string key)=>sim.WorksTarget(n,V(key)) is {Complete:true} b && b.Design?.Paused!=true?b:null;
        IEnumerable<Building> Sites()=>sim.ReviewSites(Id).Where(x=>x.Nation==Id && x.Health>0 && x.Complete && x.Design?.Paused!=true &&
            (sim.SettlementOf(x) is not {} t || sim.Occupant(t)==null));
        Settlement? District=>sim.CollectiveTown(n,V("district"));
        IEnumerable<Citizen> Crowd(Point p,int reach)=>sim.CareNeighbours(n,p,reach).Where(c=>c.Happiness>=40);
        static void Cheer(Citizen person,int amount)=>person.Happiness=Math.Min(100,person.Happiness+amount);
        void Show(string title,string detail,string goal,bool earned,string alert)
        {
            string stage=Grade switch{0=>"Public gatherings",1=>"Travelling guilds",2=>"Printed programmes",3=>"National audiences",_=>"Global audiences"};
            board!.Describe(title,$"{n.Leader?.Name??"Vacancy"} · {stage} · Window {V("days")} days\n{detail}\nGoal · {goal}");
            board.Badge(goal,earned);
            if(Blocked)board.Warn(alert);
        }
        void Offer(string id,string title,string text,int cost,string? problem,int priority,Func<string> apply)=>
            board!.Offer(id,title,text,cost,problem,priority,apply);
        void Charter(string id,string name,string detail,int cost)
        {
            Offer(id,name,detail,cost,V("office")>0?"Already authorised.":null,90,()=>
            {Set("office",1);return name+" approved.";});
        }
        void Outcome(bool success,string counter,string text)
        {
            Set("risk",success?0:1);Set("days",0);if(success){Add(counter);RememberPublicWork();}
            sim.Minute(n,success?"Public programme completed":"Programme interrupted",text,success?2:-2);
        }
        void ReviewFailure(string name,string text)
        {
            Offer("review",name,text,0,!Blocked && !Busy?"No programme under review.":null,Blocked?99:0,()=>
            {Set("risk",0);Set("days",0);return "Review closed. Current work orders are preserved.";});
        }
        // References use a campaign-history index and are revalidated against
        // the subject nation. A headline never reveals another nation's actions.
        HistoricalEvent? Source(int key)=>key>0 && key<=sim.State.History.Count && sim.State.History[key-1] is {} e && e.Nation==Id?e:null;
        IEnumerable<int> Headlines()
        {
            var records=sim.State.History;
            for(int i=records.Count-1;i>=0 && i>=records.Count-512;i--)
                if(records[i].Nation==Id && records[i].Kind is H.Birth or H.Office or H.StructureCompleted or H.SettlementFounded or H.Technology or
                    H.Honour or H.Battle or H.Voyage or H.Diplomacy or H.Monument or H.Fiscal or H.Retirement or H.CivicPolicy or H.StructureImproved)
                    yield return i+1;
        }
        void Archive(string title,string detail,Point at,int subject=0)=>sim.Record(H.Community,Id,subject,title,at,detail);
        void OpenDistrict(string purpose)
        {
            foreach(var town in sim.HealthTowns(n).OrderBy(t=>t.Id==V("last")).Take(6))
                Offer("district-"+town.Id,$"Choose {town.Name}",purpose,0,
                    Busy || Blocked || V("office")==0 || V("district")==town.Id?"Clear pending work and choose a different town.":null,District==null?76:0,()=>
                {Set("district",town.Id);Set("votes",0);Set("signers",0);return $"{town.Name} selected.";});
        }
        public void Open()
        {
            int days=V("days");
            switch(S.Number)
            {
                case 413:Architecture();break;case 414:Sculpture();break;case 415:Orchestra();break;
                case 416:Comedy();break;case 417:Festivals();break;case 418:Agency();break;
                case 419:Heritage();break;case 420:StreetArt();break;case 421:Campaigns();break;
                case 422:Puppets();break;case 423:Stories();break;case 424:Park();break;case 425:Exports();break;
            }
            if(Review && Busy && days>0)Add("days",-1);
        }

        void Architecture()
        {
            var district=District;
            bool Eligible(Building x)=>x.Settlement==V("district") && x.Design?.Protected!=true && x.Improvement==null &&
                x.Kind is B.House or B.School or B.MeetingHouse or B.Marketplace or B.CivicOffice or B.TownHall or B.Bank;
            ArchitectureTheme selected=(ArchitectureTheme)V("theme",(int)n.Profile!.Architecture);
            if(Review)
            {
                if(!Busy)return;
                if(district==null){Outcome(false,"districts","The settlement no longer controls its building programme.");return;}
                int count=0;
                foreach(var site in Sites().Where(t=>Eligible(t) && t.Architecture!=selected).Take(1+Grade))
                {
                    var door=sim.BuildingEntrance(site);
                    if(!sim.CanPayNearby(Id,new(){{R.Wood,2},{R.Stone,1}},door))continue;
                    sim.SpendNear(Id,R.Wood,2,door);sim.SpendNear(Id,R.Stone,1,door);
                    site.Architecture=selected;Set("facade",site.Id);Add("facades");count++;
                }
                if(!Sites().Any(t=>Eligible(t) && t.Architecture!=selected))
                {
                    bool changed=V("facades")>V("start");
                    if(changed)
                    {
                        district.Loyalty=Math.Min(100,district.Loyalty+3);
                        Archive($"{district.Name} · {selected}","Settlement design standard adopted.",district.Center,district.Id);
                    }
                    Outcome(changed,"districts",changed?$"Design standard adopted in {district.Name}.":"No eligible façades remained.");
                }
                else if(Last)Outcome(false,"districts",$"{district.Name} ran out of time. Completed façades remain.");
                else if(count==0)sim.Minute(n,"Materials needed","Provide local timber and stone for the remaining façades.");
                return;
            }
            int pending=district==null?0:Sites().Count(t=>Eligible(t) && t.Architecture!=selected);
            Show("Settlement design standards",$"{district?.Name??"No settlement"} · {selected} · Eligible façades {pending} · Completed {V("facades")} · Districts {V("districts")}\n"+
                $"Resurface up to {1+Grade} public or residential buildings each review. Each costs two local timber and one stone. Protected buildings and active projects are excluded.",
                "Complete three district commissions",V("districts")>=3,"Unfinished commission. Restore supplies and reopen the tender.");
            Charter("standards","Adopt design standards","Set up a settlement-wide architectural programme.",3);
            OpenDistrict("Choose the district whose façades should change.");
            foreach(var theme in new[]{n.Profile!.Architecture,ArchitectureTheme.Nordic,ArchitectureTheme.Tuscan,ArchitectureTheme.GardenCity,ArchitectureTheme.ArtDeco}.Distinct())
                Offer("style-"+(int)theme,"Select "+theme,"Preview this style in the register. No changes until authorisation.",0,
                    V("office")==0 || Busy || Blocked || selected==theme?"Open the office and finish current work.":null,
                    n.Computer && district!=null && pending==0 && V("facades")==0?65:0,()=>{Set("theme",(int)theme);return $"{theme} selected.";});
            Offer("adopt","Authorise district redesign",$"Permanently change eligible façades in {district?.Name??"the selected district"} over {8+Grade} reviews. Each building draws its own materials.",0,
                pending==0 || Busy || Blocked?"Select a district and a different style.":null,n.Computer?78:0,()=>
            {Set("days",8+Grade);Set("start",V("facades"));return $"{selected} standard authorised.";});
            ReviewFailure("Halt the redesign","Keep completed façades and stop further spending.");
        }

        void Sculpture()
        {
            var artist=Member("artist");
            var stone=sim.CommerceStock(n,R.Stone,8);
            var subject=Source(V("source"));
            if(Review)
            {
                if(!Busy)return;
                if(artist==null || V("source")>0 && subject==null)
                {Outcome(false,"statues","The sculptor withdrew or the historical reference was lost.");return;}
                Add("progress",1+Grade/2);artist.Fatigue=Math.Min(100,artist.Fatigue+4);
                if(V("progress")>=4)
                {
                    string name=subject==null?$"Portrait of {sim.State.Citizens.GetValueOrDefault(V("model"))?.PersonalName??"office holder #"+V("model")}":
                        $"{subject.Kind} · {subject.Name}, day {subject.Day}";
                    Archive(name,$"Public sculpture by {artist.PersonalName}.",n.Capital,artist.Id);
                    Set("forms",V("forms")|(subject==null?1:2));Outcome(true,"statues",name+" unveiled in the capital.");
                }
                else if(Last)Outcome(false,"statues","The unveiling date passed.");
                return;
            }
            var candidate=Talent().FirstOrDefault();
            Show("The civic sculpture commission",$"Sculptor {artist?.PersonalName??"vacant"} · Work {V("progress")}/4 · Public sculptures {V("statues")}\n"+
                "A sculptor and eight stone are required per work. Choose a living leader or commemorate a real event. Completed sculptures enter the public history.",
                "Unveil a portrait and an event sculpture",V("forms")==3,"Sculpture unfinished. Reopen the commission and appoint a willing sculptor.");
            Offer("commission","Appoint a civic sculptor",$"Commission {candidate?.PersonalName??"a willing artist"} to prepare public works.",4,
                artist!=null || candidate==null || Busy?"Need a vacancy and a willing sculptor.":null,90,()=>{Set("artist",candidate!.Id);return "Sculptor appointed.";});
            string? block=Busy || artist==null || Blocked?"Need a free commission and an artist.":stone.Problem;
            string Start(int record,int citizen)
            {
                stone.Debit();Set("source",record);Set("model",citizen);Set("days",6);Set("progress",0);return "Eight stone set aside for carving.";
            }
            Offer("portrait","Sculpt the head of government",$"Carve {n.Leader?.Name??"the new leader"} in eight stone.",0,
                n.Leader==null?"Await a leader.":block,V("forms")==0?78:54,()=>Start(0,n.Leader!.Citizen));
            foreach(int id in Headlines().Where(x=>x!=V("source")).Take(4))
            {
                var e=Source(id)!;
                Offer("event-"+id,$"{e.Kind} · day {e.Day}",$"Commemorate {e.Name} using eight local stone.",0,block,74,()=>Start(id,0));
            }
            ReviewFailure("Reopen the commission","Abandon unfinished carving. Spent stone remains committed.");
        }
    }
}
