using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Exercise the discretionary decision after the opening, including lost
    // counterparties. These controlled steps leave movement and jobs alone.
    internal static void BusinessScenarios(Balance rules,int first,int last)
    {
        List<Exception> failures=[];
        for(int id=first;id<=last;id++)
        {
            try{Scenario(id);}
            catch(Exception e){failures.Add(new InvalidOperationException($"#{id} · {e.Message}",e));}
        }
        foreach(int age in new[]{1,5,9,11,14})
            try{Progression(age);}
            catch(Exception e){failures.Add(new InvalidOperationException($"#{first} age {age} · {e.Message}",e));}
        if(failures.Count>0)throw new AggregateException(failures);
        Console.WriteLine($"Commercial cases {first}–{last} · contracts, interrupted work, costs, five development stages and checkpoint branches.");

        Simulation Start(int id,int age=0)
        {
            var profiles=rules.Nations.CampaignProfiles(3,42);
            profiles[0]=profiles[0] with{Traits=[],Government=rules.Nations.Governments.Single(x=>x.Value.CatalogueNumber==id).Key};
            var game=New(rules,42,profiles,new WorldSettings(LocalStores:id is 199 or 203 or 207 or 214 or 223,
                Food:id==199?new FoodSettings():null,Ages:age==0?null:new AgesSettings(age,age)));
            var nation=game.State.Nations[0];
            nation.SetTreasury(id==218?20:200);
            foreach(var person in game.Trials(nation)){person.Happiness=85;person.Wealth=20;}
            return game;
        }
        static void Require(bool result,string message)
        {
            if(!result)throw new InvalidOperationException(message);
        }
        static void Validate(SeatState s)
        {
            if(s.Number<=202)SeatEnterpriseRules.Validate(s);
            else if(s.Number<=214)SeatCommerceRules.Validate(s);
            else SeatVentureRules.Validate(s);
        }
        static void Decide(Simulation game,string id)
        {
            if(game.DecideSeat(0,id) is {} issue)throw new InvalidOperationException($"{id} · {issue}");
            var n=game.State.Nations[0];
            Validate(n.Seat);
            double cash=n.Treasury;
            Require(game.DecideSeat(0,id)!=null && n.Treasury==cash,$"Duplicate {id} accepted.");
        }
        static void Review(Simulation game,int count=1,bool delegated=false)
        {
            var n=game.State.Nations[0];
            while(count-->0)
            {
                game.State.Tick+=(long)(game.Rules.SecondsPerDay*game.Rules.TickRate);
                if(delegated)game.ReviewSeat(n);else game.InstitutionDay(n);
                Validate(n.Seat);
            }
        }
        void Progression(int age)
        {
            int rank=age switch {1=>0,5=>1,9=>2,11=>3,_=>4};
            int[] governments=first switch {191=>[195],203=>[203],_=>[221,223]};
            foreach(int id in governments)
            {
                var game=Start(id,age);
                var n=game.State.Nations[0];var s=n.Seat;
                string duration="operation",counter="";
                int target=0;
                if(id==195)
                {
                    Decide(game,"module");Review(game);Decide(game,"support");Review(game);Decide(game,"uptime");
                    duration="businessDays";counter="audits";target=4+rank;
                }
                else if(id==203)
                {
                    Decide(game,"puzzle");Review(game);Decide(game,"panel");
                    duration="goodwill";counter="panels";target=3+rank;
                }
                else
                {
                    s.DelegateActions=true;
                    var orders=game.Trials(n).ToDictionary(c=>c.Id,c=>c.WorkOrder);
                    Review(game,2,true);
                    Require(s.Read(id==221?"watch":"packing")>0,$"Delegate never started #{id}.");
                    Require(orders.All(p=>game.State.Citizens[p.Key].WorkOrder==p.Value),"Changed manual order.");
                    counter=id==221?"patrols":"localOrders";target=(id==221?4:3)+rank;
                }
                var branch=Load(rules,game.Save());
                foreach(var sim in new[]{game,branch})
                {
                    if(id!=203)Review(sim,id==223?2:3,id>=221);
                    var state=sim.State.Nations[0].Seat;
                    Require(state.Read(counter)==1 && state.Read(duration)==target,
                        $"Stage mismatch #{id} · {counter} {state.Read(counter)}, {duration} {state.Read(duration)}/{target}.");
                    Require(state.Read("contracts")==0 && state.Read("landings")==0,"Invented military or export credit.");
                    state.DelegateActions=false;Review(sim,target);
                    Require(state.Read(duration)==0 && state.Read(counter)==1,"Benefit failed to expire.");
                }
                var other=branch.State.Nations[0];
                Require(n.Treasury==other.Treasury && n.Stock.SequenceEqual(other.Stock) && s.Accounts.SequenceEqual(other.Seat.Accounts),
                    $"Checkpoint divergence #{id}.");
            }
        }
        void Scenario(int id)
        {
            var game=Start(id);var world=game.State;
            var n=world.Nations[0];var s=n.Seat;
            var hall=game.ReviewSites(0).First(b=>b.Nation==0 && b.Kind==B.TownHall);
            var people=game.Trials(n);
            var firstResident=people.First(c=>c.Id!=n.Leader?.Citizen);
            int V(string k)=>s.Read(k);
            void Act(string k)=>Decide(game,k);
            void Next(int count=1)=>Review(game,count);
            void Step(string k,int count=1){Act(k);Next(count);}
            void Blocked(string k)=>Require(game.DecideSeat(0,k)!=null,"Should reject "+k);
            void One(string key)=>Require(V(key)==1,$"{key} = {V(key)}");
            switch(id)
            {
                case 191:
                {
                    Step(game.SeatOptions(0).Choices.First(x=>x.Id.StartsWith("site-") && x.Problem==null).Id);
                    Step("blueprint");Step("bid1");
                    float wood=n.Amount(R.Wood);int deadline=V("days");Act("model");
                    Require(V("days")==deadline+2 && n.Amount(R.Wood)==wood-2,"Missing model cost or extension.");
                    Next();Blocked("model");
                    var home=game.CommerceFixtureSite(B.House);home.Settlement=V("town");Next();One("commissions");break;
                }
                case 192:
                    Step("chassis");Step("assemble");game.AddBuilding(0,B.Road,n.Capital+new Point(9,0),1);
                    Step("order1");Step("service");One("inspections");Next(8);Blocked("service");break;
                case 193:
                    n.Stock[(int)R.Textiles]=2;Step("pattern");Step("sew");Act("wardrobe");
                    Require(V("rack")==1 && V("sold")==0 && people.Any(c=>c.LastClothedDay==game.Day),"Garment donation inconsistent.");break;
                case 194:
                    Step("houses");n.Money.LastTrade=new(){Exports=2};Step("voyage");Blocked("charter");
                    Step("rival");Step("charter",2);One("charters");
                    Require(V("vote1")==0 && V("vote2")==0 && V("backed1")==0,"Spent endorsement counted twice.");break;
                case 195:
                    Step("module");Step("support");Step("uptime");Step("module2");
                    Require(V("auditDays")==0 && V("risk")>=4 && V("audits")==0,"Changed suite passed guarantee.");break;
                case 196:
                {
                    Step("office");Step("ship0");Step("ship0");Step("office-2");
                    int a=V("cash0"),z=V("cash1");double gold=n.Treasury;Act("balance");
                    Require(n.Treasury==gold && V("cash0")<a && a+z==V("cash0")+V("cash1"),"Branch transfer created funds.");break;
                }
                case 197:
                    Step("roadmap");n.Production[(int)R.Wood]=2;Step("sample");Step("replicate",2);
                    One("replications");Act("launch");One("generation");break;
                case 198:
                {
                    Step("fitout");Step("hold");Step("ticket");
                    var buyer=world.Citizens[V("patron")];float money=buyer.Wealth;
                    Blocked("collect");n.Stock[(int)R.Textiles]=1;Act("collect");
                    Require(buyer.Wealth==money-2 && V("margin")==3 && n.Amount(R.Textiles)==0,"Quote or stock mismatch.");
                    Next();Blocked("collect");break;
                }
                case 199:
                {
                    Step("hub-"+hall.Id);firstResident.Hunger=36;
                    float food=n.Amount(R.Food),used=n.UsedToday[(int)R.Food];Act("aid");
                    Require(firstResident.Hunger==16 && n.Amount(R.Food)==food-1 && n.UsedToday[(int)R.Food]==used+1,"Local portion mismatch.");break;
                }
                case 200:
                    game.CommerceFixtureSite(B.House,resident:firstResident);Step("catalogue");Step("craft");Step("grant",2);
                    One("grants");Require(V("homes")==0 && V("stock")==0,"Grant entered private account.");break;
                case 201:
                    Step("reception");Step("property-"+hall.Id);Step("local");Step("tour");
                    One("tours");One("stays");break;
                case 202:
                    game.CommerceFixtureSite(B.School,staff:true);Step("circuit");Step("assemble");Step("classroom",2);
                    One("lessons");Require(V("batch")==1 && V("devices")==0,"Teaching kit entered sales.");break;
                case 203:
                    Step("puzzle");Step("panel");One("panels");Blocked("panel");
                    Require(V("puzzles")==0 && V("sales")==0,"Test panel left saleable goods.");break;
                case 204:
                {
                    Step("manuscript",3);Step("publish");var room=game.CommerceFixtureSite(B.School,staff:true);
                    Step("rooms");Step("reading");room.Health=0;Next();One("cancelled");
                    room.Health=game.MaxStructureHealth(room);Step("rooms");Step("reading",2);One("tours");break;
                }
                case 205:
                {
                    Step("office");game.CommerceFixtureSite(B.Farm,staff:true);n.Production[(int)R.Food]=5;
                    Step("cultivate",3);var grower=world.Citizens[V("lastGrower")];float cash=grower.Wealth;
                    Step("award");Require(grower.Wealth==cash+3,"No grower payment.");Blocked("award");break;
                }
                case 206:
                    Step("quality");Step("study");Step("access");firstResident.Health=60;Act("outreach");
                    Require(firstResident.Health==68 && V("care")==1,"Home visit ignored vouchers.");break;
                case 207:
                    Step("brand");Step("boxes");Act("sample");One("samples");Require(V("stock")==0,"Samples stayed on shelf.");break;
                case 208:
                {
                    Step("relay");Step("subscribe");
                    var member=world.Citizens[V("member0")];var tower=world.Buildings[V("relay0")];
                    int served=V("served");
                    member.Position=tower.Position+new Point(24,0);Step("portable");
                    Require(V("served")==served+1,"Temporary relay disconnected too early.");Next(3);
                    Require(V("relayDays")==0 && V("remote")==0,"Unexpired portable relay.");break;
                }
                case 209:
                {
                    Step("capitalise");Step("cover",3);var site=game.CommerceFixtureSite(B.LumberCamp,staff:true);site.Health-=10;
                    world.Weather[631]=new(631,0,WeatherHazard.Wildfire,game.Day-1,game.Day,game.Day+6,site.Position,.25f,site.Id);
                    Next();Step("pay");float wood=n.Amount(R.Wood);Step("restore");
                    Require(site.Health==game.MaxStructureHealth(site) && V("fund")==0 && n.Amount(R.Wood)==wood-2 && V("claim")==0,"Repair charged incorrectly.");
                    Blocked("restore");break;
                }
                case 210:
                    Step("estate");var residence=game.CommerceFixtureSite(B.House,resident:firstResident);
                    Step("register");Step("lease",3);One("leases");Require(firstResident.Home==residence.Id,"Tenant reassigned.");break;
                case 211:
                {
                    var site=game.CommerceFixtureSite(B.MeetingHouse,.1f);
                    Step("tender");Act("inspect");site.Progress=.4f;Next(2);Require(V("inspected")==0,"Premature final credit.");
                    site.Progress=1;Next();One("inspected");One("civic");break;
                }
                case 212:
                    Step("finance");Step("observe");Step("chart",2);One("charts");
                    Require(V("finance")==0 && V("launches")==0,"Used prepaid grant twice.");break;
                case 213:
                    Step("rights");Step("print");Step("encore");One("readings");Blocked("encore");break;
                case 214:
                    Step("sponsor");Step("race");Step("fit");Act("race");One("customRaces");Require(V("fitted")==0,"Reusable fitting.");break;
                case 215:
                    Step("atelier");Step("carve");Step("collection");One("archives");Blocked("collection");break;
                case 216:
                {
                    Step("prototype");var farm=game.AddBuilding(0,B.Farm,n.Capital,1);game.Assign(firstResident,farm);
                    Step("reaper");Step("demonstrate",3);One("demos");break;
                }
                case 217:
                    Step("licence");Step("canteen");Act("teach");
                    people.First(c=>c.Id!=V("operator")).Hunger=18;Next();One("trained");break;
                case 218:
                {
                    Step("lot");Act("seal");int bid=V("amount");var buyer=world.Citizens[V("sealed")];float money=buyer.Wealth;
                    Next(3);One("bidWins");Require(V("proceeds")==bid && buyer.Wealth==money-bid,"Incorrect private auction debit.");break;
                }
                case 219:
                    Step("audit");Step("plan");Act("certify");s.Census.Unhoused=0;s.Census.Hungry=0;Next(10);One("certified");break;
                case 220:
                {
                    n.Administration.ProduceFood=true;n.Administration.Paused=false;game.AddBuilding(0,B.Farm,n.Capital,1);
                    Step("vacancy");Step("place");var employee=world.Citizens[V("hire")];float cash=employee.Wealth;
                    Step("bursary");Blocked("bursary");Next();One("placements");Require(employee.Wealth==cash+2,"Retention payment mismatch.");break;
                }
                case 221:
                    Act("watch");world.Citizens[V("volunteer")].Happiness=10;Next();One("claims");
                    Step("watch",3);One("patrols");Require(V("contracts")==0,"Spurious military contract.");break;
                case 222:
                    Step("tooling");Step("wings");Step("controls");Step("assemble",6);Step("assess");One("certificate");Blocked("assess");break;
                case 223:
                {
                    float wood=n.Amount(R.Wood);Act("pack");var packer=world.Citizens[V("packer")];packer.Happiness=2;
                    Next();One("damaged");packer.Happiness=85;Step("pack",2);One("localOrders");
                    Require(V("damaged")==0 && V("landings")==0 && n.Amount(R.Wood)==wood-4,"Domestic freight duplicated.");break;
                }
                case 224:
                    Step("pitch");Step("art");Step("motion");Step("art");Step("premiere");Step("screen");One("showing");Blocked("screen");break;
                case 225:
                    game.CommerceFixtureSite(B.Farm,staff:true);Step("acquire");Step("integrate");Step("acquire");
                    Step("integrate");Blocked("pool");Step("integrate");Step("pool",4);One("pools");break;
            }
            Validate(s);
            string key=id<=202?"businessDays":id<=214?"goodwill":"operation";
            s.Set(key,11);
            try{Validate(s);}
            catch(InvalidDataException){return;}
            throw new InvalidOperationException("Accepted invalid benefit duration.");
        }
    }
}
