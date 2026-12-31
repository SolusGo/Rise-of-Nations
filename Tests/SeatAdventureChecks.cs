using Sovereign.Core;

internal static class SeatAdventureChecks
{
    public static void Run(Balance rules)
    {
        static void Check(bool value,string reason)
        {
            if(!value)throw new InvalidOperationException(reason);
        }
        Simulation Start(int number)
        {
            var profiles=rules.Nations.CampaignProfiles(3,42);
            profiles[0]=profiles[0] with { Government=rules.Nations.Governments.Single(p=>p.Value.CatalogueNumber==number).Key,Traits=[] };
            var setup=WorldSettings.Standard with {Diplomacy=true};
            if(number==518)setup=setup with {Geography=Geography.IslandRealms,LocalStores=true};
            var game=Simulation.New(rules,42,profiles,setup);
            game.State.Nations[0].SetTreasury(300);
            return game;
        }
        static void Next(Simulation game,int days=1)
        {
            int until=game.Day+days;
            while(game.State.Nations[0].Seat.Reviewed<until)
            {
                game.Advance();
                if(game.Day>until)throw new InvalidOperationException($"Missing review on day {until}.");
            }
        }
        static void Act(Simulation game,string action)
        {
            if(game.DecideSeat(0,action) is string error)throw new InvalidOperationException($"{action} · {error}");
        }
        var pirate=Start(518);
        Check(pirate.SeatOptions(0).Choices.All(c=>!c.Id.StartsWith("divide-")),"Prize sharing without a warship.");
        pirate.CheckPirateCapture();
        Start(518).CheckPirateLookout();
        Start(667).CheckPoliticalIdentity(rules);
        for(int id=660;id<=668;id++)
        {
            var game=Start(id);
            var n=game.State.Nations[0];
            var s=n.Seat;
            string Option(string prefix)=>game.SeatOptions(0).Choices.First(c=>c.Id.StartsWith(prefix)&&c.Problem==null).Id;
            switch(id)
            {
                case 660:
                    var patient=game.State.Citizens[n.Leader!.Citizen];
                    patient.Health=80;
                    Act(game,"aid-3");
                    Check(patient.Health>80 && s.Read("relief")==3,"No personal relief.");
                    Next(game);
                    Check(s.Read("rescues")==1,"Successful recovery was ignored.");
                    break;
                case 661:
                    Act(game,"masque");
                    Check(s.Read("infamy")==18 && s.Read("opposition")==16,"Challenge lacks political cost.");
                    Next(game);
                    Act(game,"apology");
                    Check(s.Read("opposition")==0,"Reconciliation failed.");
                    break;
                case 662:
                    Act(game,"appear");Next(game);Act(game,"appear");
                    Check(s.Read("scandal")>0,"Touring without rest caused no controversy.");
                    Next(game);Act(game,"break");
                    Check(s.Read("scandal")==0,"Scandal persisted after retreat.");
                    break;
                case 663:
                    Act(game,"forecast-2");
                    Check(s.Read("forecast")==2,"Forecast was not committed.");
                    n.SetTreasury(500);
                    Next(game,3);
                    Check(s.Read("correct")==1 && s.Read("forecast")==0,"Treasury forecast failed to settle.");
                    break;
                case 664:
                    Act(game,Option("pupil-"));
                    Check(n.Ministry.CrownHeir==s.Read("pupil"),"Apprentice failed to enter succession.");
                    Next(game);
                    Act(game,Option("teach-"));
                    Check(s.Read("lessons")==1,"Chosen skill failed to transfer into a lesson.");
                    break;
                case 665:
                    Act(game,"reread");
                    Check(s.Read("reading")==1,"The oracle failed to change interpretation.");
                    Next(game);
                    Act(game,"sacrifice");
                    Check(s.Read("fulfilled")==1,"Sacrifice did not fulfil the prophecy.");
                    break;
                case 666:
                    if(n.Ministry.Cabinet.Count==0){Act(game,"office");Next(game);}
                    Act(game,Option("delegate-"));Next(game);
                    Check(s.Read("ambition")>0,"Delegation had no political risk.");
                    Act(game,"recall");
                    Check(s.Read("competence")==0 && s.Read("delegate")==0,"Former deputy retained powers.");
                    break;
                case 667:
                    Act(game,"visit-2");Next(game);
                    Check(s.Read("practice2")==1,"Household visit lost its practical lesson.");
                    break;
                case 668:
                    Act(game,"colony-0");Next(game);
                    Act(game,"observe-0");Next(game);
                    Act(game,"observe-0");Next(game);
                    Act(game,"publish-0");
                    Check(s.Read("ants0")>12 && s.Read("papers")==1,"Colony failed to produce a research record.");
                    break;
            }
            if(s.Acted==game.Day)Next(game);
            string action=new[]{"aftercare","truce","benefit","publish-plan","teach-back","witness","severance","honorarium","exhibit"}[id-660];
            var branch=Simulation.Load(rules,game.Save());
            Act(game,action);Act(branch,action);
            Check(game.Save()==branch.Save(),$"{id} decision changed on reload.");
            Next(game);
            Check(game.DecideSeat(0,action)!=null,$"{id} duplicate follow-up.");
            switch(id)
            {
                case 660:
                    Check(s.Read("rescues")==1 && s.Read("visits")==1,"Care counted as another rescue.");
                    Act(game,"watch");Check(s.Read("responder")>0 && s.Read("rescues")==1,"Standby credited falsely.");
                    break;
                case 661: Check(game.DecideSeat(0,"masque")!=null,"Truce ignored.");break;
                case 662: Check(s.Read("benefit")==s.Read("appearance"),"Missing community visit.");break;
                case 663:
                    Act(game,"forecast-2");
                    Check(s.Read("deadline")==game.Day+4,"Public deadline ignored.");
                    Next(game);Check(game.DecideSeat(0,"review")!=null,"Public commitment waived.");Next(game,3);
                    Check(s.Read("committed")==0 && s.Read("correct")+s.Read("misses")==2,"Unsettled public prediction.");break;
                case 664: Check(s.Read("practicum")==1 && s.Read("lessons")==1,"Practicum counted as lesson.");break;
                case 665: Check(game.DecideSeat(0,"sacrifice")!=null,"Pledge bypassed.");Act(game,"service");Next(game,2);Check(s.Read("pledge")==0,"Pledge never settled.");break;
                case 666: Check(s.Read("formerDeputy")==0,"Payment did not release deputy.");break;
                case 667: Check(s.Read("tutor")==0 && s.Read("practice2")==1,"Visitor paid twice.");break;
                case 668: Check(s.Read("display0")==s.Read("sample0") && s.Read("papers")==1,"Lending a journal fabricated data.");break;
            }
            string saved=game.Save();
            var replay=Simulation.Load(rules,saved);
            Check(replay.State.Nations[0].Seat.Accounts.SequenceEqual(s.Accounts) &&
                replay.SeatOptions(0).Briefing==game.SeatOptions(0).Briefing,$"Personal storyline {id} failed reload.");
        }
        Console.WriteLine("Prize division and all nine character storylines passed.");
    }
}

