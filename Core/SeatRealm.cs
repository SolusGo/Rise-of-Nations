using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void RealmBoard(Nation n,SeatBoard b)=>new RealmOffice(this,n,b).Open();
    private void RealmDay(Nation n)=>new RealmOffice(this,n,null).Open();

    // The realm currencies live only in this government's ledger. They never
    // enter trade inventories, move other factions' pieces or alter the clock.
    private sealed partial class RealmOffice(Simulation sim,Nation n,SeatBoard? board)
    {
        SeatState S=>n.Seat;
        int Id=>n.Id;
        int Grade=>sim.CollectiveEra(n);
        int V(string key,int initial=0)=>S.Read(key,initial);
        void Set(string key,int value)=>S.Set(key,value);
        void Add(string key,int amount=1)=>S.Add(key,amount);
        void Raise(string key,int delta,int cap)=>Set(key,Math.Clamp(V(key)+delta,0,cap));
        bool Review=>board==null;
        bool Busy=>V("days")>0;
        bool Last=>V("days")==1;
        bool Free=>!Busy && V("charter")==1 && V("risk")==0;
        bool Night=>MathF.Sin((sim.Calendar%1-.25f)*MathF.Tau)<.027f;
        int Yield=>sim.CurrentSeason switch{Season.Summer=>4,Season.Winter=>2,_=>3};
        IEnumerable<Building> Sites()=>sim.CommerceHosts(n);
        Building? Site(string key="site")=>sim.CollectiveSite(n,V(key));
        IEnumerable<Citizen> Pool()=>sim.Trials(n).Where(x=>sim.CareVolunteer(n,x.Id)!=null);
        Citizen? Member(string key)=>sim.CareVolunteer(n,V(key));
        void Show(string title,string report,string goal,bool earned,string crisis)
        {
            string era=Grade switch{0=>"Founding tales",1=>"Illuminated books",2=>"Guild traditions",3=>"National archives",_=>"Living legends"};
            board!.Describe(title,$"{n.Leader?.Name??"Vacancy"} · {era} · {V("days")} days remaining\n{report}\nGoal · {goal}");
            board.Badge(goal,earned);if(V("risk")>0)board.Warn(crisis);
        }
        void Offer(string key,string name,string detail,int gold,string? problem,int priority,Func<string> apply)=>
            board!.Offer(key,name,detail,gold,problem,priority,apply);
        void Charter(string id,string name,string text,int price)=>Offer(id,name,text,price,V("charter")!=0?"Already established.":null,89,()=>
        {Set("charter",1);return name+" approved.";});
        void Finish(bool success,string key,string detail)
        {
            if(success)Add(key);Set("risk",success?0:1);Set("days",0);
            sim.Minute(n,success?"Realm undertaking fulfilled":"Realm undertaking interrupted",detail,success?2:-2);
        }
        void Release(string name,Action? restore=null)=>Offer("review",name,"End the current undertaking or reconcile its unmet obligations. Spent resources remain committed.",0,
            !Busy && V("risk")==0?"No current obligation.":null,V("risk")>0?99:0,()=>
        {Set("days",0);Set("risk",0);restore?.Invoke();return "The undertaking was closed.";});
        public void Open()
        {
            if(Review && V("charter")==0)return;
            int days=V("days");
            if(Review && V("benefit")>0)Add("benefit",-1);
            switch(S.Number)
            {
                case 611:Vows();break;case 612:Runes();break;case 613:Crystals();break;
                case 614:Renewal();break;case 615:Dreams();break;case 616:Mirror();break;
                case 617:Shadows();break;case 618:Winter();break;case 619:Sun();break;
                case 620:Moon();break;case 621:Spirits();break;case 622:Elements();break;
                case 623:Beasts();break;case 624:Skyholds();break;case 625:Timecraft();break;
            }
            if(Review && days>0 && Busy)Add("days",-1);
            if(!Review&&V("charter")!=0)Petitions();
        }

        void Vows()
        {
            var ward=sim.CareResident(n,V("ward"));var keeper=Member("keeper");
            if(Review)
            {
                if(!Busy)return;
                if(keeper==null || ward==null){Finish(false,"rescues","The oath lost one of its participants.");return;}
                if(keeper.Position.DistanceTo(ward.Position)<=20+Grade*5 && sim.SameShore(keeper.Position,ward.Position))
                {
                    Add("visits");CareBenefit(ward,3+Grade,7);keeper.Fatigue=Math.Min(100,keeper.Fatigue+3);
                }
                if(Last)
                {
                    bool ok=V("visits")>=3 && V("debt")==0;
                    if(ok)Set("last",ward.Id);
                    Finish(ok,"rescues",ok?$"{keeper.PersonalName} honoured the vow to {ward.PersonalName}.":"The protective vow ended without sufficient visits or a dedication.");
                }
                return;
            }
            Show("The lantern vow",$"Keeper {keeper?.PersonalName??"vacant"} · Ward {ward?.PersonalName??"vacant"} · Visits {V("visits")}/3 · Spiritual obligation {V("debt")}/1 · Fulfilled {V("rescues")}\n"+
                "A guardian tends a tired or injured neighbour at the cost of personal fatigue. Visit on three of four days and dedicate a vigil before the vow closes.",
                "Honour four protective vows",V("rescues")>=4,"An oath was broken. Acknowledge the lapse before undertaking another vow.");
            Charter("vows","Establish protective vows","Form pairs of willing guardians and residents needing care.",3);
            var guardian=Pool().MinBy(c=>c.Fatigue);
            if(guardian!=null)
            foreach(var c in sim.Trials(n).Where(c=>c!=guardian && c.Id!=V("last") && CareReceiver(n,c) && (c.Health<95 || c.Fatigue>=12)).Take(5))
                Offer("guard-"+c.Id,$"{guardian.PersonalName} guards {c.PersonalName}",$"Visits within {20+Grade*5} m · Health {c.Health:0} · Fatigue {c.Fatigue:0}.",0,
                    !Free?"Resolve the previous vow.":null,c.Position.DistanceTo(guardian.Position)<=20+Grade*5?72:0,()=>
                {Set("relief",0);Set("ward",c.Id);Set("keeper",guardian.Id);Set("days",4);Set("visits",0);Set("debt",1);return "The protective vow began.";});
            Offer("vigil","Hold the lantern vigil","Fulfil the spiritual obligation in a public dedication.",1,!Busy || V("debt")==0?"Need an outstanding dedication.":null,81,()=>
            {Set("debt",0);return "The lantern vigil fulfilled the dedication.";});
            Release("Acknowledge the lapse",()=>Set("debt",0));
        }

        void Runes()
        {
            string[] roots=["unwritten","Reed spiral","Hearth knot","Crest ward"];
            int root=V("root");
            bool Match(Building site)=>root switch{1=>site.Kind is B.Farm or B.Pasture or B.Windmill,
                2=>sim.Capacity(site)>0,3=>site.Kind is B.Watchtower or B.Barracks or B.Gate,_=>false};
            if(Review)
            {
                if(!Busy)return;
                var site=Site();
                if(site==null || !Match(site)){Finish(false,"carvings","The inscription lost its matching structure.");return;}
                if(root==2)
                {
                    foreach(var c in sim.ReviewRoster(Id).Where(c=>c.Nation==Id && c.Home==site.Id && c.Health>0 && c.Embarked==0))
                        c.Happiness=Math.Min(100,c.Happiness+1);
                }
                else if(root==3)
                    site.Health=Math.Min(sim.MaxStructureHealth(site),site.Health+1+Grade);
                else
                    foreach(var worker in sim.ReviewRoster(Id).Where(c=>c.Nation==Id && c.Workplace==site.Id && c.Health>0))
                        worker.Fatigue=Math.Max(0,worker.Fatigue-3-Grade);
                if(Last)Finish(true,"carvings",$"{roots[root]} completed its inscription at #{site.Id}.");
                return;
            }
            Show("The three-stroke script",$"Root {roots[root]} · Site #{V("site")} · Carvings {V("carvings")}\n"+
                "Compose a root and choose a matching host. Reed rests food workers, Hearth cheers residents and Crest restores minor structural damage. The active carving also supports the corresponding trade.",
                "Complete three inscriptions",V("carvings")>=3,"The host closed. Clear the broken inscription and choose another structure.");
            Charter("script","Establish the inscription school","Record three original families of building marks.",3);
            for(int i=1;i<=3;i++)
            {
                int r=i;
                Offer("root-"+r,roots[r],r==1?"Bind to a farm, pasture or windmill.":r==2?"Bind to housing.":"Bind to a tower, gate or barracks.",0,
                    !Free || root==r?"Choose a new root outside an active carving.":null,root==0 && r==2?76:0,()=>{Set("root",r);return "Root chosen.";});
            }
            foreach(var host in Sites().Where(Match).Take(6))
                Offer("mark-"+host.Id,$"Carve {roots[root]} on {host.Kind} #{host.Id}",$"Consume two nearby stone for {4+Grade} days.",0,
                    !Free || !sim.WorksLocal(host,R.Stone,2)?"Need an idle carver and two local stone.":null,75,()=>
                {sim.SpendNear(Id,R.Stone,2,sim.BuildingEntrance(host));Set("inlay",0);Set("site",host.Id);Set("days",4+Grade);return "Mark carved.";});
            Release("Erase the expired mark");
        }

        void Crystals()
        {
            int stored=V("charge");
            if(Review)
            {
                Raise("charge",Grade>=3?3:2,15);
                if(!Busy)return;
                var district=sim.CollectiveTown(n,V("town"));
                if(district==null || V("charge")<3){Finish(false,"cycles","The district lost its crystal channel.");return;}
                Add("charge",-3);district.Loyalty=Math.Min(100,district.Loyalty+1);
                var other=sim.CollectiveTown(n,V("rival"));
                if(other!=null)other.Loyalty=Math.Max(0,other.Loyalty-.5f);
                if(Last){Set("last",district.Id);Finish(true,"cycles",$"{district.Name} completed its resonance cycle.");}
                return;
            }
            Show("Competing crystal channels",$"Resonance {stored}/15 · District #{V("town")} · Rival #{V("rival")} · Cycles {V("cycles")}\n"+
                $"Gain {(Grade>=3?3:2)} resonance per day. Channel three daily for four days. Recipients gain one loyalty per day while the previous district loses half a point.",
                "Complete four allocations",V("cycles")>=4,"Resonance ran dry or the district was lost. Recharge before allocating again.");
            Charter("prisms","Found the crystal treasury","Accumulate resonance for competing districts.",4);
            foreach(var town in sim.HealthTowns(n).OrderBy(t=>t.Loyalty).Take(6))
                Offer("focus-"+town.Id,"Channel to "+town.Name,$"Loyalty {town.Loyalty:0} · {(V("last")==town.Id?"Repeated allocation costs three extra resonance.":"Transfer the channel.")}",0,
                    !Free || stored<(V("last")==town.Id?7:4)?"Need four resonance or seven to repeat.":null,Math.Max(1,95-(int)town.Loyalty),()=>
                {
                    bool repeat=V("last")==town.Id;if(repeat)Add("charge",-3);
                    Set("town",town.Id);Set("rival",repeat?0:V("last"));Set("days",4);return "Resonance allocated.";
                });
            Offer("amplify","Amplify the channel","Buy three resonance up to a maximum of fifteen.",1,V("charter")==0 || stored>12?"Need room in the treasury.":null,stored<4?60:0,()=>
            {Add("charge",3);return "Three resonance added.";});
            Release("Close the crystal channel");
        }

        void Renewal()
        {
            bool crisis=n.SeatLostDay>V("defeat") || S.Legitimacy<35 || S.Trust<30;
            if(Review)
            {
                if(!Busy)return;
                if(Site()==null || Member("keeper")==null){Finish(false,"rebirths","The rebuilding council lost its hall or custodian.");return;}
                if(V("council")>0 && n.Leader!=null)Add("sittings");
                if(Last)
                {
                    bool ok=V("sittings")>=2;
                    if(ok)
                    {
                        S.Legitimacy=Math.Min(100,S.Legitimacy+15+Grade);S.Trust=Math.Min(100,S.Trust+10);
                        Set("defeat",n.SeatLostDay);Set("benefit",6+Grade);
                    }
                    Finish(ok,"rebirths",ok?"A restored council renewed the dynasty.":"The council was never restored.");
                }
                return;
            }
            var hall=Sites().FirstOrDefault(x=>x.Kind is B.TownHall or B.CivicOffice);var keeper=Pool().FirstOrDefault();
            Show("Two embers of renewal",$"Embers {2-V("spent")}/2 · Political defeat {(crisis?"recorded":"none")} · Custodian {Member("keeper")?.PersonalName??"vacant"} · Sittings {V("sittings")}/2 · Renewals {V("rebirths")}\n"+
                "After losing the seat or falling below 35 legitimacy or 30 trust, spend an ember. Convene a restored council for two sittings within five days. Failed renewals consume the ember.",
                "Restore the dynasty",V("rebirths")>0,"The renewal failed. Clear the council and repair the hall. Spent embers cannot be restored.");
            Charter("ashes","Adopt the renewal pact","Preserve two embers for the entire reign of this government.",3);
            Offer("ignite","Spend an ember",$"{keeper?.PersonalName??"Vacancy"} at hall #{hall?.Id??0}. Restore trust and legitimacy through real council sittings.",0,
                !Free || !crisis || keeper==null || hall==null || V("spent")>=2?"Need a political defeat, hall, custodian and remaining ember.":null,81,()=>
            {Add("spent");Set("site",hall!.Id);Set("extension",0);Set("keeper",keeper!.Id);Set("council",0);Set("sittings",0);Set("days",5);return "The ember was spent.";});
            Offer("convene","Convene the restored council","Use two gold to open sittings with a serving leader.",2,!Busy || V("council")>0?"Must be rebuilding.":null,89,()=>
            {Set("council",1);return "Council restored.";});
            Release("Close the renewal council");
        }
    }
}
