namespace Sovereign.Core;

internal static class SeatPatricianChecks
{
    public static void Run(Balance rules)=>Simulation.CheckPatrician(rules);
}

public sealed partial class Simulation
{
    internal static void CheckPatrician(Balance rules)
    {
        RuralTrial Start(int age=0,bool local=false)
        {
            var g=new RuralTrial(RuralStart(rules,4,age:age,local:local));
            int i=0;
            foreach(var c in g.Sim.Trials(g.N))
            {
                c.Happiness=75;c.Household=c.Id;
                if(c.Id!=g.N.Leader?.Citizen)c.Wealth=30-i++;
            }
            g.Need(i>=4,"Insufficient adult households for the market fixture.");
            g.N.Stock[(int)Resource.Wood]=40;
            g.S.Trust=65;
            return g;
        }
        static Citizen Person(RuralTrial g,string key)=>g.Sim.State.Citizens[g.R(key)];
        static void Play(RuralTrial g,params string[] actions)
        {foreach(var id in actions){g.Act(id);g.Next();}}
        static void Reject(RuralTrial g,string action)
        {
            var before=g.Sim.Save();
            g.Need(g.Sim.DecideSeat(0,action)!=null&&before==g.Sim.Save(),"Rejected action mutated state · "+action);
        }
        static void Invalid(RuralTrial g,string key,int value)
        {
            int old=g.R(key);g.S.Set(key,value);bool bad=false;
            try{g.Validate();}catch(InvalidDataException){bad=true;}
            g.S.Set(key,old);g.Need(bad,"Accepted malformed ledger · "+key);
        }
        RuralTrial Copy(RuralTrial g)=>new(Load(rules,g.Sim.Save()));
        foreach(var (age,grade) in new[]{(1,0),(5,1),(8,2),(11,3),(14,4),(0,2)})
        {
            var g=Start(age);
            Play(g,"silk","iron");
            var a=Person(g,"silkPatron");var d=Person(g,"ironPatron");
            g.Need(a.Wealth==30&&d.Wealth==29&&!CommonHouse(a,d),"The two richest distinct houses were not seated.");
            d.Wealth=1;Reject(g,"auction");d.Wealth=2;
            double before=g.N.Treasury;
            g.Act("auction");Reject(g,"awardiron");
            int wood=6-grade;
            g.Need(g.N.Treasury==before-3&&a.Wealth==29-grade&&d.Wealth==1&&g.R("timberQuote")==wood&&
                g.Sim.NationalBulletins().Any(x=>x.Title=="Patrician bids"&&x.Deadline==g.Sim.Day+2),"Posting failed to conserve household funds or show the hearing.");
            Invalid(g,"ironBid",0);Invalid(g,"silkBid",6);Invalid(g,"ironPatron",a.Id);Invalid(g,"timberQuote",1);
            var copy=Copy(g);
            foreach(var t in new[]{g,copy})
            {
                t.Next(2);Reject(t,"audit");Reject(t,"forge");int trust=t.S.Trust;
                t.Act("awardiron");
                t.Need(t.S.Trust==trust-(grade>0?5:0)&&Person(t,"silkPatron").Wealth==30&&Person(t,"ironPatron").Wealth==1&&
                    t.Sim.NationalBulletins().All(x=>x.Title!="Patrician bids"),"Refund or lower offer penalty incorrect.");
                t.Next(4);t.N.Stock[(int)Resource.Wood]=wood-1;Reject(t,"deliver");
                t.N.Stock[(int)Resource.Wood]=wood;
                var district=t.Sim.MissionStop(t.N,t.R("marketTown"))!;district.Loyalty=60;
                t.Act("deliver");Reject(t,"deliver");
                t.Need(t.N.Treasury==before-2&&district.Loyalty==67&&t.R("iron")==2&&t.R("bidWins")==1&&t.R("awardsPaid")==1&&
                    t.N.Stock[(int)Resource.Wood]==0&&t.Sim.NationalBulletins().All(x=>x.Title!="Guild contract"),
                    "Unfunded procurement, misplaced timber, duplicate bond or stale delivery.");
            }
            g.Need(copy.S.Accounts.SequenceEqual(g.S.Accounts)&&copy.S.Log.SequenceEqual(g.S.Log)&&
                g.Sim.PatricianRegister(0)==copy.Sim.PatricianRegister(0),"Reloaded award diverged.");
        }

        var queue=Start();Play(queue,"silk","iron","auction");
        queue.Need(queue.Sim.QueueDecision(0,"awardsilk")==null&&queue.Sim.ConfirmDecision(0,"awardsilk",true)==null,
            "Could not approve an award.");
        var approval=queue.S.Orders!.Queue.Single();
        var withdrawn=Copy(queue);
        Play(withdrawn,"cancelBid","auction");
        withdrawn.Need(withdrawn.S.Orders!.Queue.Count==0&&
            withdrawn.Sim.SeatOptions(0).Choices.Single(c=>c.Id=="awardsilk").Detail!=approval.Detail,
            "Withdrawal left a reusable approval on an identical second auction.");
        queue.Act("awardiron");
        queue.Need(queue.S.Orders.Queue.Count==0,"An unchosen bid blocked the decision queue.");

        var small=Start();Play(small,"iron");
        Person(small,"ironPatron").Health=0;
        var remaining=small.Sim.State.Citizens.Values.Where(c=>c.Nation==0&&c.Health>0&&c.Id!=small.N.Leader?.Citizen).ToArray();
        foreach(var c in remaining)c.Household=remaining[0].Id;
        small.Next();small.Act("iron");
        small.Need(small.R("iron")==1&&small.R("ironPatron")>0,"The vacant Iron seat lost its only available nominee to Silk.");
        small.Next();
        var witness=small.Sim.Trials(small.N).First(c=>c.Id!=small.N.Leader!.Citizen&&c.Id!=small.R("ironPatron"));
        witness.Household=100000;
        small.S.Set("silk",1); // Legacy seat with no patron.
        small.Act("forge");small.Need(small.R("clerk")==witness.Id,"A vacant chair prevented an independent inspection.");

        var lapse=Start();Play(lapse,"silk","iron","auction");lapse.Next(2);
        lapse.Need(Person(lapse,"silkPatron").Wealth==30&&Person(lapse,"ironPatron").Wealth==29&&lapse.R("bidClose")==0,
            "Unopened bids were not released on lapse.");
        Play(lapse,"auction","awardsilk");lapse.Next(4);lapse.Warning();
        lapse.Need(lapse.R("bidWins")==0&&lapse.R("silk")==1&&Person(lapse,"silkPatron").Wealth==30,"Default gave the house a seat or retained its bond.");
        Play(lapse,"settle","auction","cancelBid");lapse.Warning(false);
        lapse.Need(Person(lapse,"silkPatron").Wealth==30&&Person(lapse,"ironPatron").Wealth==29,"Withdrawal stranded funds.");
        lapse.Act("auction");var patron=Person(lapse,"silkPatron");var other=Person(lapse,"ironPatron");
        lapse.Need(lapse.Sim.AdoptCharter(0,Government.GrandDuchy)==null&&lapse.R("bidClose")==0&&patron.Wealth==30&&other.Wealth==29,
            "A constitutional change confiscated household savings.");

        var vacant=Start();Play(vacant,"silk","iron","auction");
        double treasury=vacant.N.Treasury;Person(vacant,"ironPatron").Health=0;vacant.Next();
        vacant.Need(vacant.N.Treasury==treasury+3&&vacant.R("ironPatron")==0&&Person(vacant,"silkPatron").Wealth==30,
            "Unclaimed estate or return to a surviving house missing.");
        vacant.Act("iron");vacant.Need(vacant.R("iron")==1&&vacant.R("ironPatron")!=0,"The replacement took a second seat.");

        var asc=Start();Play(asc,"silk","iron","auction");var rich=Person(asc,"silkPatron");rich.Wealth=100;
        asc.Need(asc.Sim.RetireLeader(0)==null&&asc.N.Leader?.Citizen==rich.Id,"Patrician succession ignored the wealthiest candidate.");
        asc.Need(asc.Sim.PatricianRegister(0).Silk.Contains(rich.PersonalName+" pending review · 3 held"),
            "The incoming ruler's deposit was attributed to a replacement.");
        asc.Next();asc.Need(asc.R("silkPatron")==0&&rich.Wealth==103&&asc.R("bidClose")==0,"A ruler kept a conflicting private bid.");

        var contest=Start();Play(contest,"silk","iron");
        var outgoing=Person(contest,"silkPatron");
        Reject(contest,"challengesilk");
        var wealthy=contest.Sim.Trials(contest.N).First(c=>c.Id!=contest.N.Leader!.Citizen&&
            c!=outgoing&&c!=Person(contest,"ironPatron"));
        wealthy.Wealth=50;
        contest.Act("challengesilk");
        contest.Need(contest.R("silkPatron")==wealthy.Id&&outgoing.Happiness==71&&contest.R("silk")==1&&
            contest.S.Trust==62,"A challenge minted seats or skipped its cost.");
        var merger=Start();Play(merger,"silk","iron","auction");
        Person(merger,"ironPatron").Household=Person(merger,"silkPatron").Household;
        Reject(merger,"awardsilk");merger.Next();
        merger.Need(merger.R("ironPatron")==0&&merger.R("bidClose")==0,"Related houses bid against themselves.");

        var local=Start(local:true);Play(local,"silk","cloth");
        foreach(var store in local.Sim.State.Buildings.Values.Where(x=>x.Nation==0&&x.Inventory!=null))store.Inventory![(int)Resource.Wood]=0;
        local.N.LegacyReserve[(int)Resource.Wood]=0;
        Reject(local,"deliver");local.N.LegacyReserve[(int)Resource.Wood]=4;
        Person(local,"clerk").Health=0;Reject(local,"deliver");Play(local,"replaceClerk");local.Act("deliver");
        local.Need(local.N.LegacyReserve[(int)Resource.Wood]==0,"Local reserve never paid for the cloth hall.");

        var old=Start();Play(old,"silk","cloth");old.S.Accounts.Remove("silkPatron");old.S.Accounts.Remove("timberQuote");
        old=Copy(old);old.Act("deliver");old.Need(old.R("deliveries")==1&&old.R("awardsPaid")==0,"A legacy award created a deposit.");

        var honours=Start();Play(honours,"silk","iron","auction","awardsilk","deliver","iron","iron","silk");
        honours.Need(honours.S.Honours.Contains("An open market"),"A fully contested and balanced market earned no distinction.");
        var bot=Start();bot.N.Computer=true;
        for(int i=0;i<8;i++){bot.Sim.RunDelegation(bot.N,bot.Sim.SeatOptions(0));bot.Next();}
        bot.Need(bot.R("bidWins")>=1&&bot.R("arrears")==0,"AI failed to complete a funded auction.");
        CheckReunionBids(rules);
        CompareGuildCampaigns(rules);
        Console.WriteLine("Patrician Oligarchy · six periods, sealed cash, both awards, districts, charter refunds, succession, mergers, recovery, approvals, reunification, replay and AI.");
    }