namespace Sovereign.Core
{
    public sealed partial class Simulation
    {
        internal void CheckPoliticalIdentity(Balance rules)
        {
            var nation=State.Nations[0];
            var peer=State.Nations[1];
            var profile=nation.Profile!;
            var vector=new int[PoliticalIdentity.Count];
            if((profile with { Tendencies=vector }).Clean(rules.Nations).Tendencies != null)
                throw new InvalidOperationException("Neutral preferences must not change old profiles.");
            static void Reject(NationProfile profile,NationCatalog catalog)
            {
                try { profile.Clean(catalog); }
                catch(InvalidDataException) { return; }
                throw new InvalidOperationException("Invalid political identity accepted.");
            }
            Reject(profile with { Tendencies=[1] },rules.Nations);
            vector[0]=3;
            Reject(profile with { Tendencies=vector },rules.Nations);
            vector[0]=0;
            var proposal=new TreatyOffer{Proposer=peer.Id,Receiver=nation.Id,Kind=TreatyKind.ResearchPact};
            float neutral=TreatyWillingness(proposal);
            vector[(int)PoliticalAxis.Cooperation]=2;
            vector[(int)PoliticalAxis.Science]=2;
            vector[(int)PoliticalAxis.Environment]=2;
            vector[(int)PoliticalAxis.Ownership]=-2;
            nation.Profile=(profile with { Tendencies=vector }).Clean(rules.Nations);
            Array.Clear(vector);
            if(TreatyWillingness(proposal)<=neutral || PoliticalIdentity.Priority(nation,Portfolio.Research)!=2 ||
                PoliticalIdentity.CivicPreference(nation,CivicPolicy.CleanAir)!=2)
                throw new InvalidOperationException("Political preferences did not influence the charter.");
            var electorate=Trials(nation);
            if(!electorate.Any(v => PoliticalIdentity.Election(nation,v,PoliticalInterest.Labour,CivicPolicy.PublicWorks)!=CivicPolicy.PublicWorks))
                throw new InvalidOperationException("A change of charter failed to influence ordinary election priorities.");
            var replay=Load(rules,Save());
            if(TreatyWillingness(proposal)!=replay.TreatyWillingness(proposal) ||
                !replay.State.Nations[0].Profile!.Tendencies!.SequenceEqual(nation.Profile.Tendencies!))
                throw new InvalidOperationException("Reload changed political identity.");
        }

