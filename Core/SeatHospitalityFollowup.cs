using B=Sovereign.Core.BuildingKind;
using F=Sovereign.Core.FoodKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class Stewardship
    {
        IEnumerable<Citizen> GuestsAt(Point at)=>Willing().Where(c=>c.Position.DistanceTo(at)<=20+era*5&&sim.SameShore(c.Position,at));
        void HospitalityDecisions()
        {
            switch(s.Number)
            {
                case 454 when R("open")!=0:
                {
                    var volunteer=GuestsAt(n.Capital).Where(c=>c.Fatigue<55&&c.Id!=R("lastCook")).MinBy(c=>c.Fatigue);
                    Choice("cohost","Arrange a volunteer cooking shift",
                        $"Use {Contents(F.Bread,F.Vegetables)} and 14 effort from {volunteer?.PersonalName??"a volunteer"} in place of one kitchen credit. Take turns. Prepared food lasts two serving days.",0,
                        R("fund")==0?12:0,()=>{
                            Cook(F.Bread,F.Vegetables);volunteer!.Fatigue+=14;Set("lastCook",volunteer.Id);
                            Set("portions",2);Set("expires",Day+3);Add("shifts");
                        },R("portions")!=0||volunteer==null||!Ingredients(F.Bread,F.Vegetables)?"Needs a fresh cook, spare ingredients and an empty pot.":null);
                    break;
                }
                case 455 when Booked&&Site("house") is {} house&&Worker("guest") is {} guest:
                    Choice("breakfast","Offer a late check-out",
                        $"Serve {guest.PersonalName} {Contents(F.Fruits)}. Add two days to provide the original dinners and restore twelve fatigue. Breakfast earns no evening credit.",0,
                        R("due")-Day<=2||guest.Fatigue>50?12:0,()=>{
                            Cook(F.Fruits);Serve([guest],5);guest.Fatigue=Math.Max(0,guest.Fatigue-12);
                            Set("breakfast",1);Add("due",2);Add("extensions");
                        },R("breakfast")!=0||!GuestsAt(house.Position).Contains(guest)||!Ingredients(F.Fruits)?"One breakfast per stay with fruit and an attending guest.":null);
                    break;
                case 456 when R("catch")>0:
                {
                    var smoker=GuestsAt(n.Capital).Where(c=>c.Fatigue<55).MinBy(c=>c.Fatigue);
                    Choice("smoke","Smoke the landed catch",
                        $"Use two timber and eight fatigue from {smoker?.PersonalName}. Preserve this landing an extra {2+era} days without changing its recorded species.",0,
                        R("fresh")-Day<=1?13:0,()=>{
                            Pay(Resource.Wood,2);smoker!.Fatigue+=8;Add("fresh",2+era);Set("smoked",1);Add("cures");
                        },R("smoked")!=0||smoker==null||!Has(Resource.Wood,2)?"One curing per catch. A local cook and timber required.":null);
                    break;
                }
                case 457 when R("open")>0:
                    Choice("pulse","Substitute a mixed pulse course",
                        $"Use {Contents(F.Legumes,F.Vegetables)} as an alternate protein course without relying on the usual bean supplier. Clear one pressure.",0,
                        !Ingredients(F.Beans)?12:0,()=>{
                            Cook(F.Legumes,F.Vegetables);Set("diet",R("diet")|2);Risk(-1);Add("pulses");
                        },(R("diet")&2)!=0||!Ingredients(F.Legumes,F.Vegetables)?"Requires both ingredients and an open protein slot.":null);
                    break;
                case 458 when R("temper")==3:
                {
                    var client=GuestsAt(n.Capital).Where(c=>c.Wealth>=12&&c.Happiness>=70&&c.Id!=R("client")).MaxBy(c=>c.Wealth);
                    Choice("privateSale","Fill a private praline order",
                        $"Sell the luxury batch to {client?.PersonalName??"a willing buyer"} for three personal gold and six happiness. Forego public premium recognition.",0,
                        n.Treasury<s.Reserve+12?13:0,()=>{
                            client!.Wealth-=n.Store(Resource.Gold,3,float.PositiveInfinity);Thank(client,6);
                            Set("client",client.Id);Set("temper",0);Add("orders");Add("batches");
                        },client==null?"Needs a different happy local customer with at least twelve gold.":null);
                    break;
                }
                case 459 when R("stock")>0:
                {
                    var recipient=GuestsAt(n.Capital).Where(c=>c.Fatigue>=30||c.Hunger>=8).MaxBy(c=>c.Fatigue);
                    Choice("sample","Offer a scoop before a thaw",
                        $"Give one serving to {recipient?.PersonalName??"a tired resident"} and relieve twelve fatigue. This earns no sales credit.",0,
                        R("cold")<=3?14:0,()=>{
                            Add("stock",-1);Add("samples");Serve([recipient!],5);recipient!.Fatigue=Math.Max(0,recipient.Fatigue-12);
                        },recipient==null?"Requires a tired or hungry local resident.":null);
                    break;
                }
                case 460 when Booked:
                {
                    var residents=GuestsAt(n.Capital).Where(c=>c.Hunger>=8).OrderByDescending(c=>c.Hunger).Take(2).ToArray();
                    Choice("draw","Release preserved stock early",
                        "Use two sealed jars on hungry households. Lose the current contract and two trust. The distribution does not count as a scheduled delivery.",0,
                        residents.Length==2&&!Meals?15:0,()=>{
                            Add("jars",-2);Serve(residents,7);Set("due",0);Add("emergency",2);
                            Report("Early draw","The guild released two jars to local households.",-2);
                        },residents.Length<2||R("jars")<2?"Needs two sealed jars and two hungry neighbours.":null);
                    break;
                }
                case 461 when Booked&&Site("field") is {} farm:
                {
                    var farmer=GuestsAt(farm.Position).Where(c=>c.Workplace==farm.Id&&c.Fatigue<65).MinBy(c=>c.Wealth);
                    Choice("glean","Host a fieldworker’s breakfast",
                        $"Spend {Contents(F.Potatoes)} and pay {farmer?.PersonalName??"a farm worker"} two gold. Add three days for collection. A productive shift is still needed.",2,
                        R("due")-Day<=2?14:0,()=>{
                            Cook(F.Potatoes);farmer!.Wealth+=2;Serve([farmer],5);Set("breakfast",1);Add("due",3);Add("breakfasts");
                        },R("breakfast")!=0||farmer==null||!Ingredients(F.Potatoes)||!sim.SiteOperational(farm)?"Requires a nearby assigned farmer, an active field and an unclaimed breakfast.":null);
                    break;
                }
                case 462 when Booked&&R("entry2")>0:
                {
                    var judge=GuestsAt(n.Capital).Where(c=>c.Id!=R("first")&&c.Id!=R("second")&&c.Fatigue<60).MaxBy(c=>c.Experience);
                    Choice("juror","Appoint a public juror",
                        $"Pay {judge?.PersonalName??"a neighbour"} two gold. If available for judging, their cultural preference adds three points to the matching dish. An absentee has no influence.",2,
                        R("entry1")!=R("entry2")?11:0,()=>{
                            judge!.Wealth+=2;Set("juror",judge.Id);Set("favourite",1+(int)judge.Culture%2);Add("juries");
                        },judge==null||R("juror")!=0?"One independent local juror after both dishes are ready.":null);
                    if(R("juror")>0)b!.Describe(b.Title,b.Briefing+$"\nJuror {Worker("juror")?.PersonalName??"absent"} favours dish {R("favourite")}.");
                    break;
                }
                case 463 when Booked:
                {
                    int partner=R("partner")-1;
                    var learner=GuestsAt(n.Capital).Where(c=>c.Fatigue<55).MinBy(c=>c.CareerStudy?.Work??0);
                    Choice("seminar","Hold a culinary exchange lesson",
                        $"Pay {learner?.PersonalName??"a local learner"} two gold to study the visiting recipe. Gain {3+era} study. Use one day of the remaining exchange.",2,
                        R("due")-Day>3?11:0,()=>{
                            learner!.Wealth+=2;learner.Fatigue+=6;Set("learner",learner.Id);Add("due",-1);Add("study",3+era);
                            if(sim.HasAges)
                            {
                                var training=learner.CareerStudy??=new(){Field=ResearchField.Culture};
                                training.Work=Math.Min(1000000,training.Work+3+era);training.TrainedDay=Day;
                            }
                        },learner==null||R("learner")!=0||R("due")<=Day+2||!sim.HasDiplomacy||!sim.ValidParties(n.Id,partner)||
                            sim.MayFight(n.Id,partner)||sim.TradeRestricted(n.Id,partner)||!sim.LiveTreaties(n.Id,partner,TreatyKind.ResearchPact).Any()?
                            "Needs an available learner, a live agreement and three days left.":null);
                    break;
                }
                case 464 when R("portions")>=2:
                {
                    var pair=sim.Trials(n).Where(c=>CareReceiver(n,c)&&c.Hunger>=10&&c.Id!=R("last")&&
                        c.Position.DistanceTo(n.Capital)<=20+era*4&&sim.SameShore(c.Position,n.Capital)).OrderByDescending(c=>c.Hunger).ToArray();
                    var first=pair.FirstOrDefault();var other=pair.FirstOrDefault(c=>HouseholdAccount(c)!=HouseholdAccount(first!));
                    Choice("neighbours","Serve two households together",
                        $"One relief credit delivers both portions to {first?.PersonalName} and {other?.PersonalName} in different households. Ease four pressure.",0,
                        pair.Length>=2?12:0,()=>{
                            Add("fund",-1);Set("portions",0);Set("last",other!.Id);Serve([first!,other],6);Add("recipients",2);Add("pairs");Risk(-4);
                        },other==null||R("fund")==0?"Requires hungry residents of two nearby households and a spare credit.":null);
                    break;
                }
                case 465 when Booked:
                {
                    var cook=GuestsAt(n.Capital).Where(c=>c.Fatigue<50).MinBy(c=>c.Fatigue);
                    var meal=R("event") switch{1=>F.Bread,2=>F.MilitaryRations,_=>F.PreparedMeals};
                    Choice("double","Hire a second catering cook",
                        $"Pay {cook?.PersonalName??"a local cook"} two gold and ten fatigue to prepare two trays together. Consume {Contents(meal,meal)}.",2,
                        R("due")-Day<=R("event")+1-R("trays")?14:0,()=>{
                            Cook(meal,meal);cook!.Wealth+=2;cook.Fatigue+=10;Set("kitchenAid",cook.Id);Add("trays",2);Add("doubles");
                        },R("kitchenAid")>0||cook==null||R("trays")+2>R("event")+1||!Ingredients(meal,meal)?"Requires an unclaimed double shift, two missing trays and all ingredients.":null);
                    break;
                }
            }
        }
    }
}
