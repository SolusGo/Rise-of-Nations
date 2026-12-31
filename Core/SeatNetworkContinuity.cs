using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class NetworkOffice
    {
        // Subsequent bookings cannot redirect benefits belonging to an
        // earlier passenger, station, treaty or crew.
        void KeepReceipt()
        {
            switch(S.Number)
            {
                case 342:Set("feeder",V("carrier"));Set("engine",V("train"));Set("route",V("line"));break;
                case 343:case 345:Set("traveller",V("passenger"));Set("arrival",V("to"));Set("originStrip",V("from"));break;
                case 344:Set("seller",V("merchant"));Set("escort",V("guide"));Set("fair",V("town"));break;
                case 346:Set("completed",V("track"));break;
                case 347:Set("courier",V("rider"));break;
                case 348:Set("driver",V("carrier"));Set("dispatch",V("sale"));break;
                case 350:Set("facility",V("to"));break;
            }
        }
        void Continuity()
        {
            int term=3+Grade;
            void Award(string k){Add(k);Set("extraDays",term);}
            if(Review)
            {
                if(V("extraDays")>0)Add("extraDays",-1);
                switch(S.Number)
                {
                    case 342 when V("tracking")>0:
                    {
                        var loco=W.Trains.GetValueOrDefault(V("watchTrain"));
                        var line=W.Railways.GetValueOrDefault(V("watchLine"));
                        var order=Person(V("watchDriver"))?.Freight;
                        if(loco==null || line==null || line.Nation!=Id || line.Closed || line.Health<=0 || line.Id!=loco.Line || loco.TreatyId!=0 ||
                            order==null || order.Origin!=V("watchOrigin") || order.Material!=loco.Material || order.Destination!=line.From ||
                            order.TreatyId!=0 || Site(line.From)==null || Site(line.To)==null)
                        {
                            Set("tracking",0);sim.Minute(n,"Transfer audit interrupted","The participating train, driver or route changed.",-1);break;
                        }
                        Add("tracking",-1);
                        if(order.Delivered>=V("loadMark")+1)
                        {
                            Award("verified");Set("tracking",0);
                            sim.Minute(n,"Terminal supplied","The feeder delivered another load to the rail terminal. Storage +8%.",2);
                        }
                        else if(V("tracking")==0)sim.Minute(n,"Transfer audit expired","No new road receipt arrived.",-1);
                        break;
                    }
                    case 343 when V("turnaround")>0:
                    {
                        var start=sim.CollectiveSite(n,V("departure"));var end=sim.CollectiveSite(n,V("destination"));
                        if(start?.Kind!=B.Airfield || end?.Kind!=B.Airfield)
                        {Set("turnaround",0);sim.Minute(n,"Slot review failed","A participating runway closed.",-2);}
                        else
                        {
                            Add("turnaround",-1);
                            if(V("turnaround")==0)
                            {Award("rotations");sim.Minute(n,"Airfield service","Both airfields remained available through the turnaround review. Trade +8%.",2);}
                        }
                        break;
                    }
                    case 345 when V("shore")>0:
                    {
                        var pier=Site(V("pier"));var passenger=Person(V("travellerId"));
                        if(pier==null || !IsPort(pier.Kind) || passenger==null || passenger.Embarked!=0 ||
                            passenger.Position.DistanceTo(pier.Position)>24+Grade*3)
                        {Set("shore",0);sim.Minute(n,"Passenger assistance ended","The passenger or receiving pier became unavailable.",-1);}
                        else
                        {
                            Set("shore",0);passenger.Happiness=Math.Min(100,passenger.Happiness+5);Award("assisted");
                            sim.Minute(n,"Shore connection","The passenger received onward assistance. Shipbuilding +8%.",2);
                        }
                        break;
                    }
                    case 349 when V("inspect")>0:
                    {
                        var contract=W.Treaties.GetValueOrDefault(V("inspected"));
                        if(contract==null || !Deal(contract) || contract.Proposer!=Id || contract.Receiver+1!=V("ally"))
                        {Set("inspect",0);sim.Minute(n,"Joint review ended","Access or the underlying supply treaty expired.",-1);}
                        else
                        {
                            Add("inspect",-1);
                            if(contract.LastDeliveryDay>V("deadlineMark"))
                            {
                                Set("inspect",0);Award("renewals");sim.ChangeRelation(contract.Receiver,Id,2,0,"Another authorised delivery arrived");
                                sim.Minute(n,"Corridor renewed","The partner delivered again. Influence +8%.",3);
                            }
                            else if(V("inspect")==0)sim.Minute(n,"Joint review expired","No fresh shipment reached the corridor.",-1);
                        }
                        break;
                    }
                }
                return;
            }
            void Note(string text)=>board!.Describe(board.Title,board.Briefing+"\n"+text);
            void Decide(string id,string name,string detail,int price,int priority,string? block,Action apply)=>
                Offer(id,name,detail,price,block,priority,()=>{apply();return detail;});
            string? wait=V("extraDays")>0?"The last service benefit remains active.":null;
            if(wait!=null)Note($"Service benefit · {V("extraDays")} days. Disruption suspends benefits.");
            switch(S.Number)
            {
                case 341:
                {
                    var segment=Site(V("road"));
                    Note($"Reinforcement remaining {V("surface")} days · wear avoided {V("wearSaved")}");
                    Decide("surface","Reinforce the carriageway",$"Use two local stone and one local timber to prevent one point of wear per review for {term} days. Reclassifying another road ends protection.",1,
                        V("class")==2?86:51,segment?.Kind!=B.Road || V("class")==0 || V("surface")>0 || Blocked ||
                        !sim.CanPayNearby(Id,new(){[R.Stone]=2,[R.Wood]=1},sim.BuildingEntrance(segment))?
                        "Requires a maintained classified road, two stone and one timber.":null,()=>{
                            sim.SpendNear(Id,R.Stone,2,sim.BuildingEntrance(segment!));sim.SpendNear(Id,R.Wood,1,sim.BuildingEntrance(segment!));
                            Set("segment",segment!.Id);Set("surface",term);
                        });break;
                }
                case 342:
                {
                    var route=Person(V("feeder"))?.Freight;var train=W.Trains.GetValueOrDefault(V("engine"));var line=W.Railways.GetValueOrDefault(V("route"));
                    Note($"Continuous feeders {V("verified")} · audit days {V("tracking")}");
                    Decide("tracking","Audit the terminal supply",$"Keep the same feeder and domestic train working. Another road receipt within {4+Grade} days gives 8% storage for {term} days. No dispatch orders change.",1,85,
                        wait??(V("contracts")<=V("record") || V("tracking")>0 || route==null || train==null || line==null || line.Closed ||
                            route.Destination!=line.From || route.Material!=train.Material || route.TreatyId!=0 || train.TreatyId!=0 ?
                            "Requires a new through contract receipt and the same domestic feeder route.":null),()=>{
                            Set("record",V("contracts"));Set("watchTrain",V("engine"));Set("watchLine",line!.Id);Set("watchDriver",V("feeder"));
                            Set("watchOrigin",route!.Origin);Set("tracking",4+Grade);Set("loadMark",(int)Math.Ceiling(route.Delivered));
                        });break;
                }
                case 343:
                {
                    Note($"Turnaround reviews {V("rotations")} · days due {V("turnaround")}");
                    Decide("turnaround","Inspect both airfields",$"Keep both airfields open for two reviews after a successful landing. Gain 8% trade for {term} days. Existing takeoff slots remain booked.",2,86,
                        wait??(V("arrivals")<=V("verified") || V("turnaround")>0 || sim.CollectiveSite(n,V("originStrip"))?.Kind!=B.Airfield ||
                            sim.CollectiveSite(n,V("arrival"))?.Kind!=B.Airfield?"Requires a completed arrival and two operating airfields.":null),()=>{
                            Set("turnaround",2);Set("departure",V("originStrip"));Set("destination",V("arrival"));Set("verified",V("arrivals"));
                        });break;
                }
                case 344:
                {
                    var merchant=sim.CareResident(n,V("seller"));var guide=sim.CareResident(n,V("escort"));var town=sim.MissionStop(n,V("fair"));
                    Note($"Parties paid {V("shares")} · convoy site {town?.Name??"none"}");
                    Decide("share","Divide the caravan allowance",$"Pay the merchant and guide one treasury gold each. A joint settlement within {16+Grade*3} m of the destination gives three loyalty.",2,95,
                        V("convoys")<=V("paid") || merchant==null || guide==null || merchant==guide || town==null ||
                        merchant.Position.DistanceTo(town.Center)>16+Grade*3 || guide.Position.DistanceTo(town.Center)>16+Grade*3?
                        "Need a new completed convoy and both participants still at the destination.":null,()=>{
                            Set("paid",V("convoys"));Add("shares");merchant!.Wealth+=1;guide!.Wealth+=1;MandateLoyalty(town!,3);
                        });break;
                }
                case 345:
                {
                    var passenger=Person(V("traveller"));var port=Site(V("arrival"));
                    Note($"Passengers assisted {V("assisted")} · last pier #{V("arrival")}");
                    Decide("transfer","Fund a shore connection",$"Assist the last passenger for one review. Keeping them ashore near the receiving pier earns five happiness and 8% shipbuilding for {term} days.",1,86,
                        wait??(V("shore")>0 || V("crossings")<=V("ticket") || passenger==null || passenger.Embarked!=0 || port==null ||
                            passenger.Position.DistanceTo(port.Position)>24+Grade*3?"Need a recent ferry passenger at the arrival pier.":null),()=>{
                            Set("ticket",V("crossings"));Set("pier",port!.Id);Set("travellerId",passenger!.Id);Set("shore",1);
                        });break;
                }
                case 346:
                {
                    var line=W.Railways.GetValueOrDefault(V("completed"));var station=line==null?null:Site(line.From);
                    Note($"Track renewals {V("renewals")} · completed line #{V("completed")}");
                    Decide("sleeper","Renew sleepers on the completed line",$"Use two timber and one steel at the origin station to restore up to {15+Grade*4} line health. Closed lines stay closed.",1,93,
                        line==null || line.Nation!=Id || line.Construction<1 || line.Health<=0 || line.Health>=100 || station==null ||
                        !sim.CanPayNearby(Id,new(){[R.Wood]=2,[R.Steel]=1},sim.BuildingEntrance(station))?
                        "Requires wear on a standing domestic line handed over by this office and local steel and timber.":null,()=>{
                            sim.SpendNear(Id,R.Wood,2,sim.BuildingEntrance(station!));sim.SpendNear(Id,R.Steel,1,sim.BuildingEntrance(station!));
                            line!.Health=Math.Min(100,line.Health+15+Grade*4);Add("renewals");
                        });break;
                }
                case 347:
                {
                    var rider=sim.CareResident(n,V("courier"));
                    Note($"Recovery breaks {V("breaks")} · last rider {rider?.PersonalName??"none"}");
                    Decide("rest","Offer the rider a break",$"Spend one treasury gold on the rider and restore up to {8+Grade} fatigue. The bicycle still needs maintenance.",1,
                        rider?.Fatigue>=10?96:57,Busy || rider==null || rider.Fatigue<=0 || V("drops")<=V("rested")?"Need a tired courier after a new delivery.":null,()=>{
                            Set("rested",V("drops"));rider!.Wealth+=1;rider.Fatigue=Math.Max(0,rider.Fatigue-8-Grade);Add("breaks");
                        });break;
                }
                case 348:
                {
                    var driver=sim.CareResident(n,V("driver"));var sale=W.Treaties.GetValueOrDefault(V("dispatch"));
                    Note($"Brokerage shares {V("bonuses")} · shipment #{V("dispatch")}");
                    Decide("commission","Award the carrier commission",$"Pay the carrier two treasury gold after a completed sea receipt while the agreement remains active. Gain {3+Grade} commerce support.",2,95,
                        driver==null || V("matches")<=V("settled") || sale==null || !Deal(sale) || driver.Freight?.ExportContract!=sale.Id?
                        "Need a new overseas match, an active agreement and the same contracted driver.":null,()=>{
                            Set("settled",V("matches"));driver!.Wealth+=2;Add("bonuses");MandateRelation(S,(int)PoliticalInterest.Commerce,3+Grade);
                        });break;
                }
                case 349:
                {
                    var t=W.Treaties.GetValueOrDefault(V("shipment"));
                    Note($"Renewed trade windows {V("renewals")} · reviews remaining {V("inspect")}");
                    Decide("renew","Invite a joint review",$"Keep freight access and the supply treaty in force. A further delivery within {5+Grade} days improves relations and grants 8% influence for {term} days.",2,87,
                        wait??(V("inspect")>0 || V("corridors")<=V("reviewed") || t==null || t.Proposer!=Id || !Deal(t)?
                            "Need a newly completed import corridor and continued partner consent.":null),()=>{
                            Set("reviewed",V("corridors"));Set("inspected",t!.Id);Set("ally",t.Receiver+1);Set("deadlineMark",Math.Max(Day,t.LastDeliveryDay));Set("inspect",5+Grade);
                        });break;
                }
                case 350:
                {
                    var terminal=Site(V("facility"));
                    Note($"Pod materials committed {V("parts")} · receiving facility #{V("facility")}");
                    Decide("reuse","Reinvest a recovered component",$"Use one unreserved iron at the landing facility after a completed flight. Gain 8% industry for {term} days. Recovered cargo cannot be counted again.",1,88,
                        wait??(terminal?.Kind!=B.Spaceport || V("flights")<=V("reused") || !sim.WorksLocal(terminal,R.Iron,1) ||
                            sim.HasLocalInventories && (terminal.Inventory==null || sim.LocalStock(terminal,R.Iron)-sim.ReservedAt(terminal.Id,R.Iron)<1)?
                            "Needs a new delivery and available iron at the receiving facility.":null),()=>{
                            if(sim.HasLocalInventories)
                            {
                                terminal!.Inventory![(int)R.Iron]-=1;n.Stock[(int)R.Iron]-=1;n.UsedToday[(int)R.Iron]+=1;
                            }
                            else sim.SpendNear(Id,R.Iron,1,sim.BuildingEntrance(terminal!));
                            Set("reused",V("flights"));Award("parts");
                        });break;
                }
            }
        }
    }
}

