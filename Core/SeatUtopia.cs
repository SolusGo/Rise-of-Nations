using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void UtopiaBoard(Nation n,SeatBoard b)
    {
        new UtopiaOffice(this,n,b).Open();
        new CivicObligation(this,n,b).Utopia();
    }
    private void UtopiaDay(Nation n)
    {
        new UtopiaOffice(this,n,null).Open();
        if(n.Seat.Read("pledgeDays")>0)new CivicObligation(this,n,null).Utopia();
    }

    private sealed partial class UtopiaOffice(Simulation sim,Nation n,SeatBoard? board)
    {
        SeatState S=>n.Seat;
        int V(string k,int d=0)=>S.Read(k,d);
        void Set(string k,int value)=>S.Set(k,value);
        void Add(string k,int delta=1)=>S.Add(k,delta);
        int Grade=>sim.CollectiveEra(n);
        int Id=>n.Id;
        bool Review=>board==null;
        bool Busy=>V("days")>0;
        bool Last=>V("days")==1;
        bool Ready=>V("charter")>0 && V("risk")==0 && !Busy;
        Citizen? Volunteer(string key)=>sim.CareVolunteer(n,V(key));
        IEnumerable<Citizen> Pool()=>sim.Trials(n).Where(c=>sim.CareVolunteer(n,c.Id)!=null);
        IEnumerable<Citizen> Residents()=>sim.ReviewRoster(Id).Where(c=>c.Nation==Id && c.Health>0 && c.Embarked==0 &&
            c.Field is not {Captor:>=0} && c.AgentMission==0 && c.Migration==null);
        IEnumerable<Building> Sites()=>sim.CommerceHosts(n);
        Building? Site(string key="site")=>sim.CollectiveSite(n,V(key));
        static void Cheer(Citizen person,int delta)=>person.Happiness=Math.Clamp(person.Happiness+delta,0,100);
        int Mood=>S.Census.Adults>0?(int)(S.Census.Mood.Sum()/S.Census.Adults):0;
        void Show(string title,string report,string goal,bool achieved,string crisis)
        {
            string era=Grade switch{0=>"Village circles",1=>"District councils",2=>"Public services",3=>"National programmes",_=>"Shared networks"};
            board!.Describe(title,$"{n.Leader?.Name??"Vacancy"} · {era} · Review in {V("days")} days\n{report}\nGoal · {goal}");
            board.Badge(goal,achieved);
            if(V("risk")>0)board.Warn(crisis);
        }
        void Offer(string key,string title,string text,int cost,string? issue,int priority,Func<string> result)=>
            board!.Offer(key,title,text,cost,issue,priority,result);
        void Charter(string id,string name,string text,int cost)=>Offer(id,name,text,cost,V("charter")>0?"Already established.":null,90,()=>
        {Set("charter",1);return name+" approved.";});
        void Finish(bool ok,string key,string note)
        {
            Set("days",0);Set("risk",ok?0:1);if(ok){Add(key);KeepCase();}
            sim.Minute(n,ok?"Public promise kept":"Public promise missed",note,ok?2:-2);
        }
        void Reset(string title,Action? apply=null)=>Offer("review",title,"Withdraw this commitment or resolve its shortfall. The programme can then reopen.",0,
            !Busy && V("risk")==0?"No outstanding commitment.":null,V("risk")>0?99:0,()=>
        {Set("risk",0);Set("days",0);apply?.Invoke();return "Review concluded. A new commitment can be made.";});
        public void Open()
        {
            if(Review && V("charter")==0)return;
            int days=V("days");
            if(Review && V("benefit")>0)Add("benefit",-1);
            switch(S.Number)
            {
                case 566:Standards();break;case 567:Access();break;case 568:Mediation();break;
                case 569:Scholarships();break;case 570:Gardens();break;case 571:Mandate();break;
                case 572:ShorterHours();break;case 573:Education();break;case 574:Support();break;
                case 575:Knowledge();break;case 576:Arts();break;case 577:Sanctuary();break;
                case 578:Ecology();break;case 579:Compassion();break;case 580:Friendship();break;
            }
            if(Review && days>0 && Busy)Add("days",-1);
        }

        void Standards()
        {
            int level=V("target"),cover=(int)MathF.Round(n.MealCoverage*100);
            if(Review)
            {
                if(!Busy)return;
                if(S.Census.Adults>0 && Mood>=level && cover>=level+20 && S.Census.Unhoused*100<=S.Census.Adults*(75-level))Add("met");
                if(Last)
                {
                    bool ok=V("met")>=4;
                    if(ok)Set("benefit",3+Grade+(level-60)/5);
                    Finish(ok,"periods",$"Met the {level} standard on {V("met")} of five days.");
                }
                return;
            }
            Show("Five-day living standards",$"Adult happiness {Mood} · Meals {cover}% · Unhoused {S.Census.Unhoused}/{S.Census.Adults} · Target {level} · Days met {V("met")} · Periods kept {V("periods")} · Dividend {V("benefit")} days\n"+
                "Meet all three thresholds on four days out of five. Inspections slow construction. Higher standards grant longer civic influence.",
                "Fulfil three five-day standards",V("periods")>=3,"Living standards slipped. Reopen the register and address housing or food shortages.");
            Charter("standards","Set wellbeing standards","Commission a five-day living conditions register.",3);
            foreach(int target in new[]{60,70,75})
                Offer("goal-"+target,"Pledge happiness "+target,$"Ensure {target+20}% meals and at most {75-target}% unhoused. Earn {3+Grade+(target-60)/5} days of influence.",0,
                    !Ready || V("benefit")>0?"Wait for a clear register outside a dividend.":null,Mood>=target && cover>=target+20?target:0,()=>
                {Set("target",target);Set("met",0);Set("days",5);return "Public targets announced.";});
            Reset("Reopen the standards register");
        }

        void Access()
        {
            var recipient=sim.CareResident(n,V("recipient"));
            var site=Site();
            int reach=18+Grade*6;
            if(Review)
            {
                if(!Busy)return;
                if(recipient==null || site==null){Finish(false,"gaps","The resident or public service became unavailable.");return;}
                if(recipient.Position.DistanceTo(site.Position)<=reach && recipient.Hunger<15 && recipient.Home>0)
                {
                    Cheer(recipient,5);Set("last",recipient.Id);
                    Finish(true,"gaps",$"{recipient.PersonalName} has housing, meals and local access to {site.Kind}.");
                }
                else if(Last)Finish(false,"gaps","A resident still lacks housing, a meal or local services.");
                return;
            }
            Show("Public service equity audit",$"Case {recipient?.PersonalName??"vacant"} · Service #{V("site")} · Reach {reach} m · Gaps closed {V("gaps")} · Meals served {V("meals")}\n"+
                "Offer outreach to a low-wealth or hungry resident. Verify housing, hunger below 15 and a nearby service. A meal comes from real local stocks.",
                "Resolve four access cases",V("gaps")>=4,"Services failed to reach a household. Clear the case and select a closer provider.");
            Charter("access","Open an equity audit","Survey consumption and access among disadvantaged residents.",3);
            var poor=Residents().Where(c=>c.Id!=V("last") && (c.Wealth<5 || c.Hunger>=15 || c.Home==0) && CareReceiver(n,c))
                .MaxBy(c=>c.Hunger+(c.Home==0?20:0)-c.Wealth*.1f);
            if(poor!=null)
            foreach(var host in Sites().Where(x=>x.Kind is B.MeetingHouse or B.Marketplace or B.School or B.Clinic or B.Hospital)
                .OrderBy(x=>x.Position.DistanceTo(poor.Position)).Take(4))
                Offer("case-"+host.Id,$"{poor.PersonalName} · {host.Kind} #{host.Id}",$"Distance {poor.Position.DistanceTo(host.Position):0} m · Hunger {poor.Hunger:0} · Resolve within four days.",1,
                    !Ready?"Need an open register.":null,poor.Position.DistanceTo(host.Position)<=reach?70:0,()=>
                {Set("site",host.Id);Set("recipient",poor.Id);Set("days",4);return "Resident enrolled for outreach.";});
            var meal=sim.CollectiveMeal(n,recipient,2);
            Offer("meal","Provide a local meal","Use one full local serving. Keep a two-day civilian reserve.",0,
                !Busy || recipient is not {Hunger:>=12}?"Need an active case with hunger of at least 12.":meal.Reason,84,()=>
                sim.CollectiveServe(n,recipient!,meal.Store,meal.Kind,"meals"));
            Reset("Close outreach case");
        }

        void Scholarships()
        {
            var first=Volunteer("first");var second=Volunteer("second");
            if(Review)
            {
                if(!Busy)return;
                if(first==null || second==null){Finish(false,"discoveries","A participant left the scholarship.");return;}
                if(n.Research.Completed.Count>V("base"))
                {
                    foreach(var person in new[]{first,second}){Teach(person,5+Grade);Cheer(person,5);}
                    Set("last",second.Id);
                    Finish(true,"discoveries",$"{first.PersonalName} and {second.PersonalName} shared credit for a completed discovery.");
                }
                else if(Last)Finish(false,"discoveries","No new technology was completed during the fellowship.");
                return;
            }
            Show("Universal research scholarships",$"Mentor {first?.PersonalName??"vacant"} · Student {second?.PersonalName??"vacant"} · Completed technologies {n.Research.Completed.Count} · Shared discoveries {V("discoveries")}\n"+
                "Pair an experienced resident with a novice. Research rises while the scholarship runs at a cost to industry. Complete a real technology for a shared award.",
                "Celebrate three shared discoveries",V("discoveries")>=3,"Scholarship interrupted. Check participants and fund a live technology before reissuing.");
            Charter("scholarship","Fund public scholarships","Provide open educational opportunities and joint research awards.",4);
            var mentor=Pool().MaxBy(c=>c.CareerStudy?.Work??c.Age);
            foreach(var student in Pool().Where(c=>c!=mentor && c.Id!=V("last")).OrderBy(c=>c.CareerStudy?.Work??0).Take(4))
                Offer("pair-"+student.Id,$"Teach {student.PersonalName}",$"{mentor?.PersonalName} will mentor this student for {10+Grade} days.",1,
                    !Ready || mentor==null?"Need an available mentor and an open scholarship.":null,n.Research.Queue.Count>0?70:0,()=>
                {Set("first",mentor!.Id);Set("second",student.Id);Set("base",n.Research.Completed.Count);Set("days",10+Grade);Set("extra",0);return "Scholarship funded.";});
            Offer("extend","Provide four extra days","Extend an active scholarship once.",1,!Busy || V("extra")>0?"Need an unextended fellowship.":null,V("days")<=2?77:0,()=>
            {Set("extra",1);Add("days",4);return "Extended the scholarship.";});
            Reset("Recall the scholarship");
        }

        void Gardens()
        {
            var house=Site();var farm=Site("farm");
            if(Review)
            {
                if(!Busy)return;
                if(house==null || farm==null || !sim.Terrain.NearDeposit(house.Position,DepositKind.Forest,24))
                {Finish(false,"districts","The district lost a building or its green belt.");return;}
                if(n.Production[(int)R.Food]>0 && sim.Workers(farm.Id)>0 && Residents().Any(c=>c.Home==house.Id))Add("covered");
                if(Last)
                {
                    bool ok=V("covered")>=3;
                    if(ok){Set("last",house.Id);Set("benefit",5+Grade);}
                    Finish(ok,"districts",$"Homes near farm #{farm.Id} met the district standard on {V("covered")} days.");
                }
                return;
            }
            Show("Green belt district planning",$"House #{V("site")} · Farm #{V("farm")} · Qualified days {V("covered")}/3 · Districts {V("districts")} · Construction dividend {V("benefit")} days\n"+
                "Pair occupied housing within 24 m of woodland with a nearby staffed farm. Record food production on three of four days for faster farming and housing.",
                "Certify three garden districts",V("districts")>=3,"The district failed its review. Restore homes and farm staffing before filing again.");
            Charter("garden","Commission garden plans","Map woodland, housing and farms for integrated districts.",4);
            var farms=Sites().Where(x=>x.Kind==B.Farm).ToArray();
            foreach(var h in Sites().Where(x=>x.Id!=V("last") && (x.Kind is B.House or B.Farmhouse) && sim.Terrain.NearDeposit(x.Position,DepositKind.Forest,24)).Take(6))
            {
                var f=farms.MinBy(x=>x.Position.DistanceTo(h.Position));
                Offer("district-"+h.Id,$"Plan housing #{h.Id}",$"Nearest farm #{f?.Id??0} · Needs a farm within {24+Grade*4} m.",1,
                    !Ready || f==null || f.Position.DistanceTo(h.Position)>24+Grade*4?"Need a nearby farm and an open plan.":null,70,()=>
                {Set("site",h.Id);Set("farm",f!.Id);Set("days",4);Set("covered",0);Set("extra",0);return "District review opened.";});
            }
            Offer("inspection","Allow one extra inspection","Extend the field review once after two days without a qualifying inspection.",1,
                !Busy || V("extra")>0 || V("days")!=2 || V("covered")!=0?"Only after two missed inspections.":null,82,()=>
            {Set("days",3);Set("extra",1);return "Inspection period extended.";});
            Reset("Withdraw the district plan");
        }

        void Mandate()
        {
            if(Review)
            {
                if(!Busy)return;
                Add("total",Mood);Set("low",Math.Min(Mood,V("low",100)));
                if(Last)
                {
                    int mean=V("total")/4;bool ok=mean>=V("target") && V("low")>=V("target")-8;
                    S.Legitimacy=Math.Clamp(S.Legitimacy+(ok?V("target")/12:-6),0,100);
                    Finish(ok,"mandates",$"Mean {mean}, low {V("low")}. Public confidence {(ok?"renewed":"withdrawn")}.");
                }
                return;
            }
            Show("Happiness referendum",$"Current census {Mood} · Required {V("target")} · Lowest {V("low")} · Legitimacy {S.Legitimacy} · Renewals {V("mandates")}\n"+
                "Maintain the four-day mean and never fall more than eight points below it. Missed promises cost six legitimacy.",
                "Renew four mandates",V("mandates")>=4,"Confidence was withdrawn. Lower taxes, address hunger and call a new referendum.");
            Charter("survey","Charter happiness reviews","Make measured public satisfaction the test of legitimacy.",3);
            foreach(int target in new[]{60,72,84})
                Offer("poll-"+target,$"Seek a {target} mandate",$"Gain {target/12} legitimacy if the vote succeeds.",0,!Ready?"Await the next referendum.":null,Mood>=target?target:0,()=>
                {Set("target",target);Set("low",100);Set("total",0);Set("days",4);Set("festival",0);return "A public review began.";});
            Offer("festival","Celebrate the community",$"Give up to {3+Grade} willing residents four happiness during this term.",2,!Busy || V("festival")>0?"Once per term.":null,Mood<V("target")?78:0,()=>
            {foreach(var person in Pool().OrderBy(x=>x.Happiness).Take(3+Grade))Cheer(person,4);Set("festival",1);return "A public celebration took place.";});
            Reset("Schedule a fresh referendum");
        }
    }
}
