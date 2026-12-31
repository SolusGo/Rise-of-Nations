using R=Sovereign.Core.Resource;
using H=Sovereign.Core.HistoricalEventKind;
namespace Sovereign.Core;
public sealed partial class Simulation
{
    private sealed partial class MaritimeOffice
    {
        void Conservation()
        {
            var port=Port();var ship=Ship;int pressure=V("pressure"),converted=V("converted");
            if(Review)
            {
                if(!Busy){if(!Blocked && pressure>0)Add("pressure",-1);return;}
                if(port==null || ship==null || Sailor==null){Finish(false,"surveys","The historical expedition lost its home port or crew.");return;}
                if(V("stage")==1 && ship.Position.DistanceTo(port.Position)>=38 && !Storm(ship.Position))
                {
                    Set("stage",2);Mark(ship.Position);Set("pressure",Math.Min(10,pressure+(converted==0?4:1)));
                    sim.Minute(n,"Offshore observation",$"{Label(ship)} recorded a coastal habitat survey. Return to harbour.");
                }
                if(V("stage")==2 && At(ship,port))
                {
                    Set("stage",0);if(converted>0)Add("research");Finish(true,"surveys","The crew brought its survey journals ashore.");
                    if(V("pressure")>=7)Set("risk",1);
                }
                else if(Last)Finish(false,"surveys","The voyage missed its harbour return.");
                return;
            }
            Show("The whaling fleet transition",$"Home #{V("port")} · {Label(ship)} · Phase {V("stage")}/2 · Pressure {pressure}/10 · Voyages {V("surveys")} · Conservation records {V("research")}\n"+
                "Follow a historical fleet’s transition to observation work. Sail at least 38 m offshore in calm conditions and return. Traditional voyages generate greater pressure. Converting to research exchanges trade for scientific benefits.",
                "Complete three conservation returns",V("research")>=3,"A voyage or conservation threshold failed. Stand down and restore the habitat.");
            Charter("transition","Fund the fleet transition","Open a historical expedition register. Voyages record observations without taking wildlife.",4);
            SelectPort("Name expedition harbour");
            Offer("convert","Convert to conservation research","Commit to non-extractive research. Future observation pressure falls from four to one.",2,
                !OpenBook || converted>0?"Need an unconverted idle fleet.":null,V("surveys")>0?88:0,()=>
            {Set("converted",1);return "The fleet transferred to conservation service.";});
            if(port!=null)
            foreach(var v in Fleet().Where(x=>!Military(x.Kind) && At(x,port)).Take(4))
            {
                var crew=Captain(v);
                Offer("observe-"+v.Id,"Register "+Label(v),"Track an offshore observation and the crew’s return without changing orders.",0,
                    !OpenBook || crew==null?"Need a ready crew.":null,66,()=>
                {Set("stage",1);Set("ship",v.Id);Set("sailor",crew!.Id);Set("days",9+Grade);return "Expedition opened.";});
            }
            Offer("restore","Rest the grounds","End the review and reset pressure. No ship is recalled.",1,
                !Blocked && pressure==0 && !Busy?"The grounds are rested.":null,Blocked || pressure>=6?99:0,()=>
            {Set("risk",0);Set("days",0);Set("stage",0);Set("pressure",0);return "Grounds rested.";});
        }

