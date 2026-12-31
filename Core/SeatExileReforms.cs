using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
using H=Sovereign.Core.HistoricalEventKind;
namespace Sovereign.Core;
public sealed partial class Simulation
{
    private sealed partial class ExileOffice
    {
        void Relief()
        {
            var town=Town;
            bool Isolated(Settlement x)=>!x.Capital && (!x.CapitalAccess || x.Loyalty<55 || x.Center.DistanceTo(n.Capital)>=50);
            if(Review)
            {
                if(!Busy)return;
                var job=Local(V("carrier"))?.Freight;
                if(town==null || sim.WorksTarget(n,V("site")) is not {Complete:true} store || store.Settlement!=town.Id ||
                    job==null || job.TreatyId!=0 || job.ExportContract!=0 || job.Origin!=V("origin") || job.Destination!=store.Id || (int)job.Material!=V("goods"))
                {Finish(false,"supplies","The route changed or the district became unavailable.");return;}
                if(job.Delivered>=V("base")+V("pledge"))
                {
                    town.Loyalty=Math.Min(100,town.Loyalty+V("pledge")+2);Set("last",town.Id);
                    Finish(true,"supplies",$"A verified shipment of {job.Material} reached {town.Name}.");
                }
                else if(Last)Finish(false,"supplies","The shipment fell short of the promised amount.");
                return;
            }
            Show("The isolated district compact",$"District {town?.Name??"vacant"} · Carrier #{V("carrier")} · Commitment {V("pledge",2)} units · Deliveries {V("supplies")}\n"+
                "Recognise an existing domestic food, timber or tool delivery to a distant, disconnected or low-loyalty settlement. Local inventories and a standing freight order are required. Only new delivered quantities count.",
                "Verify four isolated deliveries",V("supplies")>=4,"The supply agreement lapsed. Review the commitment and restore the route.");
            Charter("relief","Establish a district relief register","Authorise campaign agreements without altering normal shipping, inventory or diplomatic rules.",3);
            var regions=sim.HealthTowns(n).Where(Isolated).Select(t=>t.Id).ToHashSet();
            if(regions.Count>0 && sim.HasLocalInventories && !Busy && V("sustain")==0)
            {
                int count=0;
                foreach(var worker in sim.ReviewRoster(Id))
                {
                    if(worker.Nation!=Id || worker.Health<=0 || worker.Freight is not {TreatyId:0,ExportContract:0} job ||
                        job.Material is not (R.Food or R.Wood or R.Tools) || sim.WorksTarget(n,job.Destination) is not {Complete:true} store ||
                        !regions.Contains(store.Settlement) || sim.WorksTarget(n,job.Origin) is not {Complete:true} start ||
                        start.Settlement==store.Settlement)continue;
                    var district=sim.State.Settlements[store.Settlement];
                    Offer("supply-"+worker.Id,$"{worker.PersonalName} → {district.Name}",$"Observe the next {V("pledge",2)} units of {job.Material} on this live freight service.",0,
                        V("charter")==0 || Blocked?"Resolve the agreement and open a register.":null,V("last")==district.Id?61:78,()=>
                    {
                        Set("town",district.Id);Set("site",store.Id);Set("origin",start.Id);Set("carrier",worker.Id);Set("goods",(int)job.Material);
                        Set("base",(int)Math.Ceiling(job.Delivered));Set("pledge",V("pledge",2));Set("days",6+Grade);return "The freight pledge was recorded.";
                    });
                    if(++count>=4)break;
                }
            }
            Offer("quota","Adjust the supply commitment","Alternate between two and six units. Larger contributions restore more local loyalty.",0,
                V("charter")==0 || Busy?"Establish the register and finish the current agreement.":null,0,()=>
            {Set("pledge",8-V("pledge",2));return "Supply commitment revised.";});
            Reopen("Release an unmet pledge","Leave all carriers, cargo and route choices untouched.");
        }

        void Nobility()
        {
            var founder=Local(V("patron"));
            bool Related(Citizen person)=>founder!=null && (person.Family==founder.Family || person.Parent==founder.Id || person.Id==founder.Parent);
            bool Evidence(HistoricalEvent e)=>e.Nation==Id && (e.Kind is H.Honour or H.Employment or H.MilitaryService or H.Office &&
                Local(e.Subject) is {} individual && Related(individual) || e.Kind is H.StructureCompleted or H.StructureImproved or H.Monument or H.SettlementTier);
            if(Review)
            {
                if(!Busy)return;
                int index=V("evidence")-1;
                if(founder==null || (uint)index>=sim.State.History.Count || !Evidence(sim.State.History[index]))
                {Finish(false,"honours","The family sponsor or historical evidence was lost.");return;}
                if(!Last)return;
                bool met=Member("endorsed") is {} witnessAtReview && !Related(witnessAtReview) && S.Trust>=35;
                if(met)
                {
                    Set("last",index+1);Set("status",Math.Min(100,V("status")+25));
                    if(V("status")>=75)S.Legitimacy=Math.Min(100,S.Legitimacy+3);
                }
                Finish(met,"honours",met?$"House {founder.Family} was honoured for public service.":"The claim lacked an independent endorsement or public confidence.");
                return;
            }
            var patron=Pool().FirstOrDefault(c=>c.Id==n.Leader?.Citizen)??Pool().FirstOrDefault();
            var witness=Pool().FirstOrDefault(c=>!Related(c));
            Show("The petition of the fallen house",$"House {founder?.Family??"vacant"} · Standing {V("status")}/100 · Verified honours {V("honours")} · Endorsement {V("endorsed")}/1\n"+
                "Document a real appointment, service award or public works milestone in chronological order. Request independent endorsement and preserve 35 public trust. Three accepted petitions restore status.",
                "Restore family standing to 75",V("status")>=75,"A claim was rejected. Publish a correction before petitioning again.");
            Offer("lineage","Register a family history",$"Appoint {patron?.PersonalName??"a willing sponsor"} to document the family record.",3,
                patron==null || founder!=null || Busy?"Need a new family sponsor.":null,84,()=>
            {Set("patron",patron!.Id);Set("status",0);return $"House {patron.Family} opened its record.";});
            if(founder!=null)
            {
                var history=sim.State.History;
                int shown=0;
                for(int i=history.Count-1;i>=V("last") && i>=history.Count-512;i--)
                {
                    var item=history[i];if(!Evidence(item))continue;
                    int key=i+1;
                    Offer("evidence-"+key,$"{item.Kind} · day {item.Day}",$"Document {item.Name}. Earlier achievements are closed after recognition.",0,
                        Busy || Blocked?"Finish or review the current petition.":null,72,()=>
                    {Set("evidence",key);Set("endorsed",0);Set("days",3+Grade);return "A petition entered review.";});
                    if(++shown==4)break;
                }
            }
            Offer("endorse","Seek an independent endorsement",$"Invite {witness?.PersonalName??"an independent citizen"} to review the claim.",0,
                !Busy || V("endorsed")>0 || witness==null?"Need an active claim and a witness from another family.":null,95,()=>
            {Set("endorsed",witness!.Id);return "An independent witness endorsed the evidence.";});
            Reopen("Publish a correction","Close the unsuccessful petition without erasing verified honours.");
        }

