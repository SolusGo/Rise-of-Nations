namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void CheckFiscalAi(Balance rules)
    {
        static void Require(bool ok,string problem)
        {
            if(!ok)throw new InvalidOperationException("Fiscal AI · "+problem);
        }
        Simulation Start(int age,bool auto=true)=>New(rules,42,
            world:new WorldSettings(Nations:1,Ages:age==0?null:new AgesSettings(age)),allComputer:auto);

        // Separate the user reserve from the AI response to a paid or failed payroll.
        // Only trade countries run by a computer can choose a temporary rate.
        Simulation Trade(int age,bool local=true,bool computer=true,int office=193)
        {
            var profiles=rules.Nations.CampaignProfiles(3,42);
            profiles[0]=profiles[0] with {Government=rules.Nations.Governments.Single(x=>x.Value.CatalogueNumber==office).Key,Traits=[]};
            var g=New(rules,42,profiles,new WorldSettings(LocalStores:local,Ages:new AgesSettings(age)),computer);
            var n=g.State.Nations[0];
            n.SetTreasury(10);n.Money.LastPaySale=new(g.Day,120,0,48);
            n.Money.LastMarketIncome=48;n.Money.LastPayroll=60;
            return g;
        }
        foreach(var g in new[]{Trade(4,false),Trade(4,computer:false),Trade(7),Trade(4,office:1)})
        {
            var n=g.State.Nations[0];float normal=n.Tax;g.ReviewPayrollRate(n);
            Require(n.Tax==normal && n.Money.TradeTaxBase==null,"Wrong government or management changed tax.");
        }
        // The original cooperative keeps its Industry group and may still
        // finance local payroll under the same conditions as a trading firm.
        foreach(bool localStores in new[]{false,true})
        {
            var game=Trade(4,localStores,office:195);
            var n=game.State.Nations[0];
            var lenders=game.State.Citizens.Values.Where(c=>c.Nation==0).ToArray();
            foreach(var person in lenders){person.Wealth=20;person.Happiness=80;person.Hunger=0;}
            n.Research.Completed.Add("market-days");
            n.SetTreasury(0);n.Seat.Trust=60;n.MealCoverage=1;
            WageEstimate? estimate=new(12,12,0);
            game.ReviewPaydayNotes(n,lenders,ref estimate);
            Require((n.Money.Notes?.Principal??0)==(localStores?12:0) && n.Treasury==(localStores?12:0) &&
                lenders.All(c=>c.Wealth>=15),"Software cooperative bypassed lending conditions");
        }
        foreach(bool automatic in new[]{false,true})
        {
            var industrial=Trade(7,computer:automatic,office:191);
            var firm=industrial.State.Nations[0];var ordinary=firm.Tax;
            firm.Money.LastPaySale=null;firm.Money.LastMarketIncome=58;
            industrial.ReviewPayrollRate(firm,[new(0,"Store","Upkeep",15,true)]);
            Require(firm.Tax==ordinary,"A maintenance bill raised industrial tax.");
            industrial.ReviewPayrollRate(firm,[new(1,"Worker","Trade",20,false)]);
            Require(firm.Tax==(automatic?.30f:ordinary) && firm.Treasury==10,
                "Industrial response changed cash, ignored missed pay or overrode the player.");
            industrial.ReviewPayrollRate(firm);
            Require(firm.Tax==ordinary && firm.Money.TradeTaxBase==null,"Industrial tax outlasted the shortfall.");
        }
        // An established device maker can retain a limited buffer before
        // missing a wage. Verify the actual charge, thresholds and release.
        var factory=Trade(7,office:202);
        var maker=factory.State.Nations[0];
        var crew=Enumerable.Range(0,50).Select(_=>factory.AddCitizen(0,maker.Capital,28)).ToArray();
        foreach(var worker in crew)worker.WorkOrder=WorkerOrder.Gather;
        float ordinaryRate=maker.Tax;
        maker.Money.LastPaySale=null;
        maker.MealCoverage=1;
        void ReviewFactory()=>factory.ReviewPayrollRate(maker,null,crew);
        void NoBuffer()
        {
            ReviewFactory();
            Require(maker.Tax==ordinaryRate && maker.Money.TradeTaxBase==null,"Unexpected device maker reserve.");
        }
        maker.Seat.Set("devices",7);NoBuffer();
        maker.Seat.Set("devices",8);
        maker.Computer=false;NoBuffer();maker.Computer=true;
        maker.Administration.Paused=true;NoBuffer();maker.Administration.Paused=false;
        maker.MealCoverage=.95f;NoBuffer();maker.MealCoverage=1;
        maker.Money.LastMarketIncome=0;NoBuffer();maker.Money.LastMarketIncome=40;
        maker.PolicyExpiry[CivicPolicy.WageRelief]=factory.Day+1;NoBuffer();maker.PolicyExpiry.Remove(CivicPolicy.WageRelief);
        ReviewFactory();ReviewFactory();
        Require(maker.Tax==.30f && maker.Money.TradeTaxBase==ordinaryRate && maker.Treasury==10 &&
            maker.Money.LastPaySale==null && maker.Money.Notes==null,"Factory reserve created money or exceeded its cap.");
        maker.SetTreasury(500);NoBuffer();
        var normalBill=factory.EstimateWages(maker,crew);
        double full=1.5*normalBill.Net+normalBill.Margin;
        maker.SetTreasury(full-.04*normalBill.Gross);
        double cash=maker.Treasury;
        ReviewFactory();ReviewFactory();
        Require(Math.Abs(maker.Tax-ordinaryRate-.04f)<.0001f && maker.Treasury==cash &&
            Math.Abs(cash-factory.EstimateWages(maker,crew).Net-.5*normalBill.Net-normalBill.Margin)<.001,
            "Factory taxed beyond its payroll buffer, compounded tax or credited unpaid wages.");
        factory.SetTax(0,.16f);ReviewFactory();
        Require(maker.Tax==.16f && maker.Money.TradeTaxBase==null,"Factory overrode a manual wage rate.");
        var contingent=Trade(7,office:191);
        var firm191=contingent.State.Nations[0];
        firm191.MealCoverage=1;firm191.Money.LastPaySale=null;
        WageEstimate? shortBill=new(100,96,1);
        float standard=firm191.Tax;
        void CloseGap()=>contingent.ClosePayrollGap(firm191,[],ref shortBill);
        firm191.SetTreasury(10);CloseGap();
        Require(firm191.Tax==standard,"Unfundable payroll raised tax.");
        firm191.SetTreasury(90);
        firm191.Administration.Paused=true;CloseGap();firm191.Administration.Paused=false;
        firm191.Computer=false;CloseGap();firm191.Computer=true;
        Require(firm191.Tax==standard,"Emergency tax bypassed player authority.");
        CloseGap();CloseGap();
        Require(Math.Abs(firm191.Tax-standard-.07f)<.0001 && firm191.Treasury==90 &&
            firm191.Money.TradeTaxBase==standard,"Payday adjustment compounded or changed cash.");
        contingent.ReviewPayrollRate(firm191);
        Require(firm191.Tax==standard && firm191.Money.TradeTaxBase==null,"Normal rate did not resume.");

        foreach(int age in new[]{0,14})
        {
            var trial=Start(age,false);
            var owner=trial.State.Nations[0];
            owner.StaffManualConstruction=false;
            string saved=trial.Save();
            string? problem=trial.ProposeFirstMarket(0,out var quote);
            Require(problem==null && trial.Save()==saved,"Market proposal mutated the world or was blocked. "+problem);
            owner.Administration.Paused=true;
            Require(trial.ConfirmFirstMarket(quote,out _ )!=null,"A paused plan was accepted.");
            owner.Administration.Paused=false;
            int buildings=trial.State.Buildings.Count;
            float beforeWood=owner.Amount(Resource.Wood);
            Require(trial.ConfirmFirstMarket(quote,out int id)==null && trial.ConfirmFirstMarket(quote,out _ )!=null &&
                trial.State.Buildings.Count==buildings+1,"Duplicate market or no market.");
            var site=trial.State.Buildings[id];
            Require(site.OnCompletion is {Minimum:2,StaffSite:true} && trial.CanAutoStaff(site) &&
                Math.Abs(beforeWood-owner.Amount(Resource.Wood)-rules.Buildings[BuildingKind.Marketplace].Cost.GetValueOrDefault(Resource.Wood))<.01f &&
                !owner.StaffManualConstruction,"Staffing leaked or materials were free.");
            var again=Load(rules,trial.Save());
            Require(again.CanAutoStaff(again.State.Buildings[id]) &&
                again.State.Buildings[id].OnCompletion==site.OnCompletion,"Opening instructions lost.");
            for(int j=0;j<rules.SecondsPerDay*rules.TickRate*8 && !again.State.Buildings[id].Complete;j++)again.Advance();
            Require(again.State.Buildings[id] is {Complete:true,MinimumWorkers:2,OnCompletion:null},
                "Opening market did not transfer jobs on completion.");
        }
        Console.WriteLine("Market plans, staff, payment, stale quote, reserve and completion passed.");
        var cloth=Trade(4);var board=cloth.State.Nations[0];var baseTax=board.Tax;
        board.Administration.Paused=true;cloth.ReviewPayrollRate(board);
        Require(board.Tax==baseTax,"Paused government changed tax.");
        board.Administration.Paused=false;board.MealCoverage=.9f;cloth.ReviewPayrollRate(board);
        Require(board.Tax==baseTax,"An underfed trade country raised tax.");
        board.MealCoverage=1;cloth.ReviewPayrollRate(board);
        Require(Math.Abs(board.Tax-(1-46f/60))<.0001f && board.Treasury==10 && board.Money.TradeTaxBase==baseTax,
            "Temporary tax failed to preserve the ordinary rate or altered the treasury directly.");
        var restored=Load(rules,cloth.Save());var other=restored.State.Nations[0];
        Require(other.Money.TradeTaxBase==baseTax && other.Tax==board.Tax,"Temporary rate lost during reload.");
        other.Money.LastPaySale=new(restored.Day,80,0,34);
        other.Money.LastMarketIncome=34;
        restored.ReviewPayrollRate(other);
        Require(other.Money.TradeTaxBase==baseTax && other.Tax==board.Tax,
            "A lean consignment ended the emergency rate before ordinary receipts.");
        other.Money.LastMarketIncome=44;
        restored.ReviewPayrollRate(other);
        Require(other.Money.TradeTaxBase==null && other.Tax==baseTax,"Ignored a return to trading.");
        other.Money.LastPaySale=new(restored.Day,120,0,48);
        other.Money.LastMarketIncome=48;
        other.Money.LastPayroll=50;
        restored.ReviewPayrollRate(other,[new(1,"Worker","Trade",10,false),new(0,"Store","Upkeep",15,true)]);
        Require(Math.Abs(other.Tax-(1-46f/60))<.0001f,"Prior gross pay dropped unpaid wages or included upkeep.");
        other.Money.LastPayroll=150;restored.ReviewPayrollRate(other);
        Require(other.Tax==.30f,"Temporary tax exceeded its ceiling.");
        other.Money.LastMarketIncome=55;restored.ReviewPayrollRate(other);
        Require(other.Tax==baseTax && other.Money.TradeTaxBase==null,"Normal trading failed to restore tax.");
        cloth.SetTax(0,.16f);cloth.ReviewPayrollRate(board);
        Require(board.Tax==.16f && board.Money.TradeTaxBase==null,"An explicit rate was overwritten.");
        var broken=Trade(4);broken.State.Nations[0].Money.TradeTaxBase=.7f;
        bool rejectedRate=false;
        try{Load(rules,broken.Save());}catch(InvalidDataException){rejectedRate=true;}
        Require(rejectedRate,"Invalid restored rate was accepted.");

        foreach(int age in new[]{0,4})
        {
            var home=Start(age,false);
            var h=home.State.Nations[0];
            h.SetTreasury(90);h.Money.LastPayroll=26;h.Money.LastTax=4;h.Money.LastUpkeep=2;
            h.Money.LastMarketIncome=36;
            h.MissedPay=[new(h.Leader!.Citizen,"Cook","Staff",2,false),new(h.Leader.Citizen,"Guard","Guard",1,true)];
            Require(home.ProtectPaydays(0,3)!=null && home.ProtectPaydays(-1,1)!=null &&
                home.ProtectPaydays(0,4)==null,"Invalid protection options.");
            string before=home.Save();
            var r=InspectPayday(h);
            Require(r.Protected==108 && r.Shortfall==3 && r.Available==0 && r.NetCost==27 && r.AfterPay==63 &&
                r.ProgrammeFloor==108 && r.RegularIncome==36 && before==home.Save(),"Bad forecast or preview mutation.");
            var loaded=Load(rules,before);
            Require(loaded.State.Nations[0].Seat.ProtectedPaydays==4 && InspectPayday(loaded.State.Nations[0])==r,
                "Lost forecast or protection on reload.");
            var b=new SeatBoard(h,home.Day,home.Policy(0));
            b.Offer("commission","Commission","One paid commission",10,null,20,()=>"Commissioned");
            b.Offer("meeting","Meet","Volunteer meeting",0,null,1,()=>"Met");
            b.Warn("Emergency");
            Require(home.RecommendDecision(h,b,out _)?.Id=="meeting" && b.Choices[0].Problem==null,
                "An explicit floor must protect crisis delegation and permit a direct order.");
            h.SetTreasury(118);
            Require(home.RecommendDecision(h,b,out _)?.Id=="commission" && InspectPayday(h).Available==10,
                "Exact fee boundary blocked.");
            h.Seat.DelegateProgrammes=true;
            home.SetDecisionControl(0,DecisionControl.Manual);
            Require(!h.Seat.DelegateProgrammes && h.Seat.ProtectedPaydays==4,"Manual preset retained authority or lost budget.");
            home.ProtectPaydays(0,0);
            Require(RoutineReserve(h)==20 && InspectPayday(h).ProgrammeFloor==54,"Wrong default reserve.");
            h.Seat.ProtectedPaydays=-1;
            try{Load(rules,home.Save());throw new InvalidOperationException("Negative protection accepted.");}
            catch(InvalidDataException){}
        }
        Console.WriteLine("Payday forecasts, ordered floors, crisis fees, manual overrides and save guards passed.");

        var budget=Start(4);
        var cabinet=budget.State.Nations[0];
        cabinet.SetTreasury(45);
        cabinet.Seat.Reserve=20;
        cabinet.Money.LastPayroll=40;
        cabinet.Money.LastTax=5;
        cabinet.Money.LastUpkeep=7;
        var choices=new SeatBoard(cabinet,budget.Day,budget.Policy(0));
        choices.Offer("commission","Commission","One paid commission",10,null,20,()=>"Commissioned");
        choices.Offer("meeting","Meet","Volunteer meeting",0,null,1,()=>"Met");
        string? Choice()=>budget.RecommendDecision(cabinet,choices,out _)?.Id;
        Require(PreviousPayday(cabinet)==42&&Choice()=="meeting","Routine spending took the next payday.");
        cabinet.SetTreasury(52);
        Require(Choice()=="commission","Budget did not reopen on the boundary.");
        cabinet.MissedPay=[new(cabinet.Leader!.Citizen,"Scholar","Teacher",6,false),
            new(cabinet.Leader.Citizen,"Guard","Upkeep",3,true)];
        Require(RoutineReserve(cabinet)==51&&Choice()=="meeting","Missed wages or upkeep made a poor payday look cheaper.");
        choices.Warn("Emergency");
        Require(Choice()=="commission","An urgent decision could no longer use the contingency.");
        cabinet.Seat.Reserve=50;
        Require(Choice()=="meeting","Crisis spending bypassed the explicit reserve.");
        foreach(var baseline in new[]{Start(0),Start(4,false)})
        {
            var user=baseline.State.Nations[0];
            user.SetTreasury(0);
            user.Money.LastPayroll=125;
            Require(!NeedsMarketIncome(user)&&RoutineReserve(user)==user.Seat.Reserve,"Changed a human or Timeless budget.");
        }

        foreach(int age in new[]{7,8,11,14,16})
        {
            var game=Start(age);var n=game.State.Nations[0];
            n.SetTreasury(70);n.Money.LastPayroll=25;n.Stock[(int)Resource.Food]=200;
            var farm=game.AddBuilding(0,BuildingKind.Farm,n.Capital+new Point(12,0),1);
            List<BuildingKind> plan=[];
            game.AgePriorities(n,game.State.Buildings.Values.ToArray(),12,plan);
            Require(!NeedsMarketIncome(n)&&LateMarketGap(n)&&plan.FirstOrDefault()==BuildingKind.Marketplace,"First merchant arrived too late in Age "+age);
            var market=game.AddBuilding(0,BuildingKind.Marketplace,n.Capital+new Point(0,13),1);
            List<Building> jobs=[farm,market];
            Require(game.FiscalStaffing(n,jobs,false).Market==market.Id&&!game.FiscalStaffing(n,jobs,true).Active,"Urgent food or later market ignored.");
            market.BlockAutomaticCrew=true;
            Require(!game.FiscalStaffing(n,jobs,false).Active,"Manual vacancy bypassed.");market.BlockAutomaticCrew=false;
            n.Money.LastMarketIncome=4;
            Require(!LateMarketGap(n)&&!game.FiscalStaffing(n,jobs,false).Active,"Active traders counted as absent.");
            n.Money.LastMarketIncome=0;n.SetTreasury(100);Require(!LateMarketGap(n),"Forecast exceeded four paydays.");
        }

        var opening=New(rules,42,world:new WorldSettings(Nations:1,LocalStores:true,Food:new FoodSettings(),
            Ages:new AgesSettings(8)),allComputer:true);
        var settler=opening.State.Nations[0];
        settler.Money.LastPayroll=4;settler.SetTreasury(88);
        settler.Stock[(int)Resource.Food]=200;
        var foodSite=opening.AddBuilding(0,BuildingKind.Farm,settler.Capital+new Point(11,0),1);
        List<BuildingKind> priorities=[];
        opening.AgePriorities(settler,[foodSite],6,priorities);
        Require(priorities.FirstOrDefault()==BuildingKind.Marketplace &&
            !opening.FoundingTrade(settler,6,true),"Market should precede insolvency and yield to hunger.");
        settler.Administration.Paused=true;
        Require(!opening.FoundingTrade(settler,6,false),"Paused founding crew.");
        settler.Administration.Paused=false;settler.Computer=false;
        Require(!opening.FoundingTrade(settler,6,false),"Changed player staffing.");
        settler.Computer=true;settler.Money.LastMarketIncome=6;
        Require(!opening.FoundingTrade(settler,6,false),"Already solvent crew.");
        Console.WriteLine("Late starts plan the first trading shift without overriding hunger or manual control.");

        foreach(int startAge in new[]{4,5,6})
        {
            var found=New(rules,42,world:new WorldSettings(Nations:1,LocalStores:startAge!=5,Food:new FoodSettings(),
                Ages:new AgesSettings(startAge)),allComputer:true);
            var country=found.State.Nations[0];
            country.Stock[(int)Resource.Food]=200;
            Require(found.FoundingTrade(country,6,false)==(startAge>=5),"Founding market study eligibility changed.");
            Require(!found.FoundingTrade(country,6,true),"Early market displaced food.");
            country.Stock[(int)Resource.Food]=1;
            Require(!found.FoundingTrade(country,6,false),"First market ignored food reserves.");
        }

        var expansion=New(rules,42,world:new WorldSettings(Nations:1,LocalStores:true,Food:new FoodSettings(),
            MonetaryEconomy:true,Ages:new AgesSettings(7)),allComputer:true);
        var buyer=expansion.State.Nations[0];
        var outlet=expansion.AddBuilding(0,BuildingKind.Marketplace,buyer.Capital+new Point(10,0),1);
        buyer.Money.LastPayroll=80;buyer.Money.LastMarketIncome=45;buyer.SetTreasury(50);
        buyer.Research.Completed.Add("ledger-books");
        buyer.Stock[(int)Resource.Food]=700;
        bool NeedMore()=>expansion.FullMarketNeedsRelief(buyer,[outlet],90);
        Require(!NeedMore(),"Expanded before staffing a working market.");
        for(int i=0;i<expansion.StaffingLimit(outlet);i++)
            expansion.AddCitizen(0,buyer.Capital,25).Workplace=outlet.Id;
        expansion.RefreshPeople();expansion.RefreshAssignments();
        Require(NeedMore(),"An overloaded trading post with inadequate receipts never requested relief.");
        buyer.Administration.Paused=true;Require(!NeedMore(),"Paused construction expanded the market.");
        buyer.Administration.Paused=false;
        buyer.Money.LastMarketIncome=90;Require(!NeedMore(),"Full receipts triggered expansion.");
        buyer.Money.LastMarketIncome=45;buyer.MealCoverage=.9f;
        Require(!NeedMore(),"Market expansion displaced food relief.");
        buyer.MealCoverage=1;buyer.Computer=false;Require(!NeedMore(),"Player market changed without permission.");

        var guildProfiles=rules.Nations.CampaignProfiles(1,42,false);
        guildProfiles[0]=guildProfiles[0] with {
            Government=rules.Nations.Governments.Single(x=>x.Value.CatalogueNumber==191).Key,Traits=[]};
        var guildTown=New(rules,42,guildProfiles,new WorldSettings(Nations:1,LocalStores:true,
            Food:new FoodSettings(),MonetaryEconomy:true,Ages:new AgesSettings(6)),true);
        var architect=guildTown.State.Nations[0];
        architect.Money.LastPayroll=80;architect.Money.LastMarketIncome=45;
        architect.Stock[(int)Resource.Food]=750;architect.SetTreasury(75);architect.MealCoverage=1;
        int MerchantTarget()=>guildTown.GuildTradeShift(architect,90,false);
        Require(MerchantTarget()==16 && guildTown.GuildTradeShift(architect,90,true)==0,"Guild shift or meal priority.");
        architect.Administration.Paused=true;Require(MerchantTarget()==0,"Paused Guild hired traders.");
        architect.Administration.Paused=false;architect.Computer=false;
        Require(MerchantTarget()==0,"A manual Guild was reorganised.");
        architect.Computer=true;architect.Money.LastMarketIncome=80;
        Require(MerchantTarget()==0,"A fully covered payroll requested extra traders.");
        architect.Money.LastMarketIncome=45;architect.Stock[(int)Resource.Food]=1;
        Require(MerchantTarget()==0,"Scarce food was ignored.");

        var oldTown=Start(7,false);
        var ledger=oldTown.State.Nations[0];
        ledger.SetTreasury(6);ledger.Money.LastPayroll=35;ledger.Money.LastMarketIncome=20;
        string oldSave=oldTown.Save();
        Require(oldTown.NationalBulletins().Single(x=>x.Route==BulletinRoute.Payroll).Title=="Market income below payroll" &&
            oldTown.InspectMarkets(0).Target==0 && oldTown.Save()==oldSave,"Post-sale warning missing or changed an account.");
        ledger.Money.LastMarketIncome=40;
        Require(!oldTown.NationalBulletins().Any(x=>x.Route==BulletinRoute.Payroll),"Paid-up town retained a shortage notice.");
        var transition=Start(6,false);
        var early=transition.State.Nations[0];
        early.SetTreasury(4);early.Money.LastPayroll=40;early.Money.LastMarketIncome=45;
        early.Money.LastPaySale=new(transition.Day,50,0,20);
        Require(transition.PayrollTransitionRisk(early),"Emergency income was counted as ordinary trade.");
        early.Money.LastPaySale=null;
        Require(!transition.PayrollTransitionRisk(early),"No reliance on emergency sales.");

        buyer.Computer=true;buyer.Stock[(int)Resource.Food]=1400;
        buyer.Stock[(int)Resource.Wood]=500;buyer.Stock[(int)Resource.Stone]=500;
        var outlets=new List<Building>{outlet};
        for(int k=1;k<3;k++)
        {
            var extra=expansion.AddBuilding(0,BuildingKind.Marketplace,buyer.Capital+new Point(10,k*9),1);
            outlets.Add(extra);
            expansion.RefreshAssignments();
            Require(expansion.InspectMarkets(0).Target==extra.Id,"Did not identify the vacant trading post.");
            for(int i=0;i<expansion.StaffingLimit(extra);i++)
                expansion.AddCitizen(0,buyer.Capital,25).Workplace=extra.Id;
        }
        expansion.RefreshPeople();expansion.RefreshAssignments();
        Require(expansion.FullMarketNeedsRelief(buyer,outlets.ToArray(),119),"Three full markets could not grow beyond the population cap.");
        buyer.Stock[(int)Resource.Wood]=5;
        Require(!expansion.FullMarketNeedsRelief(buyer,outlets.ToArray(),119),"Consumed protected timber.");
        buyer.Stock[(int)Resource.Wood]=500;buyer.Money.LastMarketIncome=76;
        Require(!expansion.FullMarketNeedsRelief(buyer,outlets.ToArray(),119),"A small change in receipts triggered a new post.");
        Console.WriteLine("Payday transition, ordinary income, vacancies and fourth market passed.");

        var supply=Start(4);var village=supply.State.Nations[0];village.SetTreasury(42);
        village.Money.LastPayroll=14;village.Stock[(int)Resource.Wood]=150;village.Stock[(int)Resource.Stone]=120;
        Require(!EarlySupplyGap(village),"Healthy stock triggered a supply emergency.");
        village.Stock[(int)Resource.Wood]=90;
        Require(EarlySupplyGap(village)&&!NeedsMarketIncome(village),"Missed the earlier supply forecast.");
        village.SetTreasury(56);Require(!EarlySupplyGap(village),"Extended early forecast beyond four days.");

        for(int age=1;age<=6;age++)
        {
            var game=Start(age);
            var n=game.State.Nations[0];
            n.SetTreasury(40);
            n.Money.LastPayroll=25;
            n.Stock[(int)Resource.Food]=150;
            Require(NeedsMarketIncome(n)&&n.MissedPay is not {Count:>0},$"Age {age} · did not anticipate the second payday.");
            if(age>=3)
            {
                string goal=age switch{3=>"weighed-trade",4=>"coinage",_=>"ledger-books"};
                n.Research.Completed.Add("writing");
                n.Research.Completed.Remove("ledger-books");
                n.Research.Completed.Remove(goal);
                Require(game.StudyAdvice(0)==goal&&game.StudyRecommendation(0).Contains("paydays")&&
                    !n.Research.Completed.Contains(goal)&&n.Treasury==40,$"Age {age} · wrong or free commercial research.");
                n.MealCoverage=.6f;
                Require(!game.StudyRecommendation(0).Contains("paydays"),$"Age {age} · ignored failed meals.");
                n.MealCoverage=1;
                if(age>=5)n.Research.Completed.Add("ledger-books");
            }
            // Controlled vacancies. Leave exactly enough automatic hands for one post per line.
            var citizens=game.State.Citizens.Values.Where(c=>game.CanOrder(c,0)).ToArray();
            int jobs=age>=5?4:3;
            Require(citizens.Length>jobs,"Not enough founders.");
            for(int i=0;i<citizens.Length;i++)
            {
                game.Release(citizens[i]);
                citizens[i].WorkOrder=i<jobs?WorkerOrder.Automatic:WorkerOrder.Hold;
            }
            var food=game.AddBuilding(0,BuildingKind.GatheringCamp,n.Capital+new Point(-13,0),1);
            food.Priority=2;
            var sites=game.State.Buildings.Values.ToArray();
            List<BuildingKind> plan=[];
            game.AgePriorities(n,sites,12,plan);
            Require(age<5?!plan.Contains(BuildingKind.Marketplace):plan.FirstOrDefault()==BuildingKind.Marketplace,
                $"Age {age} · first market ignored availability or failed to outrank expansion.");
            var wood=game.AddBuilding(0,BuildingKind.LumberCamp,n.Capital+new Point(0,-13),1);
            var stone=game.AddBuilding(0,BuildingKind.Quarry,n.Capital+new Point(0,13),1);
            var campus=sites.First(b=>game.TeachingTier(b)>=NeededTier(age));
            var market=age>=5?game.AddBuilding(0,BuildingKind.Marketplace,n.Capital+new Point(19,0),1):null;
            game.AssignJobsAndHomes();
            Require(game.Workers(wood.Id)==1&&game.Workers(stone.Id)==1&&game.Workers(campus.Id)==1&&
                (market==null||game.Workers(market.Id)==1)&&citizens.Skip(jobs).All(c=>c.Workplace==0&&c.WorkOrder==WorkerOrder.Hold),
                $"Age {age} · first shifts failed. Timber {game.Workers(wood.Id)}, stone {game.Workers(stone.Id)}, study {game.Workers(campus.Id)}, market {(market==null?0:game.Workers(market.Id))}.");
            Require(n.Treasury==40,$"Age {age} · a job offer minted money.");
            if(market!=null)
            {
                var trader=citizens.Single(c=>c.Workplace==market.Id);
                trader.Position=game.WorkPosition(market,trader);
                game.Civilian(trader,3);
                Require(n.Treasury>40&&n.Money.MarketIncomeToday>0,$"Age {age} · merchant labour did not reach the ledger.");
            }
            foreach(var c in citizens.Take(jobs))game.Release(c);
            n.Stock[(int)Resource.Food]=0;
            n.MealCoverage=.55f;
            game.AssignJobsAndHomes();
            Require(game.Workers(food.Id)>0,$"Age {age} · fiscal posts displaced the emergency harvest.");
        }

        // A real paid foundation uses the ordinary placement and save paths.
        foreach(bool delegated in new[]{false,true})
        {
            var game=New(rules,42,world:new WorldSettings(Nations:1,LocalStores:true,Ages:new AgesSettings(4)),allComputer:delegated);
            var n=game.State.Nations[0];n.SetTreasury(42);n.Money.LastPayroll=14;
            n.Stock[(int)Resource.Food]=500;n.Stock[(int)Resource.Wood]=80;
            var source=game.AddBuilding(0,BuildingKind.GatheringCamp,n.Capital+new Point(-8,0),1);
            var post=game.AddBuilding(0,BuildingKind.LumberCamp,n.Capital+new Point(9,0),1);
            var hands=game.State.Citizens.Values.Where(c=>c.Id!=n.Leader?.Citizen && game.CanOrder(c,0)).Take(3).ToList();
            foreach(var c in hands)
            {
                game.Release(c);c.Workplace=source.Id;c.WorkOrder=WorkerOrder.Automatic;c.Activity=Activity.Working;
            }
            game.RefreshAssignments();
            List<Building> sites=[source,post];
            void Shift()=>game.RecoverPaydayShift(n,sites,hands,game.FiscalStaffing(n,sites,false));
            source.MinimumWorkers=3;Shift();source.MinimumWorkers=1;
            source.Priority=1;Shift();source.Priority=0;
            n.Administration.Paused=true;Shift();n.Administration.Paused=false;
            n.Stock[(int)Resource.Food]=0;Shift();n.Stock[(int)Resource.Food]=500;
            post.BlockAutomaticCrew=true;Shift();post.BlockAutomaticCrew=false;
            Require(game.Workers(source.Id)==3,"A protected food assignment was moved.");
            hands[0].WorkOrder=WorkerOrder.Hold;Shift();
            Require(game.Workers(post.Id)==(delegated?1:0) && hands[0].Workplace==source.Id &&
                n.Treasury==42,"An early payroll shift ignored manual orders or moved the wrong crew count.");
        }

        var city=Start(6);
        var mayor=city.State.Nations[0];
        mayor.SetTreasury(60);
        mayor.Money.LastPayroll=35;
        mayor.Research.Completed.Add("ledger-books");
        var woodBefore=mayor.Amount(Resource.Wood);
        Require(city.Plan(mayor,BuildingKind.Marketplace,mayor.Capital),"No legal founding market.");
        var foundation=city.State.Buildings.Values.Single(x=>x.Kind==BuildingKind.Marketplace);
        Require(!foundation.Complete&&mayor.Amount(Resource.Wood)<woodBefore&&mayor.Money.MarketIncomeToday==0,
            "Market opened or began earning without materials and construction.");
        var resumed=Load(rules,city.Save());
        Require(NeedsMarketIncome(resumed.State.Nations[0])&&resumed.State.Buildings[foundation.Id].Progress==foundation.Progress,
            "Reload dropped the financial signal or project.");
        for(int i=0;i<rules.TickRate*rules.SecondsPerDay;i++){city.Advance();resumed.Advance();}
        Require(city.Save()==resumed.Save(),"Market recovery diverged after a day across save/load.");

        // A legacy resident and a pooled household can share an ID and a home
        // without sharing money. Keep first-seen order across multiple reuses.
        var local=New(rules,42,world:new WorldSettings(LocalStores:true,MonetaryEconomy:true));
        var town=local.State.Nations[0];
        var residents=local.State.Citizens.Values.Where(c=>c.Nation==0).Take(5).ToArray();
        var shop=local.AddBuilding(0,BuildingKind.Marketplace,town.Capital+new Point(10,0),1);
        shop.LastStaffedDay=local.Day;
        shop.Inventory=new float[Nation.ResourceCount];
        var workspace=new DailyGroups();
        workspace.Add(residents[0].Id,residents[4]);
        foreach(int account in new[]{residents[0].Id,~residents[0].Id})
        {
            foreach(var resident in residents)
            {
                resident.Household=0;
                resident.LastBudget=default;
                resident.Wealth=0;
                resident.LastClothedDay=0;
                resident.Home=residents[0].Home;
            }
            residents[4].Embarked=1;
            residents[0].Wealth=residents[1].Wealth=residents[4].Wealth=10;
            residents[1].Household=residents[3].Household=account;
            shop.Inventory[(int)Resource.Textiles]=town.Stock[(int)Resource.Textiles]=1;
            var expected=residents.Where(c=>c.Embarked==0).GroupBy(HouseholdAccount).Select(g=>g.ToArray()).ToArray();
            local.ReviewRetail(town,residents,[shop],workspace);
            Require(workspace.Count==expected.Length&&expected.Select((group,index)=>workspace[index].SequenceEqual(group)).All(x=>x),
                "Daily retail reused stale members or mixed legacy and household IDs.");
            Require(shop.Retail is {Customers:2,Sold:>.59f and <.61f}&&residents[0].LastBudget.Clothes>0&&
                residents[1].LastBudget.Clothes==2*residents[0].LastBudget.Clothes&&residents[2].LastClothedDay==0&&
                residents[3].LastClothedDay==local.Day&&residents[4].LastClothedDay==0,
                "A legacy, pooled or embarked account paid the wrong bill.");
        }
        Console.WriteLine("Fiscal AI passed payroll, decisions, all six early Ages, work, food, market construction, replay and shared retail rosters.");
    }
}
