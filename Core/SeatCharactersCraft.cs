using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
using K=Sovereign.Core.LeadershipSkill;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class Stewardship
    {
        void Collection()
        {
            if(b==null)
            {
                if(Booked&&Due)Setback("No object was verified before the exhibition closed.");
                return;
            }
            Memoir("Cabinet of provenance",$"Catalogue {R("variety")}/7 · lifetime acquisitions {Episodes}\nAccept a crafted replica, a market or import receipt or a record from a local discovery. Each provenance needs its own exhibition and contributes a different seal.",
                "Collect objects of all three origins",R("variety")==7);
            BeginLife("cabinet","Commission a display cabinet","Open three cases with documented provenance.");
            Choice("open","Open a temporary exhibition",$"Fund a {6+era}-day exhibition.",1,10,
                ()=>Set("due",Day+6+era),!Chapter||R("variety")==7?"Establish a cabinet with an empty case.":null);
            void Exhibit(int flag,string description)
            {
                Set("variety",R("variety")|flag);
                Milestone("exhibits",K.Creativity,description);
            }
            Choice("craft","Commission a replica","Use two timber and one stone for a civic seal replica.",0,14,()=>{
                Pay(Resource.Wood,2);Pay(Resource.Stone,1);Exhibit(1,"Displayed a carved civic seal.");
            },!Booked||(R("variety")&1)!=0||!Has(Resource.Wood,2)||!Has(Resource.Stone,1)?"Needs materials and the empty craft case.":null);
            Choice("trade","Archive a trader’s receipt","Register a recent market sale or national import in the trade case.",1,15,
                ()=>Exhibit(2,n.Money.LastTrade?.Imports>0?"Archived an import manifest.":"Archived a market receipt."),
                !Booked||(R("variety")&2)!=0||!(n.Money.LastTrade?.Imports>0||n.Money.LastMarketIncome>0)?"Requires recent market income or imports and an open trade case.":null);
            var records=sim.State.History;
            for(int i=records.Count-1;i>=Math.Max(0,records.Count-384);i--)
            {
                var item=records[i];
                if(item.Nation!=n.Id||item.Kind is not (HistoricalEventKind.Technology or HistoricalEventKind.Voyage or HistoricalEventKind.SettlementFounded))continue;
                Choice("find","Preserve "+item.Name,"Accession the discovery record of day "+item.Day+".",0,13,
                    ()=>Exhibit(4,"Archived a discovery from "+item.Name+"."),!Booked||(R("variety")&4)!=0?"Requires a vacant discovery case.":null);
                break;
            }
        }

        void Standards()
        {
            var site=Site("site");
            if(b==null)
            {
                if(!Booked)return;
                if(site!=null&&site.Health>=sim.MaxStructureHealth(site)*.99f&&site.Improvement==null&&Meals)Add("days");else Set("days",0);
                if(R("days")>=R("required"))
                {
                    Set("last",site!.Id);Move("quality",R("required"),15);
                    Milestone("seals",K.Discipline,"Certified "+site.Kind+" #"+site.Id+".");
                }
                else if(Due)Setback("The inspected site failed the quality standard.");
                return;
            }
            Memoir("The inspection register",$"Inspection #{R("site")} · continuous days {R("days")}/{R("required")} · repair bonus {R("quality")}%\nInspections reduce all construction by 12%. Maintain 99% structural health, normal meals and no active improvement. Longer reviews yield better repair expertise.",
                "Certify three sites and earn twelve quality",Episodes>=3&&R("quality")>=12);
            BeginLife("standards","Publish engineering standards","Open the standards register.");
            foreach(var target in Sites().Where(x=>x.Kind!=B.Road&&x.Id!=R("last")).Take(10))
                Choice("inspect"+target.Id,"Inspect "+target.Kind+" #"+target.Id,"Schedule a five-day review at this site.",0,
                    target.Health>=sim.MaxStructureHealth(target)*.99f?12:0,()=>{
                        Set("site",target.Id);Set("days",0);Set("required",5);Set("due",Day+7+era);
                    },!Chapter?"Finish the current review.":null);
            Choice("trim","Accept a narrower scope","Shorten the review to three days. Earn two fewer quality points.",1,site!=null&&R("days")==0?14:0,
                ()=>Set("required",3),!Booked||R("required")!=5?"Needs a full inspection.":null);
        }

        void Comedy()
        {
            var venue=Site("venue");
            if(b==null)
            {
                if(!Booked)return;
                if(Meals&&venue!=null)Add("rehearsal");
                if(Due)Setback("The material became stale before opening night.");
                return;
            }
            var hall=Sites().FirstOrDefault(x=>x.Kind is B.TownHall or B.MeetingHouse);
            Memoir("The topical stage",$"Event day {R("eventDay")} · rehearsals {R("rehearsal")}/2 · performances {Episodes}\nSelect a recent national occasion. Rehearse twice in a meeting house or town hall. Perform a local sketch to cheer residents, or a satire to improve your public standing at the expense of Commerce support.",
                "Perform three topical shows",Episodes>=3);
            BeginLife("troupe","Create a comedy troupe","Build an original programme around domestic events.");
            var history=sim.State.History;int shown=0;
            for(int i=history.Count-1;i>=Math.Max(0,history.Count-256)&&shown<7;i--)
            {
                int index=i+1;var entry=history[i];
                if(index<=R("played")||entry.Nation!=n.Id||Day-entry.Day>12||entry.Kind is not (HistoricalEventKind.Office or HistoricalEventKind.StructureCompleted or HistoricalEventKind.Promotion or HistoricalEventKind.Fiscal or HistoricalEventKind.Technology or HistoricalEventKind.SettlementFounded))continue;
                string title=entry.Kind switch{HistoricalEventKind.Office=>"Who Moved the Chair?",HistoricalEventKind.Fiscal=>"The Missing Decimal",HistoricalEventKind.Promotion=>"An Extra Hat",_=>"Some Assembly Required"};
                shown++;
                Choice("write"+index,title,$"Rehearse a sketch about {entry.Name} on day {entry.Day}.",0,12,()=>{
                    Set("source",index);Set("eventDay",entry.Day);Set("venue",hall!.Id);Set("rehearsal",0);Set("due",Day+5+era);
                },!Chapter||hall==null?"Needs a stage and a free programme.":null);
            }
            foreach(int style in new[]{1,2})
                Choice("show"+style,style==1?"Play a local sketch":"Perform political satire",style==1?"Give five willing locals four happiness.":"Give the performer four standing and lose two Commerce support.",0,style==1?15:10,()=>{
                    if(style==1){foreach(var person in Willing().Take(5))Thank(person,4);}
                    else{if(n.Ministry.Current is {} m)m.Standing=Math.Min(100,m.Standing+4);MandateRelation(s,1,-2);}
                    Set("played",R("source"));Milestone("shows",K.Speaking,"Opened a topical show.");
                },!Booked||venue==null||R("rehearsal")<2?"Requires two rehearsals and a stage.":null);
        }

        void CityPlan()
        {
            var anchor=Site("anchor");int style=R("style");
            bool Match(Building place)=>style switch{1=>place.Kind==B.House,2=>place.Kind==B.Road,_=>place.Kind is B.School or B.Marketplace or B.MeetingHouse};
            if(b==null)
            {
                if(!Booked)return;
                if(anchor==null||Due)Setback("The city plan expired or lost its focal building.");
                return;
            }
            Memoir("A signature cityscape",$"Anchor #{R("anchor")} · style {style} · new works {R("new")}/2\nSelect a civic focus and a signature style. Complete two new examples within 28 m of the focus and inspect each. A wall, replacement or existing building does not count.",
                "Complete three city ensembles",Episodes>=3);
            BeginLife("blueprint","Draw a national plan","Open an architectural portfolio.");
            foreach(int i in new[]{1,2,3})
                Choice("style"+i,i==1?"1 · Residential courts":i==2?"2 · Linked streets":"3 · Civic squares",
                    i==1?"Two new houses.":i==2?"Two new road segments.":"Two new schools, markets or meeting houses.",0,style==0?12:0,
                    ()=>Set("style",i),!Chapter||i==style?"Choose a different style before the next commission.":null);
            foreach(var centre in Sites().Where(x=>x.Kind is B.TownHall or B.CivicOffice or B.MeetingHouse).Take(6))
                Choice("anchor"+centre.Id,"Design around "+centre.Kind+" #"+centre.Id,$"Reserve a {15+era*2}-day building period.",0,13,()=>{
                    Set("anchor",centre.Id);Set("new",0);Set("first",0);Set("minimum",sim.State.NextId);Set("due",Day+15+era*2);
                },!Chapter||style==0?"Choose a style first.":null);
            if(!Booked||anchor==null)return;
            foreach(var item in Sites().Where(x=>x.Id>=R("minimum")&&x.Id!=R("first")&&Match(x)&&x.Position.DistanceTo(anchor.Position)<=28).Take(8))
                Choice("inspect"+item.Id,"Inspect "+item.Kind+" #"+item.Id,"Add the new work to the national portfolio.",0,16,()=>{
                    Add("new");if(R("new")==1)Set("first",item.Id);
                    else
                    {
                        Set("variety",R("variety")|1<<(style-1));
                        if(sim.SettlementOf(anchor) is {} town)MandateLoyalty(town,4);
                        Milestone("landmarks",K.Creativity,"Recognised an architectural ensemble at "+anchor.Kind+" #"+anchor.Id+".");
                    }
                },R("new")>0&&Site("first")==null?"The first work is no longer standing.":null);
        }

        void PersonalClimb(Citizen actor)
        {
            var facility=Site("facility");int target=Math.Min(6,R("grade")+1);
            if(b==null)
            {
                if(R("strain")>0)Add("strain",-1);
                if(Booked&&(Due||facility==null))Setback("The climbing season closed without a new ascent.");
                return;
            }
            Memoir("Personal climbing log",$"Training wall #{R("facility")} · next grade {target} · practice {R("practice")}/{target*2} · strain {R("strain")}/8\nBuild a training wall with four timber and three stone. A trained, rested and healthy leader can complete a new route. Higher grades demand more sessions. Each rest day clears one strain.",
                "Reach personal grade five",R("grade")>=5);
            BeginLife("wall","Commission the climbing programme","Identify a host for a national practice facility.");
            foreach(var site in Sites().Where(x=>x.Kind is B.School or B.MeetingHouse or B.TownHall).Take(6))
                Choice("fit"+site.Id,"Fit a wall at "+site.Kind+" #"+site.Id,"Commit four timber and three stone at the host.",0,13,()=>{
                    Pay(Resource.Wood,4,site);Pay(Resource.Stone,3,site);Set("facility",site.Id);
                },!Chapter||facility!=null||!Has(Resource.Wood,4,site)||!Has(Resource.Stone,3,site)?"Needs an available host and materials.":null);
            Choice("route","Open a grade "+target+" route",$"Start a {10+target*2+era}-day practice period.",1,12,
                ()=>{Set("practice",0);Set("due",Day+10+target*2+era);},!Chapter||facility==null||R("grade")>=6?"Needs a facility and an uncompleted grade.":null);
            Choice("train","Practise technique","Gain two practice and two strain. Wait for recovery if strain exceeds four.",0,R("practice")<target*2?14:0,
                ()=>{Add("practice",2);Move("strain",2,8);},!Booked||facility==null||R("practice")>=target*2||R("strain")>4||actor.Health<70||!Meals?"Requires a healthy, fed leader with room for practice.":null);
            Choice("climb","Attempt the personal ascent","Complete this grade with sufficient practice and no more than two strain.",0,16,
                ()=>{Set("grade",target);Set("strain",5);Milestone("ascents",K.Resilience,"Completed grade "+target+".");},
                !Booked||facility==null||R("practice")<target*2||R("strain")>2||actor.Health<80||!Meals?"Requires health 80, meals, full practice and recovery.":null);
        }
    }
}

