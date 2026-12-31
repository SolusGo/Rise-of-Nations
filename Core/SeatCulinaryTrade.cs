using B=Sovereign.Core.BuildingKind;
using F=Sovereign.Core.FoodKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class Stewardship
    {
        void Fisherfolk()
        {
            var shoal=sim.WildById(R("shoal"));
            bool food=sim.HasFood;
            bool visible=shoal!=null&&sim.CanTrack(n.Id,shoal);
            if(b==null)
            {
                if(!Booked)return;
                if(!food&&Site("dock")!=null&&Production>0&&Meals&&!Winter)Add("landed");
                if(!Due)return;
                bool pass=R("landed")>0&&(!food||shoal!=null&&shoal.Count>=Math.Max(2,shoal.Capacity/3));
                Outcome(pass,"Fishing season","The licensed fishery met its conservation floor.","No catch or stocks below the protected floor. Close the fishery.","hauls");
                return;
            }
            string fish=visible?$"{shoal!.Name} {shoal.Count}/{shoal.Capacity}":"No visible selection";
            Kitchen("Fishery licences",$"Quota {R("quota")} · catch {R("landed")} · closed until {R("closed")}\n"+
                (food?fish+". The active quota limits actual catches on this shoal to the daily allotment and preserves one third of capacity. Existing protected grounds remain closed.":
                "Classic fishing rights require an operating dock and productive days outside winter. The council credits output days without generating additional food."),
                "Sustainable fleet",R("hauls")>=3,"No sustainable catch. Declare a closure.",false);
            Choice("rights","Convene the fishing council","Open licensing with a conservative daily quota of one.",3,10,()=>Set("quota",1),R("quota")!=0?"Council already active.":null);
            foreach(int count in new[]{1,2,3})
                Choice("limit"+count,"Quota of "+count,"Raise the daily limit for an abundant fishery, or leave more fish to breed.",0,
                    visible&&shoal!.Count*4>shoal.Capacity*3&&count==2?7:0,()=>Set("quota",count),
                    R("quota")==0||R("quota")==count||Booked?"Set the quota between licences.":null);
            string? block=R("quota")==0||Booked||R("closed")>Day?"Needs a sitting council and no previous licence or closure.":null;
            void Start(){Set("landed",0);Set("today",0);Set("due",Day+4+era);}
            if(food)
            {
                foreach(var fishery in sim.NearbyWild(n.Capital,90).Where(x=>x.Role==WildRole.Fish&&sim.CanTrack(n.Id,x))
                    .OrderBy(x=>(x.Position-n.Capital).LengthSquared).ThenBy(x=>x.Id).Take(8))
                    Choice("licence"+fishery.Id,"Licence "+fishery.Name+" #"+fishery.Id,$"{fishery.Count}/{fishery.Capacity} fish. Assign crews through normal fishing orders.",0,11,
                        ()=>{Set("shoal",fishery.Id);Start();},block??(!sim.OpenSeason(n.Id,fishery,null,true)||
                            fishery.Count<=Math.Max(2,fishery.Capacity/3)?"Closed season, protected site or too few fish.":null));
            }
            else foreach(var dock in Sites().Where(x=>x.Kind==B.Dock).Take(8))
                Choice("port"+dock.Id,"Licence dock #"+dock.Id,"Complete at least one productive day outside winter.",0,!Winter&&Production>0?11:0,
                    ()=>{Set("dock",dock.Id);Start();},block);
            Choice("close","Declare a fishing closure","Pause work at the selected shoal for three days. Release the licence and clear six pressure.",1,Crisis?16:0,
                ()=>{Set("due",0);Set("closed",Day+3);Risk(-6);},!Booked&&!Crisis?"No failure or outstanding licence.":null);
        }

        void Spices()
        {
            int treaty=R("treaty");
            bool Live(Treaty t)=>t.Receiver==n.Id&&t.Kind==TreatyKind.GrainSupply&&t.Ended==null&&t.Expires>Day&&t.NetPrice>0;
            if(b==null)
            {
                if(!Booked)return;
                bool export=treaty!=0;
                bool delivered;
                if(export)
                {
                    var sale=sim.State.Treaties.GetValueOrDefault(treaty);
                    delivered=sale!=null&&sale.Receiver==n.Id&&sale.Kind==TreatyKind.GrainSupply&&sale.NetPrice>0&&
                        sale.LastDeliveryDay>=R("start")&&sale.GrainDelivered>0;
                }
                else
                {
                    var market=Site("market");
                    delivered=market!=null&&Willing().Count(c=>c.Position.DistanceTo(market.Position)<14)>=2;
                }
                if(!delivered&&!Due)return;
                if(delivered)
                {
                    if(export){Add("exports");MandateRelation(s,1,4);}
                    sim.EarnMarketIncome(n,(export?7:2)+era);
                }
                Outcome(delivered,"Seasoning route",export?"The contracted shipment reached its buyer.":"Visitors sampled the market blend.",
                    "The blend expired before reaching buyers.","routes");
                return;
            }
            F[] blend=[F.Honey,F.WildVegetables];
            Kitchen("Culinary trade charter",$"Charter {R("guild")} · contract #{treaty} · routes {R("routes")} · exports {R("exports")}\nPrepare a seasoning blend from {Contents(blend)} above reserve. A paid grain supply agreement earns a premium only after a new delivery. Domestic sales require two nearby visitors.",
                "International supplier",R("exports")>=2,"Perishable cargo was lost. Inspect the route.");
            Choice("guild","Charter a seasoning company","Open licensing for food blends and market sampling.",4,12,()=>Set("guild",1),R("guild")>0?"Already chartered.":null);
            string? block=Booked||R("guild")==0||!Ingredients(blend)?"Charter a company and source a fresh blend first.":null;
            foreach(var t in sim.State.Treaties.Values.Where(Live).Take(8))
                Choice("route"+t.Id,"Supply "+sim.State.Nations[t.Proposer].Name,$"Commit the blend to the next actual delivery within {6+era} days.",1,14,()=>{
                    Cook(blend);Set("crated",0);Set("start",Day+1);Set("treaty",t.Id);Set("due",Day+6+era);
                },block);
            foreach(var shop in Sites().Where(x=>x.Kind==B.Marketplace).Take(6))
                Choice("sample"+shop.Id,"Open a tasting stall #"+shop.Id,"Use one blend for a two-day domestic tasting.",0,
                    Willing().Count(c=>c.Position.DistanceTo(shop.Position)<14)>=2?10:0,()=>{
                        Cook(blend);Set("treaty",0);Set("market",shop.Id);Set("due",Day+2);
                    },block);
            Choice("contacts","Advertise sample blends","Spend one timber and two gold on merchant introductions to improve Commerce by two.",2,0,
                ()=>{Pay(Resource.Wood,1);MandateRelation(s,1,2);},R("guild")==0||!Has(Resource.Wood,1)?"Requires a charter and timber.":null);
            Remedy("inspect","Inspect the trade route","Discard unsold stock.");
        }

        void Tea()
        {
            var town=Town();int style=R("style"),key=R("town")%4;
            int preferred=town==null?0:R("place"+key)==town.Id?R("taste"+key):1+town.Id%3;
            var hall=Site("hall");
            var guests=hall==null?[]:Willing().Where(c=>c.Id!=R("host")&&c.Position.DistanceTo(hall.Position)<18).Take(5).ToArray();
            if(b==null)
            {
                if(!Booked)return;
                if(town!=null&&Worker("host")!=null&&guests.Length>=2&&Meals)
                {
                    Serve(guests,style==preferred?5:2);MandateLoyalty(town,style==preferred?4:2);
                    if(R("place"+key)!=town.Id){Set("place"+key,town.Id);Set("taste"+key,preferred);Set("sips"+key,0);}
                    if(style!=R("last"+key))Set("sips"+key,0);
                    Set("last"+key,style);Add("sips"+key);
                    if(R("sips"+key)>=2)Set("taste"+key,style);
                    Set("served",R("served")|1<<(style-1));Outcome(true,"Tea gathering",town.Name+" hosted "+guests.Length+" residents.","","sessions");
                }
                else if(Due)Outcome(false,"Empty tea house","","The gathering failed to reach a quorum.","sessions");
                return;
            }
            string[] names=["none","Orchard","Wild leaf","Honey"];
            var host=Willing().FirstOrDefault();
            Kitchen("Regional tea houses",$"{town?.Name??"Select a district"} · preference {names[preferred]} · house #{R("hall")} · guests {guests.Length}\nChoose a local gathering place. Two consecutive successful servings of one blend change the district preference. Two guests other than the host must attend.",
                "A regional tea culture",R("served")==7,"The house opened to too few guests. Reschedule service.");
            AgrarianTowns("town","Open nominations for a host venue.",_=>Set("hall",0));
            foreach(var site in Sites().Where(x=>x.Kind is B.TownHall or B.Marketplace or B.MeetingHouse).Take(8))
                Choice("house"+site.Id,"Designate "+site.Kind+" #"+site.Id,"Use this gathering place for a tea service.",0,hall==null?11:0,()=>Set("hall",site.Id),
                    Booked||town==null||site==hall||site.Position.DistanceTo(town.Center)>36?"Choose another venue in the selected district.":null);
            foreach(int mode in new[]{1,2,3})
            {
                F item=mode==1?F.Fruits:mode==2?F.WildVegetables:F.Honey;
                Choice(mode==1?"tea":"blend"+mode,names[mode]+" tea","Brew with "+Contents(item)+". Serve within three days.",3,mode==preferred?14:10,
                    ()=>{Cook(item);Set("host",host!.Id);Set("style",mode);Set("due",Day+3);},
                    Booked||town==null||hall==null||host==null||!Ingredients(item)?"Requires a district, an available venue, a host and fresh ingredients.":null);
            }
            Remedy("invite","Reschedule the gathering","Discard yesterday’s tea.");
        }

        void Cellar()
        {
            if(b==null)
            {
                if(!Booked)return;
                if(Due){Outcome(false,"Cellar loss","","This year’s vintage spoiled.","vintages");return;}
                if(Worker("keeper")!=null&&Meals)Move("quality",Winter?2:1,40);
                if(SeasonNow==Season.Summer&&R("sealed")==0)Move("quality",-1,40);
                return;
            }
            var keeper=Willing().FirstOrDefault();int age=Day-R("start");
            Kitchen("Harvest and cellar",$"Vintage year {R("year")} · harvest lot {R("lot")} · cellar days {(Booked?age:0)} · quality {R("quality")}/40 · sealed {R("sealed")}\nPress a productive harvest using {Contents(F.Fruits,F.Fruits,F.Fruits)}. Autumn adds three quality. Winter ages twice as fast. Unsealed summer storage loses quality. Release early or hold for eight days for reserve status.",
                "Cellar master",R("reserves")>=2,"Cellar stock spoiled. Clean out the casks.");
            Choice("press","Prepare a press","Construct a reusable press with four timber.",3,11,()=>{Pay(Resource.Wood,4);Set("press",1);},
                R("press")>0||!Has(Resource.Wood,4)?"A press already exists or timber is missing.":null);
            Choice("harvest","Press a new vintage",$"Store a single lot for at most {12+era} days. Requires current food production.",0,12,()=>{
                Cook(F.Fruits,F.Fruits,F.Fruits);Add("lot");Set("start",Day);Set("year",sim.Date.Year);Set("keeper",keeper!.Id);
                Set("racked",0);Set("quality",SeasonNow==Season.Autumn?5:2);Set("sealed",0);Set("due",Day+12+era);
            },Booked||R("press")==0||Production<=0||keeper==null||!Ingredients(F.Fruits,F.Fruits,F.Fruits)?"Need a press, keeper, food production and surplus fruit.":null);
            Choice("seal","Seal the casks","Use three timber for protection in summer and four more cellar days.",0,SeasonNow==Season.Summer?14:7,
                ()=>{Pay(Resource.Wood,3);Set("sealed",1);Add("due",4);},!Booked||R("sealed")>0||!Has(Resource.Wood,3)?"No unsealed vintage or insufficient timber.":null);
            Choice("release","Release the lot","After two days, sell at current quality. Eight days and quality ten qualify for reserve status.",0,
                age>=8||R("due")<=Day+2?14:0,()=>{
                    if(age>=8&&R("quality")>=10)Add("reserves");sim.EarnMarketIncome(n,Math.Min(10,R("quality")/2));
                    Outcome(true,"Cellar release","Vintage "+R("year")+" sold at quality "+R("quality")+".","","vintages");
                },!Booked||age<2||Worker("keeper")==null||R("quality")<3?"Needs two cellar days, quality three and a keeper.":null);
            Remedy("clean","Clean the cellar","Discard the open lot.");
        }
    }
}