        internal void CheckPirateLookout()
        {
            var n=State.Nations[0];
            Point offset=new(12,0);
            var at=Enumerable.Range(0,500).Select(i=>Point.Polar(i*2.399963f,Terrain.Half*.8f))
                .First(p=>Water.Clear(p,p+offset));
            var flag=new Vessel {Id=State.NextId++,Nation=0,Kind=VesselKind.Warship,Position=at,Health=Rules.Vessels[VesselKind.Warship].Health};
            var trader=new Vessel {Id=State.NextId++,Nation=1,Kind=VesselKind.CargoShip,Position=at+offset,Health=30};
            State.Vessels.Add(flag.Id,flag);State.Vessels.Add(trader.Id,trader);
            flag.Crew=Enumerable.Range(0,Rules.Vessels[flag.Kind].Crew).Select(_=>
            {
                var person=AddCitizen(0,at,32);
                person.Embarked=flag.Id;person.Happiness=95;
                return person.Id;
            }).ToArray();
            trader.Hold[(int)Resource.Wood]=20;
            if(DecideSeat(0,"divide-"+flag.Id)!=null)throw new InvalidOperationException("Could not commission the lookout.");
            n.Computer=true;
            PirateDay(n);
            if(flag.Moving)throw new InvalidOperationException("Pursued neutral shipping.");
            if(DeclareWar(0,1,"Fixture conflict") is string problem)throw new InvalidOperationException(problem);
            n.Computer=false;
            PirateDay(n);
            if(flag.Moving)throw new InvalidOperationException("Reassigned a player ship.");
            n.Computer=true;
            flag.SeaOrders=[at];
            PirateDay(n);
            if(flag.Moving||flag.SeaOrders is not {Count:1})throw new InvalidOperationException("Overrode queued orders.");
            flag.SeaOrders=null;
            foreach(var id in flag.Crew)State.Citizens[id].UnpaidServiceDays=1;
            PirateDay(n);
            if(flag.Moving)throw new InvalidOperationException("Ordered a crew without support.");
            foreach(var id in flag.Crew)State.Citizens[id].UnpaidServiceDays=0;
            PirateDay(n);
            if(!flag.Moving||flag.Path.Last()!=trader.Position)throw new InvalidOperationException("A commissioned ship missed a visible cargo opportunity.");
            trader.Position=at;
            PirateDay(n);
            if(flag.Path.Last()!=at+offset)throw new InvalidOperationException("A sighting replaced a course in progress.");
        }

