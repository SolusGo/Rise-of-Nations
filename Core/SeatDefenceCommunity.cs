using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private bool CoordinatedBattery(Nation n,int gunId,int secondId)
    {
        if(gunId==secondId)return false;
        var allocated=new HashSet<int>();
        bool ReadyGun(int id)
        {
            if(DefenceOfficer(n,id) is not {} gun||!HeavyGun(gun)||!ArtilleryReady(gun)||gun.Moving||
                gun.Field is not {UnderOrders:true}||InWing(gun) is not {Packed:false} wing||wing.Nation!=n.Id)return false;
            var crew=GatherCrew(gun,wing,allocated);
            if(crew.Count==0)return false;
            if(crew.Second!=null)allocated.Remove(crew.Second.Id);
            return true;
        }
        return ReadyGun(gunId)&&ReadyGun(secondId);
    }

    private bool DefenceHaven(Nation n,Building house)=>house.Nation==n.Id&&house.Kind==B.House&&SiteOpen(house)&&
        !NeedsConstruction(house)&&SettlementOf(house) is {} town&&town.Nation==n.Id&&town.AbandonedDay==null&&!UnderSiege(town);

    private void DefenceCommunity(Nation n,SeatBoard b)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        int grade=DefenceGrade(n);
        switch(s.Number)
        {
            case 185:
            {
                var district=DefenceTown(n,V("district"));
                if(district==null||Occupant(district)==null)return;
                var volunteer=Competitor(n,V("local"));
                var household=Trials(n).Where(c=>c!=volunteer&&MandateCivilian(c)&&HomeTown(c.Home)==district.Id&&
                    c.Migration==null&&!SamePriorHousehold(c)&&c.Position.DistanceTo(district.Center)<=20+grade*5)
                    .OrderBy(c=>c.Wealth).ThenByDescending(c=>c.Hunger).FirstOrDefault();
                b.Offer("relief","Pay an occupied household",
                    $"Pay two treasury gold to {household?.PersonalName??"a district resident"}. Use one relief grant and one point of coordinator endurance. The same household cannot receive two consecutive awards.",2,
                    V("days")>0||V("strain")>=4||V("aid")==0?"Rest and replenish the relief network.":volunteer==null||!MandateCivilian(volunteer)||
                    volunteer.Migration!=null||volunteer.Happiness<40?"A willing coordinator is required.":household==null?"No other local household found.":
                    n.Treasury<s.Reserve+2?"Restore funds above the reserve.":null,
                    household?.Wealth<3&&V("aid")>=2&&V("strain")<=2?91:0,()=>{
                        household!.Wealth+=2;household.Happiness=Math.Min(100,household.Happiness+5+grade);
                        s.Add("aid",-1);s.Add("strain",1);s.Set("lastFamily",household.Household);s.Set("lastPerson",household.Id);s.Add("relief",1);
                        return district.Name+" recorded a payment to "+household.PersonalName+".";
                    });
                bool SamePriorHousehold(Citizen c)=>c.Household==0?c.Id==V("lastPerson"):c.Household==V("lastFamily");
                break;
            }
            case 186:
            {
                var captain=DefenceCaptain(n,V("ship"),V("captain"));
                if(captain==null)return;
                var ship=State.Vessels[V("ship")];
                var deputy=ship.Crew.Where(id=>id!=captain.Id).Select(id=>DefenceCaptain(n,ship.Id,id)).OfType<Citizen>()
                    .Where(DefenceWilling).MaxBy(c=>c.ServiceDays);
                if(V("mate")>0)DefenceExtra(b,"Flag deputy · "+(DefenceCaptain(n,ship.Id,V("mate"))?.PersonalName??"absent"));
                b.Offer("mate","Appoint a flag deputy",
                    $"After two sea days, pay {deputy?.PersonalName??"another sailor"} two gold. If the captain leaves the vessel, the serving deputy takes political responsibility and starts a fresh sea record.",2,
                    V("mate")!=0?"A deputy is in office.":V("seaDays")<2||deputy==null?"Requires two active sea days and another willing crew member.":
                    n.Treasury<s.Reserve+2?"Respect the treasury reserve.":null,85,()=>{
                        deputy!.Wealth+=2;s.Set("mate",deputy.Id);return deputy.PersonalName+" entered the naval council.";
                    });
                break;
            }
            case 187:
            {
                if(V("plans")<2)return;
                var priority=DefenceTown(n,V("priority"));
                DefenceExtra(b,"First reserve claim · "+(priority?.Name??"latest plan first"));
                for(int i=0;i<V("plans");i++)
                {
                    var target=DefenceTown(n,V("area"+i));
                    if(target==null||target==priority)continue;
                    bool urgent=V("trigger"+i)==1?UnderSiege(target):n.MealCoverage<.95f;
                    b.Offer("first-"+target.Id,"Prioritise "+target.Name,
                        $"Check {target.Name} before any other claim on the same reserve. A new preference costs one authority. Other districts still receive any stock left.",0,
                        null,urgent&&V("reserves")<V("plans")&&V("reserves")>0&&
                            (priority==null||priority.Loyalty>target.Loyalty+5)?96:0,()=>{
                            s.Set("priority",target.Id);s.Legitimacy=Math.Max(0,s.Legitimacy-1);
                            return target.Name+" holds the first claim whenever its trigger applies.";
                        });
                }
                break;
            }
            case 188:
            {
                if(V("days")==0)return;
                var guard=DefenceOfficer(n,V("guard"));
                int radius=18+grade*3;
                var reserve=_people.Around(n.Capital,radius).Where(c=>c.Id!=V("guard")&&c.Id!=n.Leader?.Citizen&&
                    DefenceWatch(c,n,n.Capital,radius)&&DefenceHalt(n,c)).OrderBy(c=>c.Fatigue).ThenBy(c=>c.Id).FirstOrDefault();
                b.Offer("substitute","Transfer the ceremonial watch",
                    $"Give {reserve?.PersonalName??"a replacement"} a second insignia. Retain at most one completed watch and add one day to the original term. Only one handover is allowed.",0,
                    V("substitute")!=0||V("insignia")==0?"Requires another insignia and an unused handover.":
                    reserve==null?"A rested, supplied replacement must be in the capital.":null,
                    guard==null||!DefenceWatch(guard,n,n.Capital,radius)?91:0,()=>{
                        s.Set("substitute",V("guard"));s.Set("guard",reserve!.Id);s.Add("insignia",-1);
                        s.Set("watches",Math.Min(1,V("watches")));s.Add("days",1);
                        return reserve.PersonalName+" took the unfinished watch.";
                    });
                break;
            }
            case 190:
            {
                if(V("layers")==0)return;
                if(V("haven")>0)
                {
                    DefenceExtra(b,$"Reception house #{V("haven")} · {V("refugeDays")} emergency days with room.");
                    b.Offer("closeHaven","Withdraw the reception service",
                        "Allow a different house to serve. No supplies are reclaimed and all residents keep their homes.",0,null,0,()=>{
                            s.Set("haven",0);return "The reception service was released.";
                        });
                    break;
                }
                var reserved=ReservedBedsByHome();
                var host=ReviewSites(n.Id).Where(x=>DefenceHaven(n,x)&&Capacity(x)>Residents(x.Id)+reserved.GetValueOrDefault(x.Id))
                    .OrderBy(x=>SettlementOf(x)!.Capital).ThenBy(x=>x.Id).FirstOrDefault();
                var door=host==null?n.Capital:BuildingEntrance(host);
                b.Offer("haven","Register a reception house",
                    $"Use two wood at house #{host?.Id} in {(host==null?"a safe district":SettlementOf(host)!.Name)}. During a supplied emergency, an open bed improves district loyalty by two daily. Beds and evacuation routes still use normal allocation.",0,
                    host==null?"Build a spare house beyond the siege.":!CanPayNearby(n.Id,new(){[R.Wood]=2},door)?"Bring two local timber to the reception house.":null,
                    n.Amount(R.Wood)>=10||n.SeatLostDay>0?86:0,()=>{
                        SpendNear(n.Id,R.Wood,2,door);s.Set("haven",host!.Id);return $"House #{host.Id} opened a reception service.";
                    });
                break;
            }
        }
    }
}
