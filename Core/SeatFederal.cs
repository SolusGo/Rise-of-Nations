namespace Sovereign.Core;

public sealed partial class Simulation
{
    // An offer does not take control of the citizen. Recheck the same person
    // and the same depot on acceptance, including manual orders and succession.
    private bool FederalVolunteer(Nation n,Citizen c,Settlement district,int heir) =>
        CanServe(c,n.Id)&&MandateCivilian(c)&&c.Id!=heir&&c.Id!=n.Leader?.Citizen&&
        c.Workplace==0&&c.WorkOrder==WorkerOrder.Automatic&&c.Court==null&&c.PendingTasks is not {Count:>0}&&
        c.Freight==null&&c.Resupply==null&&c.Supply==null&&c.Migration==null&&c.RescuedFrom==0&&
        c.IslandCamp==0&&c.Cargo==0&&c.Age<Rules.RetirementAge&&c.Fatigue<=65&&c.Hunger<25&&
        c.Happiness>=48&&c.Health>55&&c.ReenlistAfter<=Day&&c.StrikeUntilDay<=Day&&
        HomeTown(c.Home)==district.Id&&!ReturningForRest(n,c);

    private IEnumerable<Citizen> DistrictDelegates(Nation n,Settlement town,int radius)
    {
        return _people.Around(town.Center,radius).Where(c=>CanServe(c,n.Id)&&c.Embarked==0&&
            c.Position.DistanceTo(town.Center)<=radius&&HomeTown(c.Home)==town.Id);
    }

    private static void EndFederalOffer(SeatState s)
    {
        foreach(string key in new[]{"banner","bannerTown","bannerSite","bannerDue","bannerTerm","bannerFee","bannerBreach"})
            s.Accounts.Remove(key);
        s.Orders?.Queue.RemoveAll(q=>q.Id is "federalService" or "reconfirm" or "releasePledge" or "peaceGrant");
    }

    private void FederalDay(Nation n)
    {
        var s=n.Seat;
        if(s.Read("banner")>0&&s.Read("bannerBreach")==0)
        {
            var district=MissionStop(n,s.Read("bannerTown"));
            if(Day>s.Read("bannerDue")||district==null||Noble(n,s.Read("banner"))==null||
                InstitutionSite(n,s.Read("bannerSite")) is not {Kind:BuildingKind.Barracks})
            {
                if(district!=null)MandateLoyalty(district,-6);
                s.Set("bannerBreach",1);
                Minute(n,"Disputed muster","The regional crown withdrew its pledge. Negotiate compensation or concede the claim.",-5);
            }
        }
        if(s.Read("cadet")==0)return;
        var recruit=CrownCitizen(n,s.Read("cadet"));
        if(recruit?.Unit==UnitKind.Militia)
        {
            s.Add("companiesRaised",1);
            RoyalHonour(n,recruit,"Completed federal service training.");
            Minute(n,"Regional contingent",$"{recruit.PersonalName} joined the common army.",3);
        }
        else if(recruit is {Reserved:true}&&State.Buildings.GetValueOrDefault(s.Read("camp")) is {} post&&
            post.Nation==n.Id&&post.Queue.Any(q=>q.Citizen==recruit.Id&&q.Kind==UnitKind.Militia))return;
        else Minute(n,"Training interrupted","A withdrawn recruit earns no service credit.",-2);
        s.Set("cadet",0);s.Set("camp",0);
    }