    // Fork the same human-led start. Only the method of selecting
    // institutional actions changes. Leave all economic inputs untouched.
    private static void CompareGuildCampaigns(Balance rules)
    {
        var charter=rules.Nations.Governments.Single(g=>g.Value.CatalogueNumber==4);
        int fulfilled=0,recovered=0;
        foreach(int age in new[]{1,12,0})
        {
            int seed=16740+age;
            var profiles=rules.Nations.CampaignProfiles(3,seed,false);
            var traits=new List<NationTrait>();
            foreach(var t in charter.Value.SignatureTraits)
                if(traits.Count<4&&traits.All(x=>rules.Nations.Compatible(t,x)))traits.Add(t);
            profiles[0]=profiles[0] with{Government=charter.Key,Traits=traits.ToArray()};
            var start=New(rules,seed,profiles,new WorldSettings(MapSize.Huge,3,Diplomacy:true,Seasons:true,
                LocalStores:age!=0,Ages:age==0?null:new AgesSettings(Start:age),Food:new FoodSettings(),LivingPopulation:true)).Save();
            foreach(string mode in new[]{"supply","default","delegate"})
            {
                var sim=Load(rules,start);
                sim.SetDecisionControl(0,mode=="delegate"?DecisionControl.Delegated:DecisionControl.Manual);
                string[] plan=mode=="default"?["silk","iron","auction","awardsilk","settle","auction","awardiron","deliver"]:
                    ["silk","iron","auction","awardiron","deliver"];
                int cursor=0,misses=0,low=0;
                var decisions=new List<string>();
                for(int elapsed=0;elapsed<CampaignDate.DaysPerYear;elapsed++)
                {
                    sim._auditDecision=(n,a)=>{if(n.Id==0)decisions.Add(sim.Day+"-"+a.Id);};
                    if(mode!="delegate"&&cursor<plan.Length)
                    {
                        string id=plan[cursor];
                        if(sim.SeatOptions(0).Choices.Any(c=>c.Id==id&&c.Problem==null))
                        {
                            if(sim.DecideSeat(0,id) is {} block)throw new InvalidOperationException(block);
                            cursor++;
                        }
                    }
                    for(int step=0;step<rules.TickRate*rules.SecondsPerDay;step++)sim.Advance();
                    var country=sim.State.Nations[0];
                    country.Seat.Validate(sim.Day,4);
                    if(country.MissedPay is {Count:>0})misses++;
                    if(country.MealCoverage<.98f)low++;
                    if(elapsed is 2 or 4 or 8 or 12 or 23)
                    {
                        var book=sim.PatricianRegister(0);
                        sim=Load(rules,sim.Save());
                        if(sim.PatricianRegister(0)!=book)throw new InvalidOperationException("Tender register changed across a campaign checkpoint.");
                    }
                }
                var end=sim.State.Nations[0];
                int won=end.Seat.Read("bidWins");
                if(mode=="supply"&&won>0)fulfilled++;
                if(mode=="default"&&cursor==plan.Length&&won>0&&end.Seat.Read("arrears")==0)recovered++;
                Console.WriteLine($"Guild {seed},{mode},{won},{end.Seat.Read("awardsPaid")},{end.Seat.Trust},{end.Treasury:0.##},{misses},{low},{sim.Population(0)},{string.Join(" ",decisions)}");
            }
        }
        if(fulfilled==0||recovered==0)throw new InvalidOperationException("No ordinary start completed a tender or recovered from a default.");
    }

