using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

// A receipt is issued by construction. The jury checks the actual sites
// again at dawn. An older contract without a receipt keeps its net baseline.
public sealed record GuildWorks(int First=0,int Second=0);
public sealed record GuildInspection(string District,string Contract,int Delivered,int Required,
    int Houses,int Roads,int Civic,int First,int Second,int Deadline,bool Legacy);

public sealed partial class Simulation
{
    private static int GuildCategory(B kind)=>kind switch
    {
        B.House=>1,B.Road=>2,
        B.School or B.MeetingHouse or B.CivicOffice or B.Marketplace=>3,_=>0
    };

    private static bool GuildDistrict(Building site,Settlement town,int kind)=>site.Nation==town.Nation &&
        (site.Settlement==town.Id || site.Settlement==0 && site.Position.DistanceTo(town.Center)<=24) &&
        site.Health>0 && site.Design?.Paused!=true && GuildCategory(site.Kind)==kind;

    private bool DeliveredWork(int id,Settlement town,int kind)=>id>0 &&
        State.Buildings.TryGetValue(id,out var site) && site.Complete && GuildDistrict(site,town,kind);

    private void NoteGuildWork(Building site)
    {
        var n=State.Nations[site.Nation];
        var s=n.Seat;
        if(s.Number!=191 || s.Guild is not {} works || site.Id==works.First || site.Id==works.Second ||
            !site.Complete || s.Read("days")==0)return;
        var town=MandateTown(n,s.Read("town"));int plan=s.Read("plan");
        if(town==null || !GuildDistrict(site,town,plan))return;
        // Keep only the one or two deliveries owed. Before review a destroyed
        // or occupied site frees its place for a different, new completion.
        if(!DeliveredWork(works.First,town,plan))s.Guild=works with{First=site.Id};
        else if(plan==2 && !DeliveredWork(works.Second,town,plan))s.Guild=works with{Second=site.Id};
    }

    public GuildInspection? InspectGuild(int nation)
    {
        var n=State.Nations[nation];
        return n.Seat.Number==191?new Enterprise(this,n,null).InspectPlan():null;
    }

    private sealed partial class Enterprise
    {
        private int Delivered(Settlement town,int plan)
        {
            if(s.Guild is not {} works)return Math.Clamp(Built(town,plan)-R("base"),0,R("required"));
            return (sim.DeliveredWork(works.First,town,plan)?1:0)+(sim.DeliveredWork(works.Second,town,plan)?1:0);
        }

        private (int Houses,int Roads,int Civic) Pending(Settlement? district)
        {
            int houses=0,roads=0,civic=0;
            if(district!=null)
            {
                foreach(var site in sim.ReviewSites(n.Id))
                {
                    if(site.Complete || site.MaximumWorkers==0)continue;
                    int category=GuildCategory(site.Kind);
                    if(category==0 || !GuildDistrict(site,district,category))continue;
                    if(category==1)houses++;else if(category==2)roads++;else civic++;
                }
            }
            return (houses,roads,civic);
        }

        public GuildInspection InspectPlan()
        {
            var district=Town();int plan=R("plan");
            var (houses,roads,civic)=Pending(district);
            int progress=plan>0&&district!=null?Delivered(district,plan):0;
            string contract=plan switch{1=>"Housing",2=>"Roads",3=>"Civic works",_=>"No award"};
            return new(district?.Name??"No district",contract,progress,plan==0?0:R("required"),
                houses,roads,civic,s.Guild?.First??0,s.Guild?.Second??0,
                plan>0?Day+R("days")-1:0,plan>0&&s.Guild==null);
        }

        private void Award(int plan,int days)
        {
            Set("plan",plan);Set("required",plan==2?2:1);Set("days",days);
            Set("base",0);s.Guild=new();
        }

        private void ReviewPlan()
        {
            var town=Town();int plan=R("plan");
            int done=town==null?0:Delivered(town,plan);
            bool complete=town!=null && done>=R("required");
            Move("days",-1,14);
            if(!complete && town!=null && R("days")!=0)return;
            if(complete)
            {
                Add("commissions");Risk(-3);MandateLoyalty(town!,4);
                Set("lastDistrict",town!.Id);Set("lastPlan",plan);Set("acceptedDay",Day);
                string evidence=s.Guild is {} proof?$" · #{proof.First}"+(plan==2?$" and #{proof.Second}":""):"";
                string kind=plan switch{1=>"housing",2=>"two roads",_=>"civic works"};
                Report("Design jury",$"{town.Name} accepted {kind}{evidence}. The district gained four loyalty.",4);
            }
            else
            {
                Risk(6);Add("rejected");Set("rejectedDay",Day);
                Report("Design jury",town==null?"The district was lost or occupied. The commission closed.":
                    $"{town.Name} rejected the plan. Delivered {done}/{R("required")} works by the deadline.",-4);
            }
            Set("days",0);Set("town",0);Set("plan",0);Set("jury",0);Set("threshold",0);
            Set("required",0);Set("base",0);Set("modelShown",0);s.Guild=null;
        }
    }
}
