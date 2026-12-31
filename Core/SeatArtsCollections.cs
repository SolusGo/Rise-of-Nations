using B=Sovereign.Core.BuildingKind;
using H=Sovereign.Core.HistoricalEventKind;
namespace Sovereign.Core;
public sealed partial class Simulation
{
    private sealed partial class ArtsCouncil
    {
        void Fashion()
        {
            var region=Region();
            int style=R("style"),index=R("region")%4;
            string[] names=["No design","Formal","Practical","Festival"];
            int local=region!=null&&R("town"+index)==region.Id?R("preference"+index):0;
            if(b==null)
            {
                if(Expired){Set("samples",0);Close(false,"Collection retired","collections","","The samples went out of season.");}
                return;
            }
            int demand=local>0?local:region==null?0:1+(region.Id+(int)sim.CurrentSeason)%3;
            var client=People().Where(c=>region!=null&&c.Position.DistanceTo(region.Center)<28+era*4&&c.Id!=R("last")&&
                (c.LastClothedDay==0||Day-c.LastClothedDay>=5)).OrderBy(c=>c.LastClothedDay).FirstOrDefault();
            Show("Regional fashion ateliers",$"{region?.Name??"Unassigned"} · preferred {names[demand]} · collection {names[style]} · samples {R("samples")} · adopters {R("adopters")}/2\nFit two real residents before the season closes. A familiar style earns more goodwill. A new style becomes the district preference after two fittings.",
                "National taste",R("styles")==7,"A collection expired. Repair your reputation before relaunch.");
            ChooseRegion("Read regional preferences and target nearby households.");
            foreach(int k in new[]{1,2,3})
                Decision(k==1?"design":"style"+k,"Design · "+names[k],$"Open an atelier for {6+era} days. Each sample requires one real textile.",3,
                    Has(Resource.Textiles,2)?k==demand?12:7:0,
                    ()=>{Set("style",k);Set("samples",0);Set("adopters",0);Set("due",Day+6+era);},
                    Open||region==null?"Choose an uncommitted region.":null);
            var hall=region==null?null:sim.State.Buildings.GetValueOrDefault(region.AnchorBuilding);
            Decision("cut","Cut two samples","Consume two nearby textiles at the district hall.",0,14,
                ()=>{Pay(Resource.Textiles,2,hall);Set("samples",2);},
                !Open||hall==null||!Usable(hall)||R("samples")+R("adopters")>0||!Has(Resource.Textiles,2,hall)?"Requires an active collection and two local textiles.":null);
            Decision("fit","Fit "+client?.PersonalName,"Dress one resident. Repeat fittings require a different client. Two fittings establish the style.",0,15,()=>{
                Cheer(client,style==demand?6:3);client!.LastClothedDay=Day;Set("last",client.Id);Add("samples",-1);Add("adopters");
                if(R("adopters")==2)
                {
                    Set("town"+index,region!.Id);Set("preference"+index,style);Set("styles",R("styles")|1<<(style-1));
                    Close(true,"Regional fashion","collections",region.Name+" adopted "+names[style]+" clothing.","");
                }
            },!Open||R("samples")==0||client==null?"Needs a sample and a local resident due for clothing.":null);
            Decision("revise","Retire the design","Discard samples and clear six pressure.",1,Crisis?16:0,
                ()=>{Set("due",0);Set("samples",0);Risk(-6);},!Open&&!Crisis?"No disputed collection.":null);
        }

