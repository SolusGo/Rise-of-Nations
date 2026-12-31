using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static bool DefenceWilling(Citizen c)=>c.Happiness>=45&&c.UnpaidServiceDays==0&&c.ShortMeals==0&&
        c.Hunger<20&&c.Health>=40&&c.Field is not {Routed:true};
    private bool DefenceHalt(Nation n,Citizen c)=>DefenceFit(c,n)&&DefenceWilling(c)&&
        c.Fatigue<70&&!c.Moving&&c.Activity is not (Activity.Fighting or Activity.Training)&&
        c.CombatAim==null&&c.NextAttack<=Time&&(!HasLocalInventories||FieldDays(c)>=1);
    private static void DefenceExtra(SeatBoard b,string text)=>b.Describe(b.Title,b.Briefing+"\n"+text);

    private void DefenceOperations(Nation n,SeatBoard b)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        int days=V("days"),grade=DefenceGrade(n);
        bool funded=n.MealCoverage>=.95f&&n.MissedPay is not {Count:>0}&&n.SeatLostDay==0;
        switch(s.Number)
        {
            case 179:
            {
                if(V("victor")==0||V("strain")==0)return;
                var winner=DefenceOfficer(n,V("victor"));
                var rival=DefenceOfficer(n,V("runner"));
                bool Eligible(Citizen? c)=>c!=null&&DefenceCommander(n,c)&&DefenceHalt(n,c);
                var trainees=new List<Citizen>();
                if(Eligible(winner)&&Eligible(rival))
                    foreach(var coach in new[]{winner!,rival!})
                    {
                        var pupil=State.Companies[coach.Company].Members.Select(id=>DefenceOfficer(n,id))
                            .OfType<Citizen>().Where(c=>c.Company==coach.Company&&c.Id!=coach.Id&&DefenceHalt(n,c)&&
                                c.Position.DistanceTo(coach.Position)<=12+grade*2).MinBy(c=>c.Experience);
                        if(pupil!=null)trainees.Add(pupil);
                    }
                DefenceExtra(b,$"Runner-up {rival?.PersonalName??"vacant"} · joint clinics {V("clinics")}.");
                b.Offer("clinic","Hold a joint company clinic",
                    $"Both commanders train a nearby junior. Each junior earns {3+grade} experience. Clear rivalry at the cost of one consecutive win. Each commander takes six fatigue.",2,
                    trainees.Count!=2||winner==null||rival==null||winner.Company==rival.Company?"Needs the last two commanders and a rested pupil in each company.":
                    V("wins")<1?"The games have no champion.":null,funded&&V("wins")==1?104:0,()=>{
                        foreach(var c in trainees)AddExperience(c,3+grade);
                        winner!.Fatigue+=6;rival!.Fatigue+=6;s.Add("wins",-1);s.Add("clinics",1);s.Set("strain",0);
                        return $"The two companies shared instruction with {trainees[0].PersonalName} and {trainees[1].PersonalName}.";
                    });
                break;
            }
            case 180:
            {
                var (pen,herd)=DefenceStud(n);
                int held=V("reserve");
                DefenceExtra(b,$"Additional remount reserve {held} · rearing days {V("rested")}.");
                b.Offer("holdStud","Reserve one additional brood horse",
                    "Withhold a spare adult from remount issues. A staffed stud with pasture at least 35% and herd health at least 60% recovers two health points daily. Other husbandry orders remain unchanged.",2,
                    days==0||herd==null||pen==null||herd.Adults<=Math.Max(2,herd.Protected)||herd.Pasture<.35f||herd.Health<.6f?"Requires a funded stud, healthy pasture and a spare adult.":
                    held!=0?"One extra adult is already reserved.":null,funded&&herd?.Health<.8f?95:0,()=>{
                        s.Set("reserve",1);s.Set("pen",pen!.Id);return "The breeding book temporarily withheld one remount.";
                    });
                if(held>0)b.Offer("releaseStud","Release the additional horse",
                    "Return the reserve horse to the available remount count. Protected stock is still excluded.",0,null,
                    herd?.Health>=.95f||FightingWar(n.Id)?97:0,()=>{
                        s.Set("reserve",0);return "Additional breeding protection ended.";
                    });
                break;
            }
            case 181:
            {
                if(V("gun")==0)return;
                var gun=DefenceOfficer(n,V("gun"));
                var crew=gun!=null&&HeavyGun(gun)&&InWing(gun) is {Packed:false} wing?GatherCrew(gun,wing):default;
                var loader=crew.First;
                DefenceExtra(b,$"Advanced loading lessons {V("lessons")} · specialist {DefenceOfficer(n,V("specialist"))?.PersonalName??"none"}.");
                b.Offer("loading","Qualify a loading specialist",
                    $"Use one range kit and one nearby iron. {loader?.PersonalName??"A loader"} earns {4+grade} experience and six fatigue. The gun must remain deployed. Requires a fresh crew certification each time.",0,
                    gun==null||loader==null||!DefenceHalt(n,gun)||!DefenceHalt(n,loader)||!ArtilleryReady(gun)||gun.Field is not {UnderOrders:true}?
                    "Return a certified gun and available loader to position.":V("kits")==0||V("lessons")>=V("crews")?"Needs a kit and an unused crew certificate.":
                    !CanPayNearby(n.Id,new(){[R.Iron]=1},gun.Position)?"Deliver an iron fitting to the battery.":null,
                    n.Amount(R.Iron)>=4&&V("kits")>=3?91:0,()=>{
                        SpendNear(n.Id,R.Iron,1,gun!.Position);s.Add("kits",-1);s.Add("lessons",1);
                        s.Set("specialist",loader!.Id);loader.Fatigue+=6;AddExperience(loader,4+grade);
                        return $"{loader.PersonalName} qualified at gun #{gun.Id}.";
                    });
                break;
            }
            case 182:case 189:DefenceDiplomaticDuty(n,b);break;
            case 183:
            {
                if(V("kits")<2)return;
                var unit=_people.Around(n.Capital,24).Where(c=>DefenceHalt(n,c)&&c.Company!=0&&
                    c.Position.DistanceTo(n.Capital)<=24&&SameShore(c.Position,n.Capital)&&NeedsRepair(c)&&
                    ActiveCompany(n.Id,c.Company)!=null).OrderByDescending(c=>c.EquipmentWear).ThenBy(c=>c.Id).FirstOrDefault();
                b.Offer("refit","Return ordnance kits for repairs",
                    $"Consume two mobilisation kits and one nearby iron. Repair {RepairThreshold} wear on {unit?.PersonalName??"a company soldier"} without changing equipment or orders.",0,
                    unit==null?"Halt an equipped company member with at least 40 wear near the capital.":
                    !CanPayNearby(n.Id,new(){[R.Iron]=1},unit.Position)?"Provide one iron near the unit.":null,
                    n.Amount(R.Iron)>1?99:0,()=>{
                        SpendNear(n.Id,R.Iron,1,unit!.Position);unit.EquipmentWear-=RepairThreshold;s.Add("kits",-2);s.Add("refits",1);
                        return $"{unit.PersonalName} received a repair. Mobilisation training was deferred.";
                    });
                break;
            }
            case 184:
            {
                int debt=V("arrears");
                if(debt>1&&Competitor(n,V("service")) is {} employee)
                    b.Offer("partPay","Pay one disputed gold",
                        $"Pay {employee.PersonalName} one gold above reserve. The balance remains due. New salary accrues until retirement or release.",0,
                        n.Treasury<s.Reserve+1?"Restore funds above the reserve.":null,
                        n.Treasury<s.Reserve+debt?98:0,()=>{
                            n.Spend(R.Gold,1);employee.Wealth++;s.Add("arrears",-1);s.Add("instalments",1);
                            return $"{employee.PersonalName} received one gold. {V("arrears")} remains due.";
                        });
                if(days==0&&V("service")>0&&debt>0)
                    b.Offer("freeze","Suspend the career post",
                        "Stop the supplementary salary and instruction while keeping existing arrears payable. Once settled, the post reopens for an active soldier. Ordinary pay and orders continue.",0,
                        V("frozen")==1?"Already suspended.":null,n.Treasury<s.Reserve+debt?102:0,()=>{
                            s.Set("frozen",1);return "The career post is suspended until arrears are settled.";
                        });
                if(V("frozen")==1)DefenceExtra(b,"Supplementary pay and training are suspended pending settlement.");
                break;
            }
            default:DefenceCommunity(n,b);break;
        }
    }

    private void DefenceDiplomaticDuty(Nation n,SeatBoard b)
    {
        var s=n.Seat;
        if(s.Read("days")==0)return;
        bool peace=s.Number==189;
        int partner=s.Read("ally")-1,grade=DefenceGrade(n);
        // Resolve consent and fog before reading a host location for offers.
        if(!DefenceConsent(n,partner,peace)||!State.Settlements.TryGetValue(s.Read("region"),out var region)||
            region.Nation!=(peace?partner:n.Id)||region.AbandonedDay!=null||Occupant(region)!=null||
            peace&&HasReconnaissance&&VisibilityAt(n.Id,region.Center)!=Sight.Visible)return;
        int radius=24+4*grade;
        var troops=_people.Around(region.Center,radius).Where(c=>DefenceWatch(c,n,region.Center,radius)&&DefenceWilling(c)).ToArray();
        if(peace)
        {
            var patient=troops.Where(c=>c.Health<Rules.Units[c.Unit!.Value].Health).MinBy(c=>c.Health);
            var orderly=troops.Where(c=>c!=patient&&c.Health>=60&&c.Fatigue<55).MinBy(c=>c.Fatigue);
            b.Offer("outreach","Hold a peacekeeping aid day",
                $"Treat {patient?.PersonalName??"an injured peacekeeper"} for up to {8+2*grade} health under the access agreement. The helper takes eight fatigue. Improve allied relations by two. Attendance is counted separately.",3,
                s.Read("assistance")>0?"Aid already funded during this mandate.":patient==null||orderly==null?"A wounded and a rested peacekeeper must be on site.":null,
                patient!=null&&patient.Health<65?92:0,()=>{
                    patient!.Health=Math.Min(Rules.Units[patient.Unit!.Value].Health,patient.Health+8+2*grade);
                    orderly!.Fatigue+=8;s.Set("assistance",1);s.Add("outreach",1);
                    ChangeRelation(partner,n.Id,2,-1,"Joint care during peacekeeping");
                    return $"{orderly.PersonalName} assisted {patient.PersonalName} in {region.Name}.";
                });
        }
        else
        {
            var other=State.Settlements.Values.Where(t=>t.Nation==n.Id&&t.Id!=region.Id&&t.AbandonedDay==null&&Occupant(t)==null&&
                t.Center.DistanceTo(region.Center)>radius).MinBy(t=>t.Loyalty);
            var second=other==null?null:_people.Around(other.Center,radius).FirstOrDefault(c=>DefenceWatch(c,n,other.Center,radius)&&
                DefenceWilling(c)&&!troops.Contains(c));
            b.Offer("auxiliary","Cover a second allied district",
                $"Require distinct local watches in {region.Name} and {other?.Name??"another district"}. Restore six loyalty in the second district. The main three-day agreement remains in force.",2,
                s.Read("assistance")>0?"One extension per plan.":troops.Length==0||second==null?"Halt separate supplied watches at both districts.":null,
                other?.Loyalty<75?92:0,()=>{
                    MandateLoyalty(other!,6);s.Set("assistance",1);s.Add("jointWatches",1);
                    ChangeRelation(partner,n.Id,2,0,"Extended the regional defence watch");
                    return $"{second!.PersonalName} extended the defensive plan to {other!.Name}.";
                });
        }
    }
}
