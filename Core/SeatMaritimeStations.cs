using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;
public sealed partial class Simulation
{
    private sealed partial class MaritimeOffice
    {
        void Fishing()
        {
            var port=Port();var ship=Ship;
            bool Sound(Vessel v)=>v.Health>=sim.Rules.Vessels[v.Kind].Health*.7f && v.Repair==null;
            bool Known(WildGroup g)=>g.Role==WildRole.Fish && g.Region is WildRegion.Sea or WildRegion.Coast &&
                sim.VisibilityAt(Id,g.Position)==Sight.Visible;
            if(Review)
            {
                if(!Busy)return;
                if(!sim.HasFood || port==null || ship==null || !Sound(ship))
                {Finish(false,"catches","The service ship or its base requires attention.");return;}
                var shoal=sim.Food.Wildlife.FirstOrDefault(g=>g.Id==V("shoal") && Known(g));
                int latest=sim.FoodPlan(Id).Landings;
                if(shoal!=null && shoal.Count>shoal.Capacity/3 && !Storm(ship.Position) &&
                    ship.Position.DistanceTo(shoal.Position)<=18 && sim.Water.Clear(ship.Position,shoal.Position) && latest>V("base"))
                {
                    Set("last",shoal.Id);Finish(true,"catches","The fleet recorded a new landing during an attended fishing watch.");
                }
                else if(Last)Finish(false,"catches","No new landing was recorded during an attended watch.");
                else Set("base",latest);
                return;
            }
            Show("Fishing watch rotations",$"Base #{V("port")} · Service vessel {Label(ship)} · Shoal #{V("shoal")} · Verified watches {V("catches")}\n"+
                "Assign a sound service vessel and a visible shoal. Keep within 18 m while the national fishing fleet records a new landing. Rotate shoals. Actual catches, harvest rights and stock remain under Food & Agriculture.",
                "Complete four productive watches",V("catches")>=4,"A fishing watch failed. Repair the service vessel or reopen the register.");
            Charter("fishing","Issue fishing licences","Register service vessels for visible coastal fisheries. Food simulation is required for live landings.",3);
            SelectPort("Designate a maintenance port");
            foreach(var boat in Fleet().Where(v=>!Military(v.Kind)).Take(4))
                Offer("tender-"+boat.Id,"Select "+Label(boat),$"Current hull {boat.Health:0}/{sim.Rules.Vessels[boat.Kind].Health:0}. A watch needs 70% integrity.",0,
                    !OpenBook || boat==ship?"Choose a different vessel between watches.":null,ship==null || !Sound(ship)?74:0,()=>
                {Set("ship",boat.Id);return "A service vessel was selected.";});
            if(sim.HasFood && ship!=null)
            foreach(var shoal in sim.Food.Wildlife.Where(Known).OrderBy(g=>g.Position.DistanceTo(ship.Position)).Take(4))
                Offer("shoal-"+shoal.Id,$"{shoal.Name} #{shoal.Id}",$"Stock {shoal.Count}/{shoal.Capacity} · {ship.Position.DistanceTo(shoal.Position):0} m away.",0,
                    V("pause")>0?"Rest the previous ground before another watch.":
                    !OpenBook || port==null || !Sound(ship) || V("last")==shoal.Id || shoal.Count<=shoal.Capacity/3?
                    "Rotate to a viable shoal with an operational ship.":null,ship.Position.DistanceTo(shoal.Position)<=18?78:0,()=>
                {Set("shoal",shoal.Id);Set("base",sim.FoodPlan(Id).Landings);Set("days",6+Grade);return "Fishing watch opened.";});
            var quote=ship==null || port==null?null:sim.InspectHull(Id,ship.Id,port.Id);
            Offer("repair","Approve normal hull maintenance",$"Authorise up to {quote?.Wood??0} timber at the registered berth. Billing follows actual repairs.",0,
                quote==null || ship?.Repair!=null || Busy?"Return a free ship to the registered base.":quote.Problem,
                n.Computer?88:0,()=>sim.OrderHullRepair(Id,ship!.Id,quote)??"Repair authorised.");
            Release("Close the fishing watch");
        }

