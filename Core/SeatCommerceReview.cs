using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void CommerceDay(Nation n)
    {
        var s=n.Seat;
        int V(string k)=>s.Read(k);
        void Set(string k,int value)=>s.Set(k,value);
        void Add(string k,int value=1)=>s.Add(k,value);
        int grade=CommerceGrade(n),days=V("days"),risk=V("risk");
        if(days>0)Add("days",-1);
        void Drop(string count,string key,int index)
        {
            Add(count,-1);
            Set(key+index,V(key+V(count)));
            Set(key+V(count),0);
        }
        void Prune(string count,string key)
        {
            for(int i=V(count)-1;i>=0;i--)
            {
                // A temporary work stoppage interrupts service, but a lost
                // property frees its slot permanently.
                if(State.Buildings.TryGetValue(V(key+i),out var site) && site.Nation==n.Id && site.Complete && site.Health>0)continue;
                Drop(count,key,i);
                Minute(n,"Property removed","An enterprise lost its host site.");
            }
        }
        switch(s.Number)
        {
            case 203:
                if(V("play")+V("puzzles")>0)
                {
                    Set("risk",Math.Min(8,risk+1));
                    if(risk>=7)
                    {
                        Add(V("play")>V("puzzles")?"play":"puzzles",-1);Set("risk",0);
                        Minute(n,"Retired collection","One unsold set expired.",-2);
                    }
                }
                break;
            case 204:
                Prune("links","library");
                Set("active",Enumerable.Range(0,V("links")).Count(i=>CollectiveSite(n,V("library"+i))!=null));
                if(V("author")!=0)
                {
                    if(CommerceWorker(n,V("author"))==null)
                    {
                        if(risk==0)Minute(n,"Rights suspended","The author is unavailable.",-1);
                        Set("risk",1);
                    }
                    else if(risk==0 && V("draft")<3)Add("draft");
                }
                break;
            case 205:
            {
                int signed=0;
                for(int i=0;i<3;i++)
                {
                    if(V("term"+i)==0)continue;
                    int id=V("farm"+i);
                    bool present=State.Buildings.TryGetValue(id,out var farm) && farm.Nation==n.Id && farm.Kind==B.Farm && farm.Health>0 &&
                        CommerceWorker(n,V("manager"+i)) is {} grower && grower.Workplace==id;
                    Add("term"+i,-1);
                    if(present && SiteOperational(farm!) && (n.Production[(int)R.Food]>0 || n.HarvestToday>0) &&
                        (farm!.CropStock>0 || OnDuty(farm) || farm.LastStaffedDay>=Day-1 && Day>1))Add("work"+i);
                    if(V("work"+i)>=3)
                    {
                        Add("fulfilled");
                        Set("lastGrower",V("manager"+i));Set("lastFarm",id);
                        Minute(n,"Cultivation contract",$"Farm #{id} completed three productive reviews.",2);
                    }
                    else if(!present || V("term"+i)==0)
                    {
                        Set("risk",Math.Min(3,V("risk")+1));
                        Minute(n,"Grower withdrawal",$"Farm #{id} left the contract.",-1);
                    }
                    else{signed++;continue;}
                    Set("term"+i,0);Set("manager"+i,0);Set("farm"+i,0);Set("work"+i,0);
                }
                Set("signed",signed);
                break;
            }
            case 206:
                if(V("quality")>0)Add("quality",-1);
                break;
            case 207:
                if(Day%8==0 && V("stock")>0)
                {
                    Add("stock",-1);
                    Minute(n,"Shelf review","An unsold batch was withdrawn.");
                }
                break;
            case 208:
            {
                Prune("relays","relay");
                int subscribers=V("members"),delivered=0;
                for(int i=V("members")-1;i>=0;i--)
                {
                    var customer=Competitor(n,V("member"+i));
                    int address=V("address"+i);
                    if(customer!=null && (address>0 ? CoveredAddress(n,customer,address,20+8*grade) :
                        CommerceSignal(n,customer,20+8*grade))){Add("served");delivered++;}
                    else Set("risk",Math.Min(6,V("risk")+1));
                    Add("term"+i,-1);
                    if(customer!=null && V("term"+i)>0)continue;
                    Set("term"+i,V("term"+(V("members")-1)));
                    Set("address"+i,V("address"+(V("members")-1)));
                    Drop("members","member",i);
                    Set("address"+V("members"),0);
                    Set("term"+V("members"),0);
                }
                // Restore confidence through delivered service. A full shift
                // without a dropped connection resolves one open complaint.
                if(delivered>0 && delivered==subscribers && V("risk")>0)Add("risk",-1);
                // Credits alone do not rebuild public confidence. A streak
                // ends on an empty exchange or any dropped subscription.
                bool reliable=delivered>=2 && delivered==subscribers && V("risk")==0;
                int streak=reliable ? V("reliableDays")+1 : 0;
                if(streak==3)
                {
                    if(s.Trust<55)Minute(n,"Reliable exchange",
                        "Three consecutive days of full service to at least two subscribers restored confidence.",Math.Min(5,55-s.Trust));
                    streak=0;
                }
                Set("reliableDays",streak);
                Set("active",delivered);break;
            }
            case 209:
            {
                if(V("claim")>0){Set("risk",Math.Min(6,risk+1));break;}
                if(days==0)break;
                var loss=State.Weather.Values.FirstOrDefault(h=>h.Nation==n.Id && h.WarnedDay>V("insured") &&
                    h.Starts<=Day && Day<h.Ends && h.Id>V("loss"));
                if(loss==null || !State.Buildings.TryGetValue(loss.Site,out var site) || site.Nation!=n.Id ||
                    (loss.Kind!=WeatherHazard.Drought && site.Health>=MaxStructureHealth(site)) ||
                    (loss.Kind==WeatherHazard.Drought && CropWeather(site.Position)>=SeasonalGrowth(site.Position,CurrentSeason)))break;
                var resident=ReviewRoster(n.Id).Where(c=>CanServe(c,n.Id) && c.Embarked==0 &&
                    (c.Workplace==site.Id || c.Home==site.Id || c.Position.DistanceTo(loss.Center)<24))
                    .OrderByDescending(c=>c.Workplace==site.Id || c.Home==site.Id).ThenBy(c=>c.Wealth).FirstOrDefault();
                if(resident==null)break;
                Set("loss",loss.Id);Set("site",site.Id);Set("recipient",resident.Id);
                Set("claim",loss.Prepared?2:4);Set("risk",0);
                Minute(n,"Weather claim",$"{loss.Kind} · {resident.PersonalName} may claim {V("claim")} gold.");
                break;
            }
            case 210:
                Prune("houses","house");
                int capacity=0,occupied=0;
                for(int i=0;i<V("houses");i++)
                    if(CollectiveSite(n,V("house"+i)) is {} house){capacity+=Capacity(house);occupied+=Residents(house.Id);}
                bool full=capacity>0 && occupied*2>=capacity;
                Set("occupied",full?1:0);
                if(full && V("houses")>=3)Add("stable");
                Set("risk",capacity==0?0:Math.Clamp(risk+(full?-1:1),0,6));break;
            case 211 when days>0:
            {
                if(V("site")==0)
                {
                    var next=ReviewSites(n.Id).Where(x=>x.Nation==n.Id && !x.Complete && x.Health>0 && x.Kind is not (B.Road or B.Wall or B.Gate))
                        .OrderByDescending(t=>Rules.Buildings[t.Kind].Seconds).ThenBy(t=>t.Id).FirstOrDefault();
                    if(next!=null){Set("site",next.Id);Minute(n,"Contract awarded",$"{next.Kind} #{next.Id} entered the tender.");}
                }
                var works=State.Buildings.GetValueOrDefault(V("site"));
                if(works is {Complete:true,Health:>0} && works.Nation==n.Id)
                {
                    Add(V("division")==1?"civic":"works");
                    Minute(n,"Contract complete",$"{works.Kind} #{works.Id} passed inspection.",3);
                }
                else if(days==1 || V("site")>0 && (works==null || works.Nation!=n.Id || works.Health<=0))
                {
                    Set("risk",Math.Min(3,risk+1));Minute(n,"Contract closed","The tender ended without a completed site.",-2);
                }
                else break;
                Set("site",0);Set("days",0);Set("extended",0);Set("division",0);break;
            }
            case 212 when V("booked")>0:
                if(n.Knowledge?.Booked!=null)break;
                if(n.Knowledge?.LabUntil>Day)
                {Add("launches");Minute(n,"Service accepted","Joint laboratory operations confirmed.",4);}
                else
                {Set("risk",1);Minute(n,"Charter interrupted","The operator released the escrow.",-2);}
                Set("booked",0);break;
            case 213 when days==1:
                if(V("media")!=3)Minute(n,"Licence expired","The divisions did not finish both adaptations.",-2);
                Set("media",0);Set("premiere",0);break;
            case 214 when days>0:
                if(CommerceWorker(n,V("athlete"))==null || days==1)
                {
                    Set("days",0);Set("athlete",0);Set("fitted",0);
                    Minute(n,"Sponsorship closed",days==1?"The athlete completed their term.":"The athlete left voluntarily.");
                }
                break;
        }
        CommerceAccountDay(n,grade);
    }
}

