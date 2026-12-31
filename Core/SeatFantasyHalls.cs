using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;
public sealed partial class Simulation
{
    private sealed partial class Stewardship
    {
        void StoneHalls()
        {
            var hall=Site("hall");var smith=Worker("smith");
            if(b==null)
            {
                if(Booked)
                {
                    if(hall!=null&&smith!=null&&Meals)Add("work",1+R("depth"));
                    if(Due)Outcome(false,"Forge cooled","","The unfinished masterwork was abandoned.","masterworks");
                }
                if(hall==null&&R("hall")>0){Set("hall",0);Set("depth",0);Risk(6);}
                return;
            }
            var nominee=Willing().OrderByDescending(c=>c.Age).FirstOrDefault();
            Legend("Halls below the stone",$"Entrance #{R("hall")} · depth {R("depth")}/3 · master {smith?.PersonalName??"vacant"} · workmanship {R("work")}/9\nExcavate successive ancestral halls under an existing civic entrance. Deeper halls advance a craft tradition faster. Display completed pieces for lasting industrial expertise.",
                "A hall of masters",R("depth")==3&&R("masterworks")>=3,"Reopen a cooled forge.");
            Choice("hall","Charter an ancestral hall","Register the tradition and its first chambers.",4,11,()=>Set("registered",1),R("registered")>0?"Hall charter in force.":null);
            foreach(var site in Sites().Where(x=>x.Kind is B.TownHall or B.Warehouse or B.CivicOffice).Take(8))
                Choice("dig"+site.Id,"Excavate under #"+site.Id,"Use six stone and two timber to open a new level.",0,hall==null?14:9,()=>{
                    Pay(Resource.Stone,6,site);Pay(Resource.Wood,2,site);Set("hall",site.Id);Add("depth");
                },R("registered")==0||Booked||hall!=null&&site!=hall||R("depth")>=3||!Has(Resource.Stone,6,site)||!Has(Resource.Wood,2,site)?"Choose a free level with local stone and timber.":null);
            Choice("forge","Start a stone masterwork","Pay three stone. "+nominee?.PersonalName+" works at the forge with reliable meals.",0,12,
                ()=>{Pay(Resource.Stone,3,hall);Set("aide",0);Set("smith",nominee!.Id);Set("work",0);Set("due",Day+7+era);},
                hall==null||Booked||nominee==null||!Has(Resource.Stone,3,hall)?"Needs a master, hall and local stone.":null);
            Choice("display","Install a masterwork","Place the work on display. The master gains five happiness.",1,15,()=>{
                Thank(smith,5);Outcome(true,"Craft tradition","The stone hall received a completed work.","","masterworks");
            },!Booked||smith==null||hall==null||R("work")<9?"Requires nine workmanship.":null);
            ResetOffice("reset","Restore the forge","Cancel the unfinished piece.");
        }

        void AncientGroves()
        {
            int partner=R("partner")-1;
            bool Peace(Nation other)=>other.Id!=n.Id&&other.AbsorbedBy==null&&sim.KnowsNation(n.Id,other.Id)&&
                (!sim.HasDiplomacy||!sim.MayFight(n.Id,other.Id)&&sim.Agreements(n.Id,other.Id).Any());
            if(b==null)
            {
                if(!Booked)return;
                if((uint)partner>=sim.State.Nations.Count||!Peace(sim.State.Nations[partner]))
                {Outcome(false,"Forest compact","","A partner or agreement was lost.","compacts");return;}
                if(n.Production[(int)Resource.Wood]<=R("limit"))Add("quiet");
                if(n.Leader is {} leader&&leader.Sequence!=R("reignAtSigning")&&R("renewed")!=leader.Sequence)
                {
                    Set("renewed",leader.Sequence);Add("generations");
                }
                if(!Due)return;
                bool complete=R("quiet")>=R("term")-1;
                if(complete&&sim.HasDiplomacy)sim.ChangeRelation(partner,n.Id,4+Math.Min(4,R("generations")),-2,"Ancient landscape covenant");
                Outcome(complete,"Landscape covenant","The signatories protected the grove.","Harvest pressure broke the compact.","compacts");return;
            }
            Legend("The long grove covenant",$"Timber ceiling {R("limit")} · protected days {R("quiet")}/{R("term")} · successions witnessed {R("generations")}\nPledge low woodland output to a treaty partner. Without diplomacy a known nation witnesses the pledge. Permit only one day above the ceiling. The pact survives changes of leadership and rewards renewals.",
                "Across generations",R("compacts")>0&&R("generations")>0,"Review the woodland pledge.");
            Choice("grove","Register an ancestral landscape","Set a conservation ceiling of four timber a day.",3,12,()=>Set("limit",4),R("limit")>0?"Landscape registered.":null);
            Choice("preserve","Fund forest renewal","Spend four timber to support a ceiling of eight daily units.",1,8,
                ()=>{Pay(Resource.Wood,4);Set("limit",8);},R("limit")!=4||Booked||!Has(Resource.Wood,4)?"Requires an uncommitted grove and four timber.":null);
            foreach(var host in sim.State.Nations.Where(Peace).Take(12))
                Choice("pact"+host.Id,"Covenant with "+host.Name,$"Steward the landscape for {12+era} days.",0,
                    n.Production[(int)Resource.Wood]<=R("limit")?13:0,()=>{
                        Set("partner",host.Id+1);Set("quiet",0);Set("renewal",0);Set("reignAtSigning",n.Leader!.Sequence);
                        Set("term",12+era);Set("due",Day+12+era);
                    },R("limit")==0||Booked?"Register a grove and complete the previous pledge.":null);
            ResetOffice("reset","Review the woodland pledge","Withdraw the current commitment.");
        }

