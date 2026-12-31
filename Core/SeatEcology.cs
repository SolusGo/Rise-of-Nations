using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Timber orders and autonomous camps obey the same locally designated conservation areas.
    private float ManagedTimber(int nation,Point point)
    {
        var s=State.Nations[nation].Seat;
        if(s.Number is not (536 or 539 or 541 or 547))return 1;
        int count=s.Number==547?s.Read("length"):1;
        for(int i=0;i<count;i++)
        {
            int key=s.Read(i==0?"forest":"forest"+i)-1;
            if((uint)key>=Terrain.Deposits.Count)continue;
            var tree=Terrain.Deposits[key];
            if(tree.Kind!=DepositKind.Forest||point.DistanceTo(tree.Position)>tree.Radius+10)continue;
            return s.Number switch
            {
                536=>s.Read("open")>0?.72f:0,
                539=>s.Read("active")>0?.35f:1,
                541=>s.Read("growth")>0?0:s.Read("canopy")>0?1.25f:1,
                _=>.35f
            };
        }
        return 1;
    }
    private void EcologyBoard(Nation n,SeatBoard b)=>new Stewardship(this,n,b).Ecology();
    private void EcologyDay(Nation n)=>new Stewardship(this,n,null).Ecology();
    private sealed partial class Stewardship
    {
        void Environment(string title,string description,string badge,bool earned,string warning)
        {
            string period=era switch{0=>"Local stewardship",1=>"Survey ledgers",2=>"Conservation districts",3=>"Regional monitoring",_=>"Ecological modelling"};
            b!.Describe(title,$"{period} · {SeasonNow} · pressure {R("stress")}/12\n{description}");
            b.Badge(badge,earned);if(Crisis)b.Warn(warning);
        }
        int Woodland(int except=0,int link=0)
        {
            var deposits=sim.Terrain.Deposits;
            for(int i=0;i<deposits.Count;i++)
            {
                var forest=deposits[i];if(forest.Kind!=DepositKind.Forest||i+1==except||!sim.ScienceVisible(n,forest.Position))continue;
                if(link>0)
                {
                    if(link>deposits.Count||deposits[link-1].Position.DistanceTo(forest.Position)>48)continue;
                    if(Enumerable.Range(0,R("length")).Any(k=>R(k==0?"forest":"forest"+k)==i+1))continue;
                }
                return i+1;
            }
            return 0;
        }
        string WoodName(int id)=>id>0&&id<=sim.Terrain.Deposits.Count?ScienceLocation(sim.Terrain.Deposits[id-1].Position):"no visible forest";
        void Decay(string key){if(R(key)>0)Add(key,-1);}
        public void Ecology()
        {
            if(b==null)ReviewEnvironment();
            switch(s.Number)
            {
                case 536:
                {
                    if(b==null)
                    {
                        if(R("forest")==0)break;
                        if(R("open")>0){Decay("open");Move("cover",-2);if(R("open")==0){Add("cycles");Set("rest",4);}}
                        else{Decay("rest");Move("cover",1);}
                        break;
                    }
                    int forest=Woodland(R("forest"));
                    Environment("The wardens’ boundary",$"Forest {WoodName(R("forest"))} · cover {R("cover")}/12 · cutting days {R("open")} · protected days {R("rest")}.",
                        "Three harvest rotations",R("cycles")>=3,"Close the woodland to cutting.");
                    Choice("plan","Draw a forest plan","Approve a rotation of reduced timber harvests and closures.",4,8,()=>Set("plan",1),R("plan")>0?"Plan approved.":null);
                    Choice("protect","Protect "+WoodName(forest),"Close a visible woodland to timber gathering until a permit is issued.",2,R("forest")==0?8:0,()=>{
                        Set("forest",forest);Set("cover",12);
                    },R("plan")==0||forest==0||R("open")+R("rest")>0?"Need a plan and a new visible woodland outside a rotation.":null);
                    Choice("permit","Issue a two-day permit","Allow limited extraction, followed by four days of protection.",2,7,()=>Set("open",2),
                        R("cover")<10||R("open")+R("rest")>0?"Restore cover to ten and wait for the closure to end.":null);break;
                }
                case 537:case 538:
                {
                    bool rescue=s.Number==537;
                    var wild=sim.HasFood?sim.Food.Wildlife.FirstOrDefault(g=>g.Id==R("animal")&&g.Count>0&&g.Role==WildRole.Hunt):null;
                    var guest=Worker("guide");
                    if(b==null)
                    {
                        if(!Booked)break;
                        if(guest==null||R("animal")>0&&wild==null){Outcome(false,"Shelter closed","","The keeper or animals left.",rescue?"rescues":"cared");break;}
                        if(Due)
                        {
                            if(wild!=null){wild.Pressure=Math.Max(0,wild.Pressure-1);wild.Recruitment=Math.Min(.95f,wild.Recruitment+.1f);}
                            Thank(guest);Outcome(true,"Care complete",wild?.Name??"Local shelter animals","",(rescue?"rescues":"cared"));
                        }
                        break;
                    }
                    var target=sim.HasFood?sim.Food.Wildlife.Where(g=>g.Role==WildRole.Hunt&&g.Count>0&&g.Position.DistanceTo(n.Capital)<=90&&sim.ScienceVisible(n,g.Position))
                        .OrderByDescending(g=>g.Pressure+g.Position.DistanceTo(g.Home)/10).ThenBy(g=>g.Id).FirstOrDefault():null;
                    var donor=Willing().Where(c=>c.Wealth>=3&&c.Id!=R("donor")).OrderByDescending(c=>c.Wealth).FirstOrDefault();
                    var keeper=Willing().FirstOrDefault();
                    Environment(rescue?"The protected range":"The donation shelter",$"Keeper {guest?.PersonalName??"vacant"} · {(sim.HasFood?target?.Name??"find visible wildlife":"local shelter case")} · donations {R("fund")} · care until {R("due")}.",
                        "Three completed placements",R(rescue?"rescues":"cared")>=3,"Recruit a new keeper.");
                    Choice(rescue?"refuge":"shelter",rescue?"Charter a refuge":"Open a shelter","Reserve a staffed recovery area.",rescue?5:4,8,()=>Set("open",1),R("open")>0?"Area established.":null);
                    if(!rescue)Choice("donate","Collect a donation","A willing citizen contributes one surplus gold.",0,R("fund")==0?8:0,()=>{
                        donor!.Wealth-=1;Add("fund");Set("donor",donor.Id);
                    },R("open")==0||donor==null||R("fund")>=6?"Need a willing donor and room in the fund.":null);
                    Choice("care","Begin supervised care","Use two surplus food. Protect enrolled wildlife from hunting for three days.",R("fund")>0?0:2,7,()=>{
                        Pay(Resource.Food,2);
                        if(!rescue)Set("sponsor",R("fund")>0?R("donor"):0);
                        Decay("fund");Set("animal",target?.Id??0);Set("guide",keeper!.Id);Set("due",Day+3);
                    },R("open")==0||keeper==null||Booked?"Require an open shelter and an available keeper.":sim.HasFood&&target==null?"Locate a living group in range.":!Surplus(2)?"Maintain the national food reserve.":null);
                    Choice("review","Review keeper duties","Reduce pressure and end an inactive placement.",1,9,()=>Risk(-6),Booked||!Crisis?"Require an interrupted placement.":null);break;
                }
                case 539:
                {
                    if(b==null)
                    {
                        if(R("active")>0)
                        {
                            Decay("active");
                            if(R("active")==0)
                            {
                                if(R("extension")==1){Add("days",6);Set("extension",0);}
                                else{Add("agreements");Add("days",R("goal"));}
                            }
                        }
                        break;
                    }
                    int forest=Woodland(R("forest"));if(forest==0)forest=R("forest");
                    Environment("The conservation treaty",$"Target {R("goal")} days · active {R("active")} days · protected total {R("days")} · forest {WoodName(R("forest"))}.",
                        "Two protected seasons",R("days")>=12,"Replace a lapsed agreement.");
                    Choice("target","Set a protection target","Require six days of limited timber production at one woodland.",4,7,()=>Set("goal",6),R("goal")>0?"Target set.":null);
                    Choice("extend","Double the target","Commit to twelve protected days.",1,4,()=>Set("goal",12),R("goal")!=6||R("active")>0?"Set the initial target before signing.":null);
                    Choice("sign","Sign for "+WoodName(forest),"Reduce local timber output to 35 percent for the term.",2,8,()=>{Set("forest",forest);Set("active",R("goal"));},
                        forest==0||R("goal")==0||R("active")>0?"Need visible woodland and an unsigned target.":null);break;
                }
                case 540:
                {
                    if(b==null){if(R("park")>0&&R("tour")==0)Move("habitat",1);Decay("tour");break;}
                    int party=R("gate")>0?4:2;
                    Environment("The visitor reserve",$"Facilities {R("gate")}/1 · habitat {R("habitat")}/12 · visitors {R("visitors")} · tours {R("tours")}.",
                        "Twenty visitors and a healthy park",R("visitors")>=20&&R("habitat")>=8,"Restore the habitat before reopening.");
                    Choice("park","Survey a park","Open a small reserve for groups of two.",5,8,()=>{Set("park",1);Set("habitat",12);},R("park")>0?"Park surveyed.":null);
                    Choice("gate","Build a visitor shelter","Spend three wood to double party size and visitor pressure.",3,6,()=>{Pay(Resource.Wood,3);Set("gate",1);},R("park")==0||R("gate")>0||!Has(Resource.Wood,3)?"Need an undeveloped park and three wood.":null);
                    Choice("tour","Guide a party","Reduce habitat by "+party+" and close the trail for two days.",1,7,()=>{
                        Add("visitors",party);Add("tours");Move("habitat",-party);Set("tour",2);if(R("habitat")<3)Risk(6);
                    },R("park")==0||R("tour")>0||R("habitat")<party?"Rest the trail or restore habitat.":null);
                    Choice("rest","Restore the park","Recover habitat and reduce pressure.",2,R("habitat")<5?9:0,()=>{Move("habitat",5);Risk(-6);},R("park")==0||R("habitat")==12?"No restoration needed.":null);break;
                }
                case 541:
                {
                    if(b==null)
                    {
                        if(R("growth")>0)
                        {
                            if(!Winter||R("mulch")>0)Decay("growth");
                            if(R("growth")==0){Set("canopy",12);Add("stands");Set("mulch",0);}
                        }
                        else Decay("canopy");
                        break;
                    }
                    int woodland=Woodland();
                    Environment("The renewal plots",$"Seedlings {R("seed")} · forest {WoodName(R("forest"))} · growing days {R("growth")} · mature canopy {R("canopy")} days.",
                        "Three mature stands",R("stands")>=3,"Protect seedlings through winter.");
                    Choice("nursery","Open a tree nursery","Raise three batches of seedlings.",5,7,()=>Set("seed",3),R("seed")>0?"Seedlings available.":null);
                    Choice("plant","Replant "+WoodName(woodland),"Close the plot during six growing days. Mature woodland yields extra timber for twelve days.",2,8,()=>{
                        Decay("seed");Set("forest",woodland);Set("growth",6);
                    },woodland==0||R("growth")+R("canopy")>0||R("seed")==0?"Need visible woodland, seedlings and an open plot.":null);
                    Choice("mulch","Protect winter seedlings","Consume two timber to keep the plot growing in winter.",1,Winter?9:0,()=>{Pay(Resource.Wood,2);Set("mulch",1);},
                        R("growth")==0||R("mulch")==1||!Has(Resource.Wood,2)?"Need growing seedlings and two timber.":null);break;
                }
                case 542:
                {
                    var town=Town();
                    if(b==null)
                    {
                        if(R("protection")>0&&SeasonIndex>=R("start"))
                        {
                            bool success=town!=null&&SeasonIndex==R("start");
                            if(success){Set("prepared",town!.Id);Set("seasonAt",SeasonIndex);MandateLoyalty(town,3);Add("seasons");Risk(-3);}else Risk(6);
                            Set("protection",0);
                        }
                        break;
                    }
                    var region=sim.VotingTowns(n).OrderByDescending(t=>t.Residents).FirstOrDefault();
                    var season=(Season)((SeasonIndex+1)%4);
                    Environment("The adaptation calendar",$"Region {town?.Name??"none"} · upcoming {season} · readiness {R("protection")} · seasons prepared {R("seasons")}.",
                        "A full year of preparations",R("seasons")>=4,"Replace the abandoned regional plan.");
                    Choice("climate","Convene the climate council","Appoint the regional planners.",4,8,()=>Set("open",1),R("open")>0?"Council appointed.":null);
                    Choice("region","Designate "+(region?.Name??"a settlement"),"Give priority to the most populous eligible region.",1,7,()=>Set("town",region!.Id),R("open")==0||region==null||town==region||R("protection")>0?"Finish the pending plan before choosing a different eligible settlement.":null);
                    Choice("adapt","Prepare for "+season,season switch{Season.Winter=>"Insulate houses.",Season.Summer=>"Arrange shade and water.",Season.Spring=>"Clear drainage.",_=>"Protect granaries."},3,9,()=>{
                        Set("start",SeasonIndex+1);Set("protection",1+(int)season);
                    },town==null||R("protection")>0?"Choose a region without a pending plan.":null);break;
                }
                case 543:
                {
                    if(b==null)
                    {
                        if(R("budget")==0)break;
                        int draw=R("fields")+R("homes");
                        if(Day%6==1)Set("water",12);
                        if(draw>R("water")&&draw<=R("water")+R("cistern"))
                        {int use=draw-R("water");Add("water",use);Add("cistern",-use);Add("draws");}
                        if(draw<=R("water")){Add("water",-draw);if(draw==1)Add("savings");Risk(-1);}else{Risk(2);Set("fields",0);Set("homes",0);}
                        break;
                    }
                    Environment("The water allocation",$"Seasonal reserve {R("water")}/12 · cistern {R("cistern")}/2 · fields {R("fields")} · homes {R("homes")} · conservation days {R("savings")}.",
                        "Ten low-use days",R("savings")>=10,"The reserve ran dry. Reduce commitments.");
                    Choice("water","Adopt a water budget","Set aside twelve allocations every six days.",3,8,()=>{Set("budget",1);Set("water",12);},R("budget")>0?"Budget active.":null);
                    foreach(string key in new[]{"fields","homes"})
                        Choice(key,"Cycle "+key,"Switch between no water, one unit or two units per day.",1,R("fields")+R("homes")==0?8:0,()=>Set(key,(R(key)+1)%3),
                            R("budget")==0?"Adopt a budget first.":null);
                    Choice("reduce","Ration water","Clear commitments and reduce emergency pressure.",0,9,()=>{Set("fields",0);Set("homes",0);Risk(-5);},!Crisis&&R("fields")+R("homes")<3?"Usage is sustainable.":null);break;
                }
                case 544:
                {
                    var upstream=Site("plant");
                    if(b==null)
                    {
                        if(upstream?.Factory is not {} operation)break;
                        if(R("outlet")>0&&Site("outlet")==null)break;
                        if(operation.Pollution>1){Risk(2);Add("dirty");}else if(operation.Working){Set("cleanSource",upstream.Id);Risk(-2);Add("clean");}
                        break;
                    }
                    // Follow a recorded water connection from the upstream factory to a downstream dock.
                    var outlets=Sites().Where(x=>x.Kind==B.Dock).Take(6).Select(x=>sim.Berth(x.Position)).OfType<Point>().ToList();
                    bool Connected(Building factory)
                    {
                        if(outlets.Count==0)return false;
                        Point? water=sim.Berth(factory.Position);
                        return water is {} origin && outlets.Any(exit=>exit.DistanceTo(origin) is >5 and <=100&&sim.Water.Clear(origin,exit));
                    }
                    var source=Sites().Where(x=>x.Factory!=null&&Connected(x)).OrderByDescending(x=>x.Factory!.Pollution).ThenBy(x=>x.Id).FirstOrDefault();
                    Environment("The upstream watch",$"Factory #{R("plant")} · air load {upstream?.Factory?.Pollution??0:0.0} · clean shifts {R("clean")} · affected days {R("dirty")}.",
                        "Five clean shifts",R("clean")>=5,"Clean the upstream industrial site.");
                    Choice("basin","Survey the basin","Map runoff from industrial sites near local water.",4,8,()=>Set("survey",1),R("survey")>0?"Survey complete.":null);
                    var outlet=source==null?null:Sites().Where(x=>x.Kind==B.Dock).Take(6).FirstOrDefault(x=>WaterLink(source,x));
                    Choice("watch","Watch factory #"+(source?.Id??0),"Track the largest measured industrial load in this catchment.",1,8,()=>{Set("plant",source!.Id);Set("outlet",outlet!.Id);},
                        R("survey")==0||source==null||outlet==null||source==upstream&&R("outlet")==outlet.Id?"Survey a shoreline factory on a water route to a dock.":null);
                    Choice("clean","Fund a cleanup","Consume 2 stone and cut the local pollution load by half.",3,9,()=>{
                        Pay(Resource.Stone,2);upstream!.Factory!.Pollution*=.5f;Risk(-4);
                    },upstream?.Factory==null||upstream.Factory.Pollution<=.1f||!Has(Resource.Stone,2)?"Need a polluted site and two stone.":null);break;
                }
                case 545:
                {
                    var town=Town();
                    if(b==null){Decay("valid");break;}
                    var region=sim.VotingTowns(n).OrderBy(x=>x.Id==R("town")).ThenBy(x=>x.Id).FirstOrDefault();
                    var sites=Sites().Where(x=>town!=null&&x.Settlement==town.Id).ToList();
                    int close=sites.Count(x=>x.Position.DistanceTo(town!.Center)<=24),dirty=sites.Count(x=>x.Factory?.Pollution>1);
                    bool passes=close>=2&&close*4>=3*sites.Count&&dirty==0;
                    Environment("Compact city standards",$"Town {town?.Name??"none"} · core {close}/{sites.Count} buildings · dirty sites {dirty} · certificate {R("valid")} days. Require 75% inside 24 m and clean industry.",
                        "Two certified districts",R("distinct")>=2,"Correct failed inspections before reapplying.");
                    Choice("standard","Adopt city standards","Establish the compact settlement test.",4,8,()=>Set("open",1),R("open")>0?"Standard adopted.":null);
                    Choice("map","Map "+(region?.Name??"a settlement"),"Assess the centre and industrial perimeter.",1,7,()=>Set("town",region!.Id),
                        R("open")==0||region==null||region==town?"Need another eligible settlement.":null);
                    Choice("audit","Inspect the district","Pass to gain a twelve-day certificate. Failure raises pressure.",1,passes?8:0,()=>{
                        if(passes){Add("districts");if(R("last")!=town!.Id)Add("distinct");Set("last",town.Id);Set("valid",12);Risk(-6);}else Risk(3);
                    },town==null||R("valid")>0&&R("last")==town.Id?"Require an uncertified district.":null);break;
                }
                case 546:
                {
                    var mill=Site("mill");var shop=Site("shop");
                    if(b==null)
                    {
                        if(mill==null||shop==null||!sim.SiteOperational(mill)||!sim.SiteOperational(shop))break;
                        if(R("lease")>0){Decay("lease");if(R("lease")==0){if(R("refit")==0)Add("transitions");Set("refit",0);Set("running",1);}}
                        break;
                    }
                    var wind=Sites().Where(x=>x.Kind==B.Windmill).OrderByDescending(x=>sim.Terrain.Height(x.Position)).ThenBy(x=>x.Id).FirstOrDefault();
                    var factory=Sites().Where(x=>x.Kind is B.Toolworks or B.TextileMill && wind!=null&&x.Position.DistanceTo(wind.Position)<=16&&sim.SameShore(x.Position,wind.Position)).FirstOrDefault();
                    Environment("Mechanical power transition",$"Windmill #{R("mill")} · consumer #{R("shop")} · commissioning shifts {R("lease")} · transfers {R("transitions")}. Link a staffed windmill to textiles or tools within sixteen metres.",
                        "A working renewable drive",R("transitions")>0,"Restore both crews before commissioning.");
                    Choice("power","Commission a power survey","Prioritise the highest local mill and a nearby workshop.",6,8,()=>Set("survey",1),R("survey")>0?"Survey active.":null);
                    Choice("connect","Install a mechanical drive","Spend four wood. Complete three staffed shifts to reduce the connecting workshop’s emissions.",3,7,()=>{
                        Pay(Resource.Wood,4);Set("mill",wind!.Id);Set("shop",factory!.Id);Set("lease",3);Set("running",0);Set("refit",0);
                    },R("survey")==0||factory==null||!Has(Resource.Wood,4)||mill!=null&&shop!=null?"Find a free windmill and nearby workshop with four wood.":null);
                    Choice("clear","Disconnect the drive","Release both buildings and remove the benefit.",0,0,()=>{Set("mill",0);Set("shop",0);Set("lease",0);Set("running",0);Set("refit",0);Set("greenDays",0);},
                        R("mill")==0?"No connection.":null);break;
                }
                case 547:
                {
                    if(b==null)break;
                    int length=R("length");
                    int previous=length>0?R(length==1?"forest":"forest"+(length-1)):0;
                    int next=Woodland(0,previous);
                    Environment("The wildlife corridor",$"Connected areas {length}/6 · end {WoodName(previous)} · next {WoodName(next)}. Protected timber yields 35 percent.",
                        "An unbroken chain",length>=4,"Choose a different route.");
                    Choice("corridor","Map a corridor","Open surveys between woodlands no more than forty-eight metres apart.",5,8,()=>Set("map",1),R("map")>0?"Map available.":null);
                    Choice("link","Extend to "+WoodName(next),"Reserve the next adjacent woodland.",2,8,()=>{
                        Set(length==0?"forest":"forest"+length,next);Add("length");Set("habitats",Math.Max(R("habitats"),length+1));
                    },R("map")==0||next==0||length>=6?"Scout another woodland connected to the current end.":null);
                    Choice("release","Release the end plot","Remove one protected area and allow normal timber harvesting.",1,0,()=>{Set(length==1?"forest":"forest"+(length-1),0);Decay("length");},
                        length==0?"No protected plots.":null);break;
                }
                case 548:
                {
                    var site=Site("district");
                    if(b==null)
                    {
                        if(!Booked)break;
                        if(site?.Factory is not {} op){Outcome(false,"Rehabilitation lost","","The industrial site was closed.","sites");return;}
                        op.Pollution=Math.Max(0,op.Pollution-.75f);
                        if(Due){Set("passed",op.Pollution<1?R("district"):0);Outcome(op.Pollution<1,"Site assessment","The district meets the air standard.","The load remains too high. Reduce production or fit a filter.","sites");}
                        break;
                    }
                    var dirty=Sites().Where(x=>x.Factory?.Pollution>=1).OrderByDescending(x=>x.Factory!.Pollution).FirstOrDefault();
                    Environment("District rehabilitation",$"Site #{R("district")} · pollution {site?.Factory?.Pollution??0:0.0} · assessment day {R("due")} · restored {R("sites")}.",
                        "Three clean districts",R("sites")>=3,"Heavy loads require another restoration contract.");
                    Choice("restore","Open a restoration fund","Finance two rehabilitation projects.",5,7,()=>Set("fund",2),R("fund")>0?"Funds available.":null);
                    Choice("project","Treat site #"+(dirty?.Id??0),"Remove up to 0.75 industrial pollution each day for six days.",2,8,()=>{
                        Set("district",dirty!.Id);Set("due",Day+6);Decay("fund");
                    },Booked||R("fund")==0||dirty==null?"Requires a funded project and a polluted factory.":null);
                    Choice("scrub","Add a cleanup crew","Use three stone to reduce the remaining load.",2,8,()=>{
                        Pay(Resource.Stone,3);site!.Factory!.Pollution*=.65f;
                    },!Booked||site?.Factory==null||site.Factory.Pollution<=2||!Has(Resource.Stone,3)?"Need a heavy load and three stone.":null);break;
                }
                case 549:
                {
                    var town=Town();
                    int Load(Settlement region)=>Sites().Where(x=>x.Settlement==region.Id).Sum(x=>(int)Math.Ceiling(x.Factory?.Pollution??0));
                    if(b==null)
                    {
                        if(!Due)break;
                        if(town==null){Outcome(false,"Lost study","","District no longer available.","studies");break;}
                        int change=Load(town)-R("baseline");Set("increase",Math.Max(0,change));Set("decline",Math.Max(0,-change));
                        Set("eligible",change<=0?town.Id:0);Set("result",R("baseline")+change);
                        Outcome(change<=0,"Environmental study","Regional loads did not increase.","New pollution exceeded the baseline.","studies");Set("policy",0);break;
                    }
                    var sample=sim.VotingTowns(n).OrderByDescending(Load).FirstOrDefault();
                    Environment("Regional field studies",$"Region {town?.Name??"none"} · starting load {R("baseline")} · current {(town==null?0:Load(town))} · assessment day {R("due")}.",
                        "Three stable observations",R("studies")>=3,"Reduce economic pressure during the next study.");
                    Choice("field","Establish a field station","Fund three five-day observations.",4,7,()=>Set("papers",3),R("papers")>0?"Research papers available.":null);
                    foreach(int k in new[]{1,2})
                        Choice("trial"+k,k==1?"Test expansion":"Test conservation",k==1?"Raise industrial productivity during the study.":"Lower industrial output while studying the district.",1,Crisis&&k==2?9:7,()=>{
                            Set("baseline",Load(sample!));Set("town",sample!.Id);Set("due",Day+5);Set("policy",k);Decay("papers");
                        },Booked||sample==null||R("papers")==0?"Need a district and an available research paper.":null);break;
                }
                case 550:
                {
                    if(b==null){Decay("ban");break;}
                    var pen=Sites().FirstOrDefault(x=>Stock(x) is {Adults:>0});
                    var herd=Stock(pen);
                    Environment("The animal welfare register",$"Livestock {herd?.Adults??0} · protected {herd?.Protected??0} · national wildlife closure {R("ban")} days · inspections {R("inspections")}.",
                        "Livestock and wildlife protected",R("pens")>0&&R("inspections")>=2,"Protect breeding stock before inspection.");
                    Choice("welfare","Establish welfare oversight","Open inspections of livestock and wild animals.",4,8,()=>Set("office",1),R("office")>0?"Office established.":null);
                    Choice("herd","Protect breeding stock","Preserve at least half of the current adult herd from slaughter.",2,8,()=>{
                        herd!.Protected=Math.Max(herd.Protected,(herd.Adults+1)/2);Add("pens");
                    },R("office")==0||herd==null||herd.Protected*2>=herd.Adults?"Need a live herd with insufficient protection.":null);
                    Choice("close","Declare a wildlife closure","Suspend national hunting for six days.",1,7,()=>{Add("closure");Set("ban",6);},R("office")==0||R("ban")>0?"Require oversight and no active ban.":null);
                    Choice("inspect","Inspect the safeguards","Check the herd’s health and hunting closure once per season.",1,9,()=>{
                        if(herd!=null)Add("pens");Set("inspected",R("closure"));Add("inspections");Set("last",SeasonIndex+1);Risk(-3);
                    },R("ban")==0||R("last")==SeasonIndex+1||herd!=null&&(herd.Protected*2<herd.Adults||herd.Health<.5f)?"Need a new season, closure and healthy protected breeding stock.":null);break;
                }
            }
            if(b!=null)ReviewEnvironment();
        }
    }
}

