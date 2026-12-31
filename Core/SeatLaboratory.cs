using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void LaboratoryBoard(Nation n,SeatBoard b)=>Laboratory(n,b);
    private void LaboratoryDay(Nation n)=>Laboratory(n,null);

    // Only the active charter evaluates its short list of records. A preview
    // never starts a trial, spends samples or advances an experiment.
    private void Laboratory(Nation n,SeatBoard? b)
    {
        var s=n.Seat;
        int age=CurrentAge(n.Id);
        int grade=age switch {0=>2,<=3=>0,<=6=>1,<=10=>2,<=13=>3,_=>4};
        int V(string k)=>s.Read(k);
        void Set(string k,int v)=>s.Set(k,v);
        void Add(string k,int v=1)=>s.Add(k,v);
        void Cool(string k){if(V(k)>0)Add(k,-1);}
        bool Stock(Resource r,int amount)=>CanPayNearby(n.Id,new(){[r]=amount},n.Capital);
        void Take(Resource r,int amount)=>SpendNear(n.Id,r,amount,n.Capital);
        List<Citizen>? people=null;
        List<Citizen> Staff()=>people??=Trials(n).Where(c=>c.Unit==null && !c.Reserved && c.AgentMission==0).ToList();
        Citizen? Fellow(int id)=>Competitor(n,id) is {Unit:null,Reserved:false,AgentMission:0} c?c:null;
        IEnumerable<Building> Sites()=>ReviewSites(n.Id).Where(x=>x.Nation==n.Id && InstitutionSite(n,x.Id)!=null);
        void Head(string title,string report,string badge,bool earned,string? warning=null)
        {
            b!.Describe(title,$"{n.Leader?.Name} · {report}");b.Badge(badge,earned);
            if(warning!=null)b.Warn(warning);
        }
        void Act(string key,string title,string help,int price,int priority,string? block,Action go)=>
            b!.Offer(key,title,help,price,block,priority,()=>{go();return help;});
        switch(s.Number)
        {
            case 254:
            {
                var rig=InstitutionSite(n,V("host"));
                if(b==null)
                {
                    if(rig==null && V("host")!=0){Set("test",0);Set("passed",0);Set("mode",0);Set("fault",1);break;}
                    if(V("test")==0)break;
                    if(rig==null || rig.Health<MaxStructureHealth(rig)*.8f || rig.Design?.Paused==true)
                    {Set("test",0);Set("fault",1);Set("mode",0);Minute(n,"Reliability failure","The test rig lost its safe host.",-3);break;}
                    Add("test");if(V("test")>=5-grade/2){Set("test",0);Set("passed",1);}
                    break;
                }
                var site=Sites().Where(x=>x.Kind is B.TownHall or B.Toolworks or B.University or B.Farm).MaxBy(x=>x.Health/MaxStructureHealth(x));
                Head("Automation certification",$"Test site #{V("host")} · day {V("test")} · passed {V("passed")} · certified {V("certified")}\nA {(age is >0 and <9?"mechanical governor":"robotic controller")} must operate for {4-grade/2} days above 80% site health. Certify either logistics or industry. Recalibration suspends the previous design.",
                    "Certify both control systems",V("handling")>0 && V("factory")>0,V("fault")!=0?"Repair the site and rebuild the rig.":null);
                Act("bench","Build a test rig",$"Book site #{site?.Id} for the next trial. Clear any prior faults.",5,12,
                    site==null || V("test")>0 || V("passed")>0 || rig!=null && V("fault")==0?"Requires a free commission and a viable host.":null,
                    ()=>{Set("host",site!.Id);Set("fault",0);});
                Act("cycle","Run a reliability test","Consume three wood for mechanism mock-ups.",0,V("proofDays")==0?13:0,
                    rig==null || V("fault")+V("test")+V("passed")>0 || !Stock(Resource.Wood,3)?"Needs a working rig, three wood and no pending result.":null,()=>{
                        Take(Resource.Wood,3);Set("test",1);Set("mode",0);});
                foreach(int type in new[]{1,2})
                {
                    string key=type==1?"handling":"factory";
                    Act(key,type==1?"Certify material handling":"Certify factory controls","Spend a passed test to approve a single operating standard.",2,
                        V(key)==0?14:7,V("passed")==0 || rig==null?"A passed test at an existing host is required.":null,
                        ()=>{Set("mode",type);Set("passed",0);Add("certified");Add(key);});
                }
                break;
            }
            case 255:
            {
                var station=InstitutionSite(n,V("post"));
                int exposure=(int)Math.Clamp(Math.Round(10*(station?.Factory?.Pollution??0)),0,10000);
                if(b==null)
                {
                    if(V("post")==0)break;
                    if(station==null){Set("post",0);Set("alert",1);break;}
                    Set("peak",Math.Max(V("peak"),exposure));Add("days");
                    if(exposure>=30)Set("alert",1);
                    if(DaysToNextSeason==6 && exposure<30)Add("clean");
                    break;
                }
                var hot=Sites().MaxBy(site=>site.Factory?.Pollution??0);
                Head("Environmental register",$"Site #{V("post")} · pollution {exposure/10f:0.0} · peak {V("peak")/10f:0.0} · observations {V("days")} · clean seasons {V("clean")}\nMonitor the most exposed national site. At three pollution an alert is mandatory. Remediation removes real pollution from the factory.",
                    "Observe four clean season changes",V("clean")>=4 && V("alert")==0,V("alert")!=0?"Inspect the monitored site and respond to the alarm.":null);
                Act("monitor","Open a monitoring post",$"Record a baseline at {hot?.Kind} #{hot?.Id}.",4,12,
                    hot==null || hot==station?"No new site.":null,()=>{Set("post",hot!.Id);Set("peak",0);Set("days",0);});
                Act("restore","Restore the site",$"Remove up to {1+grade} pollution. Assess again after treatment.",3,15,
                    station?.Factory==null || exposure==0?"A polluted monitored factory is required.":null,()=>{
                        station!.Factory!.Pollution=Math.Max(0,station.Factory.Pollution-(1+grade));Add("restorations");});
                Act("clear","Publish the all-clear","Remove the alarm once pollution is below three.",0,17,
                    V("alert")==0 || station==null || exposure>=30?"Requires a low reading at the current post.":null,()=>Set("alert",0));
                Act("bulletin","Issue a seasonal bulletin","Publish six observations for two public trust.",0,9,V("days")<6?"Collect six readings.":null,
                    ()=>{Add("days",-6);s.Trust=Math.Min(100,s.Trust+2);Add("bulletins");});
                break;
            }
            case 256:
            {
                if(b==null)
                {
                    if(V("cycle")>0 && Day>=V("cycle"))
                    {
                        int load=V("stress")+((int)CurrentSeason==3?2:0);
                        int rating=(V("medium")==1?4:7)+grade;
                        Set("cycle",0);Set("result",rating-load+8);
                        if(rating<load){Add("cracks");Minute(n,"Test fracture","The coupon cracked before the target load.",-2);}
                        else Add("valid");
                    }
                    break;
                }
                Head("Durability laboratory",$"Specimens {V("samples")} · material {V("medium")} · test day {V("cycle")} · last margin {(V("result")==0?"untested":(V("result")-8).ToString())} · fractures {V("cracks")}\nWood resists {4+grade} load and stone {7+grade}. Winter adds two load at inspection. An approved standard helps repairs.",
                    "Publish both standards",V("wood")>0 && V("stone")>0,V("cracks")>=2?"Document fractures and use a lower load.":null);
                Act("sample","Prepare material samples","Prepare four specimen moulds for timber and stone.",4,10,V("samples")>0?"Use existing moulds.":null,()=>Set("samples",4));
                foreach(int type in new[]{1,2})
                {
                    Resource material=type==1?Resource.Wood:Resource.Stone;
                    Act(type==1?"timber":"masonry","Test "+material,$"Consume two {material} for a two-day test at load {(type==1?4:7)}.",0,
                        V("medium")==type?7:11,V("samples")==0 || V("cycle")>0 || V("valid")>0 || !Stock(material,2)?"Need two local inputs, a mould and a free testing frame.":null,
                        ()=>{Take(material,2);Cool("samples");Set("cycle",Day+2);Set("medium",type);Set("stress",type==1?4:7);});
                }
                Act("light","Reduce the test load","Reduce by two to allow for winter stress.",1,DaysToNextSeason<=2 || CurrentSeason==Season.Winter?12:1,
                    V("cycle")==0?"No pending test.":null,()=>Set("stress",Math.Max(1,V("stress")-2)));
                Act("report","Publish findings","Record a successful standard or document a fracture.",0,14,V("valid")+V("cracks")==0?"No results.":null,()=>{
                    if(V("valid")>0){Cool("valid");Add(V("medium")==1?"wood":"stone");Add("reports");}else Cool("cracks");});
                break;
            }
            case 257:
            {
                var a=InstitutionSite(n,V("a"));var z=InstitutionSite(n,V("z"));
                int Yield(Building plot)=>(int)Math.Clamp(Math.Round(plot.CropStock*10),0,100000);
                if(b==null)
                {
                    if(V("due")==0)break;
                    if(a==null || z==null || Workers(a.Id)!=Workers(z.Id) || Workers(a.Id)==0)
                    {Set("spoiled",1);Set("due",0);Minute(n,"Unmatched fields","The paired farms lost comparable staffing.",-2);break;}
                    if(Day>=V("due"))
                    {
                        Set("result",Math.Sign((Yield(a)-V("first"))-(Yield(z)-V("second")))+2);
                        Set("due",0);Add("comparisons");
                    }
                    break;
                }
                var pair=Sites().Where(x=>x.Kind==B.Farm && Workers(x.Id)>0).GroupBy(x=>Workers(x.Id)).FirstOrDefault(g=>g.Count()>=2)?.Take(2).ToArray();
                Head("Matched field trials",$"Sites #{V("a")} and #{V("z")} · due {V("due")} · comparisons {V("comparisons")} · result {new[]{"pending","second plot","tie","first plot"}[V("result")]}\nCompare change in standing crop over {6-grade} days on two equally staffed farms. Harvest timing changes the observed stock. No crops are removed by the survey.",
                    "Complete three matched field trials",V("comparisons")>=3,V("spoiled")!=0?"Match staffing on two farms to retry.":null);
                Act("plots","Establish trial plots","Fund two paired surveys. Find two equally staffed farms to begin.",5,11,V("trials")>0?"Surveys available.":null,()=>Set("trials",2));
                Act("start","Start paired observations",$"Survey farms #{pair?[0].Id} and #{pair?[1].Id}.",0,V("proofDays")==0?13:0,
                    pair==null || V("trials")==0 || V("due")>0 || V("result")>0?"Requires funding, two matching farms and published results.":null,()=>{
                        Set("a",pair![0].Id);Set("z",pair[1].Id);Set("first",Yield(pair[0]));Set("second",Yield(pair[1]));
                        Set("due",Day+6-grade);Set("spoiled",0);Cool("trials");});
                Act("advice","Issue cultivation advice","Apply a measured advantage to future harvests. A tie builds research instead.",1,16,
                    V("result")==0?"Wait for results.":null,()=>{Set("method",V("result"));Set("result",0);});
                Act("reset","Discard an invalid trial","Close the failed comparison without changing farm orders.",0,14,V("spoiled")==0?"No invalid trial.":null,()=>Set("spoiled",0));
                break;
            }
            case 258:
            {
                var colony=WildById(V("wild"));
                bool seen=colony!=null && CanTrack(n.Id,colony) && colony.Count>0;
                if(b==null)
                {
                    if(V("watch")==0 || V("wild")==0)break;
                    Cool("watch");
                    if(!seen){Add("missed");break;}
                    Set("latest",colony!.Count);Add("sightings");Cool("missed");break;
                }
                var candidate=NearbyWild(n.Capital,45+grade*10).Where(x=>x.Count>0 && x.Plant==null && CanTrack(n.Id,x)).MaxBy(x=>x.Count);
                Head("Non-invasive census",$"Subject {(seen?colony!.Name:"out of sight")} · baseline {V("base")} · last count {V("latest")} · sightings {V("sightings")} · watch days {V("watch")}\nChoose a known animal group with wildlife enabled. Only observable animals enter the log. The team takes no specimens.",
                    "Publish three wildlife records",V("records")>=3,V("missed")>=3?"The tracked group has left observation range.":null);
                Act("watch","Commission a wildlife watch",$"Provide {6+grade} days of observation equipment.",4,candidate!=null?11:0,
                    V("watch")>0?"Watch already funded.":null,()=>Set("watch",6+grade));
                Act("track","Track a known group",$"Designate {candidate?.Name} and take its first count.",0,V("wild")==0 || !seen?14:0,
                    candidate==null || V("watch")==0 || candidate==colony?"Need equipment and another visible animal group.":null,()=>{
                        Set("wild",candidate!.Id);Set("base",candidate.Count);Set("latest",candidate.Count);Set("missed",0);Set("sightings",0);});
                Act("record","Publish a field record",$"Report the observed change of {V("latest")-V("base")}. Begin a fresh interval.",0,16,
                    V("sightings")<3?"Obtain three daily sightings.":null,()=>{Set("recordedGroup",V("wild"));Set("base",V("latest"));Set("sightings",0);Add("records");});
                Act("stand","Withdraw the observers","Retain published records and close the watch.",0,V("missed")>=3?18:0,V("wild")==0?"No subject.":null,
                    ()=>{Set("wild",0);Set("watch",0);Set("sightings",0);Set("missed",0);});
                break;
            }
            case 259:
            {
                int key=V("forest");
                if(b==null)
                {
                    if(key==0 || key>Terrain.Deposits.Count)break;
                    var grove=Terrain.Deposits[key-1];
                    if(DaysToNextSeason!=6)break;
                    int camps=Sites().Count(x=>x.Kind==B.LumberCamp && x.Position.DistanceTo(grove.Position)<grove.Radius+8);
                    int change=(V("buffer")>0?2:-2)+(CurrentSeason==Season.Winter?-2:1)-Math.Min(4,camps);
                    Set("ants",Math.Clamp(V("ants")+change,0,60));Add("seasons");Cool("buffer");
                    if(V("ants")==0){Set("forest",0);Set("buffer",0);Add("losses");Minute(n,"Colony dispersed","The forest survey lost its subject.",-3);}
                    break;
                }
                int habitat=Terrain.Deposits.FindIndex(x=>x.Kind==DepositKind.Forest && x.Position.DistanceTo(n.Capital)<=50+10*grade &&
                    VisibilityAt(n.Id,x.Position)!=Sight.Unexplored);
                string where=key>0 && key<=Terrain.Deposits.Count?$"{Terrain.Deposits[key-1].Position.X:0}, {Terrain.Deposits[key-1].Position.Y:0}":"none";
                Head("Forest colony notebook",$"Grove {where} · activity {V("ants")}/60 · buffer seasons {V("buffer")} · surveys {V("seasons")} · observations {V("notes")}\nThis local ant colony changes with winter and neighbouring lumber camps. Protected woodland pauses timber gathering. Record activity once per season.",
                    "Document six seasons of colony activity",V("notes")>=6,V("losses")>0?"Restore a buffer around a newly located colony.":null);
                Act("survey","Survey for colonies","Fund a search of known forests near the capital.",3,habitat>=0?10:0,V("survey")+key>0?"Survey already active.":null,()=>Set("survey",1));
                Act("locate","Locate a nest",habitat<0?"Explore nearby woodland.":$"Record the ant colony at {Terrain.Deposits[habitat].Position.X:0}, {Terrain.Deposits[habitat].Position.Y:0}.",0,12,
                    habitat<0 || V("survey")==0?"Need a funded survey and a known forest.":null,()=>{
                        Set("forest",habitat+1);Set("survey",0);Set("ants",10+(int)Math.Min(10,Terrain.Deposits[habitat].Radius));Set("observed",V("seasons"));});
                Act("protect","Set a timber exclusion zone",$"Protect this grove for {2+grade} seasons.",2,14,
                    key==0 || V("buffer")>0?"Requires an unprotected colony.":null,()=>{Set("buffer",2+grade);Cool("losses");});
                Act("note","Record colony activity","Add a seasonal notebook entry without disturbing the nest.",0,12,key==0 || V("observed")==V("seasons")?"Wait for the next survey.":null,
                    ()=>{Set("observed",V("seasons"));Add("notes");Minute(n,"Colony activity",$"{CurrentSeason} · index {V("ants")} at {where}.");});
                Act("reopen","Reopen the grove","Remove the timber exclusion zone.",0,0,V("buffer")==0?"No restriction.":null,()=>{
                    Set("buffer",0);if(V("proofDays")>0)new FieldEvidence(this,n,grade).Cancel();});
                break;
            }
            case 260:
            {
                var site=State.Ruins.GetValueOrDefault(V("ruin"));
                var guide=Fellow(V("guide"));
                bool accessible=site!=null && site.RestoredBy==0 && VisibilityAt(n.Id,site.Position)==Sight.Visible;
                if(b==null)
                {
                    if(V("ruin")==0)break;
                    if(!accessible || guide==null || V("packs")==0)
                    {Set("ruin",0);Set("aborted",1);Minute(n,"Field team recalled","The guide, site access or provisions were lost.",-2);break;}
                    Cool("packs");
                    if(Day>=V("return"))
                    {
                        Set("find",site!.Id);Set("ruin",0);Set("aborted",0);
                        Minute(n,"Recovered field record",$"{guide.PersonalName} documented {site.Kind}, lost on day {site.Day}. The ruin remains available for reconstruction.",2);
                    }
                    break;
                }
                var target=State.Ruins.Values.Where(x=>x.RestoredBy==0 && VisibilityAt(n.Id,x.Position)==Sight.Visible &&
                    !Enumerable.Range(0,8).Any(i=>V("collection"+i)==x.Id)).MinBy(x=>x.Position.DistanceTo(n.Capital));
                var recruit=Staff().MaxBy(x=>x.Health);
                int days=target==null?0:Math.Clamp(2+(int)(target.Position.DistanceTo(n.Capital)/(25+grade*8)),2,10);
                if(target!=null && guide!=null && V("trained")==guide.Id)days--;
                Head("Mobile field team",$"Guide {guide?.PersonalName} · packs {V("packs")} · ruins #{V("ruin")} · return {V("return")} · exhibits {V("exhibits")}\nSend a survey party to a visible ruin. Recover a documented artefact for the gallery without consuming salvage or cancelling reconstruction.",
                    "Curate four different sites",V("exhibits")>=4,V("aborted")>0?"Recommission the field team and find a visible ruin.":null);
                Act("team","Commission a field team",$"Name {recruit?.PersonalName} as guide. Equip ten days of work. The team may rehearse at home before a ruin is visible.",6,
                    V("proofDays")==0 && (target!=null || guide==null && V("trained")==0)?11:0,
                    recruit==null || V("ruin")>0 || guide!=null && V("packs")>=10 && V("aborted")==0?"Need a free civilian and a vacant or depleted team.":null,
                    ()=>{Set("guide",recruit!.Id);Set("packs",10);Set("aborted",0);});
                Act("dig","Recover an artefact",$"Visit {target?.Kind} #{target?.Id}. Keep the site visible for {days} days.",0,14,
                    target==null || V("packs")<days || guide==null || V("find")+V("ruin")>0 || V("exhibits")>=8?"Need provisions, a guide, a new ruin and room in the gallery.":null,
                    ()=>{Set("ruin",target!.Id);Set("return",Day+days);});
                Act("display","Curate the find","Record provenance in one of eight gallery cases.",2,17,V("find")==0 || V("exhibits")>=8?"No find or case.":null,
                    ()=>{Set("collection"+V("exhibits"),V("find"));Set("find",0);Add("exhibits");});
                Act("recall","Recall the party","Return without a find. Keep unused provisions.",0,0,V("ruin")==0?"No active fieldwork.":null,()=>Set("ruin",0));
                break;
            }
            case 261:
            {
                var linguist=Fellow(V("linguist"));
                if(b==null)
                {
                    Cool("delay");
                    if(V("linguist")!=0 && linguist==null){Set("linguist",0);Set("vacancy",1);}
                    break;
                }
                var author=Staff().OrderByDescending(c=>c.CommunityCulture.HasValue).ThenByDescending(c=>c.Age).FirstOrDefault();
                int mask=V("languages");
                var subject=Enum.GetValues<Culture>().Where(language=>Staff().Any(c=>c.Speaks(language)) && (mask&(1<<(int)language))==0)
                    .Select(x=>(Culture?)x).FirstOrDefault();
                var partner=State.Nations.Where(x=>HasDiplomacy && ValidParties(n.Id,x.Id) && !MayFight(n.Id,x.Id) &&
                    LiveTreaties(n.Id,x.Id,TreatyKind.ResearchPact).Any() && (mask&(1<<(int)FoundingCulture(x.Id)))!=0).MinBy(x=>Attitude(x.Id,n.Id).Trust);
                Head("Dictionary and interpreters",$"Compiler {linguist?.PersonalName} · records {V("entries")} · dialogues {V("dialogues")} · interval {V("delay")}\nDocument languages spoken by real residents. Translate for a research partner whose founding language appears in the dictionary. Local classes remain available without diplomacy.",
                    "Translate three diplomatic sessions",V("dialogues")>=3,V("vacancy")>0?"Choose a new compiler.":null);
                Act("lexicon","Compile a lexicon",$"Employ {author?.PersonalName} and supply the academy.",4,12,author==null || linguist!=null?"A compiler is already appointed or unavailable.":null,
                    ()=>{Set("linguist",author!.Id);Set("vacancy",0);});
                Act("document","Record "+(subject?.ToString()??"a language"),"Publish a glossary with a willing local speaker.",0,13,
                    subject==null || linguist==null?"Requires a compiler and a new spoken language.":null,
                    ()=>{Set("languages",mask|(1<<(int)subject!.Value));Add("entries");});
                Act("translate","Interpret a session",$"Assist {partner?.Profile?.Name}. Increase their trust by three.",2,16,linguist==null || partner==null || V("delay")!=0?"Need a documented partner language, active research pact and free interpreter.":null,
                    ()=>{ChangeRelation(partner!.Id,n.Id,3,-1,"Interpreted research meeting");Add("dialogues");Set("delay",8-grade);});
                Act("class","Host a language class","Increase integration for a student of a documented language.",1,9,
                    !Staff().Any(c=>c.LearningLanguage is {} lesson && (mask&(1<<(int)lesson))!=0 && c.Integration<.9f) || linguist==null?"No suitable student.":null,()=>{
                        var student=Staff().First(c=>c.LearningLanguage is {} lesson && (mask&(1<<(int)lesson))!=0 && c.Integration<.9f);
                        student.Integration=Math.Min(.99f,student.Integration+.08f);Add("lessons");});
                break;
            }
            case 262:
            {
                var scholar=Fellow(V("mentor"));var rival=Fellow(V("rival"));
                if(b==null)
                {
                    if(V("forum")==0)break;
                    if(scholar==null || rival==null || Day>V("forum"))
                    {Set("forum",0);Add("schism");Minute(n,"Public argument","The debate ended without a judgement.",-3);}
                    break;
                }
                var mentor=Staff().MaxBy(c=>c.Age);
                var challenger=Staff().Where(c=>c!=scholar).MaxBy(c=>c.Happiness);
                Head("Rival schools",$"Teacher {scholar?.PersonalName} · challenger {rival?.PersonalName} · closes {V("forum")} · decisions {V("debates")}\nCivic duty promotes building at a cost to trade. Free inquiry advances research at a cost to influence. A hearing needs two different teachers.",
                    "Hear both schools twice",V("inquiry")>=2 && V("duty")>=2,V("schism")>0?"An abandoned hearing has split the schools.":null);
                Act("school","Endow a school",$"Invite {mentor?.PersonalName} to chair the public disputation.",5,12,
                    mentor==null || scholar!=null?"A vacant chair and a resident are required.":null,()=>Set("mentor",mentor!.Id));
                Act("debate","Invite a challenger",$"Hear {challenger?.PersonalName} for up to {3+grade} days.",1,V("proofDays")==0?10:0,
                    scholar==null || challenger==null || V("forum")!=0?"Requires two different scholars and an open calendar.":null,()=>{
                        Set("rival",challenger!.Id);Set("forum",Day+3+grade);});
                foreach(int side in new[]{1,2})
                {
                    string key=side==1?"duty":"inquiry";
                    Act(key,side==1?"Uphold civic duty":"Protect free inquiry","Adopt this position until a future judgement. Settle one schism.",0,
                        V(key)<=V(side==1?"inquiry":"duty")?15:9,V("forum")==0 || rival==null || scholar==null?"No active hearing.":null,()=>{
                            Set("position",side);Add(key);Add("debates");Set("forum",0);Cool("schism");});
                }
                break;
            }
            case 263:
            {
                var scout=Competitor(n,V("scout"));
                Point marker=new(V("east")-10000,V("north")-10000);
                if(b==null)
                {
                    if(V("end")==0)break;
                    if(scout==null || Day>V("end"))
                    {Set("end",0);Add("failures");Minute(n,"Party overdue","The nominated explorer did not complete the survey.",-3);}
                    else if(scout.Position.DistanceTo(marker)<=8 && VisibilityAt(n.Id,marker)==Sight.Visible)
                    {Set("end",0);Add("returns");Set("lastMarker",V("returns"));Cool("failures");Minute(n,"Field survey",$"{scout.PersonalName} reached the expedition marker.",4);}
                    break;
                }
                var person=Trials(n).OrderByDescending(x=>x.Unit==UnitKind.Scout).FirstOrDefault();
                // Choose a coordinate beyond current sight. No route search or hidden
                // terrain query is performed by a preview. Unknown ground can be impassable.
                Point? target=null;
                if(person!=null)
                    for(int i=0;i<24;i++)
                    {
                        var candidate=person.Position+Point.Polar((i+V("bearing"))*MathF.Tau/12,i<12?36:58);
                        candidate=new(MathF.Round(candidate.X),MathF.Round(candidate.Y));
                        if((!HasReconnaissance || VisibilityAt(n.Id,candidate)==Sight.Unexplored) && candidate.Length<=n.Capital.Length+60)
                        {target=candidate;break;}
                    }
                string coords=V("end")==0?"unset":$"{marker.X}, {marker.Y}";
                Head("Beyond the survey line",$"Explorer {scout?.PersonalName} · marker {coords} · deadline {V("end")} · returns {V("returns")}\nMove the named explorer within eight tiles and see the marker. With reconnaissance disabled, conduct an open-map traverse. Change bearing if a crossing proves impossible.",
                    "Bring back three surveys",V("returns")>=3,V("failures")>=2?"Overdue parties need support.":null);
                Act("expedition","Finance an expedition","Equip two survey parties. Movement orders remain with the commander.",6,12,V("packs")!=0?"Equipment still available.":null,
                    ()=>Set("packs",2));
                Act("assign","Assign the explorer",$"Send {person?.PersonalName} towards {target?.X}, {target?.Y} using ordinary movement orders.",0,V("proofDays")==0?13:0,
                    person==null || target==null || V("packs")==0 || V("end")>0?"Need a funded party and an unassigned marker.":null,()=>{
                        Set("lastMarker",0);Set("scout",person!.Id);Set("east",10000+(int)target!.Value.X);Set("north",10000+(int)target.Value.Y);
                        Set("end",Day+9+grade);Cool("packs");Set("bearing",(V("bearing")+1)%12);});
                Act("recall","Change bearing","Recall a party without overriding orders. Rotate the next survey line.",0,0,null,()=>{
                    Set("end",0);Set("bearing",(V("bearing")+1)%12);});
                Act("relief","Fund field support","Remove one failed survey and return a pack.",3,15,V("failures")==0 || V("packs")>=2?"Need a failed survey and pack space.":null,
                    ()=>{Cool("failures");Add("packs");});
                break;
            }
            case 264:
            {
                var first=Fellow(V("entry1"));var second=Fellow(V("entry2"));
                if(b==null)
                {
                    if(V("close")!=0 && Day>V("close"))
                    {Set("close",0);Add("cancelled");Minute(n,"Unawarded challenge","The competition expired without a prize.",-2);}
                    break;
                }
                var maker=Staff().OrderByDescending(c=>c.Workplace!=0).ThenByDescending(c=>c.Happiness).FirstOrDefault();
                var peer=Staff().Where(c=>c!=maker).MaxBy(c=>c.Age);
                Head("Citizen challenge",$"Entries {first?.PersonalName} and {second?.PersonalName} · closes {V("close")} · prizes {V("awards")}\nA workshop proposal improves industry. A household proposal improves housing. Each winning inventor receives five gold. Resolve the contest before the deadline.",
                    "Reward three new inventions",V("awards")>=3,V("cancelled")!=0?"A challenge closed without an award.":null);
                Act("challenge","Announce a challenge",$"Invite {maker?.PersonalName} and {peer?.PersonalName} to compete for {4+grade} days.",4,12,
                    maker==null || peer==null || V("close")!=0?"Needs two different civilians and no open contest.":null,()=>{
                        Set("entry1",maker!.Id);Set("entry2",peer!.Id);Set("close",Day+4+grade);});
                foreach(int entry in new[]{1,2})
                {
                    var winner=entry==1?first:second;
                    Act(entry==1?"workshop":"housing","Award "+(entry==1?"workshop tooling":"household insulation"),$"Pay {winner?.PersonalName} five gold. Licence this design in place of the current one.",5,
                        (entry==2)==(s.Census.Unhoused>0)?15:10,V("close")==0 || winner==null?"No eligible submission.":null,()=>{
                            winner!.Wealth+=5;Set("patent",entry);Set("winner",winner.Id);Set("otherFinalist",V("entry"+(3-entry)));Add("awards");Set("close",0);Cool("cancelled");});
                }
                Act("withdraw","Decline both entries","Close the tender and lose two trust.",0,0,V("close")==0?"No live tender.":null,()=>{
                    s.Trust=Math.Max(0,s.Trust-2);Set("close",0);});
                break;
            }
            case 265:
            {
                var author=Fellow(V("author"));var referee=Fellow(V("reviewer"));
                int Reading()=>Math.Clamp((int)MathF.Round(n.MealCoverage*100),0,100);
                if(b==null)
                {
                    if(V("due")==0 || Day<V("due"))break;
                    bool ok=author!=null && referee!=null && author!=referee && Math.Abs(Reading()-V("reading"))<=5;
                    Set("due",0);
                    if(ok){Set("passed",1);Add("replications");Cool("failed");}
                    else {Set("author",0);Set("reviewer",0);Add("failed");Minute(n,"Replication rejected","The reading drifted or the team changed.",-3);}
                    break;
                }
                var origin=Staff().MaxBy(c=>c.Happiness);
                var other=Staff().Where(c=>c!=author).MaxBy(c=>c.Age);
                Head("Independent replication",$"Author {author?.PersonalName} · referee {referee?.PersonalName} · reading {V("reading")}% · current {Reading()}% · due {V("due")}\nThe academy requires an independent repetition of its nutrition survey before applying the findings. Readings must agree within five percentage points.",
                    "Replicate and adopt three findings",V("adopted")>=3,V("failed")!=0?"A failed study needs fresh evidence.":null);
                Act("protocol","Register a protocol",$"Have {origin?.PersonalName} record current meal coverage.",3,12,
                    origin==null || author!=null || V("due")+V("passed")>0?"Resolve the previous protocol first.":null,
                    ()=>{Set("author",origin!.Id);Set("reading",Reading());Set("reviewer",0);});
                Act("repeat","Request independent replication",$"Invite {other?.PersonalName} to repeat the survey in {6-grade} days.",2,14,
                    author==null || other==null || V("due")+V("passed")>0?"Require an author and different civilian reviewer.":null,
                    ()=>{Set("reviewer",other!.Id);Set("due",Day+6-grade);});
                Act("adopt","Adopt the verified findings","Improve food production and research with a replicated protocol.",0,17,
                    V("passed")==0 || V("proofDays")!=0?"Complete replication and any requested third reading before adoption.":null,()=>{Set("passed",0);Set("author",0);Set("reviewer",0);Add("adopted");});
                Act("retract","Retract the protocol","Discard the entire trial. Lose two trust.",0,0,V("author")==0?"No registered study.":null,
                    ()=>{Set("author",0);Set("reviewer",0);Set("due",0);Set("passed",0);s.Trust=Math.Max(0,s.Trust-2);});
                break;
            }
        }
        if(b!=null)new FieldEvidence(this,n,grade,b).Laboratory(Staff);
        else if(V("proofDays")>0)new FieldEvidence(this,n,grade).Review();
    }
}

