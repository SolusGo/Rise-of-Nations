namespace Sovereign.Core;

public sealed partial class Simulation
{
    private string? Inspire(int nation,string source,float fraction,params string[] choices)
    {
        var k=Studies(nation);var r=State.Nations[nation].Research;
        if(k.Milestones.Contains(source))return null;
        foreach(var id in choices)
        {
            if(r.Completed.Contains(id)||r.Funded.Contains(id)||AgeBook.Current.ById[id].Age>State.World.Ages!.Ceiling||
                k.Insights.ContainsKey(id)||!Eligible(nation,AgeBook.Current.ById[id]))continue;
            k.Milestones.Add(source);
            var rule=Rules.Technologies[id];
            k.Insights[id]=Math.Min(rule.Work*.25f,fraction*rule.Work);
            k.Sources[id]=source+" · day "+Day;
            Tell(nation,$"{source} inspired {rule.Name}. {k.Insights[id]:0.#} work held until funded.");
            return id;
        }
        return null;
    }
    private void ExchangeLead(int nation,int partner,string kind,float fraction,ResearchField? subject=null)
    {
        if(State.World.Ages?.Diffusion!=true||!HasDiplomacy||!ValidParties(nation,partner)||
            !KnowsNation(nation,partner)||kind!="Intelligence"&&MayFight(nation,partner))return;
        var n=State.Nations[nation];var k=Studies(nation);var donor=State.Nations[partner];
        var pair=kind+"-"+partner;
        if(k.Contacts.GetValueOrDefault(pair)>Day||kind!="Intelligence"&&TradeRestricted(nation,partner))return;
        var idea=donor.Research.Completed.Where(x=>!n.Research.Completed.Contains(x)&&!n.Research.Funded.Contains(x)&&
            !k.Insights.ContainsKey(x)).Select(x=>AgeBook.Current.ById[x])
            .Where(d=>d.Common&&d.Age<=Math.Min(k.Age+1,State.World.Ages!.Ceiling)&&(subject==null||d.Field==subject))
            .OrderByDescending(d=>n.Research.Queue.Contains(d.Id)).ThenBy(d=>d.Age).ThenBy(d=>d.Id,StringComparer.Ordinal).FirstOrDefault();
        if(idea==null)return;
        k.Contacts[pair]=Day+18;
        Inspire(nation,$"{kind} · {donor.Name} · {idea.Id}",Math.Min(.25f,fraction+.02f*Math.Max(0,CurrentAge(partner)-k.Age)),idea.Id);
    }
    public string? AcademicReview(int id)
    {
        var n=State.Nations[id];var k=Studies(id);
        if(k.LastReviewDay!=0&&Day-k.LastReviewDay<24)return "Allow 24 days between reviews.";
        if(n.Amount(Resource.Gold)<6)return "The review requires 6 gold.";
        var pair=ReviewRoster(id).Where(c=>c.Nation==id&&c.CareerStudy is { Work:>10 }&&StaffedTier(c)>0)
            .OrderByDescending(c=>c.CareerStudy!.Work).ThenBy(c=>c.Id).Take(2).ToArray();
        if(pair.Length!=2)return "Two working scholars with over ten work each must attend.";
        n.Spend(Resource.Gold,6);
        foreach(var c in pair){c.Activity=Activity.Resting;c.NextAction=Time+Rules.SecondsPerDay*.33f;}
        k.ReviewUntil=Day+(HasService(n,"peer-review")?12:6);k.LastReviewDay=Day;
        var lead=pair.OrderByDescending(c=>Creativity(c.Id)+c.CareerStudy!.Work*.05f).First();
        var challenger=pair.First(c=>c!=lead);
        lead.CareerStudy!.Rival=challenger.Id;
        challenger.CareerStudy!.Rival=lead.Id;
        lead.CareerStudy.ReviewWins++;
        if(k.Chronicle.Count(e=>e.Id=="review")>=32)k.Chronicle.RemoveAt(k.Chronicle.FindIndex(e=>e.Id=="review"));
        k.Chronicle.Add(new(){Id="review",Day=Day,Era=k.Age,Name=lead.PersonalName,Lead=lead.Id,Site=lead.Workplace,
            Source="Won a review against "+challenger.PersonalName});
        Tell(id,$"{lead.PersonalName} won the review against {challenger.PersonalName}. Study accelerated until day {k.ReviewUntil}.");
        return null;
    }
    public string? OfferScholarPost(int host,int person,bool visiting=false)
    {
        if(!HasAges||!HasDiplomacy||!State.Citizens.TryGetValue(person,out var c)||c.CareerStudy is not {} career||
            !ValidParties(host,c.Nation)||!KnowsNation(host,c.Nation)||!CanSeeCitizen(host,c)||!c.Adult)
            return "No known visiting scholar available.";
        var origin=c.Nation;
        var n=State.Nations[host];
        if(visiting&&!HasService(n,"visiting-fellows"))return "Visiting fellows requires an active science institution.";
        if(!State.Nations[origin].Computer&&career.OfferedUntil<Day)
            return "A foreign post requires the sending nation's consent.";
        if(TradeRestricted(host,origin)||!ShelterOpen(origin,host))return "Allow civilian passage through a military access agreement in peacetime.";
        if(!FreeToRelocate(c)||career.HigherPay||career.FellowshipUntil>Day||c.Household==0||
            State.Buildings.GetValueOrDefault(c.Workplace)?.BlockAutomaticCrew==true)return "The scholar has a protected post or cannot leave.";
        if(c.Happiness>=85||Population(origin)<=5||Studies(origin).Lead==person&&ResearchStaff(origin,1)<2)
            return "Declined to leave home or abandon the only teaching post.";
        // Fellows may still be abroad. Count all live bookings once, not
        // once for each campus with an apparent vacancy.
        Dictionary<int,int>? bookings = null;
        int Booked(int site)
        {
            if (bookings == null)
            {
                bookings = [];
                foreach (var resident in State.Citizens.Values)
                    if (resident.CareerStudy is {} study && study.FellowshipUntil > Day)
                        bookings[study.ContractSite] = bookings.GetValueOrDefault(study.ContractSite) + 1;
            }
            return bookings.GetValueOrDefault(site);
        }
        var post=ReviewSites(host).Where(b=>b.Nation==host&&b.Complete&&b.Health>0&&
            !b.BlockAutomaticCrew&&TeachingTier(b)>0&&StaffingLimit(b)>Workers(b.Id)+Booked(b.Id))
            .OrderByDescending(TeachingTier).ThenBy(b=>b.Id).FirstOrDefault();
        if(n.Amount(Resource.Gold)<18||post==null)return "Provide a vacant teaching post and 18 gold.";
        if(FoodDays(host,Math.Max(1,Population(host)))<4)return "Keep four days of food at the destination.";
        var family=ReviewRoster(origin).Where(p=>p.Nation==origin&&p.Household==c.Household&&p.Health>0).ToArray();
        if(family.Length==0||family.Any(p=>!FreeToRelocate(p)||p.Rations>.001f||
            p.CareerStudy is {HigherPay:true}||p.CareerStudy?.FellowshipUntil>Day||
            State.Buildings.GetValueOrDefault(p.Workplace)?.BlockAutomaticCrew==true))return "The household cannot travel together.";
        var reserved=ReservedBedsByHome();
        foreach(var home in ReviewSites(host).Where(b=>b.Nation==host&&b.Complete&&b.Health>0&&
            SettlementOf(b)?.OccupyingNation==null&&Capacity(b)-Residents(b.Id)-reserved.GetValueOrDefault(b.Id)>=family.Length)
            .OrderBy(b=>b.Position.DistanceTo(post.Position)).ThenBy(b=>b.Id))
        {
            if(FamilyRoute(origin,family,home,[],true,out _,out float meals) is not {} plan)continue;
            if(!HasLocalInventories)meals=family.Length*RationCapacity;
            if(!CanPayNearby(origin,new(){{Resource.Food,meals}},family[0].Position))return "Supply the travellers with provisions.";
            if(!HasLocalInventories)
            {
                // National stores already feed travelling residents at each daily review.
                State.Nations[origin].Spend(Resource.Food,meals);
                meals=0;
            }
            n.Spend(Resource.Gold,18);
            career.VisitEnd=visiting?-1:0;
            career.FellowshipUntil=Day+24;career.ContractSite=post.Id;career.HostCode=host+1;career.OfferedUntil=0;
            StartJourney(origin,plan,meals);
            foreach(var member in family)member.Migration!.FacultyHousehold=true;
            Tell(host,$"{c.PersonalName} accepted a post at {DesignName(post)}. {family.Length} travelling.");
            Tell(origin,$"{c.PersonalName} is moving to {n.Name} for a funded post.");
            return null;
        }
        return "Provide a safe route and enough beds for the whole household. Overseas journeys need a crewed transport.";
    }
    private void ArrivingResearcher(Citizen person)
    {
        if(person.CareerStudy is not {ContractSite:>0} contract||contract.HostCode!=person.Nation+1)return;
        if(contract.VisitEnd==-1)
        {
            Studies(person.Nation).Visits++;
            contract.VisitEnd=Day+12;
            contract.FellowshipUntil=contract.VisitEnd;
        }
        int post=contract.ContractSite;
        contract.ContractSite=0;contract.HostCode=0;
        bool open=State.Buildings.TryGetValue(post,out var b)&&b.Nation==person.Nation&&b.Complete&&
            b.Health>0&&!b.BlockAutomaticCrew&&TeachingTier(b)>0&&StaffingLimit(b)>Workers(post);
        if(open&&person.Unit==null&&person.Workplace==0)
        {
            Assign(person,b!);
            Record(HistoricalEventKind.Employment,person.Nation,person.Id,person.PersonalName,person.Position,"Joined the faculty at "+DesignName(b!),post);
            Tell(person.Nation,$"{person.PersonalName} joined {DesignName(b!)}.");
        }
        else Tell(person.Nation,$"{person.PersonalName} arrived. The original post is no longer available.");
    }

