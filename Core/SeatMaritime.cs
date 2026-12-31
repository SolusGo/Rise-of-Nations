using B=Sovereign.Core.BuildingKind;
using VKind=Sovereign.Core.VesselKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void MaritimeBoard(Nation n,SeatBoard b)=>new MaritimeOffice(this,n,b).Open();
    private void MaritimeDay(Nation n)=>new MaritimeOffice(this,n,null).Open();

    // The register observes the live fleet. It never becomes the owner of a
    // route, duty, hold, berth reservation, family passage or rescue manifest.
    private sealed partial class MaritimeOffice(Simulation sim,Nation n,SeatBoard? board)
    {
        SeatState S=>n.Seat;
        GameState W=>sim.State;
        int V(string k,int d=0)=>S.Read(k,d);
        void Set(string k,int value)=>S.Set(k,value);
        void Add(string k,int amount=1)=>S.Add(k,amount);
        int Id=>n.Id;
        int Day=>sim.Day;
        int Grade=>sim.CollectiveEra(n);
        bool Review=>board==null;
        bool Busy=>V("days")>0;
        bool Last=>V("days")==1;
        bool Blocked=>V("risk")>0;
        bool OpenBook=>V("book")>0 && !Blocked && !Busy;
        Building? Port(string key="port")=>sim.CollectiveSite(n,V(key)) is {} b && IsPort(b.Kind)?b:null;
        IEnumerable<Building> Ports()=>sim.ReviewSites(Id).Where(x=>x.Nation==Id && IsPort(x.Kind) && sim.SiteOperational(x));
        bool InService(Vessel v)=>v.Nation==Id && v.Health>0 && sim.HasCrew(v);
        IEnumerable<Vessel> Fleet()=>W.Vessels.Values.Where(InService);
        Vessel? Ship=>W.Vessels.TryGetValue(V("ship"),out var v) && InService(v)?v:null;
        Citizen? Sailor=>sim.DefenceCaptain(n,V("ship"),V("sailor"));
        Citizen? Captain(Vessel ship)=>ship.Crew.Select(id=>sim.DefenceCaptain(n,ship.Id,id)).FirstOrDefault(p=>p!=null);
        bool Idle(Vessel v)=>sim.FreeForRepairs(v) && !v.PauseSeaOrders && v.SeaBlock==null && v.Repair==null &&
            !W.Vessels.Values.Any(x=>x.Escort?.Ship==v.Id);
        bool At(Vessel ship,Building port)=>sim.Docked(ship,port.Id)!=null;
        bool Clear(Building port)=>sim.Berth(port.Position) is Point berth && !sim.NavalBlockade(Id,berth);
        bool Storm(Point p)=>W.Weather.Values.Any(w=>w.Kind==WeatherHazard.Storm && Day>=w.Starts && Day<w.Ends && w.Center.DistanceTo(p)<32);
        bool Partner(int country)=>sim.HasDiplomacy && (uint)country<W.Nations.Count && sim.ValidParties(Id,country) &&
            sim.KnowsNation(Id,country) && sim.KnowsNation(country,Id) && !sim.MayFight(Id,country) && !sim.TradeRestricted(Id,country);
        bool Trade(Treaty t)=>t.Kind is TreatyKind.IronSupply or TreatyKind.GrainSupply && (t.Proposer==Id || t.Receiver==Id) &&
            Partner(t.Proposer==Id?t.Receiver:t.Proposer) && t.Ended==null && t.Expires>Day && sim.CommercialPassage(t.Receiver,t.Proposer);
        static string Label(Vessel? ship)=>ship==null?"unassigned":$"{ship.Kind} #{ship.Id}";
        void Offer(string key,string label,string text,int price,string? block,int priority,Func<string> run)=>
            board!.Offer(key,label,text,price,block,priority,run);
        void Charter(string key,string label,string text,int cost)=>Offer(key,label,text,cost,V("book")>0?"Already chartered.":null,88,()=>
        {Set("book",1);return label+" approved.";});
        void Show(string title,string detail,string goal,bool earned,string issue)
        {
            string era=Grade switch{0=>"Coastal crews",1=>"Merchant charters",2=>"Steam navigation",3=>"Radio dispatch",_=>"Satellite navigation"};
            board!.Describe(title,$"{n.Leader?.Name??"Vacancy"} · {era} · Window {V("days")} days\n{detail}\nGoal · {goal}");
            board.Badge(goal,earned);if(Blocked)board.Warn(issue);
        }
        void Finish(bool success,string metric,string text)
        {
            Set("days",0);Set("risk",success?0:1);if(success){Add(metric);Receipt();}
            sim.Minute(n,success?"Maritime service completed":"Maritime service interrupted",text,success?2:-2);
        }
        void Release(string title)=>Offer("close",title,"Stop oversight. Preserve vessel orders, cargo, crew, assignments and bookings.",0,
            !Busy && !Blocked?"No open or failed assignment.":null,Blocked?99:0,()=>
        {Set("days",0);Set("stage",0);Set("risk",0);return "The register entry closed.";});
        void SelectPort(string label,Func<Building,bool>? filter=null)
        {
            foreach(var p in Ports().Where(x=>filter==null || filter(x)).OrderByDescending(x=>x.Id==V("port")).Take(6))
                Offer("port-"+p.Id,$"{label} #{p.Id}",$"{p.Kind} · {sim.Workers(p.Id)} assigned · {(Clear(p)?"clear berth":"berth unavailable")}",0,
                    !OpenBook || p.Id==V("port") || !Clear(p)?"Need a free register and another open port.":null,Port()==null?79:0,()=>
                {
                    Set("port",p.Id);
                    if(S.Number==526){Set("lower",0);Set("direction",0);}
                    return $"Registered {p.Kind} #{p.Id}.";
                });
        }
        // Mark a spatial sample without persisting an array of past positions.
        void Mark(Point p){Set("x",(int)MathF.Round(p.X*100)+100000);Set("y",(int)MathF.Round(p.Y*100)+100000);}
        Point Marked=>new((V("x")-100000)/100f,(V("y")-100000)/100f);
        public void Open()
        {
            int days=V("days");
            if(Review)ReviewReceipt();
            if(Review && V("benefit")>0)Add("benefit",-1);
            switch(S.Number)
            {
                case 516:Shipwrights();break;case 517:FreePort();break;case 519:Admiralty();break;
                case 520:Floating();break;case 521:MerchantLeague();break;
                case 522:IslandsAssembly();break;case 523:Lights();break;case 524:Arsenal();break;
                case 525:Pearls();break;case 526:River();break;case 527:Conservation();break;
                case 528:Merchants();break;case 529:Exploration();break;case 530:Rescue();break;
                case 531:Berths();break;case 532:Fishing();break;case 533:MarineScience();break;
                case 534:Engineering();break;case 535:Commonwealth();break;
            }
            if(Review && days>0 && Busy)Add("days",-1);
            if(!Review)ReviewReceipt();
        }

        void Shipwrights()
        {
            var kind=(VKind)V("class");
            var yard=Port();
            if(Review)
            {
                if(!Busy)return;
                var ship=Fleet().FirstOrDefault(x=>x.HomePort==V("port") && x.Kind==kind && x.Id>=V("first"));
                if(ship!=null && yard!=null)
                {
                    Set("delivered",ship.Id);Set("classes",V("classes")|(1<<(int)kind));
                    Finish(true,"contracts",$"{Label(ship)} launched on the negotiated schedule.");
                }
                else if(yard==null || Last)Finish(false,"contracts","The construction deadline passed or the shipyard lost its crew.");
                return;
            }
            var hull=sim.Rules.Vessels[kind];
            Show("Shipwrights’ contract book",$"Class {hull.Name} · Seats {hull.Seats} · Cargo {hull.Cargo:0} · Crew {hull.Crew} · Yard #{yard?.Id??0} · Contracts {V("contracts")}\n"+
                "Select a standard hull and delivery terms, then lay its keel in the normal port panel. Only a new crewed launch from the contracted yard counts. Rush terms increase shipbuilding effort at a cost to industry.",
                "Deliver three distinct classes",System.Numerics.BitOperations.PopCount((uint)V("classes"))>=3,"Launch overdue. Close the tender and check the slipway.");
            Charter("design","Open a hull design office","Authorise contracts for existing ship classes. Construction still requires all materials and a crew.",4);
            foreach(var pair in sim.Rules.Vessels)
                Offer("class-"+(int)pair.Key,pair.Value.Name,$"{pair.Value.Crew} crew · {pair.Value.Seats} seats · {pair.Value.Cargo:0} cargo · {pair.Value.Speed:0.#} speed.",0,
                    !OpenBook || pair.Key==kind?"Choose another class between contracts.":null,
                    Ports().Any(t=>t.VesselWork?.Kind==pair.Key)?82:0,()=>{Set("class",(int)pair.Key);return pair.Value.Name+" selected.";});
            SelectPort("Contract yard",p=>p.Kind==B.Shipyard || kind is VKind.CoastalScout or VKind.CargoShip);
            foreach(int term in new[]{5,10})
                Offer("terms-"+term,term==5?"Negotiate rush terms":"Negotiate regular terms",$"{term+Grade} days. {(term==5?"Higher shipbuilding bonus and lower industry.":"Reduced bonus and lower overhead.")}",1,
                    !OpenBook || yard==null || yard.Kind==B.Dock && kind is not (VKind.CoastalScout or VKind.CargoShip) ||
                    yard.VesselWork!=null && yard.VesselWork.Kind!=kind?"Choose a suitable, available port and class.":null,
                    yard?.VesselWork?.Kind==kind && term==10?74:0,()=>
                {Set("days",term+Grade);Set("rush",term==5?1:0);Set("first",W.NextId);return $"{hull.Name} contract signed.";});
            Release("Close the shipbuilding tender");
        }

        void FreePort()
        {
            var port=Port();
            if(Review)
            {
                if(V("wait")>0)Add("wait",-1);
                if(!Busy)return;
                int country=V("partner")-1;
                if(port==null || !Clear(port) || !Partner(country) || !sim.CommercialPassage(country,Id))
                {Finish(false,"visits","A blockade or lapse in commercial access closed the charter.");return;}
                var deal=W.Treaties.GetValueOrDefault(V("sale"));
                if(deal!=null && Trade(deal) && deal.SeaDeliveries>V("base"))
                {sim.ChangeRelation(country,Id,2,-1,"Free port delivery");Finish(true,"visits","A permitted maritime import arrived.");}
                else if(Last)Finish(false,"visits","No new merchant delivery arrived.");
                return;
            }
            Show("Harbour privileges",$"Free port #{port?.Id??0} · Agreement #{V("sale")} · Shipments {V("visits")}\n"+
                "Offer foreign merchants freight access through diplomacy. Select a permitted import and voluntary sea preference. The designated free port must stay open until a new seaborne delivery reaches the nation.",
                "Welcome three merchant shipments",V("visits")>=3,"The privilege lapsed. Inspect the berth and access terms.");
            Charter("privilege","Issue a free-port charter","Authorise trade privileges. Foreign access requires an accepted agreement.",3);
            SelectPort("Designate free port");
            Offer("extension","Extend a merchant privilege","Buy two more days for a late shipment. Treaty expiry and tariffs remain unchanged.",1,
                !Busy || V("days")>2?"No imminent shipment deadline.":null,0,()=>{Add("days",2);return "The local privilege was extended.";});
            foreach(var nation in W.Nations.Where(x=>x.Id!=Id && Partner(x.Id) && !sim.CommercialPassage(x.Id,Id)).Take(3))
                Offer("access-"+nation.Id,"Offer access to "+nation.Name,"Submit a normal sixteen-day freight access treaty.",0,
                    !OpenBook || port==null || V("wait")>0?"Need an open port and an invitation slot.":null,n.Computer?68:0,()=>
                {var result=sim.ProposeTreaty(Id,nation.Id,TreatyKind.FreightAccess);Set("wait",5);return result.Problem??"Offer submitted.";});
            foreach(var sale in W.Treaties.Values.Where(t=>t.Proposer==Id && Trade(t)).Take(4))
                Offer("import-"+sale.Id,$"Charter agreement #{sale.Id}",$"Prefer sea shipment of {SupplyCargo(sale).Material}. Existing loaded journeys and prices are unchanged.",0,
                    !OpenBook || port==null || !Clear(port) || !sim.HasLocalInventories?"Need an open berth and local stores.":null,81,()=>
                {
                    if(!sim.SetSeaPreference(Id,sale.Id,true))return "Sea preference is unavailable.";
                    Set("sale",sale.Id);Set("partner",sale.Receiver+1);Set("base",sale.SeaDeliveries);Set("days",10+Grade);return "Sea preference authorised.";
                });
            Release("End the privilege review");
        }

        void Admiralty()
        {
            var vessel=Ship;var sailor=Sailor;var port=Port();int radius=45+Grade*9;
            if(Review)
            {
                if(!Busy)return;
                if(vessel==null || sailor==null || port==null){Finish(false,"promotions","A command or theatre was lost.");return;}
                if(vessel.Position.DistanceTo(port.Position)<=radius && (vessel.Patrolling || vessel.Escort!=null || vessel.DefendingPort==port.Id))
                    Add("duty");
                if(V("duty")>=3)
                {
                    sim.AddExperience(sailor,3);Set("last",sailor.Id);
                    Finish(true,"promotions",$"{sailor.PersonalName} received a theatre promotion for three duty reviews.");
                }
                else if(Last)Finish(false,"promotions","The officer did not complete the required service.");
                return;
            }
            Show("Theatre commands",$"Base #{port?.Id??0} · Radius {radius} m · Officer {sailor?.PersonalName??"vacant"} · Duty {V("duty")}/3 · Promotions {V("promotions")}\n"+
                "Nominate a living crew member. Existing patrol, escort or port-defence duty inside the theatre earns service credit. A promotion adds experience. The same sailor cannot be promoted twice in succession.",
                "Promote three theatre officers",V("promotions")>=3,"A command lapsed. Reopen appointments without changing fleet orders.");
            Charter("theatre","Establish naval theatres","Register a staffed port and nominate officers from its fleet.",3);
            SelectPort("Designate theatre");
            Offer("rotation","Extend a theatre rotation","Allow three further days for an officer with verified service.",1,
                !Busy || V("duty")==0 || V("days")>2?"Wait for service near the appointment deadline.":null,0,()=>{Add("days",3);return "Rotation extended.";});
            foreach(var ship in Fleet().Where(v=>v.Kind is VKind.Warship or VKind.Escort or VKind.CoastalScout).Take(4))
            foreach(int id in ship.Crew.Take(3))
            {
                var person=sim.DefenceCaptain(n,ship.Id,id);if(person==null)continue;
                Offer("officer-"+id,$"Nominate {person.PersonalName}",$"{Label(ship)} · {person.Experience:0} experience. Three service reviews in seven days.",0,
                    !OpenBook || port==null || V("last")==id?"Select a theatre and a different officer.":null,
                    ship.Patrolling || ship.Escort!=null || ship.DefendingPort==port?.Id?76:0,()=>
                {Set("ship",ship.Id);Set("sailor",id);Set("days",7);Set("duty",0);return "Officer nominated.";});
            }
            Release("Close the theatre appointment");
        }

        void Floating()
        {
            var vessel=Ship;var clerk=Sailor;
            if(Review)
            {
                if(!Busy)return;
                if(vessel==null || clerk==null){Finish(false,"sessions","The floating office lost its host or clerk.");return;}
                if(Last)Finish(false,"sessions","The administration did not convene at a new port.");
                return;
            }
            Show("The floating council chamber",$"Office {Label(vessel)} · Clerk {clerk?.PersonalName??"vacant"} · Last meeting #{V("last")} · Sessions {V("sessions")}\n"+
                "Fit a mobile chamber on a crewed merchant or transport ship. Sail it under existing fleet controls and hold council at another staffed harbour to improve local loyalty. The national capital remains ashore.",
                "Hold four mobile councils",V("sessions")>=4,"The council failed to meet. Reopen the floating office.");
            Charter("office","Charter a floating office","Equip a crewed administrative ship at its home berth.",4);
            foreach(var ship in Fleet().Where(v=>v.Kind is VKind.CargoShip or VKind.TroopTransport).Take(6))
            {
                var officer=Captain(ship);
                Offer("fit-"+ship.Id,"Install on "+Label(ship),"Use the existing crew and leave every destination unchanged.",1,
                    !OpenBook || officer==null || sim.Docked(ship,ship.HomePort)==null?"Choose a crewed vessel at its home port.":null,Ports().Skip(1).Any()?70:0,()=>
                {Set("ship",ship.Id);Set("sailor",officer!.Id);Set("last",ship.HomePort);Set("days",10+Grade);return "Mobile council installed.";});
            }
            var destination=vessel==null?null:Ports().FirstOrDefault(x=>x.Id!=V("last") && At(vessel,x));
            Offer("session","Convene the floating council",$"Meet at #{destination?.Id??0}. Increase local loyalty by five.",0,
                !Busy || destination==null || clerk==null?"Bring the chamber to a different staffed port.":null,96,()=>
            {
                var town=sim.SettlementOf(destination!);if(town!=null && town.Nation==Id)town.Loyalty=Math.Min(100,town.Loyalty+5);
                Add("sessions");Set("last",destination!.Id);Set("days",10+Grade);Receipt();return $"The council heard petitions at #{destination.Id}.";
            });
            Release("Return oversight to shore");
        }

        void MerchantLeague()
        {
            var first=Port();var second=Port("partnerPort");
            if(Review)
            {
                if(!Busy)return;
                if(first==null || second==null || !Clear(first) || !Clear(second) || !W.Treaties.TryGetValue(V("sale"),out var t) || !Trade(t))
                {Finish(false,"deliveries","A member harbour or commercial agreement closed.");return;}
                if(t.SeaDeliveries>V("base"))
                {
                    Set("last",t.Id);Set("benefit",6);Finish(true,"deliveries","Both member ports shared the new merchant privilege.");
                }
                else if(Last)Finish(false,"deliveries","The league received no new overseas delivery.");
                return;
            }
            Show("The merchant city league",$"Member ports #{V("port")} and #{V("partnerPort")} · Agreement #{V("sale")} · Shared benefits {V("benefit")} days · Deliveries {V("deliveries")}\n"+
                "Admit two domestic ports and underwrite an existing authorised sea agreement. Both must remain operational. Rotate agreements for each new charter. A completed shipment improves trade and hauling.",
                "Share four seaborne deliveries",V("deliveries")>=4,"The league lost a member. Review the charter and reopen the ports.");
            Charter("league","Form a merchant league","Establish shared commercial privileges across two harbours.",3);
            SelectPort("Name first member",p=>p!=second);
            Offer("renew","Renegotiate shared terms","Reopen a previous agreement for another shipment after its shared benefit expires.",1,
                !OpenBook || V("last")==0 || V("benefit")>0?"Wait for the existing agreement to mature.":null,69,()=>{Set("last",0);return "The league renewed its charter.";});
            foreach(var p in Ports().Where(x=>x!=first && x!=second).Take(4))
                Offer("admit-"+p.Id,$"Admit port #{p.Id}","Admit a second port to the commercial charter.",0,
                    !OpenBook || first==null || !Clear(p)?"Choose the first member and a clear second berth.":null,second==null?74:0,()=>
                {Set("partnerPort",p.Id);return "Second member admitted.";});
            foreach(var t in W.Treaties.Values.Where(t=>Trade(t) && t.PreferSea).Take(4))
                Offer("underwrite-"+t.Id,$"Sponsor agreement #{t.Id}","Monitor a future sea receipt. No additional cargo or gold changes hands.",1,
                    !OpenBook || first==null || second==null || V("last")==t.Id?"Need two members and a different active agreement.":null,80,()=>
                {Set("sale",t.Id);Set("base",t.SeaDeliveries);Set("days",10+Grade);return "The league underwrote the next shipment.";});
            Release("Review the merchant charter");
        }
    }
}