        void MarineScience()
        {
            var station=Port();var ship=Ship;var observer=sim.CareVolunteer(n,V("scientist"));
            if(Review)
            {
                if(!Busy)return;
                if(station==null || ship==null || observer==null || observer.Workplace!=station.Id)
                {Finish(false,"missions","The survey ship or its shore station lost staff.");return;}
                if(V("samples")>=3 && At(ship,station))
                {
                    sim.AddExperience(observer,2);
                    Finish(true,"missions","The station received a three-point coastal transect.");
                }
                else if(Last)Finish(false,"missions","The survey ship did not return with three separate samples.");
                return;
            }
            Show("The coastal observation service",$"Station #{V("port")} · Observer {observer?.PersonalName??"vacant"} · Ship {Label(ship)} · Samples {V("samples")}/3 · Missions {V("missions")}\n"+
                "Choose a staffed station. Record three calm-water observations from positions at least 16 m apart, then return to the station. No observations are drawn from unseen terrain.",
                "Bring three coastal transects ashore",V("missions")>=3,"The transect was interrupted. Restore station staff and review the mission.");
            Charter("observe","Fund a coastal observation station","Coordinate a shore-based observer with a crewed vessel.",4);
            SelectPort("Name observation base");
            var scientist=station==null?null:sim._people.Around(station.Position,10).FirstOrDefault(c=>c.Workplace==station.Id && sim.CareVolunteer(n,c.Id)!=null);
            foreach(var craft in Fleet().Take(4))
                Offer("survey-"+craft.Id,"Survey with "+Label(craft),$"Shore observer {scientist?.PersonalName??"vacant"}. Collect three samples and return in {12+Grade} days.",0,
                    !OpenBook || scientist==null?"Need a willing shore observer and a clear mission.":null,craft.Moving?73:0,()=>
                {Set("scientist",scientist!.Id);Set("ship",craft.Id);Set("days",12+Grade);Set("samples",0);return "The observation mission began.";});
            bool spaced=ship!=null && Enumerable.Range(0,V("samples")).All(i=>
                ship.Position.DistanceTo(new Point((V("sx"+i)-100000)/100f,(V("sy"+i)-100000)/100f))>=16);
            Offer("sample","Take a coastal observation","Record the crew’s current calm, visible water position.",0,
                !Busy || ship==null || V("samples")>=3 || !spaced || Storm(ship.Position) || sim.VisibilityAt(Id,ship.Position)!=Sight.Visible?
                "Check spacing, weather, visibility and sample count.":null,91,()=>
            {
                int index=V("samples");Mark(ship!.Position);Set("sx"+index,V("x"));Set("sy"+index,V("y"));Add("samples");
                return $"Coastal sample {index+1} recorded.";
            });
            Release("Review the coastal mission");
        }

        void Engineering()
        {
            var port=Port();var ship=Ship;var engineer=Sailor;
            if(Review)
            {
                if(!Busy)return;
                if(port==null || ship==null || engineer==null || ship.Health<V("minimum"))
                {Finish(false,"graduates","The trial vessel suffered damage or lost its engineer.");return;}
                if(V("stage")==1 && At(ship,port) && sim.OnDuty(port))
                {
                    Add("lessons");
                    if(V("lessons")>=2){Set("stage",2);sim.Minute(n,"Sea trial authorised","Sail at least 32 m away, then return to the training port.");}
                }
                else if(V("stage")==2 && ship.Position.DistanceTo(port.Position)>=32)Set("stage",3);
                else if(V("stage")==3 && At(ship,port))
                {
                    sim.AddExperience(engineer,4);Set("last",engineer.Id);Set("stage",0);
                    Finish(true,"graduates",$"{engineer.PersonalName} completed a dock and sea engineering trial.");return;
                }
                if(Last)Finish(false,"graduates","Dock instruction or the sea trial was incomplete.");
                return;
            }
            Show("The marine engineering academy",$"Port #{V("port")} · Ship {Label(ship)} · Engineer {engineer?.PersonalName??"vacant"} · Lessons {V("lessons")}/2 · Trial stage {V("stage")}/3 · Graduates {V("graduates")}\n"+
                "Keep the vessel in port for two staffed lessons. Sail beyond 32 m and return without serious hull deterioration. The same crew member must complete all stages.",
                "Qualify three ship engineers",V("graduates")>=3,"The trial failed. Review the vessel and enrol again.");
            Charter("academy","Charter the engineering academy","Train living crew members through dockside instruction and sea trials.",4);
            SelectPort("Register a teaching port");
            if(port!=null)
            foreach(var vessel in Fleet().Where(v=>At(v,port)).Take(4))
            foreach(int sailor in vessel.Crew.Take(3))
            {
                var c=sim.DefenceCaptain(n,vessel.Id,sailor);if(c==null)continue;
                int minimum=(int)Math.Ceiling(sim.Rules.Vessels[vessel.Kind].Health*.7f);
                Offer("enrol-"+sailor,"Enrol "+c.PersonalName,$"{Label(vessel)} · Maintain {minimum} hull health or better.",1,
                    !OpenBook || V("last")==sailor || vessel.Health<minimum?"Select a different trainee and a sound vessel.":null,73,()=>
                {Set("sailor",sailor);Set("ship",vessel.Id);Set("stage",1);Set("lessons",0);Set("days",11+Grade);Set("minimum",minimum);return "Engineering instruction began.";});
            }
            Offer("tutorial","Hold an extra tutorial","Accelerate one dock lesson by spending two timber at a staffed port.",0,
                !Busy || V("stage")!=1 || V("lessons")!=0 || port==null || ship==null || !At(ship,port) ||
                !sim.OnDuty(port) || !sim.WorksLocal(port,R.Wood,2)?"Need an initial dock class and two local timber.":null,0,()=>
            {sim.SpendNear(Id,R.Wood,2,sim.BuildingEntrance(port!));Add("lessons");return "Extra instruction delivered.";});
            Release("Review academy enrolment");
        }

