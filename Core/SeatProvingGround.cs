using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public sealed record FleetInspection(string Platform,int Generation,int Proven,int Inventory,string Contract,
    int Due,bool Road,bool Army,int Market,int Stages,bool Open,string Requirement);

public sealed partial class Simulation
{
    public FleetInspection? InspectFleet(int nation)
    {
        var n=State.Nations[nation];
        return n.Seat.Number==192?new Enterprise(this,n,null).InspectFleet():null;
    }

    private sealed partial class Enterprise
    {
        static string Platform(int style)=>style switch
        {
            1=>"Timber carriage",2=>"Iron undercarriage",3=>"Steel motor chassis",_=>"No platform"
        };

        static Dictionary<Resource,float> Batch(int model)=>model switch
        {
            2=>new(){{Resource.Wood,2},{Resource.Iron,2}},
            3=>new(){{Resource.Steel,2},{Resource.Tools,1}},
            _=>new(){{Resource.Wood,4}}
        };

        bool OpenMarket(Building? site)=>site is {Kind:B.Marketplace} && sim.SiteOperational(site);
        bool ServiceProof()=>R("servedMarket")>0?OpenMarket(Site("servedMarket")):Proof(R("customer"));

        public FleetInspection InspectFleet()
        {
            int order=R("order"),market=R("circuit");
            bool road=Proof(1),army=Proof(2),open=market>0 && OpenMarket(Site("circuit"));
            string contract=market>0?"Market circuit":order==1?"Civilian fleet":order==2?"Army transport":"No order";
            string need=order==0?"Choose a customer.":R("parts")==0?"Assemble a vehicle before the deadline.":
                market>0?$"Market #{market} · {R("stages")}/2 consecutive trials. "+
                    (open?"Keep the staff on site.":"Restore service here to resume trials."):
                order==1&&!road?"Provide a road, freight station, plant or active carrier.":
                order==2&&!army?"Staff a barracks or field a company of two.":"Ready for acceptance at dawn.";
            return new(Platform(R("model")),R("generation"),R("proven"),R("parts"),contract,
                order==0?0:Day+R("deadline")-1,road,army,market,R("stages"),open,need);
        }

        void SignOrder(int order,int market=0)
        {
            Set("order",order);Set("deadline",5+era);Set("circuit",market);Set("stages",0);
        }

        void ReviewFleet()
        {
            int order=R("order"),market=R("circuit");
            Move("deadline",-1);
            bool ready=R("parts")>0;
            if(market!=0)
            {
                // A road completed during the trial cannot replace the named
                // market. A missed shift breaks the run but keeps the vehicle.
                int passes=ready && OpenMarket(Site("circuit"))?R("stages")+1:0;
                if(passes==0 && R("stages")>0)
                    Report("Trial interrupted",$"Market #{market} lost service. Restart both shifts before the original deadline.");
                Set("stages",passes);
                ready=passes==2;
            }
            else ready=ready && Proof(order);
            if(ready)
            {
                bool military=order==2;
                Add(military?"military":"civilian");Add("deliveries");Move("parts",-1,5);Risk(-2);
                Set("proven",R("generation"));Set("customer",order);Set("servedMarket",market);
                if(market>0)Add("circuits");
                string recipient=military?"the quartermaster":market>0?$"market #{market}":"the civilian fleet";
                Report("Acceptance tests",$"{Platform(R("model"))} · generation {R("generation")} delivered to {recipient}. {R("parts")} left in stock.",3);
            }
            else
            {
                if(R("deadline")>0)return;
                Risk(6);Add("lapsed");
                Report("Vehicle order",market>0?$"Market #{market} missed the two consecutive trials. Keep the vehicle. The course materials are spent.":
                    "The required road, service unit or finished vehicle was missing. Any finished stock remains available.",-4);
            }
            Set("order",0);Set("deadline",0);Set("circuit",0);Set("stages",0);
        }