        void Warband()
        {
            var first=Worker("first");var second=Worker("second");
            if(b==null)
            {
                if(!Booked)return;
                if(first!=null&&second!=null&&Meals&&n.MissedPay is not {Count:>0})Add("shared");
                if(Due)Outcome(false,"Challenge lapsed","","The collective service test expired.","victories");
                return;
            }
            var pair=Willing().Where(c=>c.Id!=n.Leader?.Citizen).OrderByDescending(c=>c.ServiceDays).Take(2).ToArray();
            int Score(Citizen? c,int slot)=>c==null?0:5+Math.Min(10,c.ServiceDays)+R("score"+slot)+(int)c.Happiness/15;
            var winner=Worker("winner");
            Legend("Trial of the warband",$"First {first?.PersonalName??"open"} · {Score(first,0)} points · second {second?.PersonalName??"open"} · {Score(second,1)} points · collective service {R("shared")}/3\nResolve a leadership challenge through service, confidence and voluntary scored trials. Maintain food and payroll for three days. The winner can be named successor under appointment rules.",
                "Champion of service",R("victories")>=3,"Review the challenge.");
            Choice("trial","Call the challenge",$"Invite two willing adult contestants for {7+era} days.",3,11,()=>{
                Set("retrial",0);Set("first",pair[0].Id);Set("second",pair[1].Id);Set("score0",0);Set("score1",0);Set("shared",0);Set("due",Day+7+era);
            },Booked||pair.Length<2?"Needs a willing pair.":null);
            foreach(int i in new[]{0,1})
                Choice("test"+i,"Skill trial "+(i+1),"Use one timber for a scored practice target. No injuries.",0,R("score"+i)==0?14:0,
                    ()=>{Pay(Resource.Wood,1);Set("score"+i,1+sim.RandomInt(R(i==0?"first":"second")+Day*5,7));},
                    !Booked||R("score"+i)!=0||!Has(Resource.Wood,1)?"Offer each participant one trial.":null);
            Choice("judge","Recognise the winner","The higher score wins one experience toward champion succession. Ties favour the first entrant.",0,16,()=>{
                var victor=Score(first,0)>=Score(second,1)?first!:second!;Set("winner",victor.Id);Thank(victor,5);
                sim.AddExperience(victor,1);
                Outcome(true,"Trial of service",victor.PersonalName+" earned the warband’s support.","","victories");
            },!Booked||first==null||second==null||R("score0")==0||R("score1")==0||R("shared")<3?"Complete both trials and three service days.":null);
            if(sim.Policy(n.Id).Government.Succession==SuccessionMode.Champion)
                b!.Offer("challenge","Resolve the leadership challenge","Retire the incumbent. The most experienced eligible citizen succeeds, with service then happiness breaking ties.",0,
                    winner==null||Booked||winner.Id==n.Leader?.Citizen||R("challenged")==R("victories")?"Requires a new eligible challenger.":null,0,()=>{
                        if(sim.RetireLeader(n.Id) is string problem)return problem;
                        Set("challenged",R("victories"));return n.Leader!.Name+" won the leadership challenge.";
                    });
            else b!.Offer("name","Name the champion successor","Replace the current succession nomination with the reigning champion.",0,
                    winner==null||Booked||winner.Id==n.Leader?.Citizen||sim.Policy(n.Id).Government.Succession!=SuccessionMode.Appointment?"Requires an eligible champion and appointment charter.":null,0,
                    ()=>sim.DesignateSuccessor(n.Id,winner!.Id)??winner.PersonalName+" nominated.");
            ResetOffice("reset","Review the challenge","Release both competitors.");
        }

