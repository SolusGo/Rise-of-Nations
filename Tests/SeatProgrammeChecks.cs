namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void CheckProgrammes(Balance rules)
    {
        static void Need(bool ok,string label)
        {
            if(!ok)throw new InvalidOperationException("Public programme · "+label);
        }
        static void Next(Simulation game,int days=1)
        {
            int target=game.Day+days;
            while(game.Day<target)game.Advance();
            // Governments take their daily turns in different time slots after dawn.
            while(game.Day==target && game.State.Nations.Any(n=>n.AbsorbedBy==null && n.Seat.Reviewed<target))game.Advance();
            Need(game.Day==target,"Missed a staggered national review");
        }
        static void Mandate(Nation n)
        {
            n.SetTreasury(200);n.Seat.Trust=90;n.Ministry.Approval=95;
            Array.Fill(n.Seat.Relations,20);
        }
        var courts=rules.Nations.Governments.OrderBy(p=>p.Value.CatalogueNumber).ToArray();
        var links=rules.Nations.Synergies;
        var categories=new HashSet<string>();
        int bills=0,awarded=0,missed=0;
        foreach(bool shared in new[]{false,true})
        {
            int total=shared?links.Length:courts.Length;
            for(int first=0;first<total;first+=20)
            {
                int count=Math.Min(20,total-first),seed=(shared?49001:47001)+first;
                var profiles=rules.Nations.CampaignProfiles(count,seed,false);
                for(int i=0;i<count;i++)
                {
                    var court=courts[first+i];var group=court.Key;
                    var traits=court.Value.SignatureTraits.Take(2).ToArray();
                    if(shared)
                    {
                        var pair=links[first+i];
                        traits=[pair.First,pair.Second];
                        group=rules.Nations.Traits[pair.First].ExclusiveTo??rules.Nations.Traits[pair.Second].ExclusiveTo??group;
                    }
                    profiles[i]=profiles[i] with{Government=group,Traits=traits};
                }
                var game=New(rules,seed,profiles,new WorldSettings(MapSize.Huge,count,LivingPopulation:true),true);
                for(int i=0;i<count;i++)
                {
                    var n=game.State.Nations[i];Mandate(n);
                    var platform=SeatPlatform.For(n.Seat.Number);
                    if(!shared)
                    {
                        categories.Add(platform.Name);
                        var laws=game.PublicOffers(i,false).Where(x=>x.Order.Source==PublicSponsor.Leader).ToArray();
                        Need(laws.Length==3 && laws.Select(x=>x.Order.Bill).Distinct().Count()==3 &&
                            laws.All(x=>x.Vote!=null && x.Goal==platform.Goal),$"Incomplete agenda {n.Seat.Number}");
                        bills+=laws.Length;
                    }
                    var kind=shared?PublicSponsor.Tradition:PublicSponsor.Signature;
                    var offer=game.PublicOffers(i,true).Single(x=>x.Order.Source==kind);
                    Need(offer.Block==null && !string.IsNullOrEmpty(offer.Requirement),$"Unavailable {n.Seat.Number}");
                    double before=n.Treasury;
                    Need(game.SponsorProgramme(i,offer.Order)==null && n.Treasury==before-offer.Gold,offer.Name);
                    Need(game.SponsorProgramme(i,offer.Order)!=null && n.Treasury==before-offer.Gold,"Charged twice");
                }
                game=Load(rules,game.Save());
                Next(game,2);
                game=Load(rules,game.Save());
                foreach(var n in game.State.Nations.Take(count))Need(n.Seat.Programme?.Checks==2,"Midpoint review count");
                Next(game,2);
                game=Load(rules,game.Save());
                foreach(var n in game.State.Nations.Take(count))
                {
                    var results=n.Ministry.History.Select(term=>term.Outcomes).Append(n.Ministry.Current?.Outcomes).ToArray();
                    int kept=results.Sum(report=>report?.Kept??0);
                    int brokenCount=results.Sum(report=>report?.Broken??0);
                    Need(kept+brokenCount==1 && kept==(n.Seat.Programme is {Earned:true}?1:0),
                        $"Programme verdict across leadership terms {n.Seat.Number} · {kept} kept, {brokenCount} failed");
                    if(n.Seat.Programme is {Earned:true})awarded++;
                    else if(n.Seat.Programme==null && n.Seat.NextProgramme>game.Day)
                    {
                        Need(n.Seat.Hearing is {Route:HearingRoute.Petition,Bill:0} &&
                            game.PublicHearings(n.Id).Count()==2,"Lost a failed tradition's appeal");
                        missed++;
                    }
                    else Need(false,"Unsettled review");
                }
            }
        }
        Need(categories.Count==35 && bills==2295 && awarded+missed==1065 && awarded>0 && missed>0,"Roster coverage");
        Console.WriteLine($"35 platforms · {bills} leader proposals · 765 signatures and 300 trait challenges · {awarded} kept, {missed} missed · 3 reloads per world.");

        foreach(var (government,rule) in courts)
        {
            var head=rule.SignatureTraits.Take(2).ToArray();
            var fit=rules.Nations.RecommendTraditions(government,head);
            Need(fit!=null && fit==rules.Nations.RecommendTraditions(government,head) &&
                head.All(x=>rules.Nations.Compatible(x,fit.First) && rules.Nations.Compatible(x,fit.Second)) &&
                rules.Nations.Traits[fit.First].ExclusiveTo==null && rules.Nations.Traits[fit.Second].ExclusiveTo==null,
                $"Invalid shared recommendation {rule.CatalogueNumber}");
            var combo=new NationPolicy(rules.Nations,new NationProfile{Government=government,Traits=[..head,fit!.First,fit.Second]});
            Need(combo.SignaturePair && combo.ActiveSynergies.Contains(fit),"Suggestion lost its benefit");
            NationTrait[] full=rules.Nations.SuggestReplacements(government,[]);
            Need(full.Length==4 && full.Count(id=>rules.Nations.Traits[id].ExclusiveTo==government)>=2,
                $"No suggested signatures {rule.CatalogueNumber}");
            for(int count=0;count<=4;count++)
            {
                var kept=full.Reverse().Take(count).ToArray();
                var fill=rules.Nations.SuggestReplacements(government,kept);
                var draft=new NationProfile{Government=government,Traits=[..kept,..fill]};
                Need(draft.Traits.Length==4 && draft.Traits.All(t=>rules.Nations.AvailableTraits(government).Contains(t))
                    && draft.Traits.All(t=>draft.Traits.Count(v=>!rules.Nations.Compatible(t,v))==1)
                    && fill.SequenceEqual(rules.Nations.SuggestReplacements(government,kept)),
                    $"Invalid replacement {rule.CatalogueNumber} with {count} retained");
            }
        }
        Need(rules.Nations.RecommendTraditions(courts[0].Key,[])==null,"Changed incomplete choices");
        Console.WriteLine("765 deterministic four-slot recommendations with active signatures and shared links.");
        // Compare every legal four-signature selection and one proposed
        // shared pair for every compatible two-signature start. Reversing
        // the slots must preserve the final rates and every synergy.
        int pure=0,extended=0,blocked=0,overlaps=0;
        var catalog=rules.Nations;
        var effects=Enum.GetValues<NationEffect>();
        foreach(var (government,rule) in courts)
        {
            var native=rule.SignatureTraits;
            void Verify(NationTrait[] four)
            {
                var draft=new NationProfile{Government=government,Traits=four};
                var normal=new NationPolicy(catalog,draft);
                var reversed=new NationPolicy(catalog,draft with {Traits=four.Reverse().ToArray()});
                var expected=new HashSet<TraitSynergy>();
                for(int j=1;j<4;j++)
                    for(int i=0;i<j;i++)
                        if(catalog.Pairing(four[i],four[j]) is {} pair)expected.Add(pair);
                Need(normal.SignaturePair && reversed.SignaturePair && normal.ActiveSynergies.Length==expected.Count &&
                    expected.SetEquals(normal.ActiveSynergies) && expected.SetEquals(reversed.ActiveSynergies),
                    "Four-slot bonus order changed");
                if(expected.Count>1)overlaps++;
                foreach(var effect in effects)
                {
                    float value=normal.Government.Effects.GetValueOrDefault(effect)+normal.Government.PairBonus.GetValueOrDefault(effect);
                    foreach(var id in four)value+=catalog.Traits[id].Effects.GetValueOrDefault(effect);
                    foreach(var link in expected)if(link.Effect==effect)value+=link.Amount;
                    Need(MathF.Abs(normal.Adjustment(effect)-value)<.0001f &&
                        MathF.Abs(reversed.Adjustment(effect)-value)<.0001f &&
                        MathF.Abs(normal.Factor(effect)-Math.Clamp(1+value,.3f,2))<.0001f,"Incorrect stacked rate");
                }
            }
            for(int i=0;i<native.Length;i++)
            for(int j=i+1;j<native.Length;j++)
            {
                if(!catalog.Compatible(native[i],native[j]))continue;
                NationTrait[] start=[native[i],native[j]];
                var proposal=catalog.RecommendTraditions(government,start);
                Need(proposal!=null && start.All(t=>catalog.Compatible(t,proposal.First) && catalog.Compatible(t,proposal.Second)),
                    "No compatible recommendation for a valid signature pair");
                Verify([..start,proposal!.First,proposal.Second]);extended++;
                for(int k=j+1;k<native.Length;k++)
                for(int l=k+1;l<native.Length;l++)
                {
                    if(!catalog.Compatible(native[k],native[l]) ||
                        !start.All(t=>catalog.Compatible(t,native[k]) && catalog.Compatible(t,native[l]))){blocked++;continue;}
                    Verify([..start,native[k],native[l]]);pure++;
                }
            }
        }
        Need(extended==765*28 && pure+blocked==765*70,"Incomplete four-slot coverage");
        Console.WriteLine($"Four traits · {pure} native, {extended} recommendations, {overlaps} multiple links, {blocked} excluded.");


        var docket=RuralStart(rules,1);var proposer=docket.State.Nations[0];Mandate(proposer);
        proposer.Ministry.Approval=100;proposer.Seat.Trust=100;Array.Fill(proposer.Seat.Relations,30);
        var template=docket.Save();
        for(int id=1;id<=100;id++)
        {
            var sitting=Load(rules,template);
            var national=sitting.State.Nations[0];
            var motion=sitting.PlayerPledge(0,id)!;
            Need(motion.Vote==sitting.PredictAct(0,id) && motion.Block==null && motion.Goal==SeatPlatform.LawTarget(id),
                $"Forecast on law {id} · {motion.Block}");
            Need(sitting.SponsorProgramme(0,motion.Order)==null && national.Treasury==200-motion.Gold &&
                national.Seat.Statutes.ContainsKey(id) && national.Seat.Parties?.History.Count==1,$"Pledged law {id}");
            var again=Load(rules,sitting.Save());
            Need(again.State.Nations[0].Seat.Programme?.Order==motion.Order && again.SponsorProgramme(0,motion.Order)!=null,
                $"Replayed pledge {id}");
            again.CloseProgramme(again.State.Nations[0],"Review failed.",true);
            var appeal=again.PublicHearings(0).ToArray();
            Need(appeal.Length==2 && appeal[0].Order is {Appeal:true,Witness:>0} && appeal[0].Block==null &&
                appeal[1].Block!=null && again.NationalBulletins().Any(b=>b.Route==BulletinRoute.Programme && b.Target==5),
                $"Appeal forecast {id}");
            var check=Load(rules,again.Save());
            Need(check.PublicHearings(0).First().Order==appeal[0].Order,"Appeal changed on load");
            Need(check.State.Nations[0].Ministry.Current?.Outcomes is { Laws:1, Broken:1, Kept:0, Hearings:0 },
                $"Lost or duplicated the term verdict on bill {id}");
            check.State.Nations[0].Seat.Hearing=null;
            Need(check.PublicHearings(0,id).First().Order is {Appeal:false},"Missing voluntary review");
        }
        var inquiry=Load(rules,template);
        var courtNation=inquiry.State.Nations[0];
        Need(inquiry.SponsorProgramme(0,inquiry.PlayerPledge(0,42)!.Order)==null,"Meal law");
        inquiry.CloseProgramme(courtNation,"Failed meal law",true);
        var hearing=inquiry.PublicHearings(0).First().Order;
        var pending=inquiry.Save();
        var lapse=Load(rules,pending);
        Next(lapse,5);
        Need(lapse.State.Nations[0].Seat.Hearing?.Route==HearingRoute.Withdrawn &&
            lapse.OpenHearing(0,hearing)!=null,"Late appeal accepted");
        double cash=courtNation.Treasury;
        var witness=inquiry.State.Citizens[hearing.Witness];
        double wealth=witness.Wealth;
        Need(inquiry.OpenHearing(0,hearing with{Fee=0})!=null && inquiry.Save()==pending,"Tampered fee");
        Need(inquiry.OpenHearing(0,hearing)==null && inquiry.OpenHearing(0,hearing)!=null &&
            Math.Abs(courtNation.Treasury+hearing.Fee-cash)<.001 && Math.Abs(witness.Wealth-wealth-hearing.Fee)<.001,
            "Hearing payment or repeat");
        Need(inquiry.NationalBulletins().Any(b=>b.Route==BulletinRoute.Programme && b.Target==5),
            "Hearing disappeared from notices");
        Next(inquiry);
        var resumed=Load(rules,inquiry.Save());
        Need(resumed.State.Nations[0].Seat.Hearing is {Checked:1},"Lost the first day");
        Next(resumed,2);
        var repaired=resumed.State.Nations[0].Seat;
        Need(repaired.Hearing is {Route:HearingRoute.Repaired,Met:>=2} && repaired.Programme==null &&
             !resumed.PublicHearings(0,42).Any(),"Failed to resolve appeal or duplicate reward");
        var denied=Load(rules,pending);
        Need(denied.OpenHearing(0,hearing)==null,"Rejection fixture");
        var applicant=denied.State.Nations[0];
        for(int day=0;day<3;day++)
        {
            denied.State.Tick+=(long)(rules.TickRate*rules.SecondsPerDay);
            applicant.Seat.Reviewed=denied.Day;
            applicant.MealCoverage=day==1?1:.7f;
            denied.HearingDay(applicant);
            denied.HearingDay(applicant);
        }
        Need(applicant.Seat.Hearing is {Route:HearingRoute.Rejected,Met:1,Checked:3},"Failed evidence");
        Need(applicant.Ministry.Current?.Outcomes is {Hearings:1,Upheld:0,Broken:1} &&
            resumed.State.Nations[0].Ministry.Current?.Outcomes is {Hearings:1,Upheld:1,Broken:1},
            "A duplicate hearing or appeal erased the original programme result.");
        courtNation.Seat.Hearing!.Met=3;
        bool malformed=false;
        try{Load(rules,inquiry.Save());}catch(InvalidDataException){malformed=true;}
        Need(malformed,"Corrupt witness result");
        Console.WriteLine("100 pairs of hearing routes, payment, refusal, expiry, verdicts, reload and malformed evidence passed.");

        var stale=docket.PlayerPledge(0,11)!.Order;
        proposer.Seat.Statutes[12]=0;
        Need(docket.SponsorProgramme(0,stale)!=null && proposer.Seat.Statutes.ContainsKey(12),"Stale vote removed a different act.");
        proposer.Seat.Statutes.Clear();
        var delegateId=proposer.Leader!.Citizen;
        var citizen=docket.State.Citizens[delegateId];
        proposer.Ministry.Cabinet[Portfolio.Finance]=new(delegateId,1,70,70,0,0);
        proposer.Seat.Project=new(){Active=true,Ready=true,Number=1,Host=docket.State.Buildings.Values.First(b=>b.Nation==0 && b.Kind==BuildingKind.TownHall).Id};
        proposer.Seat.Factions[0]=new("Workers",1,PoliticalInterest.Labour,PoliticalInterest.Property,delegateId,23,"Pay",3,2,70,0);
        proposer.Seat.Census.Hungry=1;proposer.Seat.Census.Speaker[0]=delegateId;citizen.Hunger=25;
        var town=docket.State.Settlements.Values.First(t=>t.Nation==0);
        town.Capital=false;town.Governor=proposer.Leader;
        var options=docket.PublicOffers(0,false).ToList();
        foreach(var origin in new[]{PublicSponsor.Cabinet,PublicSponsor.Citizen,PublicSponsor.Region,
            PublicSponsor.Faction,PublicSponsor.Leader,PublicSponsor.Institution})
            Need(options.Any(o=>o.Order.Source==origin && o.Order.Sponsor>0),$"Missing proposer {origin}");
        var minister=options.First(o=>o.Order.Source==PublicSponsor.Cabinet);
        proposer.Ministry.Cabinet.Clear();
        Need(docket.SponsorProgramme(0,minister.Order)!=null,"Former minister moved a bill.");
        Console.WriteLine("100 player pledges, six sponsor sources, minister removal and replacement guards passed.");

        // The same government can take an ordinary vote without making a promise.
        var sim=RuralStart(rules,193);var person=sim.State.Nations[0];Mandate(person);
        var firstBill=sim.PublicOffers(0,false).First();
        int act=firstBill.Order.Bill;
        Need(firstBill.Vote!.Support==Math.Min(100,sim.PredictAct(0,act).Support+3),"Incorrect public backing");
        string saved=sim.Save();
        Need(sim.SponsorProgramme(0,firstBill.Order with{Sponsor=int.MaxValue})!=null && saved==sim.Save(),"Stale proposal mutated state");
        var plain=Load(rules,saved);
        Need(plain.RatifyAct(0,act,false)==null && plain.State.Nations[0].Seat.Programme==null,"Ordinary law opened a pledge");
        Need(sim.SponsorProgramme(0,firstBill.Order)==null && person.Seat.Statutes.ContainsKey(act) &&
             person.Treasury==200-firstBill.Gold && person.Seat.Legislated==sim.Day,"Sponsored vote");
        Need(sim.NationalBulletins().Any(x=>x.Route==BulletinRoute.Programme && x.Target==5),"Review alert missing");
        Next(sim);Mandate(person);
        Need(sim.RatifyAct(0,act,true)==null && person.Seat.Programme==null && person.Seat.NextProgramme>sim.Day,"Repeal left a pledge");
        var broken=Load(rules,saved);
        Need(broken.SponsorProgramme(0,firstBill.Order)==null,"Broken fixture");
        broken.State.Nations[0].Seat.Programme!.Passed=5;
        bool rejected=false;
        try{Load(rules,broken.Save());}catch(InvalidDataException){rejected=true;}
        Need(rejected,"Corrupt progress accepted");

        var free=RuralStart(rules,441);var country=free.State.Nations[0];Mandate(country);
        var food=free.PublicOffers(0,false).First();
        Need(free.SponsorProgramme(0,food.Order)==null,"Meal sponsorship");
        Next(free,4);
        Need(country.Seat.Programme is {Earned:true},"Eligible meals did not count");
        var policy=free.Policy(0);
        float earned=policy.Adjustment(food.Effect);
        Next(free,6);
        Need(country.Seat.Programme==null && Math.Abs(earned-policy.Adjustment(food.Effect)-PublicProgramme.Bonus(food.Effect))<.0001,"Benefit did not expire");
        Need(!free.NationalBulletins().Any(x=>x.Route==BulletinRoute.Programme),"Stale bulletin");
        Console.WriteLine("Ordinary votes, sponsor identity, account, bulletin, repeal, reload validation and six-day expiry passed.");
    }
}