public sealed partial class NationPolicy
{
    internal static void CommerceEffects(SeatState s,Action<E,float> change)
    {
        int V(string key)=>s.Read(key);
        bool live=V("days")>0;
        if(V("goodwill")>0)
        {
            switch(s.Number)
            {
                case 203:change(E.Happiness,2);break;
                case 204:change(E.Influence,.08f);break;
                case 205:change(E.FarmBuilding,.10f);break;
                case 207:change(E.Trade,.06f);break;
                case 210:change(E.Housebuilding,.08f);break;
                case 211:change(E.Repairs,.10f);break;
                case 212:change(E.Scouting,.10f);break;
                case 213:change(E.Happiness,3);break;
            }
        }
        switch(s.Number)
        {
            case 203:change(E.Happiness,Math.Min(4,V("sales")/2));if(V("risk")>=6)change(E.Trade,-.08f);break;
            case 204 when live:change(E.Research,.035f+.025f*V("active"));break;
            case 205:change(E.Harvest,.04f*V("signed"));break;
            case 206 when V("quality")>0:change(E.Recovery,V("care")>0?.11f:.04f);break;
            case 207:change(E.Trade,.02f*Math.Min(6,V("matches")));if(V("risk")>=3)change(E.Happiness,-3);break;
            case 208:change(E.Research,.02f*V("active"));break;
            case 209 when live:change(E.Repairs,.1f);change(E.Trade,-.04f);break;
            case 210:if(live){change(E.Housebuilding,.15f);change(E.Industry,-.06f);}if(V("occupied")>0)change(E.Trade,.08f);break;
            case 211 when live:
                change(E.CivicBuilding,V("division")==1?.15f:-.06f);change(E.Construction,V("division")==2?.09f:-.03f);break;
            case 212 when live:change(E.Research,.12f);break;
            case 213 when live:
                if((V("media")&1)!=0)change(E.Influence,.09f);
                if((V("media")&2)!=0)change(E.Research,.08f);
                break;
            case 214:change(E.March,V("design")*.02f);break;
        }
    }
}
