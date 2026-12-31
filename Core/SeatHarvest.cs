using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void HarvestBoard(Nation n,SeatBoard b)=>new Stewardship(this,n,b).Harvest();
    private void HarvestDay(Nation n)=>new Stewardship(this,n,null).Harvest();

    private sealed partial class Stewardship
    {
        public void Harvest()
        {
            switch(s.Number)
            {
                case 301:Export();break;case 302:Permaculture();break;case 303:Seeds();break;
                case 304:Livestock();break;case 305:Canals();break;case 306:Greenhouse();break;
                case 307:Terraces();break;case 308:Mushrooms();break;case 309:Apprentices();break;case 310:Festival();break;
            }
            Reserves();
        }

        void Export()
        {
            var town=Town();int quota=R("quota");
            var store=town!=null?sim.State.Buildings.GetValueOrDefault(town.AnchorBuilding):null;
            bool ready=town!=null&&store!=null&&Usable(store)&&town.CapitalAccess&&Surplus(quota,7,store)&&
                (!sim.HasFood||n.Amount(Resource.Food)-quota>=sim.FoodFloor(n.Id));
            if(b==null)
            {
                if(R("due")==0)return;
                if(Meals&&Production>0)Move("gathered",(int)Math.Min(Production,quota),quota);
                if(Due||!Meals||town==null)
                    Outcome(false,"Quota cancelled","","Food security or the export deadline failed. Existing stocks were protected.","quotas");
                return;
            }
            Show("Regional export licences",$"{town?.Name??"Choose a producing region"} · pledge {quota} · production {R("gathered")} · deadline {R("due")}\nProtect seven days of domestic meals and the trade floor. Only new output qualifies. External markets pay up to half a gold per unit. Deliver before the deadline.",
                "Food first",R("quotas")>=4&&Meals,"Export credit suspended. Survey regional needs before the next sale.");
            AgrarianTowns("district","Survey the region’s local stores and capital access.",_=>Set("gathered",0));
            Choice("survey","Survey household nutrition",$"Clear six pressure and extend the next deadline by {2+era} days.",3,Crisis?16:0,
                ()=>{Risk(-6);Set("extension",2+era);},R("due")>0||R("extension")>0&&!Crisis?"A quota or survey is active.":null);
            foreach(int size in new[]{4,8,12})
                Choice("quota"+size,"Pledge "+size+" food",$"Produce and dispatch {size} food before day {Day+5+R("extension")}. Food shortages cancel the contract.",0,
                    Production>=size/2&&ready&&Surplus(size,7,store)?7+size/2:0,
                    ()=>{Set("quota",size);Set("gathered",0);Set("due",Day+5+R("extension"));Set("extension",0);},
                    town==null||R("due")>0||!Meals?"Needs a region, adequate meals and a free contract.":null);
            Choice("sell","Dispatch the quota","Remove pledged food from regional stores and receive outside market income. No treasury guarantee above the market cap.",0,15,()=>{
                Pay(Resource.Food,quota,store);sim.EarnMarketIncome(n,quota/2);MandateLoyalty(town!,2);
                Outcome(true,"Quota cleared","The district met its quota without cutting domestic reserves.","","quotas");
            },!ready||R("due")==0||R("gathered")<quota?"Need output, capital access and regional food above all reserves.":null);
        }

        void Permaculture()
        {
            var anchor=Site("anchor");var neighbour=Site("neighbour");
            if(b==null)
            {
                if(R("anchor")==0)return;
                if(anchor==null){Set("anchor",0);Set("neighbour",0);Risk(6);return;}
                var first=Plot(anchor);var second=Plot(neighbour);
                bool compatible=neighbour!=null&&(!sim.HasFood?R("crop")!=R("other"):
                    first!=null&&second!=null&&first.Crop!=second.Crop&&(CropRule.For(first.Crop).Restores||CropRule.For(second.Crop).Restores));
                if(compatible&&Production>0)
                {
                    Move("soil",1);Risk(-1);
                    if(first!=null)first.Soil=Math.Min(1,first.Soil+.02f);
                    if(second!=null)second.Soil=Math.Min(1,second.Soil+.02f);
                    if(R("proved")!=SeasonIndex+1){Set("proved",SeasonIndex+1);Add("guilds");}
                }
                else{Move("soil",-1);if(R("soil")<=2)Risk(2);}
                return;
            }
            Show("Companion planting",$"Main field #{R("anchor")} · neighbour #{R("neighbour")} · soil {R("soil")}/12 · seasons {R("guilds")}\nPair two neighbouring farms. Food campaigns require distinct crops with beans or legumes. Classic farms receive cereal and pulse strips. Active diversity restores both fields’ soil.",
                "A living mosaic",R("guilds")>=4,"Soil exhaustion. Mulch the plot and restore a complementary pair.");
            Choice("mulch","Prepare mulch","Use two wood and restore six soil and six pressure. Improve the main plot’s fertility by 10%.",3,Crisis||R("soil")<3?14:0,
                ()=>{Pay(Resource.Wood,2);Move("soil",6);Risk(-6);if(Plot(anchor) is {} p)p.Soil=Math.Min(1,p.Soil+.1f);},
                !Has(Resource.Wood,2)||R("soil")==12&&!Crisis?"Needs timber and depleted soil.":null);
            foreach(var plot in Sites().Where(x=>x.Kind==B.Farm).Take(10))
            {
                bool main=anchor==null;
                Choice("patch"+plot.Id,(main?"Cereal anchor":"Pulse companion")+" #"+plot.Id,$"Link plots within {18+era*4} metres. Existing crop orders are preserved.",0,neighbour==null?11:0,
                    ()=>{Set(main?"anchor":"neighbour",plot.Id);Set(main?"crop":"other",main?1:2);},
                    plot==anchor||plot==neighbour||anchor!=null&&anchor.Position.DistanceTo(plot.Position)>18+era*4?"Choose another nearby farm.":null);
            }
            Choice("fallow","Release the fields","End the pairing. Return both farms to independent cultivation and ease pressure by three.",0,0,
                ()=>{Set("anchor",0);Set("neighbour",0);Risk(-3);},anchor==null?"No active field.":null);
            Choice("rotate","Rotate the strips","Reverse the roles of the two plots. Recover one soil and retain existing crop orders.",1,0,
                ()=>{Set("anchor",neighbour!.Id);Set("neighbour",anchor!.Id);Move("soil",1);},neighbour==null||anchor==null?"Need a pair.":null);
        }

        void Seeds()
        {
            int stored=R("seeds");
            var field=Site("field");var plot=Plot(field);
            if(b==null)
            {
                if(R("field")==0)return;
                bool failed=field==null||plot?.Soil<.33f||Production<=0&&(!Meals||sim.CropWeather(field.Position)<.7f);
                if(failed){Move("loss",1,3);Risk(2);}else Move("loss",-1,3);
                return;
            }
            Show("Living seed archive",$"Seed lines {System.Numerics.BitOperations.PopCount((uint)stored)}/3 · monitored farm #{R("field")} · failed days {R("loss")} · restorations {R("recoveries")}\nMonitor field damage and shortages. Replant with a preserved line after a verified local failure. Food campaigns take and return actual seed stock.",
                "Genetic lifeline",R("diverse")==1&&R("recoveries")>=2,"Crop failure. Replant a preserved line or stop monitoring a lost field.");
            Choice("archive","Open a seed archive","Prepare dry storage with three nearby wood. Recovery uses one saved line.",4,R("archive")==0?12:0,
                ()=>{Pay(Resource.Wood,3);Set("archive",1);},R("archive")>0||!Has(Resource.Wood,3)?"Archive open or missing wood.":null);
            var hall=Sites().FirstOrDefault(x=>x.Kind==B.TownHall);
            int depot=Depot(hall);
            foreach(int bit in new[]{1,2,4})
            {
                string name=bit==1?"Roots":bit==2?"Beans":"Wheat";
                bool material=sim.HasFood?depot>=0&&sim.FoodStock(n.Id,depot,FoodKind.Seeds)>=1:Surplus(1);
                Choice("save"+bit,"Preserve · "+name,sim.HasFood?"Use one seed from the capital pantry.":"Select one surplus food for propagation.",0,10,
                    ()=>{if(sim.HasFood)sim.TakeFood(n.Id,depot,FoodKind.Seeds,1);else Pay(Resource.Food,1);
                        Set("seeds",stored|bit);if(R("seeds")==7)Set("diverse",1);},
                    R("archive")==0||!material||(stored&bit)!=0?"Needs an archive, local seed and a vacant line.":null);
                Choice("restore"+bit,"Recover · "+name,"Consume this line, restore soil and return one seed to the monitored field. Current planting orders remain in force.",0,14,
                    ()=>{Set("seeds",stored&~bit);if(plot!=null){plot.SavedSeeds+=1;plot.Soil=Math.Min(1,plot.Soil+.15f+era*.03f);}
                        else field!.CropStock=Math.Min(sim.Rules.Buildings[field.Kind].Crops,field.CropStock+3+era);
                        Set("loss",0);Risk(-8);Add("recoveries");},
                    field==null||R("loss")==0||(stored&bit)==0||sim.HasFood&&plot==null?"Requires a preserved line and a surviving affected field.":null);
            }
            foreach(var farm in Sites().Where(x=>x.Kind==B.Farm).Take(10))
                Choice("watch"+farm.Id,"Monitor #"+farm.Id,"Record local soil damage and food shortages.",0,field==null?12:0,
                    ()=>{Set("field",farm.Id);Set("loss",0);},farm==field?"Already monitored.":null);
            Choice("close","Close the register","Stop field monitoring and clear six pressure. Seeds remain stored.",2,Crisis&&field==null?15:0,
                ()=>{Set("field",0);Set("loss",0);Risk(-6);},R("field")==0&&!Crisis?"No affected field.":null);
        }

        void Livestock()
        {
            var pen=Site("pen");var herd=Stock(pen);
            int heads=herd?.Count??(int)((pen?.CropStock??0)/4);
            int daily=Math.Max(1,(heads+3)/4);
            if(b==null)
            {
                if(R("pen")==0)return;
                if(pen==null){Set("pen",0);Risk(6);return;}
                if(R("feed")>=daily){Move("feed",-daily,24);Risk(-1);}
                else if(heads>0)Risk(2);
                return;
            }
            Show("Pasture market",$"Pasture #{R("pen")} · equivalent animals {heads} · feed {R("feed")}/24 · daily need {daily} · sold {R("sales")}\nA live auction removes one adult above the protected herd. In classic campaigns a sale removes four pasture stock. Feed is purchased from real surplus.",
                "Well-fed herds",R("sales")>=5&&!Crisis,"Feed coverage has failed. Purchase feed or close the market.");
            Choice("market","Open the stock fair",$"Register a selling commission for {6+era} days.",3,R("expires")<=Day?11:0,
                ()=>Set("expires",Day+6+era),R("expires")>Day?"Fair active.":null);
            foreach(var x in Sites().Where(x=>x.Kind==B.Pasture).Take(10))
                Choice("pen"+x.Id,"Register pasture #"+x.Id,"Switch the fair to this pen. Any remaining feed stays at the previous pasture.",0,pen==null?12:0,
                    ()=>{Set("pen",x.Id);Set("feed",0);},pen==x||R("expires")<=Day?"Requires an active fair and a new pasture.":null);
            Choice("fodder","Buy feed","Use three nearby surplus food for twelve feed. Clear eight pressure.",0,R("feed")<daily||Crisis?15:0,
                ()=>{Pay(Resource.Food,3,pen);Move("feed",12,24);Risk(-8);if(herd!=null)herd.Health=Math.Min(1,herd.Health+.05f);},
                pen==null||R("feed")>12||!Surplus(3,5,pen)?"Needs a pen, room and three spare food.":null);
            bool ready=sim.HasFood?herd!=null&&herd.Adults>Math.Max(2,herd.Protected)&&herd.Goal==HerdGoal.Sell&&
                herd.Adults>herd.Limit&&herd.Guide==0&&pen!=null&&sim.ReservedStalls(pen.Id)==0:heads>2;
            Choice("sell","Auction one lot","Remove one saleable animal and earn up to six outside market gold. Preserve the breeding pair. This ends any protected term.",0,R("coverage")==0?13:0,
                ()=>{if(herd!=null){herd.Adults--;herd.SoldDay=Day;}else pen!.CropStock-=4;sim.EarnMarketIncome(n,6);Add("sales");},
                !ready||R("expires")<=Day||R("feed")<daily?"Need feed, an active fair and excess sale stock. Live herds require Sell policy.":null);
            Choice("close","Close the fair","Release the pasture without removing animals. Lose the remaining feed balance and clear six pressure.",0,Crisis?10:0,
                ()=>{Set("pen",0);Set("feed",0);Set("expires",0);Risk(-6);},R("expires")==0&&!Crisis?"No fair or complaint.":null);
        }

        void Canals()
        {
            var first=Site("first");var other=Site("second");
            int depth=R("depth");
            if(b==null)
            {
                if(depth==0)return;
                if(Day%3==0)
                {
                    if(R("gates")>0 && first!=null && other!=null){Add("gates",-1);Add("savedTurns");}
                    else Move("silt",1);
                }
                if(R("silt")>=4){Risk(2);return;}
                var dest=R("turn")==0||other==null?first:other;
                if(dest==null){Risk(2);return;}
                if(Plot(dest) is {} soil)soil.Soil=Math.Min(1,soil.Soil+.025f);
                if(sim.SettlementOf(dest) is {} t)MandateLoyalty(t,1);
                Add("turns");Set("turn",other==null?0:1-R("turn"));Risk(-1);
                return;
            }
            Show("Canal water court",$"Headworks #{R("first")} · branch #{R("second")} · priority {R("turn")+1} · silt {R("silt")}/4 · deliveries {R("turns")}\nEach branch receives alternating water rights. Water improves soil and local loyalty. Clear silt before it reaches four.",
                "The two banks",R("turns")>=12&&first!=null&&other!=null,"The channel is blocked or has lost an outlet. Dredge and restore rights.");
            Choice("rights","Survey water rights",$"Map a second canal outlet within {28+era*8} metres of the first.",3,R("mapped")==0?12:0,
                ()=>Set("mapped",1),R("mapped")>0?"Rights already mapped.":null);
            foreach(var farm in Sites().Where(x=>x.Kind==B.Farm).Take(10))
            {
                int stone=first==null?6:4;
                Choice("link"+farm.Id,"Extend to farm #"+farm.Id,$"Build this channel for {stone} local stone. Replace lost outlets before adding more.",0,11,()=>{
                    Pay(Resource.Stone,stone,farm);Set(first==null?"first":"second",farm.Id);Set("depth",1);
                },R("mapped")==0||first==farm||other==farm||first!=null&&(other!=null||first.Position.DistanceTo(farm.Position)>28+era*8)||
                    !Has(Resource.Stone,stone,farm)?"Needs mapped rights, an available outlet and stone within reach.":null);
            }
            Choice("priority","Reverse the next turn","Give the other district the next water allocation. Cost one public trust.",0,0,
                ()=>{Set("turn",1-R("turn"));Report("Water decree","Priority reversed.",-1);},other==null||first==null?"Connect both farms.":null);
            Choice("dredge","Dredge the channel","Consume two wood, remove silt and clear eight pressure.",0,R("silt")>=3||Crisis?16:0,
                ()=>{Pay(Resource.Wood,2);Set("silt",0);Risk(-8);},R("silt")==0&&!Crisis||!Has(Resource.Wood,2)?"No blockage or insufficient wood.":null);
        }
    }
}

