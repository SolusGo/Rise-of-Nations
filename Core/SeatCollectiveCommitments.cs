using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private bool CollectiveBallot(Citizen c,int proposal)=>proposal==1
        ? c.Home==0||c.Hunger>0||Interest(c)==PoliticalInterest.Labour
        : c.Workplace>0||c.Home!=0||c.Wealth>10;

    private static bool CollectiveAid(Citizen? donor,Citizen? recipient)=>donor!=null&&recipient!=null&&
        CollectiveVolunteer(donor)&&donor.Happiness>=55&&donor.Wealth>=recipient.Wealth+2&&
        HouseholdAccount(donor)!=HouseholdAccount(recipient);

    private void CollectiveCommitments(Nation n,SeatBoard b,Citizen[] local,int grade)
    {
        var s=n.Seat;
        int R(string k)=>s.Read(k);
        int days=R("days"),pressure=R("pressure");
        switch(s.Number)
        {
            case 95:
            {
                var sponsor=CollectiveWorker(n,R("proposer"));
                if(sponsor==null||days!=0||R("seconder")!=0)break;
                var dissenter=local.Where(c=>CollectiveVolunteer(c)&&HouseholdAccount(c)!=HouseholdAccount(sponsor)&&
                    !CollectiveBallot(c,R("motion"))).MinBy(c=>c.Wealth);
                int votes=local.Count(c=>CollectiveBallot(c,R("motion")));
                b.Offer("amend","Negotiate a smaller investment",
                    $"Lower the quota by one to win {dissenter?.PersonalName??"a dissenter"}’s vote. Productivity falls to 6% for this target. A majority is still required.",1,
                    dissenter==null?"No willing opposition household.":null,votes*2<=local.Length&&(votes+1)*2>local.Length?97:0,()=>{
                        s.Add("quota",-1);s.Set("seconder",dissenter!.Id);
                        return dissenter.PersonalName+" seconded the amended proposal.";
                    });
                break;
            }
            case 96:
            {
                var start=CollectiveSite(n,R("origin"));var finish=CollectiveSite(n,R("destination"));
                if(start==null||finish==null||days==0)break;
                var witness=local.Where(c=>CollectiveVolunteer(c)&&c.Position.DistanceTo(start.Position)<=8+grade*2&&SameShore(c.Position,start.Position))
                    .MinBy(c=>c.Position.DistanceTo(start.Position));
                if(R("witness")>0)
                {
                    CollectiveDetail(b,$"{CollectiveWorker(n,R("witness"))?.PersonalName??"Missing witness"} must be within {6+grade} tiles of #{finish.Id} at dawn. Existing travel orders are unchanged.");
                    break;
                }
                b.Offer("inspectRoute","Commission a route inspection",
                    $"Pay {witness?.PersonalName??"a local worker"} two gold to inspect enterprise #{finish.Id} before the timetable expires. Arriving earns four trust and +5% hauling for the remaining timetable. Failure costs two trust. Direct travel separately.",2,
                    R("inspected")>0?"Timetable already checked.":witness==null?"A willing resident must visit the depot.":null,
                    witness!=null&&(witness.Workplace==finish.Id||witness.Position.DistanceTo(finish.Position)<=6+grade)?94:0,()=>{
                        witness!.Wealth+=Policy(n.Id).ActionGold("inspectRoute",2);
                        s.Set("witness",witness.Id);
                        return witness.PersonalName+" signed at the dispatch depot.";
                    });
                break;
            }
            case 97:
            {
                if(R("guarantee")==0)break;
                var applicant=local.Where(c=>CollectiveVolunteer(c)&&c.Home==0&&c.WorkOrder==WorkerOrder.Automatic&&
                    c.PendingTasks is not {Count:>0}&&!c.Moving&&c.Freight==null&&c.Cargo==0&&!c.PausedWorkQueue&&c.Supply==null)
                    .MinBy(c=>c.Wealth);
                var home=applicant==null?null:ReviewSites(n.Id).Where(x=>x.Nation==n.Id&&x.Kind==B.House&&SiteOpen(x)&&
                    !NeedsConstruction(x)&&Residents(x.Id)<Capacity(x)&&SameShore(applicant.Position,x.Position))
                    .MinBy(x=>x.Position.DistanceTo(applicant.Position));
                b.Offer("offerHome","Offer a vacant home",
                    $"Place {applicant?.PersonalName??"an unhoused resident"} at house #{home?.Id}. Keep the normal bed reservations and employment. This creates no additional housing.",1,
                    applicant==null?"No eligible unhoused civilian at rest.":home==null?"Complete a vacant house nearby.":
                    AssignWorkplace(n.Id,[applicant.Id],home.Id,preview:true,preserveQueue:true).Accepted==0?"The nearest bed is reserved or inaccessible.":null,
                    99,()=>{
                        if(AssignWorkplace(n.Id,[applicant!.Id],home!.Id,preserveQueue:true).Accepted==0)return "The placement failed.";
                        s.Add("placements",1);applicant.Happiness=Math.Min(100,applicant.Happiness+6);
                        return applicant.PersonalName+" accepted a home.";
                    });
                break;
            }
            case 98:
            {
                if(R("visits")>0)
                {
                    CollectiveDetail(b,$"{CollectiveWorker(n,R("helper"))?.PersonalName} is supporting {CollectiveWorker(n,R("patient"))?.PersonalName} · {R("visits")} visits left.");
                    break;
                }
                if(days<2)break;
                var patient=local.MinBy(c=>c.Health);
                var helper=patient==null?null:local.Where(c=>c!=patient&&CollectiveVolunteer(c)&&c.Health>=70&&
                    c.Position.DistanceTo(patient.Position)<=10+grade*4&&SameShore(patient.Position,c.Position)).MinBy(c=>c.Wealth);
                b.Offer("ward","Arrange two follow-up visits",
                    $"Pay {helper?.PersonalName??"a local helper"} three gold to support {patient?.PersonalName}. Each dawn nearby within {10+grade*4} tiles adds five health. Separation or hunger cancels care.",3,
                    patient==null||patient.Health>=100||patient.Hunger>=20?"Needs an injured resident with food.":helper==null?"No healthy volunteer nearby.":null,
                    patient?.Health<80?93:0,()=>{
                        s.Set("helper",helper!.Id);s.Set("patient",patient!.Id);s.Set("visits",2);
                        helper.Wealth+=Policy(n.Id).ActionGold("ward",3);
                        return helper.PersonalName+" accepted home care duty.";
                    });
                break;
            }
            case 99:
            {
                if(R("access")==0)break;
                int stock=6-R("automation");
                var user=local.Where(CollectiveVolunteer).OrderBy(c=>c.Workplace>0).ThenBy(c=>c.Wealth).FirstOrDefault();
                b.Offer("toolKit","Issue a household tool kit",
                    $"Use one actual tool at {user?.PersonalName??"a household"}’s location. Retain {stock-1} tools for public access. Raise happiness by eight and labour support by three.",0,
                    user==null?"A willing civilian is needed.":n.Amount(Resource.Tools)<stock||
                    !CanPayNearby(n.Id,new(){[Resource.Tools]=1},user.Position)?"Deliver a spare tool beyond the workshop minimum.":null,
                    user?.Happiness<60&&n.Amount(Resource.Tools)>=stock+2?95:0,()=>{
                        SpendNear(n.Id,Resource.Tools,1,user!.Position);s.Add("kits",1);CollectiveSide(s,PoliticalInterest.Labour,3);
                        user.Happiness=Math.Min(100,user.Happiness+8);return user.PersonalName+" collected household tools.";
                    });
                break;
            }
            case 100:
            {
                if(R("instalments")>0)
                {
                    CollectiveDetail(b,$"{CollectiveWorker(n,R("donor"))?.PersonalName} → {CollectiveWorker(n,R("needy"))?.PersonalName} · {R("instalments")} planned gifts.");
                    b.Offer("releaseAid","Release the donor","Cancel future contributions without collecting them.",0,null,pressure>=4?92:0,()=>{
                        s.Set("instalments",0);return "Both households left the agreement.";
                    });
                    break;
                }
                if(days<2)break;
                var recipient=local.MinBy(c=>c.Wealth);
                var donor=local.Where(c=>CollectiveAid(c,recipient)).MaxBy(c=>c.Wealth);
                int count=Math.Min(days,2+grade);
                b.Offer("pledgeAid","Arrange continuing household support",
                    $"{donor?.PersonalName??"A donor"} offers one personal gold to {recipient?.PersonalName} each dawn for up to {count} days. Only with renewed consent, a two-gold difference and no burnout.",0,
                    pressure>=4?"Rest volunteers first.":donor==null?"No willing household with a surplus.":null,
                    donor!=null&&donor.Wealth>=recipient!.Wealth+4?91:0,()=>{
                        s.Set("donor",donor!.Id);s.Set("needy",recipient!.Id);s.Set("instalments",count);
                        return "The circle recorded a voluntary promise. No savings were taken.";
                    });
                break;
            }
        }
    }
}
