using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class TransitOffice
    {
        // Capture only resolved service receipts. A new dispatch or a cancelled
        // booking must never stand in for the last successful journey.
        void Receipt()
        {
            switch(s.Number)
            {
                case 331:Set("engine",R("train"));break;
                case 332:Set("guest",R("traveller"));Set("host",R("partner"));Set("arrival",R("to"));break;
                case 333:Set("runner",R("carrier"));break;
                case 334:Set("depot",R("to"));break;
                case 335:Set("customer",R("rider"));Set("ticket",R("fare"));break;
                case 336:Set("employee",R("commuter"));Set("job",R("work"));Set("house",R("home"));break;
                case 337:Set("landing",R("to"));Set("unloaded",R("ship"));break;
                case 338:Set("address",R("from"));Set("office",R("to"));break;
                case 339:Set("origin",R("to"));Set("berth",R("from"));break;
            }
        }
        void Returns()
        {
            int duration=4+era;
            void Reward(string key){Add(key);Set("serviceDays",duration);Risk(-2);}
            if(b==null)
            {
                if(R("serviceDays")>0)Add("serviceDays",-1);
                switch(s.Number)
                {
                    case 331 when R("repeat")>0:
                    {
                        var train=World.Trains.GetValueOrDefault(R("returnTrain"));
                        var track=train==null?null:World.Railways.GetValueOrDefault(train.Line);
                        if(train!=null && train.TreatyId==0 && track!=null && !track.Closed && track.Health>0 &&
                            track.Nation==n.Id && track.Id==R("track") && sim.DomesticRail(track))
                        {
                            bool arrived=R("returnCoach")==1 ? train.PassengerTrips>R("receipt") : train.Delivered>=R("receipt")+4;
                            if(arrived)
                            {
                                Reward("repeats");Set("repeat",0);Report("Rail continuity","A second delivery met the service pledge. Hauling +8%.",2);break;
                            }
                            if(Day<R("repeat"))break;
                        }
                        Set("repeat",0);Risk(4);Report("Rail interruption","The train failed its repeat service. No extra delivery was recorded.",-2);break;
                    }
                    case 332 when R("lounge")>0:
                    {
                        int i=R("host")-1;
                        var passenger=Person("guest");var terminal=Site("arrival");
                        if((uint)i>=World.Nations.Count || !Known(World.Nations[i]) || terminal==null || passenger==null ||
                            passenger.Embarked!=0 || passenger.Position.DistanceTo(terminal.Position)>20+3*era)
                        {Set("lounge",0);Risk(3);Report("Layover cancelled","The passenger, terminal or partner became unavailable.",-2);}
                        else
                        {
                            Set("lounge",0);Reward("lounges");passenger.Happiness=Math.Min(100,passenger.Happiness+5);
                            Report("Passenger service","The traveller completed a supported layover. Influence +8%.",2);
                        }
                        break;
                    }
                    case 336 when R("pass")>0:
                    {
                        var employee=Person("employee");
                        if(employee==null || employee.Home!=R("house") || employee.Workplace!=R("job") ||
                            Site("house")==null || Site("job")==null)
                        {Set("pass",0);Risk(3);Report("Pass lapsed","The workplace or home changed. The travel allowance remains with the employee.",-1);}
                        else
                        {
                            Add("pass",-1);
                            if(R("pass")==0)
                            {
                                Reward("passes");employee.Happiness=Math.Min(100,employee.Happiness+4);
                                Report("Regular commute","The employee kept the same journey for two reviews. Industry +8%.",2);
                            }
                        }
                        break;
                    }
                    case 338 when R("hearing")>0:
                    {
                        var author=Person("author");var institution=Site("answer");
                        if(author==null || author.Home!=R("senderHome") || Site("senderHome")==null || institution==null)
                        {Set("hearing",0);Risk(3);Report("Petition returned","The original sender, home or institution could not be reached.",-2);}
                        else
                        {
                            Add("hearing",-1);
                            if(R("hearing")==0)
                            {
                                Add("answers");author.Happiness=Math.Min(100,author.Happiness+5);
                                MandateRelation(s,(int)(institution.Kind==B.School?PoliticalInterest.Scholarship:PoliticalInterest.Regional),3+era);
                                Report("Petition heard",author.PersonalName+" received an official answer.",2);
                            }
                        }
                        break;
                    }
                    case 339 when R("returnBy")>0:
                    {
                        bool ok=R("passages")>R("outward") && R("from")==R("returnTo") && R("to")==R("returnFrom");
                        if(ok){Reward("pairs");Set("returnBy",0);Report("Round trip","Both directions were cleared. Sailing +8%.",2);}
                        else if(Day>=R("returnBy") || R("from")!=R("returnFrom") || R("to")!=R("returnTo"))
                        {Set("returnBy",0);Risk(3);Report("Return slot missed","The reverse transit was not completed.",-2);}
                        break;
                    }
                }
                return;
            }
            void Note(string text)=>b.Describe(b.Title,b.Briefing+"\n"+text);
            string? wait=R("serviceDays")>0?"The previous benefit is active.":null;
            if(wait!=null)Note($"Service benefit · {R("serviceDays")} days");
            switch(s.Number)
            {
                case 331:
                {
                    var train=World.Trains.GetValueOrDefault(R("engine"));
                    var line=train==null?null:World.Railways.GetValueOrDefault(train.Line);
                    bool passenger=R("coach")==1;
                    Note($"Repeat services {R("repeats")} · due day {R("repeat")}");
                    Choice("repeat","Guarantee the next arrival",$"Record {(passenger?"another passenger trip":"four more freight units")} on train #{train?.Id} within {4+era} days to earn 8% hauling for {duration} days. This extra arrival uses the train's existing orders.",1,
                        train?.Moving==true?13:0,()=>{
                            Set("returnTrain",train!.Id);Set("track",line!.Id);Set("repeat",Day+4+era);Set("run",R("services"));Set("returnCoach",R("coach"));
                            Set("receipt",passenger?train.PassengerTrips:(int)Math.Ceiling(train.Delivered));
                        },wait??(R("services")<=R("run") || Active || R("repeat")>0 || line==null || line.Closed || line.Health<=0 ||
                            !sim.DomesticRail(line) || line.Nation!=n.Id || train==null || train.TreatyId!=0 || passenger && train.Passengers==null?
                            "Requires a completed service, a suitable domestic train and a free schedule.":null));break;
                }
                case 332:
                {
                    var traveller=Person("guest");var hub=Site("arrival");
                    Note($"Supported layovers {R("lounges")} · traveller {traveller?.PersonalName??"none"}");
                    Choice("lounge","Arrange a layover",$"Keep the traveller within {20+3*era} m of the arrival hub and the partner accessible through tomorrow. Gain five happiness and 8% influence for {duration} days.",2,12,
                        ()=>{Set("lounge",1);Set("booked",R("connections"));},
                        wait??(Active || hub==null || traveller==null || R("connections")<=R("booked") || traveller.Position.DistanceTo(hub.Position)>20+3*era?
                        "Need a recent arrival and a traveller still at the terminal.":null));break;
                }
                case 333:
                {
                    var runner=sim.CareResident(n,R("runner"));
                    Note($"Courier bonuses {R("tips")} · last recipient #{R("paid")}");
                    Choice("bonus","Pay the courier · "+runner?.PersonalName,$"Pay two gold to the last successful courier and reduce fatigue by {6+era}. One award per delivery.",2,
                        runner?.Fatigue>10?15:7,()=>{
                            Set("awarded",R("contracts"));Set("paid",runner!.Id);Add("tips");
                            runner.Wealth+=2;runner.Fatigue=Math.Max(0,runner.Fatigue-6-era);Risk(-2);
                        },runner==null || R("contracts")<=R("awarded")?"No new eligible completed delivery.":null);break;
                }
                case 334:
                {
                    var store=Site("depot");
                    Note($"Receipt racks installed {R("racks")} · destination #{R("depot")}");
                    Choice("rack","Build receiving racks",$"Spend two unreserved timber at the receiving depot. Gain 8% storage for {duration} days. The standing route remains unchanged.",1,13,()=>{
                        store!.Inventory![(int)Resource.Wood]-=2;n.Stock[(int)Resource.Wood]-=2;n.UsedToday[(int)Resource.Wood]+=2;
                        Set("racked",R("hauls"));Reward("racks");
                    },wait??(!sim.HasLocalInventories || R("hauls")<=R("racked") || store?.Inventory==null ||
                        sim.LocalStock(store,Resource.Wood)-sim.ReservedAt(store.Id,Resource.Wood)<2 || n.Amount(Resource.Wood)<2?
                        "Need a new signed cart receipt and two unreserved timber at the destination.":null));break;
                }
                case 335:
                {
                    var guest=sim.CareResident(n,R("customer"));
                    Note($"Fare rebates {R("rebates")} · last fare {R("ticket")} gold");
                    Choice("rebate","Reimburse · "+guest?.PersonalName,$"Return one treasury gold to the passenger. The driver keeps the original fare. Labour standing +{2+era}.",1,
                        guest?.Wealth<=5?14:5,()=>{
                            guest!.Wealth+=1;Set("discount",R("fares"));Add("rebates");MandateRelation(s,(int)PoliticalInterest.Labour,2+era);
                        },guest==null || R("fares")<=R("discount") || R("ticket")==0?"Requires a new paid journey and the original passenger.":null);break;
                }
                case 336:
                {
                    var employee=sim.CareResident(n,R("employee"));
                    Note($"Season passes {R("passes")} · days required {R("pass")}");
                    Choice("pass","Fund a season pass",$"Pay {employee?.PersonalName??"a commuter"} two gold. Keep the same home and workplace for two days to earn 8% industry for {duration} days.",2,12,
                        ()=>{employee!.Wealth+=2;Set("pass",2);Set("access",R("commutes"));},
                        wait??(R("pass")>0 || R("commutes")<=R("access") || employee==null || employee.Home!=R("house") || employee.Workplace!=R("job")?
                        "Need the same employee after a successful commute.":null));break;
                }
                case 337:
                {
                    var ship=World.Vessels.GetValueOrDefault(R("unloaded"));var dock=Site("landing");
                    var sailor=ship==null?null:ship.Crew.Select(id=>World.Citizens.GetValueOrDefault(id))
                        .FirstOrDefault(c=>c!=null && c.Nation==n.Id && c.Health>0 && c.Embarked==ship.Id);
                    Note($"Shore allowances {R("allowances")} · receiving port #{R("landing")}");
                    Choice("allowance","Pay port allowance · "+sailor?.PersonalName,$"Pay two gold to a crew member still docked at the receiving port. Gain 8% sailing for {duration} days.",2,13,
                        ()=>{sailor!.Wealth+=2;sailor.Happiness=Math.Min(100,sailor.Happiness+4);Set("paidVoyage",R("sailings"));Reward("allowances");},
                        wait??(sailor==null || ship==null || ship.Nation!=n.Id || dock==null || sim.Docked(ship,dock.Id)==null || R("sailings")<=R("paidVoyage")?
                        "Need a new cleared manifest and the original crewed ship still at its berth.":null));break;
                }
                case 338:
                {
                    var resident=Person("served");var office=Site("office");
                    Note($"Petitions answered {R("answers")} · days due {R("hearing")}");
                    Choice("answer","Review the household petition",$"Use a stamp and one timber. Keep the original household and institution for two days. Award five happiness and {3+era} interest standing.",1,12,()=>{
                        Use(Resource.Wood,1,office);Add("stamps",-1);Set("author",resident!.Id);Set("senderHome",resident.Home);
                        Set("answer",office!.Id);Set("hearing",2);Set("petition",R("letters"));
                    },resident==null || resident.Home!=R("address") || office==null || R("stamps")==0 || R("letters")<=R("petition") || R("hearing")>0 ||
                        !Have(Resource.Wood,1,office)?"Requires new delivered mail, one stamp, one local timber and the original household.":null);break;
                }
                case 339:
                {
                    Note($"Paired passages {R("pairs")} · return by day {R("returnBy")}");
                    Choice("return","Guarantee a return slot",$"Book a permit and sail the return leg within {10+era} days. A second verified passage improves sailing by 8% for {duration} days. Existing courses remain unchanged.",1,0,()=>{
                        Set("returnBy",Day+10+era);Set("outward",R("passages"));Set("returnTo",R("to"));Set("returnFrom",R("from"));
                    },wait??(Active || R("passages")<=R("outward") || R("returnBy")!=0 || R("origin")!=R("to") || R("berth")!=R("from") ||
                        Site("from")==null || Site("to")==null || R("depth")==0?"Need an open return lane after a completed transit.":null));break;
                }
                case 340:
                {
                    var section=Enumerable.Range(0,R("span")).Select(i=>Site("road"+i))
                        .Where(x=>x!=null && x.Kind==B.Road && x.Improvement==null && x.Health<sim.MaxStructureHealth(x)).MinBy(x=>x!.Health);
                    Note($"Deck repairs {R("patched")} · weakest section #{section?.Id}");
                    Choice("patch","Patch the deck",$"Use two local wood to restore up to {15+5*era} health to the weakest damaged section. A closed commission still requires inspection.",0,
                        section!=null && section.Health<sim.MaxStructureHealth(section)*.75f?17:7,()=>{
                            Use(Resource.Wood,2,section);section!.Health=Math.Min(sim.MaxStructureHealth(section),section.Health+15+5*era);Add("patched");
                        },section==null || !Have(Resource.Wood,2,section)?"Need damage to a standing section and two nearby wood.":null);break;
                }
            }
        }
    }
}