        void Reform()
        {
            int shadow=V("legacy",4);
            var site=Site;
            if(Review)
            {
                if(V("charter")==0)return;
                if(shadow>0 && V("collect")==1)
                {
                    var supporter=Pool().FirstOrDefault(c=>c.Wealth>=2);
                    if(supporter!=null)
                    {
                        supporter.Wealth-=1;n.Store(R.Gold,1,float.PositiveInfinity);Add("receipts");Set("payer",supporter.Id);
                        S.Trust=Math.Max(0,S.Trust-2);Set("pressure",Math.Min(6,V("pressure")+1));
                        if(V("pressure")>=4){Set("risk",1);Set("collect",0);}
                    }
                }
                if(!Busy)return;
                var worker=Member("worker");
                if(site==null || worker==null || worker.Workplace!=site.Id)
                {Finish(false,"enterprises","The registered workshop or its participant left the programme.");return;}
                if(worker.Activity==Activity.Working && worker.Position.DistanceTo(site.Position)<=sim.Rules.Buildings[site.Kind].Radius+2)Add("shifts");
                if(V("shifts")>=2)
                {
                    Set("legacy",Math.Max(0,shadow-1));Set("last",site.Id);Set("collect",0);
                    worker.Happiness=Math.Min(100,worker.Happiness+5);
                    Finish(true,"enterprises",$"{site.Kind} #{site.Id} completed its transition to licensed enterprise.");
                }
                else if(Last)Finish(false,"enterprises","The enterprise missed its two-shift target.");
                return;
            }
            Show("The transition to licensed enterprise",$"Unreformed accounts {shadow}/4 · Private receipts {V("receipts")} · Pressure {V("pressure")}/6 · Worker {Member("worker")?.PersonalName??"vacant"} · Shifts {V("shifts")}/2 · Enterprises {V("enterprises")}\n"+
                "Private dues bring one gold from a willing supporter but reduce public confidence. End collection and sponsor two actual working shifts at a participating business to retire a legacy account.",
                "Retire all four legacy accounts",shadow==0,"A workshop failed or public pressure forced suspension. Convene an independent review.");
            Charter("reform","Adopt a reform programme","Create four transitional accounts. Private collections start suspended.",4);
            Offer("dues",V("collect")==1?"Suspend private dues":"Authorise private dues","At most one willing supporter contributes one gold per day. Each receipt costs two trust and raises pressure.",0,
                V("charter")==0 || shadow==0 || Busy || Blocked?"End the current project and check outstanding accounts.":null,
                V("collect")==1?94:0,()=>{Set("collect",1-V("collect"));return "The contribution policy changed.";});
            var employers=Sites().Where(x=>x.Id!=V("last") && x.Kind is B.Marketplace or B.Farm or B.LumberCamp or B.Quarry or B.Toolworks or B.Foundry).Take(8);
            foreach(var workplace in employers)
            {
                var staff=sim._people.Around(workplace.Position,10).FirstOrDefault(c=>c.Nation==Id && c.Workplace==workplace.Id && sim.CareVolunteer(n,c.Id)!=null);
                if(staff==null)continue;
                Offer("license-"+workplace.Id,$"License {workplace.Kind} #{workplace.Id}",$"Sponsor {staff.PersonalName} through two actual working shifts.",2,
                    V("charter")==0 || Busy || Blocked || shadow==0 || V("collect")>0?"Open a programme and suspend private dues.":null,77,()=>
                {Set("site",workplace.Id);Set("worker",staff.Id);Set("shifts",0);Set("days",5+Grade);return "Enterprise review opened.";});
            }
            Offer("review","Convene an independent review","End private collections, release outstanding reviews and clear pressure.",0,
                !Blocked && V("pressure")==0 && !Busy?"No outstanding dispute.":null,Blocked?99:0,()=>
            {Set("risk",0);Set("pressure",0);Set("collect",0);Set("days",0);return "Public accounts reconciled.";});
        }
    }
}