internal static class SeatLaboratoryRules
{
    internal static void Validate(SeatState s)
    {
        SeatScienceEvidence.Validate(s);
        int V(string key)=>s.Read(key);
        foreach(var (key,value) in s.Accounts)
        {
            int cap=key switch
            {
                "passed" or "fault" or "alert" or "valid" or "spoiled" or "survey" or "aborted" or "vacancy"=>1,
                "position" or "mode" or "medium" or "trials" or "patent"=>2,
                "method"=>3,"samples"=>4,"exhibits"=>8,"bearing"=>11,
                "languages"=>63,"ants"=>60,"reading"=>100,"result"=>s.Number==257?3:24,
                _=>int.MaxValue
            };
            if(value<0 || value>cap)throw new InvalidDataException($"Invalid {key} for programme {s.Number}.");
        }
        if(s.Number==265 && V("author")!=0 && V("author")==V("reviewer") ||
           s.Number==257 && V("due")!=0 && V("a")==V("z") ||
           s.Number==264 && V("close")!=0 && V("entry1")==V("entry2"))
            throw new InvalidDataException("Research requires independent participants.");
    }
}

public sealed partial class NationPolicy
{
    private static void LaboratoryEffects(SeatState s,Action<E,float> change)
    {
        int V(string key)=>s.Read(key);
        switch(s.Number)
        {
            case 254:if(V("mode")!=0)change(V("mode")==1?E.Hauling:E.Industry,.13f);
                change(E.Repairs,-.08f*V("fault"));break;
            case 255:change(E.Happiness,V("alert")>0?-4:Math.Min(4,V("clean")));break;
            case 256:change(E.Repairs,.03f*Math.Clamp(V("reports")-V("cracks"),-5,5));break;
            case 257:if(V("method")!=0)change(V("method")==2?E.Research:E.Harvest,.12f);break;
            case 258:change(E.Scouting,.04f*Math.Min(4,V("records")));break;
            case 259:change(E.Research,.02f*Math.Clamp(V("notes")-V("losses"),-4,6));break;
            case 260:change(E.Influence,.02f*V("exhibits"));break;
            case 261:change(E.Trade,.025f*Math.Min(6,V("entries")));break;
            case 262:if(V("position")==1){change(E.CivicBuilding,.16f);change(E.Trade,-.06f);}
                if(V("position")==2){change(E.Research,.12f);change(E.Influence,-.06f);}
                change(E.Happiness,-Math.Min(4,V("schism")));break;
            case 263:change(E.March,.025f*Math.Clamp(V("returns")-V("failures"),-4,5));break;
            case 264:if(V("patent")>0)change(V("patent")==1?E.Industry:E.Housebuilding,.13f);break;
            case 265:change(E.Food,.02f*Math.Min(5,V("adopted")));change(E.Research,.025f*Math.Clamp(V("adopted")-V("failed"),-4,5));break;
        }
    }
}
