namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void CheckSeatCrises(Balance rules)
    {
        static void Need(bool valid,string why)
        {
            if(!valid)throw new InvalidOperationException("Crisis review · "+why);
        }
        static Simulation World(Balance rules,int[] ids,bool observers)
        {
            const int seed=2412;
            var profiles=rules.Nations.CampaignProfiles(ids.Length,seed,false);
            for(int i=0;i<ids.Length;i++)
                profiles[i]=profiles[i] with {Government=rules.Nations.Governments.Single(g=>g.Value.CatalogueNumber==ids[i]).Key,Traits=[]};
            return New(rules,seed,profiles,new WorldSettings(ids.Length>8?MapSize.Huge:MapSize.Standard,ids.Length,
                Diplomacy:true,LivingPopulation:true),observers);
        }
        static void Days(Simulation sim,int count)
        {
            int start=sim.Day;
            int ticks=(int)(sim.Rules.TickRate*sim.Rules.SecondsPerDay);
            for(int i=0;i<ticks*count;i++)sim.Advance();
            Need(sim.Day==start+count,"Campaign clock stalled.");
        }

        // Reproduce the absence of an opening opportunity before changing one condition.
        static RuralTrial Waiting(Balance rules,int id)
        {
            var g=new RuralTrial(RuralStart(rules,id,food:id==445,local:id==445));
            g.N.Computer=true;
            if(id==234)g.S.Set("quote",8);
            if(id==31)g.Sim.VotingTowns(g.N).First(t=>t.Capital).Loyalty=85;
            g.Next(2);
            g.Need(g.Sim.RecommendDecision(g.N,g.Sim.Institution(g.N),out _)==null,"Expected a quiet opening.");
            return g;
        }
        static void Decide(RuralTrial g)
        {
            g.Sim.RunDelegation(g.N,g.Sim.Institution(g.N));g.Validate();
            g.Need(g.S.Acted==g.Sim.Day,"No delegated response.");
        }
        var field=Waiting(rules,11);
        var ruler=field.Sim.State.Citizens[field.N.Leader!.Citizen];
        ruler.Unit=UnitKind.Infantry;
        Decide(field);
        field.Need(field.R("champion")==ruler.Id,"A serving leader did not take the field.");
        field.Next();ruler.ServiceDays++;Decide(field);
        field.Need(field.R("honours")==1,"New personal service ignored.");
        field.Next();ruler.Unit=null;Decide(field);
        field.Need(field.R("standard")==0,"Retired leader left the banner in the field.");

        var federal=Waiting(rules,31);
        var town=federal.Sim.VotingTowns(federal.N).First(t=>t.Capital);
        town.Loyalty=45;federal.N.SetTreasury(federal.S.Reserve);
        federal.Need(federal.Sim.RecommendDecision(federal.N,federal.Sim.Institution(federal.N),out _)==null,
            "Committed an unaffordable recurring grant.");
        federal.N.SetTreasury(100);Decide(federal);
        var paid=federal.Sim.FederalRecipient(federal.N,town)!;
        float wealth=paid.Wealth;
        int rate=federal.R("share");
        federal.Next(3-federal.Sim.Day%3);
        federal.Need(rate==2&&federal.R("paid")==rate&&Math.Abs(paid.Wealth-wealth-rate)<.001,"Transfer failed to reach the household.");
        federal.N.SetTreasury(federal.S.Reserve);Decide(federal);
        federal.Need(federal.R("share")==0,"A discretionary compact ignored the reserve.");

        var province=Waiting(rules,70);
        var region=province.Sim.VotingTowns(province.N).First(t=>t.Capital);
        region.Loyalty=40;Decide(province);
        province.Need(province.R("mandateTown0")==region.Id&&region.Loyalty==45,"No local response to collapsing loyalty.");
        province.Next();province.Need(region.Loyalty==47,"Local self-government did not persist.");

        var armoury=Waiting(rules,183);
        armoury.N.Production[(int)Resource.Wood]=6;Decide(armoury);
        armoury.Need(armoury.R("orders")==1 && armoury.R("material")==0,"Timber output ignored.");

        var shares=Waiting(rules,234);
        shares.S.Set("quote",4);Decide(shares);
        shares.Need(shares.R("shares")==1,"Discounted share ignored.");
        shares.Next();shares.S.Set("quote",8);
        foreach(var c in shares.Sim.Trials(shares.N))c.Wealth=15;
        Decide(shares);
        shares.Need(shares.R("shares")==0 && shares.R("trades")==1,"A rising quote and solvent buyer did not close the sale.");

        var patent=Waiting(rules,237);
        patent.N.Production[(int)Resource.Wood]=4;
        patent.N.Stock[(int)Resource.Wood]=10;Decide(patent);
        patent.Need(patent.R("inventor")>0 && patent.R("stake")>0 && patent.N.Amount(Resource.Wood)==8,
            "A working laboratory did not receive seed capital.");

        // The Age 1 survey sometimes closes with timber but no place to
        // prove a design. Establish the host, then remove it in one replay.
        var maker=Waiting(rules,246);
        maker.N.Stock[(int)Resource.Wood]=9;
        maker.Need(maker.Sim.RecommendDecision(maker.N,maker.Sim.Institution(maker.N),out _)==null,
            "Timber alone made an untestable design urgent.");
        var quarry=maker.Sim.ScienceTestSite(BuildingKind.Quarry,1,true);
        Decide(maker);
        maker.Need(maker.R("prototype")==1 && maker.N.Amount(Resource.Wood)==6,"A staffed quarry did not commission the frame.");
        var lost=new RuralTrial(Load(rules,maker.Sim.Save()));
        lost.Sim.State.Buildings[quarry.Id].Health=0;
        lost.Next(2);Decide(lost);
        lost.Need(lost.R("prototype")==0 && lost.R("licences")==0 && lost.N.Amount(Resource.Wood)==6,
            "A lost quarry granted a licence or refunded the materials.");
        maker.Next(2);Decide(maker);
        maker.Need(maker.R("licences")==1 && maker.R("line")==1,"Working quarry trials did not unlock production.");

        var dairy=Waiting(rules,445);
        int hall=dairy.Sim.State.Buildings.Values.First(b=>b.Nation==0&&b.Kind==BuildingKind.TownHall).Id;
        dairy.Need(dairy.Sim.PutFood(0,hall,FoodKind.Milk,6)==6,"Could not supply fresh milk.");
        for(int i=0;i<6;i++){if(i!=0)dairy.Next();Decide(dairy);}
        dairy.Need(dairy.R("butter")==1&&dairy.R("cheese")==1&&dairy.Sim.FoodStock(0,hall,FoodKind.Milk)==0,
            "A fresh supply did not produce two different dairy products.");
        Console.WriteLine("Quiet openings · personal service, household transfer, provincial loyalty, production orders, share trading, venture capital, prototype trials and milk deliveries all unlocked responses.");

        // Start with a senior ruler. Only the normal daily ageing rules
        // may reduce health or trigger the transfer of office.
        var senior=World(rules,[656,11,70],false);
        var protagonist=senior.State.Nations[0];
        int elder=protagonist.Leader!.Citizen;
        senior.State.Citizens[elder].Age=81;
        // Hold the food supply constant at setup so a famine cannot
        // confound the ageing path. All subsequent meals are consumed.
        protagonist.Stock[(int)Resource.Food]=400;
        Need(senior.BeginPersonalGoal(0)==null,"A healthy elder could not start a goal.");
        for(int d=1;d<=40 && !senior.State.CitizenArchive.ContainsKey(elder);d++)
        {
            Days(senior,1);
            if(d%6==0)senior=Load(rules,senior.Save());
        }
        Need(senior.State.CitizenArchive.TryGetValue(elder,out var loss) && loss.Cause=="Old age",
            $"Expected retirement by age. Archive entry {loss?.Cause ?? "missing"}.");
        Days(senior,2);
        senior=Load(rules,senior.Save());
        protagonist=senior.State.Nations[0];
        int successor=protagonist.Leader?.Citizen??0;
        Need(successor>0 && successor!=elder && protagonist.Seat.Read("personalState")==3 &&
            senior.BeginPersonalGoal(0)==null && protagonist.Seat.Read("personalOwner")==successor,
            "The successor could not start an independent career.");
        var nextCourt=Load(rules,senior.Save());
        Need(nextCourt.State.Nations[0].Seat.Read("personalOwner")==successor &&
            nextCourt.State.CitizenArchive[elder].Cause=="Old age","Succession diverged on reload.");
        Console.WriteLine($"F · Protagonist aged 81 died on day {loss!.LastDay} · new goal under successor {successor}.");

        // Controlled casualty, no fabricated history, new ruler or restored political ledger.
        var crisis=World(rules,[11,31,70],false);
        var n=crisis.State.Nations[0];
        n.SetTreasury(100);
        Need(crisis.DeclareWar(0,1,"Contested grain stores")==null&&crisis.MayFight(1,0),"Legal declaration rejected.");
        var king=crisis.State.Citizens[n.Leader!.Citizen];
        king.Unit=UnitKind.Infantry;
        Need(crisis.DecideSeat(0,"banner")==null,"Missing field commitment.");
        var opponent=crisis.Battalion(1,1,king.Position+new Point(2,0),UnitKind.Infantry)[0];
        king.Health=0;king.DeathCause="Battle";
        crisis.RecordCombat(1,opponent,opponent.Position,0,king.Position,king,false);
        crisis.RemoveCasualties();crisis.RefreshPeople();crisis.ReviewLeadership();
        n.Stock[(int)Resource.Food]=0;
        crisis.NewDay();
        Need(n.MealCoverage<.5f&&crisis.State.CitizenArchive.ContainsKey(king.Id),"Missing famine or fatality.");
        Need(n.Leader!=null&&n.Leader.Citizen!=king.Id,"No successor.");
        var branch=Load(rules,crisis.Save());
        static void Relief(Simulation sim)
        {
            var survivor=sim.State.Nations[0];
            var peace=sim.ProposeTreaty(0,1,TreatyKind.WhitePeace);
            Need(peace.Offer!=null&&sim.AnswerTreaty(1,peace.Offer.Id,true)==null&&!sim.MayFight(0,1),"No peace after defeat.");
            survivor.Store(Resource.Food,100,500);
            Days(sim,2);
            Need(survivor.MealCoverage>=.95f&&sim.Population(0)>0&&sim.State.Battles.Values.Any(b=>b.Second.Nation==0&&
                b.Second.MilitaryLosses==1&&b.First.MilitaryLosses==0),"Incomplete defeat history or failed food recovery.");
            survivor.Ministry.Approval=65;
            survivor.SetTreasury(100);
            Need(sim.AdoptCharter(0,Government.Parliamentary)==null&&survivor.Seat.Number!=11&&survivor.Seat.Read("standard")==0,
                "Constitutional transfer kept the old field mandate.");
            Days(sim,2);
            survivor.Seat.Validate(sim.Day,survivor.Seat.Number);
        }
        Relief(crisis);Relief(branch);
        var restored=Load(rules,branch.Save());
        var peer=restored.State.Nations[0];
        Need(peer.Leader!=null&&peer.Leader.Citizen==n.Leader?.Citizen&&n.Seat.Accounts.SequenceEqual(peer.Seat.Accounts)&&
            n.Treasury==peer.Treasury&&restored.State.CitizenArchive.ContainsKey(king.Id)&&restored.Population(0)==crisis.Population(0),
            "Recovered campaign diverged after loading.");
        Console.WriteLine($"K · ruler {king.Id} lost, government #{peer.Seat.Number}, {restored.Population(0)} survivors, {peer.MealCoverage:P0} meals.");

        int[] ids=[11,31,70,445,1,27,34,79,82,121,151,167,191,226,291,363,381,441,518,736];
        var world=World(rules,ids,true);
        // Isolate deliberate diplomacy from the unassisted twenty-country run.
        var negotiation=Load(rules,world.Save());
        var pact=negotiation.ProposeTreaty(0,1,TreatyKind.DefensiveAlliance,30);
        Need(pact.Offer!=null&&negotiation.AnswerTreaty(1,pact.Offer.Id,true)==null,
            "Founding governments could not ratify a defensive alliance.");
        Need(negotiation.DeclareWar(0,1,"Pact restriction")!=null&&!negotiation.MayFight(0,1),
            "Declaration against an ally bypassed breach review.");
        Need(negotiation.DeclareWar(2,1,"Frontier dispute")==null&&negotiation.MayFight(2,1)&&negotiation.MayFight(2,0),
            "A legal declaration did not call the defensive ally.");
        // Supply troops for the controlled war only. Position two small
        // forces within range. Let movement, ammunition and combat resolve
        // all hits. The unassisted comparison below gets neither force.
        var front=negotiation.State.Nations[1].Capital+new Point(0,15);
        negotiation.Battalion(1,6,front,UnitKind.Archer,6);
        negotiation.Battalion(2,6,front+new Point(0,5),UnitKind.Infantry,6);
        int atWar=0,alliedDays=0;
        for(int d=1;d<=CampaignDate.DaysPerYear;d++)
        {
            Days(negotiation,1);
            bool attacked=negotiation.MayFight(2,1),defending=negotiation.MayFight(2,0);
            if(attacked)atWar++;
            if(defending)alliedDays++;
            if(d%6!=0)continue;
            var after=Load(rules,negotiation.Save());
            Need(after.MayFight(2,1)==attacked && after.MayFight(2,0)==defending &&
                after.State.Wars.Count==negotiation.State.Wars.Count &&
                after.State.Nations.Select(n=>n.Seat.Acted).SequenceEqual(negotiation.State.Nations.Select(n=>n.Seat.Acted)),
                "Alliance or government decisions changed on reload.");
            negotiation=after;
        }
        Console.WriteLine($"H · Defensive alliance · {atWar} war days, {alliedDays} allied days, {negotiation.State.Battles.Count} completed battles.");
        Need(atWar>=6 && alliedDays>=6 && negotiation.State.Battles.Values.Any(b=>
            b.First.Nation==1 && b.Second.Nation==2 || b.First.Nation==2 && b.Second.Nation==1),
            "The allied campaign did not sustain hostilities or retain a battle.");
        var used=new HashSet<int>();var goals=new HashSet<StrategicGoal>();
        int changed=0,treaties=0,wars=0;
        var terms=world.State.Nations.Select(x=>x.Leader?.Sequence??0).ToArray();
        for(int day=1;day<=CampaignDate.DaysPerYear;day++)
        {
            Days(world,1);
            foreach(var state in world.State.Nations.Take(ids.Length))
            {
                var s=state.Seat;
                s.Validate(world.Day,ids[state.Id]);
                Need(state.Computer&&double.IsFinite(state.Treasury)&&state.Treasury>=0&&world.Population(state.Id)>0,
                    $"Invalid economy or lost population at #{s.Number} on day {world.Day}.");
                if(s.Acted>0)used.Add(s.Number);
                if(state.Strategy is {} plan)goals.Add(plan.Goal);
                if(state.Leader is {} leader&&leader.Sequence>terms[state.Id]){changed++;terms[state.Id]=leader.Sequence;}
            }
            treaties=Math.Max(treaties,world.State.Treaties.Count);
            wars=Math.Max(wars,world.State.Wars.Count);
            if(day==12)world=Load(rules,world.Save());
        }
        Console.WriteLine($"H · {ids.Length} nations · {used.Count} active institutions · {goals.Count} strategy goals · {changed} leadership reviews changing term · {treaties} treaties · {wars} wars.");
        Need(used.Count>=10&&goals.Count>=2&&changed>0,"No diversity in institutional or political activity.");
    }
}
