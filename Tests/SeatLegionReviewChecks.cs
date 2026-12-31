using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static RuralTrial ArmedStart(Balance rules,int id,int age=0)
    {
        var profiles=rules.Nations.CampaignProfiles(3,42);
        profiles[0]=profiles[0] with{Traits=[],Government=rules.Nations.Governments.Single(x=>x.Value.CatalogueNumber==id).Key};
        var game=New(rules,42,profiles,new WorldSettings(Diplomacy:true,Ages:age==0?null:new AgesSettings(Start:age),Food:id==180?new FoodSettings():null));
        var g=new RuralTrial(game);
        g.N.SetTreasury(500);
        g.N.Stock[(int)R.Wood]=100;
        if(!game.HasFood)g.N.Stock[(int)R.Food]=150;
        foreach(var c in game.Trials(g.N)){c.Happiness=80;c.Hunger=0;c.Health=100;}
        return g;
    }

    private static Citizen[] ArmedRanks(RuralTrial g,int count=3,UnitKind kind=UnitKind.Infantry)
    {
        var troops=g.Sim.TrialRanks(0,count,g.N.Capital+new Point(0,9),kind,count);
        foreach(var c in troops){c.ServiceDays=6;c.Happiness=80;c.Hunger=0;c.Rations=3;}
        return troops;
    }

    private static void ArmedPair(Balance rules,int number,string opening,Action<RuralTrial> scenario)
    {
        var g=ArmedStart(rules,number);
        g.First(opening);
        var clone=new RuralTrial(Load(rules,g.Sim.Save()));
        scenario(g);scenario(clone);
        static IEnumerable<(int,float,float,float,float,int,int)> People(RuralTrial t)=>
            t.Sim.State.Citizens.Values.Where(c=>c.Nation==0).Select(c=>(c.Id,c.Health,c.Wealth,c.Happiness,c.Experience,c.Company,c.EquipmentWear));
        g.Need(g.N.Treasury==clone.N.Treasury&&g.N.Stock.SequenceEqual(clone.N.Stock)&&g.S.Accounts.SequenceEqual(clone.S.Accounts)&&
            g.S.Log.SequenceEqual(clone.S.Log)&&People(g).SequenceEqual(People(clone)),"Military continuation diverged from reload.");
        g.Validate();
    }

    private static void ArmedAgeReviews(Balance rules,int from,int to)
    {
        foreach(int age in new[]{1,5,9,11,16})
        for(int number=from;number<=to;number++)
        {
            var g=ArmedStart(rules,number,age);
            g.S.DelegateActions=true;
            for(int i=0;i<2;i++)
            {
                g.Sim.State.Tick+=(long)(rules.TickRate*rules.SecondsPerDay);
                g.Sim.ReviewSeat(g.N);g.Validate();
            }
            if(number is 167 or 170 or 175 or 176)
            {
                string marker=number switch{167=>"survey",170=>"licence",175=>"surveyDays",_=>"writing"};
                g.Need(g.S.Acted==g.Sim.Day&&g.R(marker)>0,"Inactive preparatory review in Age "+age);
                g.Need(g.R("served")+g.R("reliefs")+g.R("contracts")+g.R("reports")+g.R("graduates")==0,"Civilian preparation earned military credit.");
            }
            var replay=new RuralTrial(Load(rules,g.Sim.Save()));
            g.Need(g.S.Accounts.SequenceEqual(replay.S.Accounts)&&g.Sim.SeatOptions(0).Briefing==replay.Sim.SeatOptions(0).Briefing,
                "Age "+age+" lost its reviewed military register.");
        }
    }

    private static void LegionDepth(Balance rules)
    {
        static Company Bind(RuralTrial g,Citizen[] ranks)=>g.Sim.FormCompany(0,ranks.Select(c=>c.Id),"Second review")!;
        static Citizen Get(RuralTrial g,string key)=>g.Sim.State.Citizens[g.R(key)];
        ArmedPair(rules,166,"school",g=>{
            var archers=ArmedRanks(g,2,UnitKind.Archer);Bind(g,archers);
            g.Next();g.Act("enter-"+archers[0].Id);g.Next();
            while(g.R("practice")<2){g.Act("coach");g.Next();}
            int shots=archers.Sum(c=>c.ShotsUsed);g.Act("match");
            g.Need(g.R("matches")==1&&Get(g,"champion").Experience>0&&archers.Sum(c=>c.ShotsUsed)==shots+4,"Competitive round skipped physical ammunition.");
        });
        ArmedPair(rules,167,"survey",g=>{
            var army=ArmedRanks(g);var force=Bind(g,army);g.Next();g.Act("sector1");
            g.Need(g.R("watch")==4,"Survey did not extend deployment.");
            foreach(var c in army)c.Position=g.N.Capital+new Point(32,0);
            g.Next();g.Act("post-"+force.Id);g.Next();
            foreach(var c in army)c.Position=g.N.Capital+new Point(-32,0);
            g.Next();g.Act("redeploy3");g.Next();
            g.Need(g.R("days")==1&&g.R("sector")==3&&g.R("reliefs")==0,"Reassignment created false relief.");
        });
        ArmedPair(rules,168,"zone-",g=>{
            var troops=ArmedRanks(g);var gate=g.Build(B.Gate,8);
            foreach(var c in troops)c.Position=gate.Position;g.Sim.RefreshPeople();g.Next();
            float wood=g.N.Amount(R.Wood);g.Act("gatePost");g.Next();
            g.Need(g.R("watches")==1&&g.N.Amount(R.Wood)==wood-2,"The post missed its watch or timber cost.");
            gate.Health=1;g.Next();g.Need(g.R("gateDays")==0&&g.R("watches")==1,"Ruined gate retained a watch.");
        });
        ArmedPair(rules,169,"chapter",g=>{
            var force=Bind(g,ArmedRanks(g));
            g.Next();g.Act("bind-"+force.Id);g.Next();g.Act("vow1");g.Next(3);g.Act("vow2");g.Next(3);
            g.Need(g.R("duties")==3,"Repeated company duties failed to accumulate.");
            g.Act("standard");g.Need(g.R("banners")==1&&g.R("duties")==0,"Company standard did not spend its distinctions.");
        });
        ArmedPair(rules,170,"rateCard",g=>{
            var client=g.Sim.Trials(g.N).First(c=>c.Id!=g.N.Leader!.Citizen);
            client.Wealth=30;var guard=ArmedRanks(g);var force=Bind(g,guard);
            var chief=g.Sim.State.Citizens[force.Commander];float pay=chief.Wealth;
            foreach(var person in guard)person.Position=client.Position;
            g.Next();double start=g.N.Treasury;g.Act("broker");g.Next();g.Act("detail-"+force.Id);g.Next();g.Act("premium");
            g.Next();g.Act("sign");g.Next(4);
            g.Need(g.R("contracts")==1&&client.Wealth==24&&chief.Wealth==pay+1&&g.N.Treasury==start+4,"Premium guard fee or commander share was duplicated.");
        });
        ArmedPair(rules,171,"register",g=>{
            g.Next();g.Act("call1");g.Next();
            double gold=g.N.Treasury;double savings=g.Sim.State.Citizens.Values.Sum(c=>(double)c.Wealth);
            g.Act("allowance");g.Next();
            g.Need(g.N.Treasury==gold-2&&Math.Abs(g.Sim.State.Citizens.Values.Sum(c=>(double)c.Wealth)-savings-2)<.0001&&
                g.Sim.DecideSeat(0,"allowance")!=null,"Household allowance repeated or went missing.");
        });
        ArmedPair(rules,172,"ward-",g=>{
            var troops=ArmedRanks(g);var force=Bind(g,troops);
            foreach(var c in troops)c.Position=Get(g,"ward").Position;
            g.Next();g.Act("guard-"+force.Id);g.Next();g.Act("detail");g.Next(2);g.Act("commend");
            g.Need(Get(g,"decorated").Id!=force.Commander&&g.R("elite")==2,"A junior commendation did not cost drill.");
        });
        ArmedPair(rules,173,"design",g=>{
            var rank=ArmedRanks(g);Bind(g,rank);g.Next();g.Act("builder-"+rank[0].Id);
            g.Next();g.Act("frame");g.Next(2);g.Act("certify");g.Next();g.Act("practicum");
            g.Need(Get(g,"apprentice").Experience>0&&g.N.Amount(R.Wood)==94,"Missing apprentice or materials.");
            rank[0].Unit=null;g.Next();g.Need(g.R("field")==0,"A discharged instructor kept field accreditation.");
        });
        ArmedPair(rules,174,"roll",g=>{
            var ranks=ArmedRanks(g);Bind(g,ranks);foreach(var c in ranks)c.UnpaidServiceDays=2;
            g.Next();g.Act("count");g.Next();int days=g.R("term");double total=ranks.Sum(c=>(double)c.Wealth);
            g.Act("appropriation");
            g.Need(g.R("mandate")==2&&g.R("term")==days-1&&Math.Abs(ranks.Sum(c=>(double)c.Wealth)-total-3)<.0001&&
                ranks.All(c=>c.UnpaidServiceDays==2),"Welfare grant overwrote normal pay claims.");
        });
        ArmedPair(rules,175,"sketch",g=>{
            g.Next(2);double cash=g.N.Treasury;g.Act("maps");
            g.Need(g.R("charts")==1&&g.N.Treasury==cash-1&&g.R("reports")==0,"A map sketch counted as a patrol.");
            var scouts=ArmedRanks(g,2,UnitKind.Scout);Bind(g,scouts);
            scouts[0].Position=g.N.Capital+new Point(28,0);scouts[1].Position=g.N.Capital+new Point(-28,0);
            g.Next();g.Act("ranger-"+scouts[0].Id);g.Next();g.Act("ranger-"+scouts[1].Id);g.Next();
            g.Need(g.R("network")==2&&g.R("reports")==2,"Mapped positions lost.");
        });
        ArmedPair(rules,176,"lectures",g=>{
            g.Next(2);g.Act("class");g.Need(g.R("class")==8+g.Sim.MandateEra(g.N),"Prepared syllabus did not extend instruction.");
            var ranks=ArmedRanks(g);var force=Bind(g,ranks);g.Next();g.Act("lead-"+force.Commander);g.Next();
            g.Act("changeCourse");g.Need(g.R("course")==2&&g.R("practice")==0,"Changed course retained credit.");
            g.Next(3);foreach(var c in ranks)c.EquipmentWear=55;
            g.Need(g.Sim.DecideSeat(0,"examine")!=null,"An unfit majority passed the exam.");
            foreach(var c in ranks)c.EquipmentWear=0;
            g.Act("examine");g.Need(g.R("graduates")==1,"Logistics exam did not recover.");
        });
        ArmedPair(rules,177,"depot",g=>{
            var ranks=ArmedRanks(g);var force=Bind(g,ranks);g.Next();g.Act("expedition-"+force.Id);g.Next();
            foreach(var c in ranks){c.Position=g.N.Capital+new Point(60,0);c.EquipmentWear=50;}
            g.N.Stock[(int)R.Tools]=1;int depot=g.R("depot");g.Act("camp");
            g.Need(g.N.Amount(R.Tools)==0&&g.R("serviced")==3&&g.R("depot")==depot-2&&ranks.All(c=>c.EquipmentWear==30),"Camp lacked tools or did not service the ranks.");
        });
        ArmedPair(rules,178,"town-",g=>{
            var residents=g.Sim.Trials(g.N).Where(c=>c.Id!=g.N.Leader!.Citizen&&g.Sim.HomeTown(c.Home)==g.R("district")).DistinctBy(HouseholdAccount).Take(2).ToArray();
            g.Need(residents.Length==2,"Two resident households needed.");foreach(var c in residents)c.ServiceDays=5;
            g.Next();g.Act("grant");g.Next();g.Act("privilege1");g.Next();g.Act("cohort");
            g.Need(g.R("rights")==2&&g.R("partner")!=g.R("veteran"),"The second household was not represented.");
        });
        var muster=ArmedStart(rules,176);var free=ArmedRanks(muster,4);
        free[1].Orders.Add(new(Order.Move,muster.N.Capital,Formation.Line));free[2].ManualMilitaryOrder=true;free[3].Activity=Activity.Fighting;
        var choice=muster.Sim.SeatOptions(0).Choices.Single(c=>c.Id.StartsWith("muster-"));
        muster.Need(choice.Priority==0,"A human company muster was delegated.");
        free[0].Field!.Wing=17;
        muster.Need(muster.Sim.DecideSeat(0,choice.Id)!=null,"Stale muster stole a wing member.");
        free[0].Field!.Wing=0;muster.N.Computer=true;
        var offer=muster.Sim.SeatOptions(0);
        muster.Sim.RunDelegation(muster.N,offer);
        muster.Need(free[0].Company!=0&&free.Skip(1).All(c=>c.Company==0)&&free[1].Orders.Count==1,"Muster displaced committed soldiers.");
        ArmedAgeReviews(rules,166,178);
        Console.WriteLine("Legion · 13 paired continuations, protected manual orders, four peacetime preparations and 65 Age openings.");
    }
}
