using F=Sovereign.Core.FoodKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class Stewardship
    {
        void KitchenDecisions()
        {
            void Note(string message)=>b!.Describe(b.Title,b.Briefing+"\n"+message);
            IEnumerable<Citizen> Nearby(Point point)=>Willing().Where(c=>c.Fatigue<60&&c.Position.DistanceTo(point)<=18+4*era&&sim.SameShore(c.Position,point));
            switch(s.Number)
            {
                case 442 when Booked&&Town() is {} town:
                {
                    var aide=Nearby(town.Center).Where(c=>c.Id!=R("baker")).MinBy(c=>c.Wealth);
                    Choice("nightOven","Add an evening oven shift",
                        $"Pay {aide?.PersonalName??"an assistant"} two gold. Two consenting bakers with eight spare fatigue can keep the oven hot for the next batch without a fresh timber charge.",2,
                        n.Amount(Resource.Wood)<10?15:0,()=>{
                            aide!.Wealth+=2;Set("aide",aide.Id);
                        },R("aide")!=0||aide==null||Worker("baker")==null?"One rested local assistant per batch.":null);
                    break;
                }
                case 443 when Booked&&Worker("host") is {} host:
                {
                    var taster=Nearby(host.Position).Where(c=>c!=host).MaxBy(c=>c.Happiness);
                    Choice("cup","Invite a regular to taste",
                        $"Serve {taster?.PersonalName??"a guest"} one sample from {Contents(F.Nuts)} to lighten a roast by one grade and improve their happiness by six. The supplier is unchanged.",0,
                        R("roast")>1+(SeasonIndex+n.Id)%3?14:0,()=>{
                            Cook(F.Nuts);Add("roast",-1);Set("taster",taster!.Id);Serve([taster],6);Add("samples");
                        },R("roast")<=1||R("taster")>0||taster==null||!Ingredients(F.Nuts)?"One local tasting per medium or dark roast with spare roasting stock.":null);
                    break;
                }
                case 444 when Booked&&Worker("master") is {} master&&Worker("pupil") is {} pupil:
                    Choice("test","Run a practical kitchen lesson",
                        $"Use {Contents(F.Roots)} and six fatigue from each participant for one tuition credit. The final examination still needs a complete unknown recipe.",0,
                        Meals&&R("tuition")==1?12:0,()=>{
                            Cook(F.Roots);master.Fatigue+=6;pupil.Fatigue+=6;Add("tuition");Add("practicals");
                        },R("tuition")!=1||master.Fatigue>=60||pupil.Fatigue>=60||master.Position.DistanceTo(pupil.Position)>16+era*4||
                        !sim.SameShore(master.Position,pupil.Position)||!Ingredients(F.Roots)?"Needs one completed class, two rested cooks together and the ingredients.":null);
                    break;
                case 445 when R("milk")==3&&Worker("agent") is {} agent:
                {
                    var residents=Nearby(agent.Position).Where(c=>c!=agent&&c.Hunger>=6).OrderByDescending(c=>c.Hunger).Take(3).ToArray();
                    Choice("share","Distribute the collected milk",
                        "Give the entire collection to three hungry local residents while fresh. Gain four happiness each and ease three pressure. Forgo dairy processing.",0,
                        R("fresh")<8||Crisis?16:0,()=>{
                            Serve(residents,4);Set("routePen",0);Set("milk",0);Set("due",0);Risk(-3);Add("served",3);Report("Milk round","Three neighbours shared the fresh batch.",2);
                        },residents.Length<3||R("fresh")<5||Pantry!=R("source")?"Requires three hungry neighbours and fresh milk at the original pantry.":null);
                    break;
                }
                case 446 when Booked:
                {
                    var stock=sim.HasFood?sim.WildById(R("shoal")):null;
                    Choice("sanctuary","Close the season early",
                        "After a qualifying landing, stop the licence and close the grounds for six days. Clear four pressure and gain regional goodwill instead of a completed season.",0,
                        stock!=null&&stock.Count<=Math.Max(2,stock.Capacity/3)+1?15:0,()=>{
                            Set("closed",Day+6);Set("due",0);Set("quota",1);Add("closures");Risk(-4);
                            Report("Voluntary closure","The fishery reserved the remaining season for recovery.",3);
                        },R("landed")==0?"Requires a recorded catch.":null);
                    break;
                }
                case 447 when Booked&&R("treaty")>0:
                {
                    var agreement=sim.State.Treaties.GetValueOrDefault(R("treaty"));
                    Choice("crate","Repack the export blend",
                        "Use three timber to extend the trade deadline by three days. An actual paid shipment must arrive before the agreement ends.",0,
                        R("due")-Day<=2?13:0,()=>{
                            Pay(Resource.Wood,3);Set("crated",1);Add("due",3);Add("crates");
                        },agreement==null||agreement.Ended!=null||agreement.Expires<=R("due")?"Requires a supply contract valid beyond the current deadline.":
                        R("crated")!=0||!Has(Resource.Wood,3)?"One crate per route with three local timber.":null);
                    break;
                }
                case 448 when Town() is {} district&&Site("hall") is {} hall:
                {
                    int key=district.Id%4;
                    var guide=Nearby(hall.Position).Where(c=>sim.AtHomeIn(c,district)).MaxBy(c=>c.Age);
                    Choice("guide","Host a neighbourhood tasting",
                        $"Pay {guide?.PersonalName??"a local guide"} two gold and serve {Contents(F.Honey)}. Let the district try honey tea immediately. Further sessions can change its preference.",2,
                        R("served")>0&&(R("served")&4)==0?12:0,()=>{
                            Cook(F.Honey);guide!.Wealth+=2;Serve([guide]);Set("place"+key,district.Id);Set("taste"+key,3);
                            Set("last"+key,3);Set("sips"+key,0);Add("tastings");
                        },Booked||guide==null||!Ingredients(F.Honey)||R("place"+key)==district.Id&&R("taste"+key)==3?
                            "Requires an idle venue, a resident guide, honey and a different preferred blend.":null);
                    break;
                }
                case 449 when Booked&&Worker("keeper") is {} keeper:
                    Choice("rack","Rack the vintage",
                        "Lose two quality and add six keeper fatigue to preserve this lot for three more days. Available once before expiry.",1,
                        R("due")-Day<=2&&R("quality")<10?16:0,()=>{
                            Add("quality",-2);keeper.Fatigue+=6;Set("racked",1);Add("due",3);Add("rackings");
                        },R("racked")!=0||R("quality")<5||keeper.Fatigue>=60?"Requires five quality and a rested keeper.":null);
                    break;
                case 450 when Booked&&Worker("cook") is {} cook:
                {
                    var poor=sim.Trials(n).Where(c=>c!=cook&&CareReceiver(n,c)&&c.Hunger>=10&&c.Position.DistanceTo(n.Capital)<22&&
                        sim.SameShore(c.Position,n.Capital)).OrderBy(c=>c.Wealth).Take(2).ToArray();
                    Choice("voucher","Offer both counter meals to hungry residents",
                        "Use both prepared portions on the two poorest hungry neighbours. Restore extra happiness and ease three pressure. This interrupts the standard service streak.",0,
                        Crisis||poor.Any(c=>c.Hunger>=20)?18:0,()=>{
                            Serve(poor,7);Set("packed",0);Set("due",0);Set("streak",0);Add("vouchers",2);Risk(-3);
                            Report("Counter vouchers",poor[0].PersonalName+" and "+poor[1].PersonalName+" received meals.",2);
                        },R("packed")!=2||poor.Length<2?"Two hungry residents and two portions required.":null);
                    break;
                }
                case 451 when Booked&&Worker("critic") is {} critic:
                {
                    var reviewer=Nearby(critic.Position).Where(c=>c!=critic&&c.Id!=R("chef")).MinBy(c=>c.Wealth);
                    if(R("panel")!=0)Note($"Second critic {Worker("panel")?.PersonalName??"unavailable"} · a missing or dissenting critic subtracts one.");
                    Choice("panel","Add an independent reviewer",
                        $"Invite {reviewer?.PersonalName??"a second critic"} for {Contents(F.Bread)}. Their seasonal choice adds two rating, any other plate loses one. The main critic stays.",1,
                        R("experience")==0&&R("practice")<=1?11:0,()=>{
                            Cook(F.Bread);Set("panel",reviewer!.Id);Add("panels");
                        },R("panel")!=0||reviewer==null||!Ingredients(F.Bread)?"One other local reviewer and a bread serving are required.":null);
                    break;
                }
                case 452 when Booked&&Site("stall") is {} stall:
                {
                    var audience=Diners(stall,R("vendor"));
                    Choice("lastCall","Hold a single-customer closing sale",
                        "Serve the lone visitor and the vendor with the two prepared portions. Ease two pressure. No busy-pitch or relocation credit.",0,
                        R("due")<=Day+1?16:0,()=>{
                            Serve([audience[0],Worker("vendor")!],4);Set("due",0);Add("singles");Risk(-2);
                        },audience.Length!=1||Worker("vendor")==null?"Requires exactly one customer and the assigned vendor.":null);
                    break;
                }
                case 453 when R("kitchen")>0:
                    if(R("box")>0)Note("Extra insulated box fitted · the next journey needs three servings.");
                    Choice("box","Fit an extra insulated lunch box",
                        $"Use two timber. The next trip carries {Contents(F.Roots,F.Roots,F.Roots)} and can serve three residents. The box is used on dispatch.",0,
                        Streets().Any(x=>Diners(x).Length>=4)&&n.Amount(Resource.Wood)>=12?12:0,()=>{
                            Pay(Resource.Wood,2);Set("box",1);Add("boxes");
                        },Booked||R("box")!=0||!Has(Resource.Wood,2)?"Needs an idle cart, two timber and a free box slot.":null);
                    if(R("box")>0)Choice("unfit","Remove the extra box","Revert to two portions and lose the timber.",0,
                        !Ingredients(F.Roots,F.Roots,F.Roots)&&Ingredients(F.Roots,F.Roots)?15:0,()=>Set("box",0));
                    break;
            }
        }
    }
}