        void Merchants()
        {
            var a=Port();var z=Port("to");var ship=Ship;var cargo=(R)V("goods");
            if(Review)
            {
                if(!Busy)return;
                if(a==null || z==null || ship==null || ship.Hold[(int)cargo]<V("units") || ship.Commerce!=null || ship.ReservedForPassage)
                {Finish(false,"voyages","The vessel, contracted cargo or destination became unavailable.");return;}
                if(At(ship,z))Set("arrived",1);
                if(Last)Finish(false,"voyages","The delivery window expired. Cargo remains under fleet control.");
                return;
            }
            Show("The regional sailing schedule",$"Route #{V("port")} → #{V("to")} · Carrier {Label(ship)} · Cargo {V("units")} {cargo} · Completed {V("voyages")}\n"+
                "Load a merchant ship at the first harbour. Register up to eight existing units for a scheduled delivery. Sail normally. Confirm unloading at the destination to credit physical stores once.",
                "Complete three scheduled cargo deliveries",V("voyages")>=3,"The cargo contract lapsed. Check manifest and storage, then review.");
            Charter("schedule","Fund maritime timetables","Coordinate domestic merchant departures with a destination deadline.",3);
            SelectPort("Name departure harbour",x=>x!=z);
            foreach(var dest in Ports().Where(x=>x!=a && x!=z).Take(5))
                Offer("to-"+dest.Id,$"Deliver to #{dest.Id}","Use a different staffed port at least 15 m away.",0,
                    !OpenBook || a==null || a.Position.DistanceTo(dest.Position)<15?"Choose a more distant port.":null,z==null?77:0,()=>
                {Set("to",dest.Id);return "Delivery harbour selected.";});
            if(a!=null && z!=null && !Busy)
            foreach(var merchant in Fleet().Where(x=>x.Kind==VesselKind.CargoShip && At(x,a) && Idle(x)).Take(4))
            {
                foreach(var item in Enum.GetValues<R>().Where(r=>r!=R.Gold && merchant.Hold[(int)r]>=1).Take(3))
                {
                    int amount=(int)Math.Min(8,merchant.Hold[(int)item]);
                    Offer($"cargo-{merchant.Id}-{item}",$"Schedule {amount} {item} on #{merchant.Id}",$"Confirm delivery at #{z.Id} within {9+Grade} days.",0,
                        !OpenBook?"Open a clear schedule.":null,n.Computer?74:0,()=>
                    {
                        Set("goods",(int)item);Set("ship",merchant.Id);Set("units",amount);Set("arrived",0);Set("days",9+Grade);
                        return "Departure recorded. Use the fleet controls to sail.";
                    });
                }
            }
            Offer("unload","Unload the scheduled cargo","Move only the contracted quantity from the vessel to physical harbour stock.",0,
                !Busy || ship==null || z==null || !Idle(ship) || !At(ship,z) || ship.Hold[(int)cargo]<V("units") ||
                sim.CargoSpace(z,cargo,ship.Id)<V("units")?"Need an idle loaded carrier at the destination with room to unload.":null,96,()=>
            {
                int units=V("units");
                float moved=sim.TransferShipCargo(Id,ship!.Id,z!.Id,cargo,units,false);
                if(moved<units)return "The cargo could not be accepted.";
                Add("voyages");Add("volume",units);Set("days",0);Set("arrived",1);Receipt();
                return $"Delivered {units} {cargo} to #{z.Id}.";
            });
            Release("Review the sailing calendar");
        }

