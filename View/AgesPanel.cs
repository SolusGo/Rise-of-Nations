using Godot;
using Sovereign.Core;
namespace Sovereign.View;
public sealed partial class Game
{
    private void ShowAges(string? selected=null,int? compare=null)
    {
        if(!Sim.HasAges)return;
        int id=Sim.ObservationNation<0?compare??0:Sim.ObservationNation;
        var n=Sim.State.Nations[id];var k=Sim.Studies(id);var r=n.Research;
        var settings=Sim.State.World.Ages!;var book=AgeBook.Current;
        var area=GetViewport().GetVisibleRect().Size;
        var root=CampaignPanel($"{n.Name}   /   {AgeBook.Name(k.Age)} Age",Math.Min(718,area.X/2-14),Math.Min(387,area.Y/2-12));
        var bar=Ui.Row(root,5);
        var summary=Ui.Text(bar,"",15,Ui.Paper);
        summary.ClipText=true;summary.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        Button Act(Node row,string caption,Action action,string tip="",bool primary=false)
        {
            var b=Ui.Button(row,caption,action,tip,primary);b.FocusMode=Control.FocusModeEnum.All;return b;
        }
        var diagram=new DiscoveryMap();
        var chooser=Ui.Row(root,4);
        var strip=Ui.Row(root,5);
        var layout=Ui.Row(root,14);
        layout.SizeFlagsVertical=Control.SizeFlags.ExpandFill;
        layout.AddChild(diagram);
        var pane=Ui.Column(layout,7);pane.CustomMinimumSize=new(385,0);
        var pages=Ui.Row(pane,4);
        var scroll=new ScrollContainer{SizeFlagsVertical=Control.SizeFlags.ExpandFill,HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled};
        pane.AddChild(scroll);
        var col=Ui.Column(scroll,8);col.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        HFlowContainer Row(){var flow=new HFlowContainer();col.AddChild(flow);return flow;}
        void P(string text,Color? colour=null,int font=14)=>NationText.Paragraph(col,text,font,colour);
        void Title(string text)=>P(text,Ui.Gold,19);
        int tab=0;string note="";
        var ageLabel=Ui.Text(bar,"",14,Ui.Gold);
        Button? researchAll=null;
        var search=new LineEdit{PlaceholderText="Find an idea or effect…",SizeFlagsHorizontal=Control.SizeFlags.ExpandFill,ClearButtonEnabled=true};
        var filter=new OptionButton();
        researchAll=Act(bar,"Research all technology",()=>{
            if(Spectating)return;
            int age=diagram.Choice.Age;
            var order=Sim.PlanAgeResearch(id,age);
            tab=1;
            Report(order.Problem??$"Added {order.Technologies} from the {AgeBook.Name(age)} Age"+
                (order.Prerequisites>0?$" and {order.Prerequisites} earlier prerequisites.":".")+
                (r.Paused?" Research is paused.":""));
        },primary:true);
        researchAll.Visible=ageLabel.Visible=!Spectating;
        filter.AddItem("All fields");foreach(var f in Enum.GetValues<ResearchField>())filter.AddItem(f.ToString());
        void Open(string key)
        {
            if(diagram.Query.Length>0)search.Text="";
            diagram.Query="";filter.Select(0);diagram.Field=-1;
            diagram.Filter();diagram.SelectCard(book.ById[key]);
        }
        string Current()=>r.Queue.FirstOrDefault()??Sim.StudyAdvice(id)??book.Technologies.First(d=>d.Age==k.Age).Id;
        void Page(int which){note="";tab=which;Render();}
        void Report(string? text=null){note=text??"";Render();}
        void Link(Node parent,string key)=>Act(parent,book.ById[key].Name,()=>Open(key),book.ById[key].Outcome);
        void Render()
        {
            summary.Text=Sim.StudySummary(id);
            summary.TooltipText=summary.Text;
            if(!Spectating && researchAll!=null)
            {
                int age=diagram.Choice.Age;
                var order=Sim.PlanAgeResearch(id,age,preview:true);
                ageLabel.Text=$"Age {age:D2} · {AgeBook.Name(age)}"+(order.Technologies>0?$"  +{order.Technologies}":"");
                researchAll.Disabled=order.Problem!=null;
                researchAll.TooltipText=order.Problem??
                    $"Add {order.Technologies} eligible technologies from all fields in this age"+
                    (order.Prerequisites>0?$" and {order.Prerequisites} earlier prerequisites.":".")+
                    " Keeps existing orders. Scholars research them in sequence at normal cost.";
            }
            foreach(var child in col.GetChildren()){col.RemoveChild(child);child.QueueFree();}
            scroll.ScrollVertical=0;diagram.QueueRedraw();
            if(note!="")P(note,Ui.Gold);
            if(tab==0)Details(diagram.Choice);
            if(tab==1)Orders();
            if(tab==2)Advance();
            if(tab==3)Faculty();
            if(tab==4)History();
        }
        void Details(Discovery d)
        {
            var rule=Sim.Rules.Technologies[d.Id];var access=Sim.Availability(id,d.Id);
            Title(d.Name);
            P($"{AgeBook.Name(d.Age)}   ·   {d.Field}"+(d.Foundation?"   ·   Foundation":d.Common?"":"   ·   "+d.Eligibility));
            bool done=r.Completed.Contains(d.Id);
            P(d.Outcome,Ui.Paper,16);
            if(!done&&!Spectating&&access.State is not (AccessState.AboveCeiling or AccessState.Unavailable))
            {
                var actions=Row();
                if(!r.Queue.Contains(d.Id)&&!k.Plan.Contains(d.Id))
                {
                    Act(actions,"Queue to target",()=>{Sim.PlanStudy(id,d.Id);Page(1);},"Store prerequisites and fill eight active slots in order.",true);
                    Act(actions,"Queue only",()=>Report(Sim.QueueTechnology(id,d.Id)));
                }
                else Act(actions,"Manage queue",()=>Page(1));
                Act(actions,"Assign scholar",()=>Report(Sim.AppointLearner(id)??"Assigned. Return to the map to let them walk to work."));
                if(Sim.NextResearchLoad(id) is {} load)
                    Act(actions,"Arrange delivery",()=>Report(Workers.Count==1&&Sim.SendResearchLoad(id,Workers.First(),load)?"Delivery assigned.":"Select one available carrier on the map first."));
            }
            P(string.Join("   ",rule.Effects.Select(x=>$"{x.Key} +{x.Value:P1}"))+
                (d.Sight>0?$"   Sight +{d.Sight:0.#}":"")+(d.Capacity>0?$"   Cargo +{d.Capacity:0.#}":""));
            if(Sim.HasFood)
            {
                foreach(var works in FoodWorks.Facilities.Values.Where(f=>f.Technology==d.Id))
                    P($"Food and agriculture · {works.Name} (Age {works.Age})  ·  {works.Use}");
                string? practice=d.Id switch
                {
                    "crop-selection"=>"Collect planting seed from wild grain, berries, vegetables, nuts, roots and fruit.",
                    "domestication"=>"Tame wild stock, keep breeding pairs and collect renewable products.",
                    "spearcraft"=>"Equip hunters with throwing spears and fish from shore.",
                    "hideworking"=>"Recover more hides and fur from each successful hunt.",
                    "game-trails"=>"Extend the search for visible game to 54 metres.",
                    "reed-boats"=>"Send crews out to fishing grounds by boat.",
                    "cultivation"=>"Plant crops, keep seed and bring the harvest to a store.",
                    "irrigation"=>"Irrigate fields to improve water availability.",
                    "crop-rotation"=>"Rotate crops and let tired soil recover.",
                    "precision-agriculture"=>"Improve the harvested yield of each field by 8%.",
                    "mechanised-farming"=>"Equip fields with agricultural machinery.",
                    _=>null
                };
                if(practice!=null)P("Food and agriculture · "+practice);
            }
            foreach(var kind in book.Unlocks.Where(x=>x.Value==d.Id).Select(x=>x.Key))
            {
                var site=Sim.Rules.Buildings[kind];
                P($"Unlocks {site.Name}   ·   {Ui.Cost(site.Cost)}"+(kind==BuildingKind.Foundry?"   ·   Industrial":""));
                if(!Spectating&&Sim.BuildLock(id,kind)==null)Act(Row(),"Place "+site.Name,()=>{CloseOverlay();ChooseBuild(kind);});
            }
            foreach(var order in Simulation.Works.Where(o=>o.Study==d.Id))
            {
                P(Sim.Rules.Buildings[order.Site].Name+"   ·   "+order.Label+"\n"+Ui.Cost(order.Price)+$"   ·   {order.Days} days"+(order.Electricity?"   ·   power":""));
                var site=Sim.State.Buildings.Values.FirstOrDefault(b=>b.Nation==id&&b.Complete&&b.Kind==order.Site);
                if(!Spectating&&site!=null&&r.Completed.Contains(d.Id))Act(Row(),"Open site orders",()=>ShowDesign(site));
            }
            foreach(var s in Simulation.Shuttles.Where(s=>s.Key==d.Id))
            {
                string route=s.Key switch
                {
                    "reed-boats"=>"Open shore   ·   five food on return   ·   two-day turnaround",
                    "message-runners"=>"One courier   ·   footpath to another settlement",
                    "sledges"=>"Stone only   ·   up to 24 m",
                    "intermodal-ports"=>"Staff the terminals and match the train cargo within 24 m",
                    "freight-brokers"=>"Road from the freight platform to a warehouse",
                    _=>s.Road?"Continuous road":"Up to 24 m"
                };
                P($"{Sim.Rules.Buildings[s.Source].Name} → {Sim.Rules.Buildings[s.Target].Name}   ·   {s.Capacity} {(s.Passenger?"seats":"units")}" +
                    $"   ·   {s.Gold} gold"+(s.Fuel>0?$" and {s.Fuel} fuel":"")+(s.Powered?"   ·   power":"")+"\n"+route);
                if(!s.Passenger&&s.Source!=BuildingKind.Farm&&s.Key!="reed-boats"&&!Sim.HasLocalInventories)P("Transfers between stores require local inventories.");
                else if(!Spectating&&done&&Sim.State.Buildings.Values.FirstOrDefault(b=>b.Nation==id&&b.Complete&&b.Kind==s.Source) is {} terminal)
                    Act(Row(),"Open departures",()=>ShowDesign(terminal));
            }
            foreach(var arm in book.Armaments.Where(a=>a.Id==d.Id))
                P($"Barracks   ·   {arm.Role} → {arm.Name}   ·   {arm.Days} days\n"+Ui.Cost(arm.Cost));
            var cost=Sim.StudyCost(id,d.Id);
            bool paid=r.Funded.Contains(d.Id);
            if(!done)
            {
                P((paid?"Paid":cost.Count==0?"Labour":Ui.Cost(cost))+
                    ((paid?k.Bartered.Contains(d.Id):cost.Count<rule.Cost.Count)?"   ·   Hardship study at half rate":"")+
                    $"\n{r.Progress.GetValueOrDefault(d.Id):0.#} / {rule.Work:0} study work   ·   {Sim.StudySiteName(rule.Facility)}   ·   {Sim.ResearchStaff(id,rule.Facility)} on duty");
                if(k.Insights.TryGetValue(d.Id,out float insight))P($"+{insight:0.#} from {k.Sources[d.Id]}",Ui.Green);
                if(k.Donations.TryGetValue(d.Id,out float aid))P($"Partners contributed {aid:0.##} work. Insights and donations together cannot exceed 45%.");
                string blocker=Sim.ResearchStatus(id,d.Id);
                if(blocker!="")P(blocker,Ui.Red);
                else if(r.Queue.FirstOrDefault()==d.Id)P(summary.Text,Ui.Green);
                var path=Sim.StudyPath(id,d.Id);
                if(path.Count>1)
                {
                    var prices=path.Where(x=>!r.Funded.Contains(x)).SelectMany(x=>Sim.Rules.Technologies[x].Cost)
                        .GroupBy(x=>x.Key).ToDictionary(g=>g.Key,g=>g.Sum(x=>x.Value));
                    P($"{path.Count} new steps   ·   {Ui.Cost(prices)} before hardship relief");
                    if(d.Age>k.Age)P("Projects required   ·   "+string.Join(" → ",book.Ages.Skip(k.Age-1).Take(d.Age-k.Age).Select(e=>e.Project)));
                }

            }
            else
            {
                P("Known   ·   "+(Sim.Eligible(id,d)?"active":"institution inactive"),Ui.Green);
                if(k.Chronicle.LastOrDefault(e=>e.Id==d.Id) is {} discovery)
                {
                    P($"Completed on day {discovery.Day} by {discovery.Name}   ·   Site #{discovery.Site}");
                    P(discovery.Source,Ui.Gold);
                    if(discovery.Lead>0&&(Sim.State.Citizens.TryGetValue(discovery.Lead,out var person)&&person.Nation==id||
                        Sim.KnownArchive(id,discovery.Lead)!=null))Act(Row(),"Scholar biography",()=>ShowBiography(discovery.Lead));
                }
            }
            if(d.Requires.Length>0){P("Requires");var req=Row();foreach(string dep in d.Requires)Link(req,dep);}
            if(book.Children[d.Id].Length>0){P("Opens");var after=Row();foreach(var child in book.Children[d.Id])Link(after,child.Id);}
            if(k.Site>0&&Sim.State.Buildings.ContainsKey(k.Site))Act(Row(),"Locate study site",()=>{CloseOverlay();FocusSite(k.Site);});
        }
        void Orders()
        {
            Title($"Research queue   ·   {r.Queue.Count} / 8");
            if(k.GrantUntil>Sim.Day)P($"{k.Grant} grant   ·   +18% work until day {k.GrantUntil}",Ui.Green);
            if(!Spectating)
            {
                var controls=Row();
                Act(controls,r.Paused?"Resume research":"Pause research",()=>{Sim.PauseResearch(id,!r.Paused);Report();});
                Act(controls,"Cancel plan",()=>{Sim.CancelStudyPlan(id);Report("Investment retained. Automatic research switched off.");});
                Act(Row(),"Management   ·   "+k.Management,()=>{k.Management=(StudyManagement)(((int)k.Management+1)%3);Report();});
                Act(Row(),"Focus   ·   "+k.Focus,()=>{k.Focus=(StudyFocus)(((int)k.Focus+1)%7);Report();});
                P("Automatic keeps studying after this plan. A chosen field gains 20% work, others lose 8%.");
            }
            if(Sim.StudyAdvice(id) is {} adv)
            {
                P("Suggested next step");
                Link(Row(),adv);
                if(!Spectating||Sim.ObservationNation<0)P(Sim.StudyRecommendation(id));
            }
            foreach(string key in r.Queue)
            {
                int pos=r.Queue.IndexOf(key);
                var row=Row();Link(row,key);
                if(Spectating)continue;
                Act(row,"↑",()=>Report(Sim.MoveStudy(id,pos,-1)?"":"Keep prerequisites first."));
                Act(row,"↓",()=>Report(Sim.MoveStudy(id,pos,1)?"":"Keep prerequisites first."));
                Act(row,"First",()=>Report(Sim.PrioritiseTechnology(id,key)?"":"Complete prerequisites first."));
                var affected=Sim.DependentOrders(id,key);
                Act(row,"Remove"+(affected.Length==0?"":$" +{affected.Length}"),()=>{Sim.RemoveTechnology(id,key);Report();},
                    "Retains paid work. Also removes "+string.Join(", ",affected.Select(key=>book.ById[key].Name)));
            }
            Title($"Following plan   ·   {k.Plan.Count}");
            P(k.Plan.Count>0?string.Join(" → ",k.Plan.Select(x=>book.ById[x].Name)):"Choose a distant discovery to prepare a longer plan.");
        }
        void Advance()
        {
            var gate=Sim.GateProgress(id);
            Title(Sim.ProjectTitle(id));
            P(gate.Summary,Ui.Paper);
            var foundations=Row();
            foreach(var d in book.Technologies.Where(d=>d.Age==k.Age&&d.Foundation))Link(foundations,d.Id);
            void Evidence(bool met,string text)=>P((met?"✓   ":"○   ")+text,met?Ui.Green:Ui.Muted);
            Evidence(gate.Learning,$"Housed community and two study days ({k.DaysLearning})");
            Evidence(gate.Services,"Two working services or a civic improvement");
            Evidence(gate.Supplies,"Three days of food and a material delivery");
            Evidence(gate.Civic,$"Seat and two funded public duties ({k.CivicDays})");
            P($"{k.Transition:0.#} / {Sim.ProjectWork(id):0} work   ·   "+(k.Commissioned?"Commissioned":k.Endowment>0?$"Endowed · {k.Endowment} projects left":Ui.Cost(Sim.ProjectCost(id))+" or double labour"));
            if(!settings.Independent)
            {
                var vote=Sim.FrontierQuorum();
                P($"Open to {AgeBook.Name(Sim.State.Frontier!.Open)}   ·   {vote.Ready}/{vote.Required} ready"+(vote.Deadline>0?$"   ·   Deadline day {vote.Deadline}":""));
            }
            if(k.Synthesis)P("Synthesis funded   ·   half work on the next refinement",Ui.Green);
            if(k.Pledge>0)P($"Town {k.Pledge} has pledged materials. Use a second Civic Office to complete Planetary works.");
            if(k.Booked is {} contract)P($"Charter from {Sim.State.Nations[contract.Operator].Name}   ·   {contract.Shifts}/3 powered shifts   ·   eight gold held until day {contract.Expires}");
            else if(!Spectating&&k.LabUntil<=Sim.Day)
            foreach(var port in Sim.CivilianLaunches(id))
            {
                P($"{Sim.State.Nations[port.Nation].Name} offers twelve laboratory days. Pay eight gold on completion. Full refund on expiry or loss of access.");
                Act(Row(),"Reserve launch #"+port.Id,()=>Report(Sim.BookLaunch(id,port.Id)));
            }
            if(k.Capstone)P($"Exhibition completed   ·   {k.OperatingDays} days operating   ·   {k.Repeat} refinements",Ui.Green);
            if(Spectating)return;
            var acts=Row();
            Act(acts,"Commission",()=>Report(Sim.CommissionAge(id)),primary:true).Disabled=k.Commissioned||k.Ready;
            Act(acts,"Advance   ·   "+k.Advancement,()=>{k.Advancement=(AdvancementPolicy)(((int)k.Advancement+1)%3);Report();});
            if(k.Capstone)
            {
                float bonus=Simulation.CourseBonus(Sim.CourseCount(id,k.Course));
                P($"Applied studies   ·   {k.Course} +{bonus:P1}   ·   12% limit. Each completion adds 2 happiness for 12 days.");
                var choicesRow=Row();
                foreach(var subject in Enum.GetValues<AppliedCourse>())
                    Act(choicesRow,subject.ToString(),()=>{Sim.ChooseCourse(id,subject);Report();},primary:k.Course==subject)
                        .Disabled=k.Commissioned;
            }
            if(gate.Final)Act(Row(),k.RepeatOn?"Stop repeat studies":"Allow repeat studies",()=>{k.RepeatOn=!k.RepeatOn;Report();});
            Title("National directions");
            P("5 gold per change   ·   12 days between changes");
            string[][] choices=[["Seed stores","Intensive harvests"],["Civic schools","Patronage"],["Freight","Passengers"],["Central computing","Distributed systems"]];
            int[] ages=[2,5,9,13];
            for(int i=0;i<4;i++)
            {
                int branch=i;
                P(AgeBook.Name(ages[i])+(k.ChangeDay[i]>Sim.Day?$"   ·   available day {k.ChangeDay[i]}":""));
                P(i switch
                {
                    0=>$"Set aside 12% until less than three food days remain ({k.SeedStores:0.#}/24), or gain 14% with two field workers.",
                    1=>"Extra civic pay for 15% more group work, or 20% more solo work and 6% less group work.",
                    2=>"Spend 2 steel for 48 freight and +10% loaded speed, or carry 36 with +25% passenger speed.",
                    _=>"35% faster when powered, 10% slower offline, or 17% faster with two teachers and 0.5 gold per day."
                });
                var row=Row();
                foreach(int side in new[]{1,2})
                    Act(row,choices[i][side-1],()=>Report(Sim.ChooseDirection(id,branch,side)?"":"Check funds or cooldown."),primary:k.Directions[i]==side)
                        .Disabled=k.Age<ages[i]||k.Directions[i]==side;
            }
        }
        void Faculty()
        {
            Title("Scholars and apprentices");
            P("A working Hearth teaches early lessons. Study requires a free post, a living worker and time to reach the site.");
            if(!Spectating)
            {
                Act(Row(),"Assign available worker",()=>Report(Sim.AppointLearner(id)));
                Act(Row(),"Train an apprentice",()=>Report(Sim.AddAssistant(id)));
                Act(Row(),"Joint review   ·   6 gold",()=>Report(Sim.AcademicReview(id)??"Review underway. Six days of increased output."),
                    "Two experienced scholars spend one third of a day in discussion. +12% work for six days. 24 day cooldown.");
                if(Sim.HasDiplomacy)
                    foreach(var visitor in Sim.State.Citizens.Values.Where(c=>c.Nation!=id&&c.CareerStudy!=null&&Sim.CanSeeCitizen(id,c)))
                    {
                        Act(Row(),"Invite "+visitor.PersonalName+"   ·   18 gold",()=>Report(Sim.OfferScholarPost(id,visitor.Id)??"Fellowship offered. Household departing."));
                        if(r.Completed.Contains("visiting-fellows")&&Sim.Eligible(id,book.ById["visiting-fellows"]))
                            Act(Row(),"12-day visit   ·   18 gold",()=>Report(Sim.OfferScholarPost(id,visitor.Id,true)??"Visiting fellow on the way."),
                                "The faculty appointment ends after twelve days. The household retains its new residence.");
                    }
            }
            foreach(var c in Sim.State.Citizens.Values.Where(c=>c.Nation==id&&(c.CareerStudy!=null||
                Sim.State.Buildings.TryGetValue(c.Workplace,out var job)&&Sim.TeachingTier(job)>0)).OrderByDescending(c=>c.Id==k.Lead))
            {
                var career=c.CareerStudy;
                P((c.Id==k.Lead?"◆   ":"")+c.PersonalName+"   ·   "+(career?.Rank??"Learner"),Ui.Gold,16);
                P($"{career?.Field}   ·   {career?.Work??0:0.#} work   ·   {career?.Discoveries??0} discoveries\nAptitude {Simulation.Aptitude(c.Id)}   ·   Creativity {Simulation.Creativity(c.Id)}   ·   {c.Activity}");
                if(career?.AwardDay>0)P($"Breakthrough on day {career.AwardDay}",Ui.Green);
                if(career?.FellowshipUntil>Sim.Day&&career.PreviousField!=null)P($"{career.Field} fellowship until day {career.FellowshipUntil}");
                if(career?.VisitEnd>Sim.Day)P($"Visiting fellow   ·   {career.VisitEnd-Sim.Day} days remaining");
                if(career is {Rival:>0})
                    P($"Rival   ·   {Sim.State.Citizens.GetValueOrDefault(career.Rival)?.PersonalName??"former colleague"}   ·   {career.ReviewWins} reviews won");
                if(career is {ContractSite:>0})P($"Travelling to post {career.ContractSite}");
                var row=Row();
                Act(row,"Biography",()=>ShowBiography(c.Id));
                if(Spectating)continue;
                Act(row,"Make lead",()=>Report(Sim.AppointLearner(id,c.Id)));
                if(career!=null)
                    Act(row,career.HigherPay?"Standard pay":"Pay +50%",()=>{career.HigherPay=!career.HigherPay;Report();},
                        "Higher teaching pay helps retain this scholar and increases daily wage costs.");
                if(career!=null&&Sim.HasDiplomacy)
                    Act(Row(),career.OfferedUntil>=Sim.Day?"Withdraw permission to move":"Allow foreign offers for 12 days",()=>
                    {career.OfferedUntil=career.OfferedUntil>=Sim.Day?0:Sim.Day+12;Report();},
                    "Allows a foreign employer to recruit this scholar and household. A higher salary or fellowship still protects the post.");
                if(career!=null)
                    Act(Row(),"6 gold   ·   "+diagram.Choice.Field+" fellowship",()=>Report(Sim.Fellowship(id,c.Id,diagram.Choice.Field)?
                        "Specialisation funded for 12 days.":"Check treasury or existing fellowship."));
            }
        }
        void History()
        {
            if(r.Completed.Contains("public-accounts"))
            {
                Title("Previous day’s accounts");
                P($"Study administration · {Sim.StudyAdministrationCost(id):0.##} gold on the next paid day. A staffed Civic Office reduces this fee by 20%.");
                foreach(var resource in Enum.GetValues<Sovereign.Core.Resource>())
                {
                    int slot=(int)resource;
                    float gain=n.Production[slot],spent=n.Consumption[slot],deficit=spent-gain;
                    if(gain==0&&spent==0)continue;
                    string outlook=r.Completed.Contains("data-science")&&deficit>.01f?
                        $"   ·   {n.Stock[slot]/deficit:0.#} days left at that rate":"";
                    P($"{resource}   ·   +{gain:0.#}   −{spent:0.#}   ·   {n.Stock[slot]:0.#} in reserve"+outlook);
                }
            }
            Title("Annals of discovery");
            if(Sim.ObservationNation<0)
            {
                foreach(var other in Sim.State.Nations)
                {
                    int era=Sim.CurrentAge(other.Id);
                    Act(Row(),other.Name+"   ·   "+AgeBook.Name(era),()=>ShowAges(null,other.Id));
                    P($"Day {other.Knowledge!.Entered[era]}   ·   {Sim.StudySummary(other.Id)}");
                    P("Next priority · "+Sim.StudyRecommendation(other.Id));
                }
            }
            foreach(var entry in k.Chronicle.AsEnumerable().Reverse())
            {
                var d=book.ById.GetValueOrDefault(entry.Id);
                P($"Day {entry.Day}   ·   {AgeBook.Name(entry.Era)}   ·   {d?.Name??entry.Id}",Ui.Gold);
                P((entry.Name==""?"":entry.Name+"   ·   ")+entry.Source+(entry.Site>0?"   ·   #"+entry.Site:""));
            }
        }
        Act(bar,"Current",()=>Open(Current()));
        Act(bar,"Return",CloseOverlay,primary:true);
        chooser.AddChild(search);chooser.AddChild(filter);
        Act(chooser,"List / tree",()=>{var old=diagram.Choice;diagram.Compact=!diagram.Compact;diagram.Filter();diagram.SelectCard(old);});
        Act(chooser,"Fit",diagram.Fit);
        Act(chooser,"−",()=>diagram.Magnify(.85f,diagram.Size*.5f));
        Act(chooser,"+",()=>diagram.Magnify(1.18f,diagram.Size*.5f));
        Act(chooser,"Focus",()=>diagram.SelectCard(diagram.Choice));
        foreach(var a in book.Ages)
        {
            var b=Act(strip,$"{(a.Number>settings.Ceiling?"×":a.Number<k.Age?"✓":a.Number==k.Age?"◆":"")} {a.Number:D2}",
                ()=>Open(book.Technologies.First(d=>d.Age==a.Number).Id),a.Name+"   ·   "+a.Theme,a.Number==k.Age);
            b.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        }
        string[] tabs=["Idea","Plan","Age","People","History"];
        foreach(var label in tabs)Act(pages,label,()=>Page(Array.IndexOf(tabs,label)));
        diagram.Bind(Sim,id,d=>Page(0));
        search.TextChanged+=s=>{diagram.Query=s.Trim();diagram.Filter();};
        filter.ItemSelected+=i=>{diagram.Field=(int)i-1;diagram.Filter();};
        diagram.SelectCard(book.ById[selected??Current()]);
        Callable.From(()=>{if(IsInstanceValid(diagram)&&diagram.IsInsideTree())diagram.Recentre();}).CallDeferred();
    }
}
