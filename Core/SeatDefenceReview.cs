using E=Sovereign.Core.NationEffect;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void DefenceDay(Nation n)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Add(string key,int amount=1)=>s.Add(key,amount);
        int grade=DefenceGrade(n),term=V("days");
        if(term>0)Add("days",-1);
        switch(s.Number)
        {
            case 179:
                if(V("victor")>0 && (State.Citizens.GetValueOrDefault(V("victor")) is not {} champion || !DefenceCommander(n,champion)))
                {
                    Set("victor",0);Set("wins",0);
                    Minute(n,"Company games","The champion no longer commands an eligible company.");
                }
                break;
            case 180:
                if(term>0)
                {
                    var (pen,herd)=DefenceStud(n);
                    if(pen!=null && herd!=null)
                    {
                        Set("pen",pen.Id);Set("strain",0);
                        // No animals are created here. Stock review still owns
                        // the welfare, housing, maturity and breeding checks.
                        if(herd.Count<herd.Limit || herd.Goal==HerdGoal.Breed)
                            herd.Breeding=Math.Min(.99f,herd.Breeding+.05f+.02f*grade);
                    }
                    else Set("strain",Math.Min(6,V("strain")+1));
                    if(V("reserve")==1)
                    {
                        if(herd!=null && herd.Adults>Math.Max(2,herd.Protected)&&herd.Pasture>=.35f&&herd.Health>=.6f)
                        {herd.Health=Math.Min(1,herd.Health+.02f);Add("rested");}
                        else
                        {Set("reserve",0);Minute(n,"Stud reserve released","The stud lost its spare adult, pasture or herd condition.");}
                    }
                    if(term==1){Set("pen",0);Set("reserve",0);}
                }
                else if(Day%6==0 && V("tradition")>0)Add("tradition",-1);
                break;
            case 181:
                if(term>0 && !CoordinatedBattery(n,V("gun"),V("pair")))
                {
                    Set("days",0);Minute(n,"Gun line","Coordination lapsed when a gun or assigned loader left deployment.");
                }
                break;
            case 182:
            case 189:
            {
                if(V("liaison")>0 && (Competitor(n,V("liaison")) is not {} liaison || liaison.Unit!=null ||
                    liaison.AgentMission!=0 || liaison.Happiness<35))Set("liaison",0);
                if(term==0)break;
                int partner=V("ally")-1;
                bool peace=s.Number==189;
                var region=State.Settlements.GetValueOrDefault(V("region"));
                if(!DefenceConsent(n,partner,peace) || V("liaison")==0 || region==null ||
                    region.Nation!=(peace?partner:n.Id) || region.AbandonedDay!=null ||
                    peace&&HasReconnaissance&&VisibilityAt(n.Id,region.Center)!=Sight.Visible || Occupant(region)!=null)
                {
                    Set("days",0);Set("served",0);
                    Minute(n,"Mission suspended","The parties, access or district no longer meet the agreement.");
                    break;
                }
                if(_people.Around(region.Center,40).Any(c=>DefenceWatch(c,n,region.Center,24+4*grade)))
                {
                    Add("served");
                    if(!peace)region.Loyalty=Math.Min(100,region.Loyalty+2);
                }
                if(V("served")>=3)
                {
                    Set("days",0);Add("missions");
                    ChangeRelation(partner,n.Id,!peace && ShareWarSide(n.Id,partner)?7:4,-2,"Defence commitment met");
                    Minute(n,"Allied service",$"{State.Nations[partner].Name} acknowledged the completed assignment.",4);
                }
                else if(term==1)
                {
                    Set("strain",1);ChangeRelation(partner,n.Id,-3,2,"Deployment promise missed");
                    Minute(n,"Undermanned mission","The agreed three watches were missed.",-3);
                }
                break;
            }
            case 183 when term>0:
            {
                var resource=V("material")==1?R.Steel:R.Wood;
                if(term==1)
                {
                    Set("overtime",0);Set("partMade",0);
                    Add("strain");Minute(n,"Contract overdue","The shipment missed the deadline.",-3);
                    break;
                }
                int tally=Math.Min(resource==R.Steel?2000:6000,V("made")*1000+V("partMade")+NewOrdnance(n,resource));
                Set("made",tally/1000);Set("partMade",tally%1000);
                break;
            }
            case 184 when V("service")>0:
            {
                if(!State.Citizens.TryGetValue(V("service"),out var c) || c.Nation!=n.Id || c.Health<=0)
                {
                    Set("service",0);Set("days",0);Set("paid",0);Set("arrears",0);Set("frozen",0);
                    Minute(n,"Career roll","The recipient left the national roll.");
                    break;
                }
                if(term==0&&V("frozen")!=0)break;
                if(term==0 && c.Unit==null)
                {
                    if(V("paid")<3 && V("arrears")>0){Set("frozen",1);break;}
                    if(V("paid")<3)
                    {Set("service",0);Set("paid",0);Minute(n,"Career roll","Early demobilisation closed the post.");break;}
                    term=5;Set("days",5);Minute(n,"Pension","Demobilisation opened a pension.");
                }
                int due=term>0?1:2;
                if(n.Treasury<s.Reserve+due || V("arrears")>0)
                {
                    if(term>0)Set("days",term);
                    else if(V("arrears")+due<=20)Add("arrears",due);
                    else {Set("frozen",1);Minute(n,"Post suspended","Salary suspended until outstanding arrears are paid.",-1);}
                    if(term>0 && V("arrears")==0)Minute(n,"Pension suspended","The reserve prevented payment. Replenish the treasury.",-1);
                    break;
                }
                n.Spend(R.Gold,due);c.Wealth+=due;
                if(term==0){Add("paid");AddExperience(c,2+grade);}
                else
                {
                    Set("days",term-1);
                    if(term==1)
                    {
                        Set("service",0);Set("paid",0);Add("retired");
                        Minute(n,"Pension fulfilled",$"{c.PersonalName} received the final instalment.",3);
                    }
                }
                break;
            }
            case 185 when V("local")>0:
            {
                var district=DefenceTown(n,V("district"));
                if(district==null || Competitor(n,V("local")) is not {} c || c.Happiness<40 || c.Unit!=null ||
                    c.AgentMission!=0 || c.Migration!=null)
                {
                    Set("local",0);Set("district",0);Set("aid",0);Set("strain",0);
                    Minute(n,"Network closure","The coordinator stood down or the district was lost.");
                }
                else if(term==0 && V("strain")<4 && Occupant(district)!=null)
                {
                    if(V("aid")>0)
                    {
                        Add("aid",-1);Add("held");Add("strain");district.Loyalty=Math.Min(100,district.Loyalty+4);
                        Minute(n,"Civic relief",$"{district.Name} preserved its local council.",1);
                    }
                    else Set("strain",4);
                }
                break;
            }
            case 186 when V("captain")>0:
            {
                if(V("mate")>0)
                {
                    if(DefenceCaptain(n,V("ship"),V("mate")) is not {} mate||!DefenceWilling(mate))Set("mate",0);
                    else if(DefenceCaptain(n,V("ship"),V("captain"))==null)
                    {
                        Set("captain",mate.Id);Set("mate",0);Set("seaDays",0);Set("strain",0);Add("successions");
                        Minute(n,"Flagship succession",mate.PersonalName+" took political command. Sea service counts again from this appointment.",1);
                    }
                }
                if(DefenceCaptain(n,V("ship"),V("captain")) is {} c)
                {
                    var ship=State.Vessels[V("ship")];
                    if(ship.Moving || ship.Patrolling || ship.Escort!=null)
                    {
                        Add("seaDays");Set("strain",0);
                        if(V("seaDays")==3)Minute(n,"Naval delegates",$"{c.PersonalName} now has a claim to leadership.",2);
                    }
                    else Set("strain",Math.Min(6,V("strain")+1));
                }
                else {Set("strain",6);Set("seaDays",0);}
                break;
            }
            case 187:
            {
                if(V("supplyDays")>0)Add("supplyDays",-1);
                for(int i=V("plans")-1;i>=0;i--)
                {
                    var town=DefenceTown(n,V("area"+i));
                    if(town==null)
                    {
                        if(V("priority")==V("area"+i))Set("priority",0);
                        Add("plans",-1);Set("area"+i,V("area"+V("plans")));Set("trigger"+i,V("trigger"+V("plans")));
                        Minute(n,"Contingency closed","The assigned region left the national register.");
                    }
                }
                for(int pass=V("priority")>0?0:1;pass<=1;pass++)
                for(int i=V("plans")-1;i>=0;i--)
                {
                    if((V("area"+i)==V("priority"))!=(pass==0))continue;
                    var town=DefenceTown(n,V("area"+i))!;
                    bool siege=V("trigger"+i)==1;
                    if(siege?!UnderSiege(town):n.MealCoverage>=.95f)continue;
                    if(V("reserves")==0){Set("strain",1);continue;}
                    Add("reserves",-1);Add("responses");town.Loyalty=Math.Min(100,town.Loyalty+4);Set(siege?"days":"supplyDays",3);
                    if(V("theatres")==0){Set("first",town.Id);Set("theatres",1);}
                    else if(V("first")!=town.Id)Set("theatres",2);
                    Minute(n,"Contingency activated",$"{town.Name} · {(siege?"repair":"supply")} reserve released.",1);
                }
                break;
            }
            case 188 when term>0:
            {
                var guard=DefenceOfficer(n,V("guard"));
                if(guard!=null && DefenceWatch(guard,n,n.Capital,18+3*grade))Add("watches");
                if(V("watches")>=3 && guard!=null)
                {
                    Set("days",0);Set("guard",0);Add("honours");AddExperience(guard,8+grade);
                    guard.Happiness=Math.Min(100,guard.Happiness+5);
                    Minute(n,"Honour earned",$"{guard.PersonalName} completed the capital watch.",3);
                }
                else if(term==1)
                {
                    Set("strain",1);Minute(n,"Watch failed","The sash must be recalled.",-3);
                }
                break;
            }
            case 190 when V("layers")>0:
                if(V("haven")>0&&(!State.Buildings.TryGetValue(V("haven"),out var shelter)||!DefenceHaven(n,shelter)))
                {
                    Set("haven",0);Minute(n,"Fallback hall lost","The registered shelter is no longer safe.");
                }
                if(n.SeatLostDay>0 || State.Settlements.Values.Any(t=>t.Nation==n.Id && UnderSiege(t)))
                {
                    if(V("supplies")>0)
                    {
                        Add("supplies",-1);Set("days",2);
                        if(V("haven")>0 && Capacity(State.Buildings[V("haven")])>Residents(V("haven"))+ReservedBedsByHome().GetValueOrDefault(V("haven")))
                        {
                            Add("refugeDays");
                            if(SettlementOf(State.Buildings[V("haven")]) is {} destination)MandateLoyalty(destination,2);
                        }
                    }
                    else Set("strain",1);
                }
                break;
        }
    }
}

