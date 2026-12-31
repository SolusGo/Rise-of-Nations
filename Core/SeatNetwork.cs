using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void NetworkBoard(Nation n,SeatBoard b)=>new NetworkOffice(this,n,b).Open();
    private void NetworkDay(Nation n)=>new NetworkOffice(this,n,null).Open();

    private sealed partial class NetworkOffice(Simulation sim,Nation n,SeatBoard? board)
    {
        SeatState S=>n.Seat;
        GameState W=>sim.State;
        int Grade=>sim.CollectiveEra(n);
        int Id=>n.Id;
        int V(string k)=>S.Read(k);
        void Set(string k,int v)=>S.Set(k,v);
        void Add(string k,int d=1)=>S.Add(k,d);
        bool Review=>board==null;
        bool Busy=>V("days")>0;
        bool Late=>V("days")==1;
        bool Blocked=>V("risk")>0;
        int Day=>sim.Day;
        Citizen? Person(int id)=>W.Citizens.TryGetValue(id,out var c) && c.Nation==Id && c.Health>0?c:null;
        bool Free(Citizen c)=>sim.CareVolunteer(n,c.Id)!=null && sim.HealthAvailable(n,c) && c.WorkOrder==WorkerOrder.Automatic &&
            c.Workplace==0 && !c.Moving && c.Freight==null && c.PendingTasks is not {Count:>0} && c.Activity==Activity.Idle;
        Building? Site(int id)=>sim.WorksTarget(n,id) is {Complete:true} b && b.Design?.Paused!=true?b:null;
        IEnumerable<Building> Sites()=>sim.ReviewSites(Id).Where(x=>x.Nation==Id && Site(x.Id)!=null);
        bool Known(int other)=>sim.HasDiplomacy && (uint)other<W.Nations.Count && sim.ValidParties(Id,other) &&
            sim.KnowsNation(Id,other) && sim.KnowsNation(other,Id) && !sim.MayFight(Id,other) && !sim.TradeRestricted(Id,other);
        void Show(string title,string detail,string badge,bool earned,string warning)
        {
            string era=Grade switch{0=>"Local routes",1=>"Regional services",2=>"Industrial transport",3=>"Motor networks",_=>"Advanced logistics"};
            board!.Describe(title,$"{n.Leader?.Name??"Vacancy"} · {era} · Window {V("days")} days\n{detail}\nGoal · {badge}");
            board.Badge(badge,earned);
            if(Blocked)board.Warn(warning);
        }
        void Offer(string id,string name,string detail,int gold,string? block,int priority,Func<string> apply)=>
            board!.Offer(id,name,detail,gold,block,priority,apply);
        void Finish(bool success,string count,string report)
        {
            Set("days",0);Set("risk",success?0:1);
            if(success){Add(count);KeepReceipt();}
            sim.Minute(n,success?"Transport completed":"Transport disrupted",report,success?2:-2);
        }
        void Licence(string id,string name,string detail,int cost,string key)
        {
            Offer(id,name,detail,cost,V(key)>0?"Already authorised.":null,75,()=>{Set(key,1);return name+" approved.";});
        }
        void Cancel(string name,string detail)
        {
            Offer("release",name,detail,0,!Busy && !Blocked?"No open or interrupted service.":null,Blocked?99:0,()=>
            {Set("days",0);Set("risk",0);Set("stage",0);return "The service record closed. All physical orders remain in effect.";});
        }
        public void Open()
        {
            int days=V("days");
            switch(S.Number)
            {
                case 341:Highways();break;
                case 342:Connections();break;
                case 343:Runways();break;
                case 344:Caravans();break;
                case 345:Ferries();break;
                case 346:Engineering();break;
                case 347:Couriers();break;
                case 348:Brokers();break;
                case 349:Corridors();break;
                case 350:Orbital();break;
            }
            if(Review && days>0 && Busy)Add("days",-1);
            Continuity();
        }

        void Highways()
        {
            var road=Site(V("road"));
            int type=V("class"),capacity=type==2?8+Grade:4+Grade;
            if(Review)
            {
                if(type==0){Set("surface",0);return;}
                if(road?.Kind!=B.Road){Set("class",0);Set("surface",0);Set("risk",1);return;}
                int traffic=sim._people.Around(road.Position,4).Count(c=>c.Nation==Id && c.Position.DistanceTo(road.Position)<=4 && c.Moving);
                int wear=traffic>capacity?3:type==2?2:1;
                if(V("segment")!=road.Id)Set("surface",0);
                if(V("surface")>0){Add("surface",-1);Add("wearSaved");wear--;}
                Set("flow",traffic);Set("wear",Math.Min(12,V("wear")+wear));
                if(V("wear")>=8 || road.Health<sim.MaxStructureHealth(road)*.4f)Set("risk",1);
                return;
            }
            var roads=Sites().Where(x=>x.Kind==B.Road).OrderBy(x=>x.Health).ThenBy(x=>x.Id).Take(5).ToArray();
            Show("The highway register",$"Road #{V("road")} · {(type==2?"Arterial":type==1?"Local":"Unclassified")} · Traffic {V("flow")}/{capacity} · Wear {V("wear")}/12 · Inspections {V("inspections")}\n"+
                "Choose a priority road from the most damaged sections. Local routes support repairs. Arterials improve hauling but need service twice as often. Over-capacity traffic hastens wear.",
                "Maintain both road classes",V("classes")==3,"The priority road needs service or reclassification.");
            Licence("classify","Publish road classifications","Open the priority road register.",3,"book");
            foreach(var segment in roads)
                Offer("road-"+segment.Id,$"Designate road #{segment.Id}",$"Local classification · {segment.Health:0}/{sim.MaxStructureHealth(segment):0} health. Existing wear follows the maintenance budget.",0,
                    V("book")==0 || road==segment?"Need an authorised register and a different segment.":null,type==0?76:0,()=>
                {Set("road",segment.Id);Set("class",1);Set("flow",0);return "Local road designated.";});
            Offer("grade",type==2?"Return to local service":"Upgrade to arterial service","Choose between a 9% repair bonus and 12% hauling with higher wear.",1,
                road==null || type==0 || Blocked?"Designate and service a section first.":null,type==1 && V("flow")>capacity?73:0,()=>
            {Set("class",3-type);return "Road class changed.";});
            Offer("maintain","Resurface the priority road",$"Use two nearby stone to clear wear and repair up to {18+Grade*5} health.",0,
                road==null || type==0 || V("wear")==0 && !Blocked || !sim.WorksLocal(road,R.Stone,2)?"Need a worn road and two local stone.":null,Blocked || V("wear")>=6?96:0,()=>
            {
                sim.SpendNear(Id,R.Stone,2,sim.BuildingEntrance(road!));road!.Health=Math.Min(sim.MaxStructureHealth(road),road.Health+18+Grade*5);
                Set("wear",0);Set("risk",0);Add("inspections");Set("classes",V("classes")|type);return $"Road #{road.Id} resurfaced.";
            });
            Offer("close","Suspend the classification","End priority service and publish a maintenance shortfall. Outstanding wear remains.",0,
                type==0 && !Blocked?"No classification to suspend.":null,Blocked?78:0,()=>{Set("class",0);Set("road",0);Set("risk",0);return "Removed priority status.";});
        }

        void Connections()
        {
            bool Domestic(FreightTrain train)=>train.TreatyId==0 && W.Railways.TryGetValue(train.Line,out var line) && line.Nation==Id &&
                Site(line.From)!=null && Site(line.To)!=null && line.Health>0 && !line.Closed;
            bool Feeds(FreightTrain t,FreightOrder order)=>order.Destination==W.Railways[t.Line].From && order.Material==t.Material &&
                order.TreatyId==0 && Site(order.Origin)!=null;
            if(Review)
            {
                if(!Busy)return;
                bool running=W.Trains.TryGetValue(V("train"),out var loco) && Domestic(loco) && loco.Line==V("line") && (int)loco.Material==V("goods");
                var order=Person(V("carrier"))?.Freight;
                if(running && V("stage")==1 && order!=null && Feeds(loco!,order) && order.Origin==V("origin") && order.Delivered>=V("base")+1)
                {
                    Set("stage",2);Set("base",(int)Math.Ceiling(loco!.Delivered));
                    sim.Minute(n,"Feeder arrived","The station received a new load. Awaiting onward rail delivery.",1);
                }
                else if(running && V("stage")==2 && loco!.Delivered>=V("base")+1)
                {Set("stage",0);Finish(true,"contracts","Both the road carrier and the train recorded new deliveries.");return;}
                if(!running || Late){Set("stage",0);Finish(false,"contracts","No qualifying connection within the window.");}
                return;
            }
            Show("Through freight contracts",$"Train #{V("train")} · Carrier #{V("carrier")} · Stage {V("stage")}/2 · Fulfilled {V("contracts")}\n"+
                "Connect a standing hauler route to a domestic train carrying the same material. A new station delivery must precede a new rail receipt. Existing schedules stay in force.",
                "Complete three intermodal contracts",V("contracts")>=3,"A connection failed. Release the contract and check both routes.");
            Licence("contract","Fund through contracts","Authorise matching between road and railway services.",4,"office");
            var trains=W.Trains.Values.Where(Domestic).Take(5).ToArray();
            if(trains.Length>0)
            {
                var drivers=sim.ReviewRoster(Id).Where(c=>c.Nation==Id && c.Health>0 && c.Freight!=null).Take(64);
                int shown=0;
                foreach(var c in drivers)
                {
                    var t=trains.FirstOrDefault(t=>Feeds(t,c.Freight!));if(t==null)continue;
                    Offer("feeder-"+c.Id,$"Connect {c.PersonalName} → train #{t.Id}",$"{t.Material} · {8+Grade} day window. The route remains under its current operator.",0,
                        Busy || Blocked || V("office")==0?"Clear the schedule and fund contracts.":null,80,()=>
                    {
                        Set("train",t.Id);Set("line",t.Line);Set("carrier",c.Id);Set("origin",c.Freight!.Origin);Set("goods",(int)t.Material);
                        Set("stage",1);Set("base",(int)Math.Ceiling(c.Freight.Delivered));Set("days",8+Grade);return "Through contract opened.";
                    });
                    if(++shown==4)break;
                }
            }
            Offer("grace","Extend a rail connection","Grant three extra days once the feeder has arrived. This costs two gold.",2,
                V("stage")!=2 || V("days")>3?"Available in the final three days after road delivery.":null,V("days")==1?85:0,()=>
            {Add("days",3);return "The rail window was extended.";});
            Cancel("Release the contract","End monitoring without cancelling freight or trains.");
        }

        void Runways()
        {
            if(Review)
            {
                if(!Busy)return;
                bool arrived=false;
                long departed=V("depart")+1000000L*V("epoch");
                for(int i=W.History.Count-1;i>=0 && W.History[i].Tick>departed;i--)
                {
                    var e=W.History[i];
                    if(e.Nation==Id && e.Kind==HistoricalEventKind.Voyage && e.Subject==V("passenger") && e.Related==V("to") &&
                        e.Cause.StartsWith("Passenger landed",StringComparison.Ordinal)){arrived=true;break;}
                }
                if(arrived){Finish(true,"arrivals","A civilian arrived at the scheduled runway.");return;}
                if(Late || Person(V("passenger"))==null || Site(V("to"))==null)Finish(false,"arrivals","Flight missed its landing window.");
                return;
            }
            var fields=sim.HasAges?Sites().Where(x=>x.Kind==B.Airfield && sim.FlightBase(Id,x.Id,true)!=null).Take(6).ToArray():[];
            var dest=Site(V("to"));
            Show("The runway slot auction",$"Landing field #{dest?.Id??0} · Departure #{V("from")} · Passenger #{V("passenger")} · Arrivals {V("arrivals")}\n"+
                "Nominate a destination, then allocate the single service slot to a staffed departure runway with a ready plane. Each flight consumes two local fuel. Only the recorded civilian arrival counts.",
                "Coordinate four civilian arrivals",V("arrivals")>=4,"The slot was missed. Clear the record and inspect the runway.");
            Licence("slots","Establish a landing schedule","Fund a shared landing slot for staffed civilian airfields.",3,"office");
            foreach(var field in fields)
            {
                if(field!=dest)
                    Offer("land-"+field.Id,$"Allocate landing #{field.Id}","Authorise one arrival at this staffed airfield.",0,
                        V("office")==0 || Busy || Blocked?"Resolve the preceding flight and fund slots.":null,dest==null && sim.Wing(Id,field.Id)?.Plane!=true?76:0,()=>
                    {Set("to",field.Id);return "Arrival slot reserved.";});
                else continue;
                if(dest?.Kind!=B.Airfield)continue;
                var plane=sim.Wing(Id,field.Id);
                var passenger=sim.WaitingPassengers(Id,field.Id).FirstOrDefault(Free);
                Offer("depart-"+field.Id,$"Release flight from #{field.Id}",$"Send {passenger?.PersonalName??"an idle volunteer"} to #{dest.Id}. Runway, range and fuel checks apply.",0,
                    Busy || Blocked || passenger==null || plane is not {Plane:true,Flight:null} || plane.ReadyDay>Day ||
                    dest.Position.DistanceTo(field.Position)>sim.PatrolRadius(Id) || !sim.WorksLocal(field,R.Fuel,2) ||
                    n.Knowledge!.Aviation.Any(a=>a.Flight?.Arrival==dest.Id)?"Check the aircraft, volunteer, slot, range and two fuel.":null,81,()=>
                {
                    if(sim.AirTransfer(Id,field.Id,dest.Id,[passenger!.Id]) is {} error)return error;
                    Set("from",field.Id);Set("passenger",passenger.Id);Set("epoch",(int)(sim.Tick/1000000));Set("depart",(int)(sim.Tick%1000000));Set("days",4+Grade);
                    return $"{passenger.PersonalName} boarded the aircraft.";
                });
            }
            Offer("standby","Release a reserved runway","Allow a different destination to take the next slot.",0,
                Busy || V("to")==0?"No unused reserved runway.":null,0,()=>{Set("to",0);return "Landing reservation released.";});
            Cancel("Close the flight record","Existing aircraft keep their orders.");
        }
    }
}