internal static class NetworkContinuity
{
    internal static bool Valid(SeatState s)
    {
        int V(string k)=>s.Read(k);
        return V("extraDays")<=7 && (s.Number switch
        {
            341=>V("surface")<=7 && (V("surface")==0 || V("segment")>0),
            342=>V("tracking")<=8 && V("record")<=V("contracts") && (V("tracking")==0 || V("watchTrain")>0 && V("watchLine")>0 && V("watchDriver")>0 && V("watchOrigin")>0),
            343=>V("turnaround")<=2 && V("verified")<=V("arrivals") && (V("turnaround")==0 || V("departure")>0 && V("destination")>0 && V("departure")!=V("destination")),
            344=>V("shares")<=V("paid") && V("paid")<=V("convoys"),
            345=>V("shore")<=1 && V("ticket")<=V("crossings") && (V("shore")==0 || V("pier")>0 && V("travellerId")>0),
            346=>V("completed")==0 || V("projects")>0,
            347=>V("breaks")<=V("rested") && V("rested")<=V("drops"),
            348=>V("bonuses")<=V("settled") && V("settled")<=V("matches"),
            349=>V("inspect")<=9 && V("reviewed")<=V("corridors") && (V("inspect")==0 || V("inspected")>0 && V("ally") is >=1 and <=WorldSettings.MaximumNations),
            350=>V("parts")<=V("reused") && V("reused")<=V("flights"),
            _=>true
        });
    }
}