        void Commonwealth()
        {
            var town=sim.CollectiveTown(n,V("island"));var port=Port();
            if(Review)
            {
                if(!Busy)return;
                if(town==null || !IsIsland(town) || port==null || port.Settlement!=town.Id || !Clear(port))
                {Finish(false,"rounds","An isolated district lost access to its harbour.");return;}
                var locals=Residents(town).Take(8).ToArray();
                bool office=sim.CommerceHosts(n).Any(x=>x.Settlement==town.Id && x.Kind is B.School or B.Clinic or B.Hospital or B.MeetingHouse);
                if(locals.Length>0 && office && sim.OnDuty(port))Add("coverage");
                if(V("coverage")>=3)
                {
                    foreach(var c in locals)c.Happiness=Math.Min(100,c.Happiness+5);
                    town.Loyalty=Math.Min(100,town.Loyalty+6);
                    if(V("last")>0 && V("last")!=town.Id)Add("rotations");
                    Set("last",town.Id);Finish(true,"rounds",$"{town.Name} sustained three staffed service days.");
                }
                else if(Last)Finish(false,"rounds","The island lacked residents, an active harbour or community services.");
                return;
            }
            Show("Island public service rotations",$"Island {town?.Name??"vacant"} · Pier #{V("port")} · Service {V("coverage")}/3 · Visits {V("rounds")} · Rotations {V("rotations")}\n"+
                "A separate island needs an open staffed port, local residents, and at least one staffed school, clinic, hospital or meeting house. Three successful days improve loyalty and happiness.",
                "Rotate services between three island assignments",V("rotations")>=2,"Island access failed. Reopen the service charter after restoring local staffing.");
            Charter("services","Fund inter-island public services","Create a schedule for separated communities and their local institutions.",3);
            foreach(var island in Islands().OrderBy(t=>t.Id==V("last")).Take(6))
            {
                var pier=Ports().FirstOrDefault(x=>x.Settlement==island.Id && Clear(x));
                Offer("serve-"+island.Id,$"Fund services in {island.Name}",$"Coordinate port #{pier?.Id??0} for {6+Grade} reviews.",1,
                    !OpenBook || pier==null?"Need a staffed open harbour on this island.":null,V("last")==island.Id?48:78,()=>
                {Set("port",pier!.Id);Set("island",island.Id);Set("coverage",0);Set("days",6+Grade);return "Local services funded.";});
            }
            Offer("extend","Extend island funding","Add three reviews while awaiting a staff return.",2,
                !Busy || V("days")>2?"No island grant near expiry.":null,0,()=>{Add("days",3);return "Service funding extended.";});
            Release("Review island staffing");
        }
    }
}