    private void FederalBoard(Nation n,SeatBoard b,Settlement[] regions,int stage)
    {
        var s=n.Seat;
        int V(string k)=>s.Read(k);
        bool crisis=V("bannerBreach")!=0;
        if(crisis)b.Warn("The crown broke its recruitment agreement. Pay a peace grant or release the pledge.");
        if(V("banner")==0)
        {
            if(V("cadet")>0||regions.Length==0)return;
            var posts=State.Buildings.Values.Where(p=>p.Kind==BuildingKind.Barracks&&p.Nation==n.Id&&
                p.Complete&&p.Health>0&&regions.Any(t=>t.Id==p.Settlement)).OrderBy(p=>p.Id).ToArray();
            if(posts.Length==0)return;
            int heir=PresumptiveHeir(n.Id)?.Id??0;
            foreach(var t in regions)
            {
                var yard=posts.Where(p=>p.Settlement==t.Id).OrderByDescending(p=>Workers(p.Id)>0)
                    .ThenBy(p=>p.Queue.Count).FirstOrDefault();
                if(yard==null)continue;
                var candidate=DistrictDelegates(n,t,24).Where(c=>FederalVolunteer(n,c,t,heir))
                    .OrderByDescending(c=>c.ServiceDays).ThenBy(c=>c.Id).FirstOrDefault();
                bool ready=candidate!=null&&t.Loyalty>=50&&V("arrears")<3&&V("levies")>0&&Workers(yard.Id)>0;
                int fee=2+stage;
                bool need=ready&&n.MealCoverage>=.98f&&n.MissedPay is not {Count:>0}&&n.Treasury>=s.Reserve+fee+12&&
                    n.Amount(Resource.Food)>=30&&n.Amount(Resource.Wood)>=12&&
                    State.Wars.Values.Any(w=>w.Ended==null&&(w.Attackers.Contains(n.Id)||w.Defenders.Contains(n.Id)));
                b.Offer("pledge-"+t.Id,"Seek troops from "+t.Name,
                    $"{candidate?.PersonalName??"An idle resident"} · Barracks #{yard.Id}. Reserve one training share for {4+stage} days. Signing pays {fee} personal gold on enlistment. A missed call costs 6 loyalty and 5 trust.",
                    0,ready?null:"Requires a staffed barracks, a fit local volunteer, a share, 50 loyalty and fewer than three grant claims.",need?12:0,()=>{
                        s.Add("levies",-1);s.Set("banner",candidate!.Id);s.Set("bannerTown",t.Id);s.Set("bannerSite",yard.Id);
                        s.Set("bannerDue",Day+4+stage);s.Set("bannerTerm",n.Leader!.Sequence);s.Set("bannerFee",fee);
                        return $"{t.Name} pledged {candidate.PersonalName} for service by day {V("bannerDue")}.";
                    });
            }
            return;
        }
        var district=MissionStop(n,V("bannerTown"));
        var volunteer=Noble(n,V("banner"));
        int site=V("bannerSite"),deadline=V("bannerDue"),stipend=V("bannerFee");
        bool inherited=V("bannerTerm")!=n.Leader?.Sequence;
        string? block=crisis||Day>deadline?"Resolve the disputed muster.":inherited?"Confirm the inherited pledge.":
            V("arrears")>=3?"Pay outstanding regional grants.":district==null||district.Loyalty<45?"The original district needs 45 loyalty.":
            InstitutionSite(n,site) is not {Kind:BuildingKind.Barracks} depot||depot.Settlement!=district.Id?"The pledged barracks is unavailable.":
            volunteer==null||!FederalVolunteer(n,volunteer,district,PresumptiveHeir(n.Id)?.Id??0)?"The volunteer is unavailable or protected by succession.":
            QueueRecruit(n.Id,site,UnitKind.Militia,0,true,volunteer.Id,true);
        string cost=string.Join(", ",Rules.Units[UnitKind.Militia].Cost.Select(p=>$"{p.Value} {p.Key}"));
        b.Offer("federalService","Enlist the regional volunteer",
            $"{volunteer?.PersonalName??"Volunteer"} · {district?.Name??"lost region"} · day {deadline}. Pay {stipend} personal gold. Barracks #{site} consumes {cost}. Adds one grant claim.",
            stipend,block,25,()=>{
                // The validated preview and the real queue execute on one board.
                if(QueueRecruit(n.Id,site,UnitKind.Militia,0,true,volunteer!.Id) is {} error)throw new InvalidOperationException(error);
                volunteer.Wealth+=stipend;s.Add("arrears",1);s.Set("cadet",volunteer.Id);s.Set("camp",site);
                EndFederalOffer(s);
                return $"{volunteer.PersonalName} entered training at {district!.Name}. The army retains the order even after a change of charter.";
            });
        if(inherited&&!crisis)
            b.Offer("reconfirm","Countersign the inherited call",$"Keep day {deadline} for {district?.Name}. Lose two authority.",
                0,Day>=deadline?"No time remains for training approval.":null,23,()=>{
                    s.Set("bannerTerm",n.Leader!.Sequence);s.Legitimacy=Math.Max(0,s.Legitimacy-2);
                    return "The new sovereign accepted the previous ruler's terms.";
                });
        if(crisis)b.Offer("peaceGrant","Pay a regional peace grant","Restore six regional loyalty and three trust. Release the volunteer.",5,
            district==null?"District lost. Release the pledge instead.":null,26,()=>{
                MandateLoyalty(district!,6);EndFederalOffer(s);s.Trust=Math.Min(100,s.Trust+3);
                return $"{district!.Name} accepted the peace grant.";
            });
        b.Offer("releasePledge","Release the regional pledge",$"Give up the reserved share and lose four authority. Agreement ends on day {deadline}.",
            0,null,crisis||Day>=deadline&&block!=null?15:0,()=>{
                EndFederalOffer(s);s.Legitimacy=Math.Max(0,s.Legitimacy-4);return "The regional crown released its volunteer.";
            });
    }
}