        void Exploration()
        {
            var port=Port();var ship=Ship;
            if(Review)
            {
                if(!Busy)return;
                if(port==null || ship==null || Sailor==null){Finish(false,"returns","The expedition lost its vessel, navigator or origin.");return;}
                if(V("stage")==1 && ship.Position.DistanceTo(Marked)<=18 &&
                    (!sim.HasReconnaissance || sim.VisibilityAt(Id,Marked)!=Sight.Unexplored))
                {Set("stage",2);sim.Minute(n,"Objective reached","The vessel charted the assigned area. Return to its home harbour.");}
                if(V("stage")==2 && At(ship,port))
                {
                    Set("stage",0);if(V("frontier")==1)Add("discoveries");
                    Finish(true,"returns","The expedition returned with the completed survey.");
                }
                else if(Last)Finish(false,"returns","The vessel did not return before the charter expired.");
                return;
            }
            Show("The discovery commission",$"Base #{V("port")} · Explorer {Label(ship)} · {(V("stage")==2?"Return to base":Busy?$"Goal {Marked.X:0}, {Marked.Y:0}":"No voyage")} · Returns {V("returns")} · New frontiers {V("discoveries")}\n"+
                "Choose an offshore coordinate and navigate to within 18 m. Reconnaissance campaigns require newly charted territory. The crew must then return. Coordinates reveal no hidden terrain or foreign positions.",
                "Bring three survey reports home",V("returns")>=3,"The expedition missed its return. Release the charter and review the planned route.");
            Charter("discovery","Fund a discovery commission","Authorise crewed expeditions from registered harbours.",4);
            SelectPort("Choose survey base");
            var vessel=port==null?null:Fleet().Where(x=>At(x,port)).OrderByDescending(x=>x.Kind==VesselKind.CoastalScout).FirstOrDefault();
            if(port!=null && vessel!=null)
            {
                var navigator=Captain(vessel);
                for(int i=0;i<8;i++)
                {
                    var target=port.Position+Point.Polar(i*MathF.Tau/8,60+Grade*7);
                    if(Math.Abs(target.X)>=sim.Terrain.Half-1 || Math.Abs(target.Y)>=sim.Terrain.Half-1)continue;
                    bool unknown=sim.VisibilityAt(Id,target)==Sight.Unexplored;
                    if(sim.HasReconnaissance && !unknown || !sim.HasReconnaissance && !sim.Water.Open(target))continue;
                    if(V("returns")>0 && target.DistanceTo(Marked)<15)continue;
                    Offer("chart-"+i,$"Chart {target.X:0}, {target.Y:0}",$"{Label(vessel)} · Confirm the area before returning. Terrain must be surveyed by the fleet.",0,
                        !OpenBook || navigator==null?"Need a free charter and navigator.":null,n.Computer?55:0,()=>
                    {
                        Set("ship",vessel.Id);Set("sailor",navigator!.Id);Mark(target);Set("frontier",unknown?1:0);Set("stage",1);Set("days",12+Grade);
                        return $"Objective assigned at {target.X:0}, {target.Y:0}.";
                    });
                }
            }
            Offer("extend","Extend a discovery charter","Add three days during the return leg.",1,
                !Busy || V("stage")!=2 || V("days")>3?"Need a return voyage in its final three days.":null,Last?86:0,()=>{Add("days",3);return "Return deadline extended.";});
            Release("Close the expedition log");
        }

        void Rescue()
        {
            var boat=Ship;
            if(Review)
            {
                if(!Busy)return;
                // Both transfers happen in the existing naval rescue system.
                // Look for a survivor boarded by this boat and their safe landing.
                int start=Math.Min(W.History.Count,V("fromEvent"));
                int survivor=V("survivor");
                for(int i=start;i<W.History.Count;i++)
                {
                    var e=W.History[i];if(e.Nation!=Id || e.Kind!=H.Rescue)continue;
                    if(e.Related==V("ship") && survivor==0){survivor=e.Subject;Set("survivor",survivor);}
                    if(survivor!=0 && e.Subject==survivor && W.Buildings.TryGetValue(e.Related,out var pier) && IsPort(pier.Kind) && pier.Nation==Id)
                    {
                        Set("landing",pier.Id);Finish(true,"rescues",$"{e.Name} reached the harbour after rescue.");return;
                    }
                }
                Set("fromEvent",W.History.Count);
                if(boat==null || Last && (survivor>0 || sim.SurvivorsAboard(boat)>0))Finish(false,"rescues","The rescue watch could not confirm a safe landing.");
                else if(Last){Set("days",0);Add("watches");sim.Minute(n,"Rescue watch","The patrol completed a watch without an outstanding emergency.");}
                return;
            }
            Show("The maritime rescue watch",$"Standby {Label(boat)} · Coverage {(boat==null?0:sim.RescueRadius(boat)):0} m · Survivor #{V("survivor")} · Safe returns {V("rescues")}\n"+
                "Register a crewed rescue vessel with passenger space or survivors aboard. Rescue and landing happen through normal naval operations. A quiet watch earns readiness but never counts as a rescue.",
                "Bring two survivors safely ashore",V("rescues")>=2,"A safe landing was not confirmed. Restore relief capacity and inspect the manifest.");
            Charter("rescue","Fund a relief watch","Coordinate rescue boats with the ordinary survivor system.",3);
            foreach(var ship in Fleet().Where(x=>x.Ferry==null && (sim.SurvivorsAboard(x)>0 || sim.Rules.Vessels[x.Kind].Seats>x.Passengers.Length)).Take(5))
                Offer("watch-"+ship.Id,"Register "+Label(ship),$"Passenger space {sim.Rules.Vessels[ship.Kind].Seats-ship.Passengers.Length} · Survivors {sim.SurvivorsAboard(ship)}.",0,
                    !OpenBook?"Need a free relief watch.":null,sim.SurvivorsAboard(ship)>0?93:71,()=>
                {
                    Set("ship",ship.Id);Set("days",8+Grade);Set("fromEvent",W.History.Count);
                    Set("survivor",ship.Passengers.FirstOrDefault(id=>W.Citizens.GetValueOrDefault(id)?.RescuedFrom>0));
                    return "Rescue watch began.";
                });
            Offer("drone","Equip a rescue drone","Use one local tool and one fuel through the ordinary drone programme at an open berth.",0,
                !Busy || boat==null || boat.RescueDrone || !sim.HasAges || !n.Research.Completed.Contains("rescue-drones")?
                "Need a registered ship and Rescue Drones research.":null,0,()=>sim.CommissionDrone(Id,boat!.Id)??"Drone ready.");
            Offer("aid","Provide shipboard care","Use four food and two gold through the ordinary infirmary. Maintain four days of national food.",0,
                !Busy || boat==null || !sim.HasAges || !n.Research.Completed.Contains("maritime-health") || n.Treasury<2?
                "Need Maritime Health and a registered ship at a berth.":null,0,()=>sim.ProvisionVessel(Id,boat!.Id,false)??"Infirmary stocked.");
            Release("Close the rescue watch");
        }

