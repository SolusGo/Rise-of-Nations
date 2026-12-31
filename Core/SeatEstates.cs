using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private bool EligibleTenant(Nation n,Citizen c)
    {
        if(c.Id==n.Leader?.Citizen||!CanServe(c,n.Id)||!MandateCivilian(c)||c.Migration!=null)return false;
        for(int i=1;i<=n.Seat.Read("settled");i++)
            if(CrownCitizen(n,n.Seat.Read("tenant"+i)) is {} tenant&&CommonHouse(c,tenant))return false;
        return true;
    }
    private Citizen? EstateApplicant(Nation n)=>Trials(n).Where(c=>EligibleTenant(n,c))
        .OrderByDescending(c=>c.Refuge!=null).ThenBy(c=>c.Home!=0).ThenBy(c=>c.Wealth).ThenBy(c=>c.Id).FirstOrDefault();

    private void RecordTenant(Nation n,Citizen c)
    {
        var s=n.Seat;s.Add("settled",1);s.Set("tenant"+s.Read("settled"),c.Id);
    }

    private void EstateDay(Nation n)
    {
        var s=n.Seat;
        for(int i=1;i<=s.Read("settled");i++)
        {
            int owner=s.Read("tenant"+i),site=s.Read("deed"+i);
            if(owner==0)continue; // Tenancies before household records were introduced.
            var c=CrownCitizen(n,owner);
            if(c==null)
            {
                var heir=Trials(n).FirstOrDefault(x=>x.Parent==owner&&EligibleTenant(n,x));
                if(heir!=null)
                {
                    s.Set("tenant"+i,heir.Id);s.Set("deed"+i,0);
                    Minute(n,"Inherited tenancy",heir.PersonalName+" inherited the estate application.");
                    continue;
                }
                int last=s.Read("settled");
                s.Set("tenant"+i,s.Read("tenant"+last));s.Set("deed"+i,s.Read("deed"+last));
                s.Accounts.Remove("tenant"+last);s.Accounts.Remove("deed"+last);s.Add("settled",-1);
                s.Add("displaced",2);i--;
                Minute(n,"Unclaimed estate","A tenancy opened for another household.",-2);
            }
            else if(site>0&&(c.Home!=site||InstitutionSite(n,site)==null))
            {
                s.Set("deed"+i,0);
                if(c.Home==0){s.Add("displaced",3);Minute(n,"Displaced tenant",c.PersonalName+" needs another home.",-2);}
            }
        }
    }
    private void EstateBoard(Nation n,SeatBoard b,Citizen? pending,int stage)
    {
        var s=n.Seat;
        for(int i=1;i<=s.Read("settled");i++)
        {
            int slot=i;
            var tenant=Competitor(n,s.Read("tenant"+i));
            if(tenant==null||s.Read("deed"+i)>0)continue;
            var house=InstitutionSite(n,tenant.Home);
            int materials=5-stage;
            bool lodged=house is {Kind:BuildingKind.House};
            if(!lodged&&tenant.Home==0&&MandateCivilian(tenant)&&tenant.Migration==null)
                house=State.Buildings.Values.Where(p=>p.Nation==n.Id&&p.Kind==BuildingKind.House&&
                    InstitutionSite(n,p.Id)!=null&&Residents(p.Id)<Capacity(p))
                    .OrderBy(p=>p.Position.DistanceTo(tenant.Position)).ThenBy(p=>p.Id)
                    .FirstOrDefault(p=>CanCommute(n.Id,tenant.Position,p));
            string? block=house is not {Kind:BuildingKind.House}?"Needs an existing home in a house or an unhoused tenant with a reachable vacant bed.":
                !CanPayNearby(n.Id,new(){[R.Wood]=materials},house.Position)?$"Deliver {materials} wood near the property.":null;
            b.Offer("deed-"+tenant.Id,(lodged?"Confirm the home of ":"House ")+tenant.PersonalName,
                $"Property #{house?.Id??0} · {materials} local wood. "+(lodged?"Confirm the current address.":"Move the applicant into one spare bed.")+
                " Receive 5 trust and clear two displacement.",2,block,lodged?4:14,()=>{
                    SpendNear(n.Id,R.Wood,materials,house!.Position);
                    if(!lodged)ChangeResidence(tenant,house);
                    s.Set("deed"+slot,house.Id);s.Set("displaced",Math.Max(0,s.Read("displaced")-2));
                    s.Trust=Math.Min(100,s.Trust+5);RoyalMood(tenant,5);
                    RoyalHonour(n,tenant,$"Registered a restored home at property #{house.Id}.");
                    return $"{tenant.PersonalName} holds the keys to house #{house.Id}.";
                });
        }
        if(pending!=null&&!EligibleTenant(n,pending))b.Warn("The applicant cannot take this tenancy. Reopen applications.");
    }

    private void JudgeProtector(Nation n)
    {
        var s=n.Seat;
        var district=MissionStop(n,s.Read("district"));var warden=Noble(n,s.Read("warden"));
        int form=s.Read("mandate");
        var speaker=Noble(n,s.Read("pledgedBy"));
        bool consent=form!=1||speaker!=null&&HomeTown(speaker.Home)==district?.Id&&speaker.Happiness>=50;
        bool guard=form!=2||speaker is {Unit:not null,Health:>35,Fatigue:<85}&&district!=null&&
            speaker.Position.DistanceTo(district.Center)<=s.Read("watchRadius");
        s.Set("inspection",0);s.Set("mandate",0);s.Set("pledgedBy",0);
        if(district==null||warden==null||district.Loyalty<(form==1?40:50)||!consent||!guard)
        {
            s.Set("rejected",1);RoyalMood(warden,-4);
            Minute(n,"Commission rejected",!consent?"The local sponsor withdrew consent.":!guard?"The pledged guard missed inspection.":
                "The district or protector could not ratify the report.",-5);
            return;
        }
        s.Add("inspections",1);MandateLoyalty(district,form==1?12:7);RoyalMood(warden,3);
        if(form==1){s.Add("autonomies",1);RoyalMood(speaker,4);}
        if(form==2)
        {
            s.Add("marches",1);MandateLoyalty(district,-4);speaker!.Experience+=1;
            RoyalHonour(n,speaker,"Held the district for the protector's review.");
        }
        RoyalHonour(n,warden,"Confirmed the royal commission in "+district.Name+".");
        Minute(n,"Commission ratified",district.Name+" welcomed the protector.",4);
    }
    private void ProtectorBoard(Nation n,SeatBoard b,Settlement? t,Citizen? warden,int stage)
    {
        var s=n.Seat;
        int due=s.Read("inspection"),radius=12+stage*2;
        if(t==null||warden==null||due==0||s.Read("mandate")>0)return;
        var local=DistrictDelegates(n,t,24).Where(c=>c.Id!=warden.Id&&c.Id!=n.Leader?.Citizen&&
            MandateCivilian(c)&&c.Happiness>=50).OrderByDescending(c=>c.Happiness).ThenBy(c=>c.Id).FirstOrDefault();
        var guard=Trials(n).FirstOrDefault(c=>c.Unit!=null&&c.Id!=warden.Id&&c.Id!=n.Leader?.Citizen&&
            c.Health>35&&c.Fatigue<85&&c.Position.DistanceTo(t.Center)<=radius);
        b.Offer("localSeal","Invite a resident to countersign",
            $"{local?.PersonalName??"Local sponsor"} must stay in {t.Name} with 50 happiness through day {due}. Inspection needs 40 loyalty instead of 50 and gives 12 loyalty. Lose 3 authority.",
            1,local==null?"Needs a consenting local civilian outside the protector's office.":null,t.Loyalty<50&&t.Loyalty>=40?11:0,()=>{
                s.Set("mandate",1);s.Set("pledgedBy",local!.Id);s.Legitimacy=Math.Max(0,s.Legitimacy-3);
                return $"{local.PersonalName} countersigned the autonomy charter.";
            });
        b.Offer("watchSeal","Request a garrison review",
            $"Keep {guard?.PersonalName??"a guard"} within {radius} tiles of {t.Name} at inspection on day {due}. Gain one march, 3 net loyalty and one experience. No movement order is issued.",
            4,guard==null||s.Read("marches")>=4?"Needs a fit guard in the delegation at the district and an open march.":null,
            t.Loyalty>=55&&s.Read("marches")<2?10:0,()=>{
                s.Set("mandate",2);s.Set("pledgedBy",guard!.Id);s.Set("watchRadius",radius);
                return $"{guard.PersonalName} will stand inspection on day {due}.";
            });
    }

    private void ChapterBoard(Nation n,SeatBoard b,Settlement? chapter,Citizen? prior,int stage)
    {
        var s=n.Seat;
        if(chapter==null||prior==null||s.Read("vow")==0||s.Read("breach")!=0)return;
        bool shield=s.Read("vow")==1;
        int radius=10+stage*3;
        var local=Trials(n).Where(c=>c.Id!=prior.Id&&c.Position.DistanceTo(chapter.Center)<=radius&&
            c.Id!=n.Leader?.Citizen&&c.Fatigue<90&&c.Health>30);
        var person=shield?local.Where(c=>c.Unit!=null).MinBy(c=>c.Experience):
            local.Where(c=>MandateCivilian(c)&&c.Fatigue>=15).MaxBy(c=>c.Fatigue);
        R good=shield?R.Wood:R.Food;
        bool ready=CanPayNearby(n.Id,new(){[good]=3},chapter.Center);
        b.Offer(shield?"watch":"care",shield?"Train a chapter guard":"Treat a tired neighbour",
            $"{person?.PersonalName??"A volunteer"} within {radius} tiles of {chapter.Name}. Use 3 local {good} for "+
            (shield?"2 experience and 5 fatigue.":"up to 15 fatigue relief and 3 happiness.")+" This fulfils the territorial duty.",
            2,s.Read("witnessed")!=0?"Only one witnessed service per oath.":
              shield&&n.Tax>.2f?"Lower the tax rate to keep the Shield oath.":
              person==null||!ready?"Needs local supplies and an eligible delegate near the chapter.":null,18,()=>{
                SpendNear(n.Id,good,3,chapter.Center);
                if(shield){person!.Experience+=2;person.Fatigue+=5;}
                else{person!.Fatigue=Math.Max(0,person.Fatigue-15);RoyalMood(person,3);}
                s.Add("services",1);s.Set("served",1);s.Set("witnessed",1);s.Set("duty",Day+4+stage);
                s.Add(shield?"trained":"cared",1);MandateLoyalty(chapter,4);
                RoyalHonour(n,prior,$"Served {person.PersonalName} at {chapter.Name}.");
                return $"{person.PersonalName} witnessed the oath of {prior.PersonalName}.";
            });
        if(s.Read("trained")>0&&s.Read("cared")>0&&s.Read("concord")==0)
            b.Offer("concord","Join the two chapters","Lose 5 authority. Both orders now provide 6% each while the current vow is in good standing.",4,
                s.Read("served")==0?"Fulfil the current duty first.":null,11,()=>{
                    s.Set("concord",1);s.Legitimacy=Math.Max(0,s.Legitimacy-5);
                    return "The watch and the hospice share a chapter.";
                });
    }
}