internal static class TransitReceipts
{
    internal static bool Valid(SeatState s)
    {
        int V(string k)=>s.Read(k);
        return s.Accounts.Count<=128 && s.Accounts.Values.All(v=>v is >=0 and <=1000000) && V("serviceDays")<=8 && (s.Number switch
        {
            331=>V("returnCoach")<=1 && V("run")<=V("services") && (V("repeat")==0 || V("returnTrain")>0 && V("track")>0),
            332=>V("lounge")<=1 && V("booked")<=V("connections") && (V("lounge")==0 || V("guest")>0 && V("host")>0 && V("arrival")>0),
            333=>V("tips")<=V("awarded") && V("awarded")<=V("contracts"),
            334=>V("racks")<=V("racked") && V("racked")<=V("hauls"),
            335=>V("ticket")<=3 && V("rebates")<=V("discount") && V("discount")<=V("fares"),
            336=>V("pass")<=2 && V("access")<=V("commutes") && (V("pass")==0 || V("employee")>0 && V("job")>0 && V("house")>0),
            337=>V("paidVoyage")<=V("sailings") && V("allowances")<=V("paidVoyage"),
            338=>V("petition")<=V("letters") && V("hearing")<=2 && (V("hearing")==0 || V("author")>0 && V("senderHome")>0 && V("answer")>0),
            339=>V("outward")<=V("passages") && (V("returnBy")==0 || V("returnTo")>0 && V("returnFrom")>0 && V("returnTo")!=V("returnFrom")),
            _=>true
        });
    }
}