        private void Vehicles()
        {
            var f=InspectFleet();
            int gen=f.Generation,model=R("model"),civil=R("civilian"),military=R("military");
            var materials=Batch(model);
            bool supplied=Stock(materials);
            // A vehicle batch should not displace the next house or payday.
            // Signed orders still take precedence over new designs.
            bool expanding=n.MissedPay is not {Count:>0} && n.Treasury>=RoutineReserve(n)+
                Math.Max(12,2*PreviousPayday(n)) && n.Amount(Resource.Wood)>=20;
            bool customers=f.Road || f.Army || civil<2 || expanding && n.Amount(Resource.Stone)>=24;
            string due=f.Due>0?$"{f.Contract} · last day {f.Due}. {f.Requirement}":$"Orders run for {5+era} days.";
            Show("Vehicle proving ground",$"{f.Platform} · generation {gen} · proven {f.Proven} · inventory {f.Inventory}\nCivilian {civil}/2 · military {military}/2 · design target 3. Deliveries give the latest customer 2% hauling or march per proven generation, up to 12%.\n{due}",
                "Fleet supplier",civil>=2 && military>=2 && gen>=3,"A contract has lapsed. Pay warranty costs or deliver another model.");
            // Value a proven upgrade over another batch while generations
            // still improve performance. Never lock the delegate into a
            // chassis whose materials cannot be sourced at the capital.
            for(int style=1;style<=3;style++)
            {
                int design=style;
                var bill=Batch(style);
                bool redesign=gen<6 || !supplied && model!=style;
                bool founding=gen==0 && n.Computer && !f.Army && !f.Road && n.Money.LastMarketIncome<=0;
                int score=style<=era+1 && redesign && (gen==0 || expanding && customers) && Stock(bill)?
                    (founding?15-style:11+style):0;
                Offer(style==1?"chassis":"chassis"+style,Platform(style),
                    $"Design generation {gen+1}. Each batch costs {Cost(bill)} and yields {style}. Prove the current design and deliver all stock before redesign.",
                    style==1?6:style==2?8:10,score,()=>{Set("model",design);Add("generation");},
                    f.Inventory>0 || R("order")>0 || gen>f.Proven?"Complete the previous generation.":style>era+1?"Requires more advanced manufacturing.":null);
            }
            Offer("assemble","Assemble a vehicle batch",$"Use {Cost(materials)} from nearby stores to produce {Math.Max(1,model)} finished units.",0,R("order")>0?20:customers && (gen>f.Proven || gen>=6 && expanding)?9:0,
                ()=>{Pay(materials);Move("parts",model,5);},model==0 || f.Inventory>0 || !supplied?"Needs a platform, local materials and an empty showroom.":null);
            foreach(int order in new[]{1,2})
            {
                bool civilian=order==1,eligible=civilian?f.Road:f.Army;
                bool preferred=civilian?civil<military:military<civil;
                string trial=civilian?"Provide a road, freight station, vehicle plant or active carrier.":"Staff a barracks or field a company of two.";
                int score=eligible && f.Inventory>0?(preferred?17:14):0;
                Offer("order"+order,civilian?"Civilian fleet order":"Army transport order",
                    $"{trial} Deliver one vehicle within {5+era} days. "+(eligible?"Trial available.":"Trial unavailable today.")+" Failure adds six risk but preserves inventory.",
                    0,score,()=>SignOrder(order),R("order")!=0||model==0?"Needs a platform and no outstanding order.":null);
            }
            // A market can sponsor an alternative civilian trial before a
            // permanent road exists. Bind the named staff/site on signing.
            var market=Sites().Where(OpenMarket).MinBy(x=>x.Id);
            Dictionary<Resource,float> track=new(){{Resource.Wood,1},{Resource.Stone,2}};
            Offer("circuit","Run a market circuit"+(market==null?"":$" · #{market.Id}"),
                $"Spend one local wood and two stone to test a finished vehicle. Keep this market staffed for two consecutive dawns within {5+era} days. Success supplies one civilian unit. Failure adds six risk.",
                1,!f.Road && f.Inventory>0 && (!f.Army||civil<military) && (civil==0 || expanding)?16:0,()=>{Pay(track);SignOrder(1,market!.Id);},
                R("order")!=0||f.Inventory==0?"Needs a finished vehicle and no outstanding order.":
                market==null?"Staff a working marketplace.":!Stock(track)?"Needs one local wood and two stone.":null);
            Offer("refit","Refit the design for timber","Change this generation to timber without advancing it. Lose two trust. Assembly costs four wood.",2,
                !supplied && Stock(Batch(1))?12:0,()=>{Set("model",1);Trust(-2);Add("refits");},
                model<=1 || f.Inventory>0 || R("order")!=0 || gen==f.Proven?"Needs an unproven metal design, no stock and no order.":null);
            Offer("warranty","Settle warranty claims","Clear six risk and recover two public trust.",4,18,()=>{Risk(-6);Trust(2);},R("risk")==0?"No outstanding claims.":null);
        }
    }
}