    private void ReviewLearning(Nation n)
    {
        var k=n.Knowledge!;
        if(k.Visits>0)
        {
            k.Visits=0;
            foreach(var c in ReviewRoster(n.Id).Where(c=>c.Nation==n.Id&&c.CareerStudy is {VisitEnd:>0}))
            {
                var job=c.CareerStudy!;
                if(job.VisitEnd>Day){k.Visits++;continue;}
                job.VisitEnd=0;
                if(c.Workplace!=0&&State.Buildings.GetValueOrDefault(c.Workplace) is {} campus&&TeachingTier(campus)>0)
                    Release(c);
                Tell(n.Id,$"{c.PersonalName} completed the visiting appointment and is free to choose a new post.");
            }
        }
        if(n.MealCoverage<.55f)k.Hungry=true;
        if(k.Hungry&&n.MealCoverage>.99f&&FoodDays(n.Id,Math.Max(1,Population(n.Id)))>=3)
        {
            k.Hungry=false;Inspire(n.Id,"Famine recovery",.2f,"pottery","village-silos","refrigeration","food-science");
        }
        if(Population(n.Id)>=1000)Inspire(n.Id,"A thousand residents",.2f,"urban-planning","high-rises","modular-housing");
        k.Peace=FightingWar(n.Id)?0:k.Peace+1;
        if(k.Peace==50*CampaignDate.DaysPerYear)Inspire(n.Id,"Fifty peaceful years",.2f,"public-forum","overseas-charters","intergenerational-trust");
        if(n.Computer&&Day%12==n.Id%12&&n.Amount(Resource.Gold)>85&&!n.Administration.Paused)
        {
            if(!FightingWar(n.Id)&&ResearchStaff(n.Id,1)>1)AcademicReview(n.Id);
            if(HasDiplomacy&&n.Research.Completed.Contains("public-libraries")&&n.Amount(Resource.Gold)>105)
                foreach(var visitor in State.Citizens.Values.Where(c=>c.Nation!=n.Id&&c.CareerStudy is {Work:>20}&&
                    c.Happiness<70&&CanSeeCitizen(n.Id,c)&&ShelterOpen(c.Nation,n.Id)).OrderByDescending(c=>c.CareerStudy!.Work).ThenBy(c=>c.Id).Take(3))
                    if(OfferScholarPost(n.Id,visitor.Id,HasService(n,"visiting-fellows"))==null)break;
            if(k.Age>=9&&k.Directions[2]==0)ChooseDirection(n.Id,2,n.Amount(Resource.Steel)>10?1:2);
            if(k.Age>=13&&k.Directions[3]==0)ChooseDirection(n.Id,3,ReviewSites(n.Id).Any(b=>b.Nation==n.Id&&b.Kind==BuildingKind.PowerStation)?1:2);
            if(k.Age>=2&&k.Directions[0]==0)ChooseDirection(n.Id,0,FoodDays(n.Id,Math.Max(1,Population(n.Id)))<4?1:2);
            if(k.Age>=5&&k.Directions[1]==0)ChooseDirection(n.Id,1,ResearchStaff(n.Id,1)>2?1:2);
        }
        if(!HasDiplomacy||State.World.Ages!.Diffusion==false||n.Research.Paused||Day%6!=n.Id%6)return;
        foreach(var t in TreatyCandidates.Where(t=>t.Kind==TreatyKind.ResearchPact&&t.Ended==null&&t.Expires>Day&&
                    (t.Proposer==n.Id||t.Receiver==n.Id)))
        {
            int other=t.Proposer==n.Id?t.Receiver:t.Proposer;
            if(!State.Nations[other].Research.Paused&&ResearchStaff(other,1)>0&&ResearchStaff(n.Id,1)>0)
                ExchangeLead(n.Id,other,"Published studies",.15f);
        }
    }
}