public sealed partial class NationPolicy
{
    internal static void HarvestEffects(SeatState s,Action<E,float> change)
    {
        int R(string key)=>s.Read(key);
        if(R("stress")>=6)change(E.Harvest,-.08f);
        if(R("reserveDays")>0 && s.Number is 302 or 304 or 309)
            change(s.Number switch{302=>E.FarmBuilding,304=>E.Food,_=>E.Harvest},.08f);
        switch(s.Number)
        {
            case 301:change(E.Trade,.02f*Math.Min(5,R("quotas")));break;
            case 302 when R("neighbour")>0:change(E.Harvest,.01f*R("soil"));break;
            case 303:change(E.FarmBuilding,.03f*System.Numerics.BitOperations.PopCount((uint)R("seeds")));break;
            case 304:change(E.Hauling,.02f*Math.Min(4,R("sales")));break;
            case 305 when R("depth")>0 && R("silt")<4:change(E.Harvest,.06f);break;
            case 306:change(E.Food,.02f*Math.Min(4,R("batches")));break;
            case 307:change(E.FarmBuilding,.025f*Math.Min(4,R("terraces")));break;
            case 308:change(E.Storage,.02f*Math.Min(4,R("flushes")));break;
            case 309:change(E.Research,.03f*Math.Min(4,R("graduates")));break;
            case 310 when R("joy")>0:change(E.Happiness,R("joy"));break;
        }
    }
}