        // The national chronicle is append-only. Keep the ordinal split into
        // two words to support long campaigns without growing the save ledger.
        int Ordinal(string tag)=>R(tag+"Hi")*10000+R(tag+"Lo")-1;
        void FileRecord(string tag,int index)
        {Set(tag+"Hi",(index+1)/10000);Set(tag+"Lo",(index+1)%10000);}
        HistoricalEvent? RecordAt(int index)=>index>=0&&index<sim.State.History.Count&&sim.State.History[index].Nation==n.Id?sim.State.History[index]:null;
        static bool PublicMilestone(H kind)=>kind is H.SettlementFounded or H.SettlementTier or H.Office or H.StructureCompleted or H.Monument or
            H.Technology or H.Honour or H.Diplomacy or H.Voyage or H.Organisation or H.Rescue or H.StructureImproved;
        string Caption(int index)=>RecordAt(index) is {} e?$"Day {e.Day} · {e.Kind} · {e.Name}":"Empty";
        IEnumerable<int> Sources(string key,int slots,bool recent)
        {
            var log=sim.State.History;
            var held=new HashSet<int>();
            for(int i=0;i<slots;i++)held.Add(Ordinal(key+i));
            int stop=Math.Max(0,log.Count-256);
            for(int i=log.Count-1;i>=stop;i--)
            {
                if(recent&&Day-log[i].Day>4+era)yield break;
                if(log[i].Nation==n.Id&&PublicMilestone(log[i].Kind)&&!held.Contains(i))yield return i;
            }
        }
        void Museum()
        {
            int total=R("items"),place=R("active");
            var venue=Site("hall");
            if(b==null)
            {
                if(!Open)return;
                var record=RecordAt(Ordinal("case"+place));
                if(record==null||venue==null||WorkerMissing())
                {Close(false,"Exhibit withdrawn","shows","","The venue, provenance record or custodian became unavailable.");return;}
                if(n.MealCoverage>=.95f)Add("visits",Math.Max(1,Math.Min(s.Census.Adults,4+era)));
                if(!Expired)return;
                bool met=R("visits")>=6;
                Close(met,"Exhibition","shows",$"{Caption(Ordinal("case"+place))} attracted {R("visits")} visits.","The exhibition closed below its attendance target.");
                if(met){Set("shown",R("shown")|1<<place);Cheer(Person("curator"));}
                return;
            }
            bool WorkerMissing()=>Person("curator")==null;
            string cases=string.Join("\n",Enumerable.Range(0,total).Select(i=>"Case "+(i+1)+" · "+Caption(Ordinal("case"+i))));
            var curator=People().MaxBy(c=>Talent(c,2));
            Show("Trustees’ public collection",$"Venue #{R("hall")} · curator {Person("curator")?.PersonalName??"vacant"} · visits {R("visits")}/6 · exhibitions {R("shows")}\nAcquire public records from your own chronicle. Each accession keeps its original date, subject and source. Four cases available.\n"+cases,
                "A public archive",R("shown")==15,"The exhibit closed early. Restore the venue or conserve the collection.");
            foreach(var site in Sites().Where(x=>x.Kind is B.TownHall or B.School or B.University or B.MeetingHouse).Take(8))
                Decision("gallery"+site.Id,"Open gallery #"+site.Id,"Designate a public building for the next exhibition.",0,venue==null?10:0,
                    ()=>Set("hall",site.Id),Open||site==venue?"Finish the exhibition or choose another venue.":null);
            foreach(int i in Sources("case",total,false).Take(8))
                Decision("acquire"+i,"Acquire · "+Caption(i),"Accession a verified domestic public record into the collection. No foreign property is taken.",2,total==0?14:total<4?8:0,
                    ()=>{FileRecord("case"+total,i);Add("items");},total>=4?"All four cases occupied.":null);
            for(int j=0;j<total;j++)
            {
                int slot=j;
                Decision(slot==0?"curate":"case"+slot,"Exhibit case "+(slot+1),$"Appoint {curator?.PersonalName} for three days. Require six visits while meals remain reliable.",4,
                    (R("shown")&1<<slot)==0?12:0,()=>{
                        Set("curator",curator!.Id);Set("active",slot);Set("visits",0);Set("due",Day+3);
                    },Open||venue==null||curator==null||RecordAt(Ordinal("case"+slot))==null?"Need an open venue, verified source and available custodian.":null);
            }
            Decision("conserve","Conserve the cases","Use two timber for replacement cases and clear eight pressure.",0,Crisis?16:0,
                ()=>{Pay(Resource.Wood,2);Risk(-8);},!Crisis||!Has(Resource.Wood,2)?"Requires damaged reputation and timber.":null);
            Decision("rails","Prepare display rails","Use two timber and raise Scholarship standing by two.",0,0,
                ()=>{Pay(Resource.Wood,2);MandateRelation(s,(int)PoliticalInterest.Scholarship,2);},Has(Resource.Wood,2)?null:"Need two wood.");
        }

        void Photography()
        {
            int frames=R("frames"),plate=Ordinal("pending"),capacity=3+era;
            if(b==null)
            {
                if(Expired||Open&&Person("photographer")==null)
                {FileRecord("pending",-1);Close(false,"Exposure lost","plates","","The developing window closed or the photographer withdrew.");}
                return;
            }
            var photographer=People().MaxBy(c=>Talent(c,3));
            string captions=string.Join("\n",Enumerable.Range(0,Math.Min(6,R("plates"))).Select(i=>Caption(Ordinal("photo"+i))));
            Show("National milestone album",$"Exposures {frames}/{capacity} · awaiting development {(Open?Caption(plate):"none")} · collection {R("plates")}\nSelect a newly recorded public milestone within {4+era} days. Develop the plate before expiry. Six recent captions remain in the album.\n"+captions,
                "A visual history",System.Numerics.BitOperations.PopCount((uint)R("genres"))>=4,"A plate was lost. Reopen the darkroom.");
            Decision("album","Prepare fresh plates",$"Use two local timber to prepare {capacity} exposures and clear six pressure.",3,
                frames==0||Crisis?15:0,()=>{Pay(Resource.Wood,2);Set("frames",capacity);Risk(-6);},
                Open||frames>0&&!Crisis||!Has(Resource.Wood,2)?"Finish development or use the prepared plates.":null);
            foreach(int index in Sources("photo",6,true).Take(8))
                Decision("expose"+index,"Expose · "+Caption(index),$"Assign {photographer?.PersonalName}. Consume one plate. Develop within {2+era} days.",0,10,()=>{
                    FileRecord("pending",index);Set("photographer",photographer!.Id);Set("due",Day+2+era);Add("frames",-1);
                },Open||frames==0||photographer==null?"Prepare a plate and invite a willing photographer.":null);
            Decision("develop","Develop and caption","Record the verified historical subject and its date in the national album.",1,16,()=>{
                var item=RecordAt(plate)!;
                FileRecord("photo"+R("plates")%6,plate);FileRecord("pending",-1);
                int group=item.Kind switch{H.Office or H.Diplomacy=>0,H.StructureCompleted or H.StructureImproved or H.Monument=>1,
                    H.Technology or H.Organisation=>2,H.Rescue or H.Honour or H.Voyage=>3,_=>4};
                Set("genres",R("genres")|1<<group);Cheer(Person("photographer"));
                Close(true,"Plate developed","plates",Caption(plate),"");
            },!Open||RecordAt(plate)==null||Person("photographer")==null?"Select a witnessed milestone first.":null);
            Decision("print","Issue a public print","Use one timber to distribute the latest caption. Improve Scholarship by three once per plate.",0,8,
                ()=>{Pay(Resource.Wood,1);Set("printed",R("plates"));MandateRelation(s,(int)PoliticalInterest.Scholarship,3);},
                R("printed")==R("plates")||!Has(Resource.Wood,1)?"No new print or timber.":null);
        }
    }
}