public sealed partial class NationPolicy
{
    internal static void DefenceEffects(SeatState s,Action<E,float> change)
    {
        int V(string k)=>s.Read(k);
        bool active=V("days")>0;
        switch(s.Number)
        {
            case 179 when active:change(E.Training,.12f);change(E.Happiness,-V("strain"));break;
            case 180:change(E.March,V("tradition")*.02f);if(active)change(E.Housebuilding,-.05f);break;
            case 181 when active:change(E.Siege,.16f);break;
            case 182:
            case 189:
                if(V("liaison")>0)change(E.Influence,.04f);
                if(active){change(E.Trade,-.06f);change(s.Number==182?E.Fortification:E.Recovery,.12f);}
                break;
            case 183 when active:change(E.Industry,.1f);change(E.Housebuilding,-.08f);break;
            case 184 when V("academy")>0:change(E.Training,.07f);if(V("arrears")>0)change(E.Happiness,-4);break;
            case 185 when V("local")>0 && V("strain")<4 && !active:change(E.Scouting,.08f);break;
            case 186:
                if(active)change(E.Shipbuilding,.12f);
                if(V("brief")>0 && V("strain")<4)
                {change(E.Sailing,V("brief")==1?.12f:-.04f);change(E.Trade,V("brief")==2?.12f:-.04f);}
                break;
            case 187:if(active)change(E.Repairs,.16f);if(V("supplyDays")>0)change(E.Hauling,.12f);break;
            case 188 when active:change(E.Influence,.09f);change(E.Fortification,.06f);break;
            case 190:change(E.Fortification,V("layers")*.05f);change(E.Trade,-V("layers")*.02f);if(active)change(E.Repairs,.16f);break;
        }
    }
}