public sealed partial class NationPolicy
{
    internal static void CharactersEffects(SeatState s,Action<E,float> change)
    {
        int R(string key)=>s.Read(key);
        if(R("stress")>=6)change(E.Influence,-.08f);
        switch(s.Number)
        {
            case 669:change(E.Construction,.025f*Math.Min(4,R("records")));break;
            case 670:if(R("care")>R("duty"))change(E.Happiness,3);else if(R("duty")>R("care"))change(E.Influence,.08f);break;
            case 671:change(E.Research,.03f*Math.Min(4,R("papers")));break;
            case 672:change(E.Scouting,.04f*Math.Min(3,R("discoveries")));break;
            case 673:change(E.Trade,.03f*Math.Min(4,R("ventures"))+(R("due")>0&&R("posted")==R("due")?.06f:0));break;
            case 674:if(R("focus")>0)change(R("focus")==1?E.Training:R("focus")==2?E.Archery:E.Recovery,.09f);break;
            case 675:change(E.Influence,.03f*Math.Min(4,R("settlements")));break;
            case 676:if(R("rounds")>0)change(E.Happiness,2);break;
            case 677:change(E.Research,.03f*Math.Min(3,R("exhibits")));break;
            case 678:if(R("due")>0)change(E.Construction,-.12f);change(E.Repairs,.01f*R("quality"));break;
            case 679:change(E.Happiness,Math.Min(4,R("shows")));break;
            case 680:change(E.CivicBuilding,.04f*Math.Min(3,R("landmarks")));break;
            case 681:change(E.Recovery,.02f*Math.Min(5,R("grade")));break;
        }
    }
}