        void Echoes()
        {
            if(b==null)
            {
                if(R("memory")>0)Add("memory",-1);
                if(Booked&&Due)Outcome(false,"Echo faded","","The memorial was not completed.","echoes");
                return;
            }
            Legend("Ancestral echoes",$"Memorial light {R("light")}/10 · remembrance days {R("memory")} · ancestors honoured {R("echoes")}\nName a memorial from an actual domestic death record. Sustain a purely symbolic echo by committing light from the memorial hall. An active remembrance improves public morale.",
                "Voices remembered",R("echoes")>=3,"Restore the memorial light.");
            Choice("memorial","Open a memorial hall","Begin with three units of light.",3,12,()=>{Set("hall",1);Set("light",3);},R("hall")>0?"Hall established.":null);
            Choice("light","Offer a carved token","Use two timber to add three memorial light.",0,R("light")<3?13:0,
                ()=>{Pay(Resource.Wood,2);Move("light",3,10);},R("hall")==0||R("light")>7||!Has(Resource.Wood,2)?"Needs a hall, space and timber.":null);
            var records=sim.State.History;
            int shown=0;
            for(int i=records.Count-1;i>=Math.Max(0,records.Count-256)&&shown<8;i--)
            {
                var death=records[i];
                if(death.Kind!=HistoricalEventKind.Death||death.Nation!=n.Id||death.Subject<=0||death.Subject==R("last"))continue;
                shown++;
                Choice("honour"+death.Subject,"Remember "+death.Name,$"Open a remembrance of day {death.Day}.",0,11,
                    ()=>{Set("ancestor",death.Subject);Set("due",Day+5+era);},Booked||R("hall")==0?"Open a memorial between ceremonies.":null);
            }
            Choice("echo","Preserve the echo","Spend three light for a period of shared national remembrance.",0,15,()=>{
                Add("light",-3);Set("vigil",0);Set("memory",6+era);Set("last",R("ancestor"));Outcome(true,"Remembrance","The ancestral name entered the memorial.","","echoes");
            },!Booked||R("light")<3?"Select a domestic record and three light.":null);
            ResetOffice("reset","Restore the memorial","Close the unfinished remembrance.");
        }

        void Wizards()
        {
            string[] names=["Unselected","Dawnscript","Mist geometry","Quiet tides"];
            int topic=R("topic");
            if(b==null)
            {
                if(!Booked)return;
                if(Worker("mentor")!=null&&Meals)Add("notes",2+era+(topic==1?1:0));
                if(Due)Outcome(false,"Research interrupted","","The schools lost their shared research term.","disciplines");return;
            }
            var mentor=Willing().MaxBy(c=>c.Age);
            Legend("Council of three schools",$"{names[topic]} · discoveries {R("disciplines")}/3 · notes {R("notes")}/12 · rivalry {R("rivalry")}/6\nBack one school at a time. Dawnscript earns an extra daily note. Each discovery raises rivalry by three. Mediate before assigning another project when rivalry reaches six.",
                "Council of disciplines",R("disciplines")==3,"Mediate the rivalry.");
            Choice("school","Charter the three colleges","Open the research council.",3,12,()=>Set("college",1),R("college")>0?"Colleges established.":null);
            foreach(int i in new[]{1,2,3})
                Choice("topic"+i,"Study "+names[i],"Fund one new discipline under "+mentor?.PersonalName+".",1,11,
                    ()=>{Set("topic",i);Set("peer",0);Set("mentor",mentor!.Id);Set("notes",0);Set("due",Day+8+era);},
                    R("college")==0||Booked||R("rivalry")>=6||(R("mastered")&1<<(i-1))!=0||mentor==null?"Requires an unstudied discipline, a mentor and a cooperative council.":null);
            Choice("record","Record a discipline","Exchange twelve notes for lasting research expertise.",1,14,()=>{
                Set("mastered",R("mastered")|1<<(topic-1));Move("rivalry",3,6);Thank(Worker("mentor"));
                Outcome(true,"New discipline",names[topic]+" entered the teaching canon.","","disciplines");
            },!Booked||R("notes")<12||Worker("mentor")==null?"Needs a mentor and twelve notes.":null);
            Choice("mediate","Mediate the schools","Cancel any research in progress. Clear rivalry and six pressure.",2,Crisis||R("rivalry")>=6?17:0,
                ()=>{Set("due",0);Set("rivalry",0);Risk(-6);},!Booked&&!Crisis&&R("rivalry")==0?"No issue to mediate.":null);
        }
    }
}