        void Berths()
        {
            var port=Port();bool navy=V("navy")>0;
            if(Review)
            {
                if(!Busy)return;
                var ship=Ship;
                if(ship==null || port==null || !Clear(port)){Finish(false,"calls","The berth or scheduled vessel became unavailable.");return;}
                if(At(ship,port) && port.VesselWork==null && !W.Vessels.Values.Any(v=>v.Repair?.Port==port.Id))
                {
                    Set("served",V("served")|(navy?2:1));Set("queue",Math.Max(0,V("queue")-1));
                    Finish(true,"calls",$"A {(navy?"naval":"civilian")} vessel used the scheduled service slot.");
                }
                else if(Last){Set("queue",Math.Min(6,V("queue")+1));Finish(false,"calls","The berth was occupied or the vessel arrived late.");}
                return;
            }
            Show("The harbourmaster’s ledger",$"Terminal #{V("port")} · {(navy?"Naval":"Civilian")} priority · Vessel #{V("ship")} · Service backlog {V("queue")} · Calls {V("calls")}\n"+
                "Allocate one priority service slot. A new arrival must reach the berth while its slipway is free. Construction and active hull repairs take precedence. Vessel access and sailing orders are unchanged.",
                "Serve both civilian and naval arrivals",V("served")==3,"A service slot was missed. Review the schedule or clear the backlog.");
            Charter("dock","Charter a berth authority","Schedule priority service at one working harbour.",3);
            SelectPort("Select terminal");
            Offer("priority","Switch berth priority","Alternate civilian and naval appointments between arrivals.",0,
                !OpenBook?"Open the register and complete the current call.":null,0,()=>{Set("navy",navy?0:1);return "Priority changed.";});
            if(port!=null)
            foreach(var craft in Fleet().Where(x=>Military(x.Kind)==navy && !At(x,port)).Take(5))
                Offer("call-"+craft.Id,"Schedule "+Label(craft),$"Reserve priority service at #{port.Id} for {6+Grade} days.",0,
                    !OpenBook || V("queue")>=3?"Clear the outstanding slot or backlog.":null,craft.Moving?76:0,()=>
                {Set("ship",craft.Id);Set("days",6+Grade);return "A berth appointment was issued.";});
            Offer("clear","Clear the service backlog","Reconcile missed calls. No slipway project is cancelled.",1,
                V("queue")==0?"No missed calls.":null,95,()=>{Set("queue",0);Set("risk",0);return "Appointments reconciled.";});
            Release("Release service oversight");
        }
    }
}