    private static void CheckReunionBids(Balance rules)
    {
        var baseWorld=New(rules,42,world:new(MapSize.Huge,3,Diplomacy:true));
        var hall=baseWorld.AddBuilding(0,BuildingKind.TownHall,baseWorld.State.Nations[0].Capital+new Point(14,0),1);
        var town=baseWorld.AddSettlement(0,hall.Position,hall.Id,"Guildport");
        hall.Settlement=town.Id;
        for(int i=0;i<9;i++)
        {
            var c=baseWorld.AddCitizen(0,hall.Position,28+i);
            c.Household=c.Id;c.Home=hall.Id;c.Wealth=30;c.Happiness=80;
            town.Movement=new(c.Id,"Guildport",1,1,9,9,MovementStage.Referendum);
        }
        if(baseWorld.RecogniseIndependence(0,town.Id) is {} problem)throw new InvalidOperationException(problem);
        string original=baseWorld.Save();
        foreach(var (id,actions) in new (int,string[])[]{
            (4,["silk","iron","auction"]),(4,["silk","iron","auction","awardiron"]),(10,["house","bond"])})
        {
            var sim=Load(rules,original);
            var child=sim.State.Nations[3];
            child.SetTreasury(300);child.Ministry.Approval=90;
            var gov=rules.Nations.Governments.Single(g=>g.Value.CatalogueNumber==id).Key;
            if(sim.AdoptCharter(3,gov) is {} block)throw new InvalidOperationException("Reunion charter · "+block);
            foreach(var action in actions)
            {
                sim.State.Tick+=(long)(rules.TickRate*rules.SecondsPerDay);
                sim.InstitutionDay(child);
                if(sim.DecideSeat(3,action) is {} hold)throw new InvalidOperationException("Reunion "+action+" · "+hold);
            }
            var claims=new Dictionary<int,float>();
            foreach(var (key,account) in new[]{("silkPatron","silkBid"),("ironPatron","ironBid"),("bondPerson","bondStake")})
            {
                int owner=child.Seat.Read(key),deposit=child.Seat.Read(account);
                if(deposit>0)claims.Add(owner,sim.State.Citizens[owner].Wealth+deposit);
            }
            if(claims.Count!=(actions[^1]=="auction"?2:1))throw new InvalidOperationException("Missing private deposit.");
            sim=Load(rules,sim.Save());
            sim.Reintegrate(sim.State.Nations[3],sim.State.Nations[0]);
            sim=Load(rules,sim.Save());
            var old=sim.State.Nations[3];
            if(old.AbsorbedBy!=0||old.Seat.Read("silkBid")+old.Seat.Read("ironBid")+old.Seat.Read("bondStake")!=0||
                claims.Any(x=>sim.State.Citizens[x.Key].Nation!=0||sim.State.Citizens[x.Key].Wealth!=x.Value))
                throw new InvalidOperationException("Reunification stranded or duplicated a private deposit.");
        }
    }
}