        internal void CheckPirateCapture()
        {
            var n=State.Nations[0];
            var at=new Point(Terrain.Half-1,Terrain.Half-1);
            var raider=new Vessel{Id=State.NextId++,Nation=0,Kind=VesselKind.Warship,Position=at,Health=200};
            var prize=new Vessel{Id=State.NextId++,Nation=1,Kind=VesselKind.CargoShip,Position=at,Health=30};
            State.Vessels.Add(raider.Id,raider);
            State.Vessels.Add(prize.Id,prize);
            raider.Crew=Enumerable.Range(0,Rules.Vessels[raider.Kind].Crew).Select(_=>
            {
                var sailor=AddCitizen(0,at,30);
                sailor.Embarked=raider.Id;
                sailor.Happiness=90;
                return sailor.Id;
            }).ToArray();
            if(DecideSeat(0,"pledge")!=null)throw new InvalidOperationException("Could not draft an auction pledge.");
            State.Tick+=(long)(Rules.SecondsPerDay*Rules.TickRate);
            if(DecideSeat(0,"elect-"+raider.Id)!=null||n.Seat.Read("captain")!=raider.Crew[0])
                throw new InvalidOperationException("The serving crew did not choose their captain.");
            State.Tick+=(long)(Rules.SecondsPerDay*Rules.TickRate);
            var error=DecideSeat(0,"divide-"+raider.Id);
            if(error!=null || !raider.TakePrizes)throw new InvalidOperationException(error??"The boarding vote failed.");
            int wood=(int)Resource.Wood;
            prize.Hold[wood]=30;
            prize.Hold[(int)Resource.Food]=5;
            raider.Hold[wood]=CargoLimit(raider)-4;
            float stock=n.Amount(Resource.Wood);
            if(!TryTakePrize(raider,prize)||prize.Nation!=0||prize.Hold[wood]!=26||
                raider.Hold[wood]!=CargoLimit(raider)||prize.Hold[(int)Resource.Food]!=5||
                n.Amount(Resource.Wood)!=stock||n.Seat.Read("prizes")!=1)
                throw new InvalidOperationException("Prize sharing failed to respect capacity, preserve food or conserve cargo.");
            State.Tick+=(long)(Rules.SecondsPerDay*Rules.TickRate);
            var copy=Load(Rules,Save());
            foreach(var game in new[]{this,copy})
            {
                var flagship=game.State.Vessels[raider.Id];var captured=game.State.Vessels[prize.Id];
                var crew=game.LivingCrew(captured);
                foreach(var c in crew)c.Happiness=20;
                if(game.DecideSeat(0,"ballast")==null)throw new InvalidOperationException("Ignored the prize crew.");
                foreach(var c in crew)c.Happiness=90;
                float before=flagship.Hold[wood]+captured.Hold[wood];
                var issue=game.DecideSeat(0,"ballast");
                if(issue!=null || before!=flagship.Hold[wood]+captured.Hold[wood] || captured.Hold[wood]<=26 ||
                    captured.Hold[(int)Resource.Food]!=5 || game.State.Nations[0].Amount(Resource.Wood)!=stock)
                    throw new InvalidOperationException(issue??"The return ballot changed stocks or total cargo.");
                game.State.Tick+=(long)(Rules.SecondsPerDay*Rules.TickRate);
                if(game.DecideSeat(0,"ballast")==null)throw new InvalidOperationException("Double appeal.");
            }
            if(copy.Save()!=Save())throw new InvalidOperationException("Return ballot replay diverged.");
            var s=n.Seat;
            if(DecideSeat(0,"auction")==null||s.Read("ashore"+wood)!=0||s.Read("promised")!=1||prize.Hold[wood]!=30)
                throw new InvalidOperationException("Ashore receipts issued at sea or a broken charter.");
            var shore=Enumerable.Range(0,2500).Select(i=>n.Capital+Point.Polar(i*2.399963f,27+MathF.Sqrt(i)*.5f))
                .First(p=>Terrain.Walkable(p)&&Berth(p)!=null);
            var pier=AddBuilding(0,BuildingKind.Dock,shore,1);
            var worker=AddCitizen(0,shore,31);worker.Workplace=pier.Id;worker.Activity=Activity.Working;
            var buyer=AddCitizen(0,shore,28);buyer.Happiness=95;buyer.Wealth=300;
            prize.Commerce=null;prize.Path.Clear();prize.Waypoint=0;prize.Position=Berth(shore)!.Value;
            var party=LivingCrew(prize);
            foreach(var c in party)c.Position=prize.Position;
            RefreshAssignments();RefreshPeople();
            float goods=TransferShipCargo(0,prize.Id,pier.Id,Resource.Wood,8,false);
            if(goods<party.Length||n.Amount(Resource.Wood)!=stock+goods||s.Read("ashore"+wood)!=goods*100||
                s.Read("shareDay")!=Day||s.Read("landing")!=pier.Id)
                throw new InvalidOperationException("The first home port lost cargo provenance.");
            if(TransferShipCargo(0,prize.Id,pier.Id,Resource.Wood,1,true)!=1||
                TransferShipCargo(0,prize.Id,pier.Id,Resource.Wood,1,false)!=1||s.Read("ashore"+wood)!=goods*100)
                throw new InvalidOperationException("Mixed freight credited a second delivery.");
            var alternate=Load(Rules,Save());
            var other=alternate.State.Nations[0];
            string? issueWatch=alternate.DecideSeat(0,"watch");
            if(issueWatch!=null||other.Amount(Resource.Wood)!=stock+goods-2||other.Seat.Read("discontent")!=3||other.Seat.Read("watch")<4)
                throw new InvalidOperationException(issueWatch??"A broken pledge left no consequence.");
            alternate.State.Tick+=(long)(Rules.SecondsPerDay*Rules.TickRate);
            if(alternate.DecideSeat(0,"grievance")!=null||other.Seat.Read("discontent")!=0)
                throw new InvalidOperationException("The crew could not settle a grievance.");
            float money=party.Sum(c=>c.Wealth);
            string? auction=DecideSeat(0,"auction");
            if(auction!=null||buyer.Wealth!=300-party.Length||party.Sum(c=>c.Wealth)!=money+party.Length||
                n.Amount(Resource.Wood)!=stock+goods-party.Length||LocalStock(pier,Resource.Wood)!=goods-party.Length||
                s.Read("sales")!=1||s.Read("discontent")!=0)
                throw new InvalidOperationException(auction??"An auction created or lost goods or money.");
            State.Tick+=(long)(Rules.SecondsPerDay*Rules.TickRate);
            if(DecideSeat(0,"auction")==null||DecideSeat(0,"watch")==null)
                throw new InvalidOperationException("Double spending a closed cargo receipt.");
            SeatPirateRules.Validate(s);
            s.Set("ashore"+wood,3100);
            try { SeatPirateRules.Validate(s);throw new InvalidOperationException("Accepted an oversized claim."); }
            catch(InvalidDataException) { }
        }
    }
}
