namespace Sovereign.Core;

internal static class SeatRoyalChecks
{
    public static void Run(Balance rules)
    {
        Simulation.CheckRoyalCourts(rules);
        Simulation.CheckDucalPatents(rules);
    }
}

public sealed partial class Simulation
{
    internal static void CheckRoyalCourts(Balance rules)
    {
        RuralTrial Start(int id,int age=0)
        {
            var g=new RuralTrial(RuralStart(rules,id,age:age));
            foreach(var person in g.Sim.Trials(g.N))person.Happiness=75;
            var capital=g.Sim.VotingTowns(g.N).Single(t=>t.Capital);
            capital.Residents=5;capital.Loyalty=65;
            return g;
        }
        static void Reject(RuralTrial g,string id)
        {
            var before=g.S.Accounts.ToArray();double gold=g.N.Treasury;int day=g.S.Acted;
            g.Need(g.Sim.DecideSeat(0,id)!=null&&before.SequenceEqual(g.S.Accounts)&&gold==g.N.Treasury&&g.S.Acted==day,
                "Rejected action changed state · "+id);
        }
        static void Play(RuralTrial g,params string[] orders)
        {
            foreach(string action in orders){g.Act(action);g.Next();}
        }
        static void Until(RuralTrial g,string key,int extra=0)
        {
            int steps=g.R(key)-g.Sim.Day+extra;g.Need(steps is >0 and <=20,key+" deadline missing.");g.Next(steps);
        }
        static Citizen Ruler(RuralTrial g)=>g.Sim.State.Citizens[g.N.Leader!.Citizen];
        static Citizen Candidate(RuralTrial g)=>g.Sim.Trials(g.N).First(c=>c.Id!=g.N.Leader!.Citizen);
        static Settlement Capital(RuralTrial g)=>g.Sim.VotingTowns(g.N).Single(t=>t.Capital);
        static bool Honoured(RuralTrial g,int id)=>g.Sim.State.History.Any(e=>e.Kind==HistoricalEventKind.Honour&&e.Nation==0&&e.Subject==id);
        // Exercise the same ranking and affordability filter as a delegated
        // institution. Every era must present the functional parameter in the
        // dedicated briefing, in addition to the age name.
        foreach(int id in Enumerable.Range(2,24))
        {
            var briefs=new HashSet<string>();
            foreach(int age in new[]{1,5,8,11,14,0})
            {
                var g=Start(id,age);var board=g.Sim.SeatOptions(0);
                var best=board.Choices.Where(a=>a.Problem==null&&a.Priority>0&&g.N.Treasury-a.Gold>=g.S.Reserve).MaxBy(a=>a.Priority);
                // Warrior kings may wait for enlistment, a veteran, or a battle.
                if(id==11)best??=board.Choices.FirstOrDefault(a=>a.Problem==null);
                g.Need(best!=null,$"No viable opening at age {age}.");
                string parameter=board.Briefing.Split("\nAuthority ")[0]+string.Join("|",board.Choices.Select(a=>a.Detail));if(age!=0)briefs.Add(parameter);
                g.Act(best!.Id);Reject(g,best.Id);
                if(age==0)
                {
                    var copy=new RuralTrial(Load(rules,g.Sim.Save()));g.Next();copy.Next();
                    g.Need(g.S.Accounts.SequenceEqual(copy.S.Accounts)&&g.S.Log.SequenceEqual(copy.S.Log)&&
                        g.N.Treasury==copy.N.Treasury&&g.Sim.SeatOptions(0).Briefing==copy.Sim.SeatOptions(0).Briefing,
                        "Restored first daily review diverged.");
                }
            }
            // Timed terms can be displayed in action descriptions instead.
            if(briefs.Count!=5)throw new InvalidOperationException($"#{id} · Skipped an institutional age.");
        }

        var diet=Start(2);
        diet.Act("promise");int voter=diet.R("elector");Until(diet,"due",1);diet.Warning();
        diet.Need(diet.R("votes")==0&&diet.Sim.State.Citizens[voter].Happiness<75,"No penalty for a broken seat promise.");
        Play(diet,"repair","promise","honour","estate","hear","diet");diet.Warning(false);
        diet.Need(diet.R("mandates")==1&&diet.R("votes")==0&&Honoured(diet,Ruler(diet).Id),"Diet ratified without votes or omitted its mandate.");
        var probate=Start(3);probate.Act("entail");probate.Sim.State.Citizens[probate.R("steward")].Health=0;
        Until(probate,"inherit");probate.Warning();probate.Act("mediate");probate.Warning(false);
        probate.Need(probate.R("duchies")==1&&probate.R("privileges")==1,"Arbitration bypassed privilege.");
        var tender=Start(4);Play(tender,"silk","cloth");tender.N.Stock[(int)Resource.Wood]=0;Reject(tender,"deliver");
        tender.N.Stock[(int)Resource.Wood]=10;tender.Act("deliver");
        tender.Need(tender.N.Stock[(int)Resource.Wood]==6&&tender.R("deliveries")==1&&Honoured(tender,tender.R("clerk")),"Unfunded cloth hall.");
        tender.Next();tender.Act("cloth");Until(tender,"closing",1);tender.Warning();tender.Act("settle");tender.Warning(false);
        var commons=Start(5);commons.Act("table");Until(commons,"close",1);commons.Warning();
        Play(commons,"confidence","rights","table");commons.N.Ministry.Approval=95;commons.S.Trust=90;commons.S.Legitimacy=90;
        commons.Act("assent");commons.Warning(false);commons.Need(commons.R("assents")==1,"Bill did not pass.");
        Until(commons,"supply");commons.Need(commons.R("supply")==0,"Supply never expired.");
        var decrees=Start(6);decrees.Act("edict1");Until(decrees,"expires");decrees.Act("edict2");decrees.Warning();
        decrees.Next();decrees.Act("suspend");decrees.Warning(false);
        decrees.Need(decrees.R("fulfilled")==1&&decrees.R("edict")==0&&decrees.R("opposition")==3,"Suspended decree counted as completed.");
        var budgets=Start(7);Play(budgets,"river","river","advance","join");Until(budgets,"repay",1);budgets.Warning();
        budgets.Act("reconcile");budgets.Warning(false);budgets.Need(budgets.R("loan")==0&&budgets.R("cleared")==1,"Advance did not settle.");
        var ward=Start(8);Play(ward,"ward","teach","teach");Reject(ward,"transfer");int heir=ward.R("ward");
        ward.Act("teach");ward.Warning();ward.Next();ward.Act("council");ward.Next();ward.Act("transfer");ward.Warning(false);
        ward.Need(ward.N.Ministry.Deputy==heir&&ward.N.Ministry.CrownHeir==heir&&Honoured(ward,heir),"Seal never reached the trained heir.");

        var profiles=rules.Nations.CampaignProfiles(3,42);
        profiles[0]=profiles[0] with {Government=Government.ImperialDynasty,Traits=[]};
        var archive=new RuralTrial(New(rules,42,profiles,new WorldSettings(Diplomacy:true)));archive.N.SetTreasury(500);
        var proposal=archive.Sim.ProposeTreaty(0,1,TreatyKind.NonAggression);
        archive.Need(proposal.Offer!=null&&archive.Sim.AnswerTreaty(1,proposal.Offer.Id,true)==null,"Could not obtain an archival partner.");
        archive.Sim.Record(HistoricalEventKind.Monument,0,1,"The law stones",archive.N.Capital,"Royal commission");
        Play(archive,"annals");Reject(archive,"annals");float oldTrust=archive.Sim.Attitude(1,0).Trust;
        archive.Act("copy");archive.Need(archive.Sim.Attitude(1,0).Trust>oldTrust&&archive.R("legacy")>=4,"Archive exchange lost diplomatic trust or legacy.");
        archive.Need(archive.Sim.RetireLeader(0)==null,"Ordinary accession failed.");archive.Next();
        archive.Need(archive.R("generations")==1&&archive.R("legacy")==0,"Imperial legacy paid twice or omitted.");
        archive.Act("glorify");archive.Warning();archive.Next();archive.Act("review");archive.Warning(false);
        var markets=Start(10);var merchant=Candidate(markets);merchant.Wealth=100;
        markets.Act("house");markets.Need(merchant.Wealth==94&&markets.N.Treasury==506,"Household receipts lacked a matching debit.");
        markets.Next();Play(markets,"patent","patent");markets.Warning();markets.Act("buyout");markets.Warning(false);Until(markets,"until");
        markets.Need(markets.R("charters")==0&&markets.R("factor")==0,"Expired household charter persisted.");

        var guard=Start(11);guard.Act("banner");guard.Warning();guard.Next();guard.Act("recall");guard.Warning(false);guard.Next();
        var king=Ruler(guard);king.Unit=UnitKind.Infantry;Play(guard,"banner");Reject(guard,"honours");king.ServiceDays++;Play(guard,"honours");
        var state=guard.Sim.State;
        var field=new Engagement{Id=state.NextBattleId++,Name="Birch Hill",EndedDay=guard.Sim.Day,First=new(){Nation=0,Engaged=5},Second=new(){Nation=1,Engaged=5,MilitaryLosses=4}};
        field.Trace.Add(new(0,default,default,0,4,0,0,5));state.Battles.Add(field.Id,field);
        Reject(guard,"triumph");
        guard.Sim.Record(HistoricalEventKind.MilitaryService,0,king.Id,king.PersonalName,king.Position,"Infantry",field.Id);
        guard.Act("triumph");guard.Next();Reject(guard,"triumph");
        guard.Need(Honoured(guard,king.Id)&&guard.R("victories")==1,"Missing personal field honour.");
        var navy=Start(12);var ocean=navy.Sim.State;
        var ship=new Vessel{Id=ocean.NextId++,Nation=0,Kind=VesselKind.CoastalScout,Position=navy.N.Capital,Health=80};
        ocean.Vessels.Add(ship.Id,ship);navy.Act("sail");Until(navy,"return");navy.Need(navy.R("charts")==0,"Stationary flagship mapped new water.");
        navy.Act("sail");ship.Position+=new Point(9,0);Until(navy,"return");navy.Need(navy.R("surveys")==1,"Survey range not recorded.");
        navy.Act("sail");ship.Health=0;Until(navy,"return");navy.Warning();navy.Act("relief");navy.Warning(false);
        var sacred=Start(13);sacred.Next(10);sacred.Warning();sacred.N.Stock[(int)Resource.Food]=12;
        sacred.Act("table");sacred.Warning(false);sacred.Need(sacred.R("feasts")==1&&sacred.N.Stock[(int)Resource.Food]==8,"Offering was not consumed.");
        var house=Start(14);
        foreach(var person in house.Sim.Trials(house.N)){person.Age=27;person.Household=person.Id;person.Parent=0;person.Hunger=0;}
        house.Act("lineage");house.Warning();house.Next();Play(house,"hearing","marry");house.Warning(false);
        house.Need(house.R("alliances")==1&&house.N.Ministry.CrownHeir==house.R("line")&&house.R("spouse")>0,"Unrecognised alliance.");
        Reject(house,"marry");
        var rotation=Start(15);rotation.Act("pact");Until(rotation,"rotationDay",1);rotation.Warning();
        Play(rotation,"redress","pact","convene");rotation.Sim.ReviewLeadership();rotation.Next();
        rotation.Need(rotation.R("turn")==1&&rotation.R("accords")==1&&rotation.R("partner")==0,"House rotation did not honour the agreed turn.");
        var factions=Start(16);
        if(factions.N.Ministry.Cabinet.Count==0)Play(factions,"staff");
        factions.Act("patron");int client=factions.R("client");
        foreach(var item in factions.N.Ministry.Cabinet.Where(p=>p.Value.Citizen==client).ToArray())
            factions.Need(factions.Sim.AssignMinister(0,item.Key,0)==null,"Client could not be dismissed.");
        factions.Next();factions.Warning();
        factions.Need(factions.R("patrons")==0&&factions.R("client")==0,"Dismissed client retained patronage.");
        factions.Act("petition");factions.Warning(false);
        var reform=Start(17);Play(reform,"academy","academy");reform.Warning();reform.S.Statutes[1]=0;
        reform.Act("study");reform.Warning(false);reform.Next();Reject(reform,"study");
        reform.Need(reform.R("studies")==1&&reform.R("studied")==1,"Published study not bound to enacted statute.");
        var federal=Start(18);
        var region=new Settlement{Id=federal.Sim.State.NextSettlementId++,Nation=0,Name="March",Center=federal.N.Capital+new Point(24,0),Residents=1,Loyalty=70};
        federal.Sim.State.Settlements.Add(region.Id,region);
        var estate=federal.Build(BuildingKind.House);estate.Settlement=region.Id;var taxpayer=Candidate(federal);taxpayer.Home=estate.Id;taxpayer.Wealth=12;
        federal.Act("quota");federal.Need(taxpayer.Wealth==8&&federal.N.Treasury==504&&region.Loyalty==65,"Regional tax not paid by real delegate.");
        federal.Next();Play(federal,"muster","muster");federal.Warning();Reject(federal,"muster");federal.Act("grant");federal.Warning(false);
        var exile=Start(19);exile.N.SeatLostDay=1;exile.Next(5);exile.Warning();Play(exile,"return");
        var tenant=exile.Sim.State.Citizens[exile.R("claimant")];float balance=tenant.Wealth;
        exile.Act("settle");exile.Warning(false);
        exile.Need(tenant.Wealth==balance+4&&exile.R("settled")==1,"Restored estate lacked a tenant.");
        exile.Next();Reject(exile,"petition");
        var march=Start(20);march.Act("protector");Capital(march).Loyalty=45;Until(march,"inspection");march.Warning();
        march.Act("recall");march.Warning(false);march.Next();Play(march,"rights","protector");Until(march,"inspection");
        march.Need(march.R("inspections")==1&&Honoured(march,march.R("warden")),"Failed to renew protector commission.");
        var order=Start(21);order.N.Tax=.1f;order.Act("vow");order.N.Tax=.3f;order.Next();order.Warning();
        Play(order,"absolve","hospice");order.Warning(false);order.N.Stock[(int)Resource.Food]=8;
        order.Act("service");order.Need(order.Sim.SeatOptions(0).Earned&&order.N.Stock[(int)Resource.Food]==6,"Territorial vow omitted supplies or badge.");
        Until(order,"duty",1);order.Warning();order.Act("absolve");order.Warning(false);
        var partition=Start(22);Play(partition,"fief","fief","fief","eldest");partition.Warning();
        partition.Need(Honoured(partition,partition.R("principal")),"No heir received the entailed estates.");
        partition.Act("dower");partition.Warning(false);partition.Need(partition.R("junior")==0&&partition.R("fiefs")==3,"Dower forfeited property.");
        var exams=Start(23);var skills=exams.N.Ministry.Current!.Skills;
        skills[(int)LeadershipSkill.Intelligence]=50;exams.Act("exam");exams.Warning();exams.Next();
        Play(exams,"study","study","exam","chair","study","study","exam","defend");exams.Warning(false);
        exams.Need(skills[(int)LeadershipSkill.Intelligence]==53&&exams.R("passes")==0&&exams.R("chairs")==1,"Royal thesis failed to apply its skill or spent a diploma twice.");
        var visits=Start(24);float tired=Ruler(visits).Fatigue;
        Play(visits,"tour","tour");visits.Warning();Reject(visits,"tour");float raised=Ruler(visits).Fatigue;visits.Act("rest");visits.Warning(false);
        visits.Need(raised>tired&&Ruler(visits).Fatigue<raised&&Capital(visits).Loyalty==75,"Public tour failed to affect both ruler and district.");
        var title=Start(25);var town=title.Sim.State.Settlements.Values.First(t=>t.Nation==1);
        town.OccupyingNation=0;town.OccupationDays=1;town.Residents=3;Play(title,"writ");Reject(title,"integrate");
        town.OccupationDays=3;Play(title,"integrate");town.OccupyingNation=null;title.Next();title.Warning();
        Reject(title,"hearing");title.Act("withdraw");title.Warning(false);title.Next();
        title.Need(title.R("titles")==0&&title.R("title"+town.Id)==0&&town.Nation==1,"Lapsed occupation retained a title or changed sovereignty.");
        town.OccupyingNation=0;Play(title,"writ","integrate","hearing","clerk");
        title.Need(title.R("hearings")==1&&title.R("burden")==0&&town.Nation==1,"The hearing did not preserve peace terms.");

        // Old saves have no type on the office pledge or steward on probate.
        var legacy=Start(2);legacy.S.Set("due",legacy.Sim.Day+2);legacy.S.Set("votes",2);
        var loaded=new RuralTrial(Load(rules,legacy.Sim.Save()));loaded.Act("honour");
        loaded.Need(loaded.R("votes")==2&&loaded.R("due")==0,"Legacy office could not be fulfilled.");
        var estateClaim=Start(3);estateClaim.S.Set("inherit",estateClaim.Sim.Day+1);estateClaim.Next();
        estateClaim.Need(estateClaim.R("duchies")==1,"Existing probate incorrectly required a new steward.");
        var invalid=Start(25);invalid.S.Set("pendingTitle",42);
        bool refused=false;try{invalid.Validate();}catch(InvalidDataException){refused=true;}
        invalid.Need(refused,"Missing title record accepted.");
        Console.WriteLine("Royal courts 002–025 · 144 opening scenarios, restored daily reviews, personal consequences, diplomacy, succession, crises and recovery passed.");
    }
}