internal static class SeatEcologyRules
{
    internal static void Validate(SeatState s)
    {
        int V(string k)=>s.Read(k);
        bool ok=s.Accounts.Values.All(value=>value>=0)&&V("stress")<=12&&SeatEcologyReviews.Valid(s)&&(s.Number switch
        {
            536=>V("rest")<=6&&V("open")<=2&&V("cover")<=12,
            537 or 538=>V("fund")<=6,
            539=>V("goal")<=12&&V("active")<=12,
            540=>V("habitat")<=12&&V("gate")<=1,
            541=>V("seed")<=3&&V("growth")<=6&&V("canopy")<=12,
            542=>V("protection")<=4,
            543=>V("water")<=12&&V("homes")<=2&&V("fields")<=2,
            544=>V("survey")<=1,
            545=>V("valid")<=12,
            546=>V("running")<=1&&V("lease")<=3,
            547=>V("length")<=6&&V("habitats")<=6,
            548=>V("fund")<=2,
            549=>V("papers")<=3&&V("policy")<=2,
            550=>V("ban")<=8,
            _=>false
        });
        if(!ok)throw new InvalidDataException("Invalid environmental ledger.");
    }
}

public sealed partial class NationPolicy
{
    private static void EcologyEffects(SeatState s,Action<E,float> change)
    {
        int V(string k)=>s.Read(k);
        if(V("stress")>=6)change(E.Happiness,-3);
        if(V("greenDays")>0)change(SeatEcologyReviews.Effect(s.Number),.08f);
        switch(s.Number)
        {
            case 536:change(E.Timber,.02f*Math.Min(5,V("cycles")));break;
            case 537:change(E.Foraging,.025f*Math.Min(5,V("rescues")));break;
            case 538:change(E.Happiness,Math.Min(5,V("cared")));break;
            case 539:change(E.Influence,.03f*Math.Min(5,V("agreements")));break;
            case 540:change(E.Trade,.015f*Math.Min(8,V("tours")));break;
            case 541:change(E.Timber,.02f*Math.Min(6,V("stands")));break;
            case 542:change(E.Recovery,.035f*Math.Min(4,V("seasons")));break;
            case 543:change(E.Harvest,.06f*V("fields"));change(E.Happiness,2*V("homes"));break;
            case 544:change(E.Growth,.015f*Math.Clamp(V("clean")-V("dirty"),-8,8));break;
            case 545:if(V("valid")>0)change(E.Housebuilding,.14f);break;
            case 546:change(E.Research,.03f*Math.Min(4,V("transitions")));break;
            case 547:change(E.Influence,.02f*V("length"));break;
            case 548:change(E.Growth,.025f*Math.Min(5,V("sites")));break;
            case 549:change(E.Industry,V("policy")==1?.12f:V("policy")==2?-.12f:0);change(E.Research,.025f*Math.Min(5,V("studies")));break;
            case 550:change(E.Happiness,Math.Min(5,V("inspections")));break;
        }
    }
}
