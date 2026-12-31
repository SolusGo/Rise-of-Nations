using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    internal void ShowGovernment() => GovernmentPage(0);
    private static readonly string[] SeatSections =
    [
        "Overview","Unique mechanic","Leader","Cabinet","Politics","Legislation","Elections",
        "Constitution","Reforms","National traits","Public opinion","Regions","Projects","National history","Statistics","Automation"
    ];

    private void TransitionComparison(VBoxContainer panel,NationPolicy current,NationPolicy proposed)
    {
        var delta=NationText.DraftChange(current,proposed);
        foreach(var pair in current.ActiveSynergies.Except(proposed.ActiveSynergies))
            SeatLine(panel,"Lost   ·   "+NationDesigner.SynergyText(pair),Ui.Red,14);
        if(delta.Length>0)
            SeatLine(panel,"Change from charter and traits alone   ·   excludes laws and conditional bonuses\n"+delta,Ui.Muted,14);
    }

    private void TransitionTraits(VBoxContainer panel,Nation n,Government target,NationTrait[] retained,List<NationTrait> chosen)
    {
        const int size=7;
        var catalog=_rules.Nations;
        var profile=n.Profile!;
        int capacity=NationProfile.TraitLimit-retained.Length;
        // Start with the incoming signatures and shared pool. Foreign
        // signatures follow only in unrestricted campaigns.
        var source=catalog.AvailableTraits(target);
        if(profile.UnrestrictedTraits)source=source.Concat(catalog.Traits.Keys);
        var candidates=source.Except(retained).ToArray();
        int current=0;
        var baseline=new NationPolicy(catalog,profile);
        var selectedRows=Ui.Column(panel,4);
        var search=new LineEdit { Name="TransitionTraitSearch",PlaceholderText="Search traits by name, category or effect",
            ClearButtonEnabled=true,MaxLength=64,SizeFlagsHorizontal=Control.SizeFlags.ExpandFill };
        panel.AddChild(search);
        var pages=Ui.Row(panel,8);
        var matches=candidates;
        Button previous=null!,next=null!,suggest=null!,clear=null!;
        Label count=null!;
        VBoxContainer results=null!;
        previous=MenuButton(pages,"Previous",()=>Show(current-1));
        count=Ui.Text(pages,"",14,Ui.Muted);
        next=MenuButton(pages,"Next",()=>Show(current+1));
        results=Ui.Column(panel,3);
        var options=Ui.Row(panel,6);
        suggest=MenuButton(options,"Suggest compatible traits",()=>
        {
            chosen.AddRange(catalog.SuggestReplacements(target,[..retained,..chosen]));
            Show(current);
        });
        clear=MenuButton(options,"Clear replacements",()=>{chosen.Clear();Show(current);});
        panel.MoveChild(options,selectedRows.GetIndex());
        void Toggle(NationTrait id)
        {
            if(!chosen.Remove(id))
            {
                if(chosen.Count>=capacity || !chosen.Concat(retained).All(t=>catalog.Compatible(t,id)))return;
                chosen.Add(id);
            }
            Show(current);
        }
        void Show(int page)
        {
            int total=Math.Max(1,(matches.Length+size-1)/size);
            current=Math.Clamp(page,0,total-1);
            previous.Disabled=current==0;
            next.Disabled=current+1==total;
            count.Text=$"{matches.Length} results   ·   {current+1} / {total}";
            Ui.Clear(selectedRows);
            suggest.Disabled=chosen.Count>=capacity;
            clear.Disabled=chosen.Count==0;
            SeatLine(selectedRows,$"Optional replacements   ·   {chosen.Count}/{capacity}",Ui.Gold);
            foreach(var id in chosen)
                MenuButton(selectedRows,"Remove   ·   "+catalog.Traits[id].Name,()=>Toggle(id),true);
            var preview=new NationPolicy(catalog,profile with {Government=target,Traits=[..retained,..chosen]});
            if(preview.SignaturePair)SeatLine(selectedRows,"Pair   ·   "+NationText.Pair(preview.Government),Ui.Green,14);
            foreach(var pair in preview.ActiveSynergies)SeatLine(selectedRows,NationDesigner.SynergyText(pair),Ui.Green,14);
            TransitionComparison(selectedRows,baseline,preview);
            foreach(var id in chosen)
                if(catalog.Traits[id].Conditional is {} bonus)
                    SeatLine(selectedRows,catalog.Traits[id].Name+"   ·   "+NationDesigner.ConditionalText(bonus),Ui.Muted,14);
            Ui.Clear(results);
            if(matches.Length==0)SeatLine(results,"No matching traits. Try a shorter search.",Ui.Muted);
            foreach(var id in matches.Skip(current*size).Take(size))
            {
                var trait=catalog.Traits[id];
                bool active=chosen.Contains(id);
                var block=chosen.Concat(retained).Where(t=>t!=id && !catalog.Compatible(t,id))
                    .Select(t=>"Conflicts with "+catalog.Traits[t].Name).FirstOrDefault();
                if(!active && chosen.Count>=capacity)block="Remove a trait to make room.";
                var owner=trait.ExclusiveTo is {} g ? catalog.Governments[g].Name : "Shared";
                var button=MenuButton(results,(active?"Remove   ·   ":"")+trait.Name+"   ·   "+owner,()=>Toggle(id),active);
                button.ClipText=true;
                button.Alignment=HorizontalAlignment.Left;
                button.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;
                button.Disabled=!active && block!=null;
                button.TooltipText=trait.Description+"\n"+NationText.Summary(trait);
                if(trait.Conditional is {} condition)button.TooltipText+="\n"+NationDesigner.ConditionalText(condition);
                if(NationDesigner.InactiveBenefit(catalog,trait,target) is {} reason)button.TooltipText+="\n"+reason;
                if(block!=null)button.TooltipText+="\n"+block;
            }
        }
        search.TextChanged+=value=>
        {
            string query=value.Trim();
            bool Contains(string text)=>text.Contains(query,StringComparison.OrdinalIgnoreCase);
            matches=query.Length==0?candidates:candidates.Where(id=>
            {
                var trait=catalog.Traits[id];
                return Contains(trait.Name) || Contains(trait.Category) || Contains(trait.Description) ||
                    trait.ExclusiveTo is {} owner && Contains(catalog.Governments[owner].Name) ||
                    trait.Effects.Keys.Any(e=>Contains(NationText.EffectName(e))) ||
                    trait.Conditional is {} benefit && (Contains(benefit.When)||Contains(NationText.EffectName(benefit.Effect)));
            }).ToArray();
            Show(0);
        };
        Show(0);
    }

    private static string DecisionAmounts(DecisionReceipt d)=>
        $"Fee {d.Fee}   ·   Net gold {d.NetGold:+0.##;-0.##;0}   ·   Trust {d.Trust:+0;-0;0}   ·   Legitimacy {d.Legitimacy:+0;-0;0}";

    private bool _showProgrammeBills,_showPlayerPledges,_showHearings;

    private void GovernmentPage(int page,int offset=0,string? message=null,Government? proposed=null,NationTrait[]? selected=null)
    {
        if(!_playing || Spectating)return;
        var n=Sim.State.Nations[0]; var s=n.Seat; var m=n.Ministry;
        var policy=Sim.Policy(0); var rule=policy.Government;
        var body=CampaignPanel("The Seat of Power",504,295);
        body.Name="SeatDashboard";
        var title=Ui.Row(body,12);
        NationFlags.Add(title,new Vector2(51,32),_view.Nations.Flag(0));
        var identity=Ui.Text(title,n.Name,17,Ui.Gold,true);
        identity.ClipText=true;identity.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;
        identity.TooltipText=n.Name;identity.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        var charter=Ui.Text(title,rule.Name,16);
        charter.ClipText=true;charter.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;
        charter.TooltipText=rule.Name;charter.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        Ui.Text(title,$"{m.Approval}% approval     {n.Treasury:0.#} gold",15,Ui.Gold);
        MenuButton(title,"Close",CloseOverlay);
        var split=Ui.Row(body,18);split.SizeFlagsVertical=Control.SizeFlags.ExpandFill;
        VBoxContainer Pane(float width)
        {
            var scroll=new ScrollContainer {CustomMinimumSize=new Vector2(width,0),FollowFocus=true,
                HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled,SizeFlagsVertical=Control.SizeFlags.ExpandFill};
            if(width==0)scroll.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
            split.AddChild(scroll);
            var controls=Ui.Column(scroll,width>0 ? 3 : 9);
            controls.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
            return controls;
        }
        var sidebar=Pane(202);
        sidebar.Name="GovernmentSections";
        var navigation=new List<Button>();
        var panel=Pane(0);
        for(int i=0;i<SeatSections.Length;i++)
        {
            int tab=i;
            var button=MenuButton(sidebar,SeatSections[i],()=>Go(tab),i==page);
            navigation.Add(button);
            button.Alignment=HorizontalAlignment.Left;
            button.GuiInput+=e=>
            {
                if(e is not InputEventKey {Pressed:true} key)return;
                int next=key.Keycode switch {Key.Up=>(tab+SeatSections.Length-1)%SeatSections.Length,
                    Key.Down=>(tab+1)%SeatSections.Length,Key.Home=>0,Key.End=>SeatSections.Length-1,_=>-1};
                if(next<0)return;
                button.AcceptEvent();
                navigation[next].GrabFocus();
            };
        }
        void Go(int tab)
        {
            switch(tab)
            {
                case 2: ShowMinistry();break;
                case 3: MinistryPage(1);break;
                case 6: ShowLeadership();break;
                default:GovernmentPage(tab);break;
            }
        }
        void Line(string text,Color? colour=null,int size=15)=>SeatLine(panel,text,colour,size);
        void Sub(string text)=>Line(text,Ui.Gold,19);
        void Refresh(string? issue=null)=>GovernmentPage(page,offset,issue,proposed);
        void Switch(string label,bool current,Action toggle)=>MenuButton(panel,$"{label}     ·     {(current?"On":"Off")}",()=>{toggle();Refresh();},current);
        void Paged(int total,int step)
        {
            var row=Ui.Row(panel,12);
            MenuButton(row,"Previous",()=>GovernmentPage(page,offset-step)).Disabled=offset==0;
            Ui.Text(row,$"{offset+1}–{Math.Min(total,offset+step)} of {total}",15,Ui.Muted);
            MenuButton(row,"Next",()=>GovernmentPage(page,offset+step)).Disabled=offset+step>=total;
        }
        Control ActionRow(string name,string detail,string? blocked,Action action,SeatOption? offer=null)
        {
            var row=Ui.Row(panel,10);
            var button=MenuButton(row,name,action);
            button.TooltipText=blocked??detail;
            button.Disabled=blocked!=null;
            button.CustomMinimumSize=new Vector2(205,32);
            button.ClipText=true;button.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;
            button.TooltipText=name+"\n"+detail+(blocked==null?"":"\n"+blocked);
            var info=Ui.Column(row,3);info.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
            SeatLine(info,detail,Ui.Paper,14);
            if(blocked!=null)SeatLine(info,blocked,Ui.Muted,13);
            if(offer!=null)
            {
                bool queued=s.Orders?.Queue.Any(t=>t.Id==offer.Id)==true;
                bool reserved=s.Orders?.Reserved(offer.Id)==true;
                var task=MenuButton(row,reserved?"Manual only":queued?"Queued":"Queue",()=>GovernmentPage(15,0,queued||reserved?null:Sim.QueueDecision(0,offer.Id)));
                task.TooltipText=reserved?"Only you may take this choice. Open Automation to release it.":queued?"Review queued decisions.":"Save this decision for later review. No spending or automatic approval.";
            }
            return row;
        }
        void Hearings(int bill=0)
        {
            foreach(var offer in Sim.PublicHearings(0,bill))
                ActionRow(offer.Caption,offer.Terms,offer.Block,()=>Refresh(Sim.OpenHearing(0,offer.Order)));
        }
        void HearingRecord()
        {
            var report=s.Hearing;
            if(report is {Route:HearingRoute.Petition} && Sim.Day<=report.Filed+4)
            {
                Sub("Appeal · "+report.Subject);
                Line($"File by day {report.Filed+4}. A successful appeal restores trust. The original reward remains lost.",Ui.Gold);
                Hearings();
                return;
            }
            if(report is {Sitting:true})
            {
                Sub((report.Partner<0?"Public hearing":"Joint inquiry with "+Sim.State.Nations[report.Partner].Name)+" · "+report.Subject);
                string witness=Sim.State.Citizens.TryGetValue(report.Witness,out var civilian)?civilian.Name:"Former resident";
                Line($"{witness} received {report.Paid} gold. {report.Met} qualifying days in {report.Checked} reviews. Need two by day {report.Begun+3}.");
                Line(SeatPlatform.Requirement(report.Goal),Ui.Gold);
                if(report.Partner>=0)Line("The partner must also meet its charter goal on each qualifying day.");
                return;
            }
            if(report!=null)
                Line($"{report.Subject} · {report.Route} · {report.Met}/{report.Checked} days qualified."+
                    (Sim.Day<report.Closed+12?$" New hearings from day {report.Closed+12}.":""));
            Switch("Public hearings",_showHearings,()=>_showHearings=!_showHearings);
            if(_showHearings)
                Line(s.Programme is {Earned:false}?"Finish the current promise first.":"Choose a law in force below. Repeal ends its hearing. Witness fees are final.",Ui.Muted,14);
        }
        void Programmes(bool traditions)
        {
            var active=s.Programme;
            if(active!=null)
            {
                Sub(Sim.ProgrammeName(active));
                if(active.Earned)
                    Line($"Pledge kept   ·   {PublicProgramme.BonusText(active.Effect)} until day {active.End}.",Ui.Green);
                else
                {
                    Line(SeatPlatform.Requirement(active.Goal)+$"   ·   {active.Passed}/3 qualifying days   ·   {4-active.Checks} left.");
                    Line($"Review on day {active.Deadline}. Success earns {PublicProgramme.BonusText(active.Effect)} for six days and 3 trust. Failure costs 3 trust.",Ui.Muted,14);
                }
                return;
            }
            if(s.NextProgramme>Sim.Day){Line($"Sponsorship opens on day {s.NextProgramme}.",Ui.Muted);return;}
            var offers=Sim.PublicOffers(0,traditions).ToArray();
            if(offers.Length==0)
            {
                Line(traditions?"Select two signatures or a compatible synergy at founding to unlock a national programme.":"No sponsors have a new measure.",Ui.Muted,14);
                return;
            }
            Line("Meet a goal on three of the next four days. Success earns 3 trust and a six-day bonus. Failure costs 3 trust. Start one programme every twelve days.",Ui.Muted,14);
            if(!traditions)Line("A sponsor adds votes. Early repeal ends the programme. Supporters +5 and opponents −2 if kept, −5 and +4 if missed. Standard votes remain available below.",Ui.Muted,14);
            foreach(var offer in offers)
            {
                string text=offer.Name+"   ·   "+offer.By+"\n"+offer.Requirement+"   ·   "+(offer.Ready?"Met today":"Unmet today")+"\nReward   ·   "+offer.Reward;
                if(offer.Vote is {} v)
                {
                    var act=SeatLaw.Book[offer.Order.Bill];
                    text+="\n"+act.Description+(act.Duration!=0?$"   ·   {act.Duration} days":"")+
                        (v.Replaces>0?"   ·   Replaces "+SeatLaw.Book[v.Replaces].Name:"")+"\n"+v.Forecast;
                }
                ActionRow((traditions?"Fund":"Sponsor and enact")+$"   ·   {offer.Gold} gold",text,offer.Block,()=>Refresh(Sim.SponsorProgramme(0,offer.Order)));
            }
        }
        if(message!=null)Line(message,Ui.Gold);
        switch(page)
        {
            case 0:
            {
                var leader=Ui.Row(panel,15);OfficePortrait(leader,n.Leader?.Citizen??0,88,n.Leader?.Sequence==1?n.Profile?.FounderPortrait:null,n.Profile?.Accent);
                var text=Ui.Column(leader,5);text.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
                SeatLine(text,$"{rule.LeaderTitle}   ·   {n.Leader?.Name??"Interregnum"}",Ui.Gold,21);
                SeatLine(text,$"{m.Current?.Personality}   ·   {m.Current?.Ceremony}",Ui.Muted);
                SeatLine(text,n.Profile!.Motto,Ui.Paper,16);
                if(n.Profile.NationalStory is {Length:>0} story)SeatLine(text,story,Ui.Muted);
                Sub(rule.Category);
                Line(rule.Mechanic);
                if(n.Profile.Tendencies!=null)Line(PoliticalIdentity.Summary(n.Profile),Ui.Muted,14);
                if(!Simulation.HasSeatMechanics(s.Number))Line("This institution’s dedicated gameplay is still in development.",Ui.Muted);
                var links=Flow(panel);
                MenuButton(links,"Decisions",()=>Go(1),true);
                MenuButton(links,"Ministry",ShowMinistry);
                MenuButton(links,"Council",()=>ShowCouncil());
                MenuButton(links,n.Agenda.Pending!=null?"Petition waiting":"Petitions",ShowSeatEvents,n.Agenda.Pending!=null);
                Line($"Authority {s.Legitimacy}    ·    Public trust {s.Trust}    ·    Cabinet {m.CabinetRating}    ·    {new CampaignDate(Sim.Day)}",Ui.Gold);
                if(Sim.SeatOptions(0).Crisis is {} crisis)Line(crisis,Ui.Red);
                GovernmentBrief(panel,n);
                SeatEvolution(panel,n);
                Sub("Recent decisions");
                foreach(var entry in s.Log.AsEnumerable().Reverse().Take(4))Line($"Day {entry.Day}  ·  {entry.Subject}   {entry.Text}");
                break;
            }
            case 1:
            {
                var board=Sim.SeatOptions(0);
                if(s.Number==381)SeatEraTag(panel,n);
                var heading=Ui.Row(panel,10);
                SeatEmblems.Add(heading,s.Number);
                NationText.Paragraph(heading,board.Title,19,Ui.Gold).SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
                IReadOnlyList<SeatOption> choices=board.Choices;
                if(s.Number is 357 or 363 or 381)choices=ClubDesk(panel,n,board,offset);
                else if(s.Number==441)choices=RestaurantDesk(panel,n,board,offset);
                else if(s.Number==518)choices=PirateDesk(panel,n,board,offset);
                else Line(board.Briefing);
                if(board.Crisis!=null)Line(board.Crisis,Ui.Red);
                if(board.Achievement is {} badge)
                {
                    if(s.Honours.Contains(badge))
                    {
                        var award=Ui.Row(panel,9);
                        SeatEmblems.Add(award,s.Number,true);
                        NationText.Paragraph(award,"Earned   ·   "+badge,15,Ui.Gold).SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
                    }
                    else Line("Achievement   ·   "+badge,Ui.Gold);
                }
                if(s.Number is >=656 and <=695)
                {
                    int status=s.Read("personalState");
                    if(status==2)Line($"Personal victory on day {s.Read("personalEnd")} · national play continues.",Ui.Green);
                    else
                    {
                        string objective="Meet the achievement with 50 trust after three days in the same term. Defeat, succession or health below 25 ends the attempt.";
                        if(status==1)
                        {
                            Line($"Personal challenge · {Sim.Day-s.Read("personalStart")} days · {s.Trust} trust. "+objective,Ui.Gold);
                            if(s.Number is 656 or 682 or 685 or 686 or 688 or 693 or 694 or 695)
                            {
                                var proposal=Ui.Column(panel,4);
                                MenuButton(proposal,"Review next career order",()=>
                                {
                                    foreach(Node child in proposal.GetChildren()){proposal.RemoveChild(child);child.QueueFree();}
                                    if(Sim.PlanCareerOrder(0) is not {} order)
                                    {
                                        SeatLine(proposal,"No new order is ready. Check the objective, existing orders and available resources.",Ui.Muted,14);
                                        return;
                                    }
                                    string cost=order.Building is {} kind?Ui.Cost(Sim.Rules.Buildings[kind].Cost):
                                        order.Study is {} key?Ui.Cost(Sim.StudyCost(0,key)):"";
                                    SeatLine(proposal,order.Action+(cost.Length>0?"   ·   "+cost:""),Ui.Gold,15);
                                    SeatLine(proposal,order.Terms,Ui.Paper,14);
                                    MenuButton(proposal,"Confirm career order",()=>Refresh(Sim.ConfirmCareerOrder(order)));
                                    MenuButton(proposal,"Cancel",()=>Refresh());
                                });
                            }
                        }
                        else ActionRow(status==3?"Retry personal goal":"Start personal goal",objective,Sim.PersonalGoalProblem(0),()=>Refresh(Sim.BeginPersonalGoal(0)));
                    }
                }
                if(s.Number==672 && n.Leader is {} explorer && Sim.State.Citizens.TryGetValue(explorer.Citizen,out var scout))
                {
                    if(scout.WorkOrder==WorkerOrder.Hold && Sim.CanOrder(scout,0) && scout.PendingTasks is not {Count:>0}
                        && !scout.PausedWorkQueue && Sim.WorkerBlock(scout,0)==null)
                        MenuButton(panel,"Return leader to automatic work",()=>{Sim.ReleaseWorkers(0,[scout.Id]);Refresh();});
                    else if(s.Read("due")>Sim.Day)
                        ActionRow("Send leader on survey","Leave automatic work and walk to a known, unsurveyed landscape within 100 m. The leader holds position until released.",
                            Sim.SurveyTravelProblem(0),()=>Refresh(Sim.TravelForSurvey(0)));
                }
                if(s.Acted==Sim.Day && s.Log.LastOrDefault(x=>x.Day==Sim.Day&&x.Decision!=null) is {} last)
                {
                    Line(last.Text,Ui.Green);
                    Line(DecisionAmounts(last.Decision!),Ui.Muted,14);
                }
                else if(s.Acted==Sim.Day && s.Log.LastOrDefault() is {} previous)Line(previous.Text,Ui.Green);
                StrategyGuide(panel,s.Number);
                TaskSummary(panel,n,board);
                if(Sim.State.World.RoyalLegacy)LegacyPanel(panel,n);
                if(Sim.State.World.CharterVictories)CharterPanel(panel,n);
                if(s.Number==1)RoyalHouse(panel,n);
                if(s.Number==2)ElectiveDesk(panel,n);
                if(s.Number==3)DuchyDesk(panel,n);
                if(s.Number==4)PatricianDesk(panel,n);
                if(s.Number is 5 or 6)PrerogativeDesk(panel,n);
                if(s.Number is 7 or 8)RegencyDesk(panel,n);
                if(s.Number is 9 or 10)DynasticPanel(panel,n);
                if(s.Number==11)StandardDesk(panel,n);
                if(s.Number is 12 or 13)VotiveDesk(panel,n);
                if(s.Number is 14 or 15)HouseDesk(panel,n);
                if(s.Number is 16 or 17)PalaceDesk(panel,n);
                if(s.Number is >=18 and <=120)DistrictDesk(panel,n);
                if(OfficeBook.For(s.Number) is {} volume)ShowOfficeBook(panel,n,volume);
                if(s.Number==121)VassalPanel(panel,n);
                if(s.Number==266)ExaminationDesk(panel,n,board,id=>Refresh(Sim.DecideSeat(0,id)));
                if(s.Number==266)choices=choices.Where(opt=>!(opt.Id.StartsWith("sit-",StringComparison.Ordinal) ||
                    opt.Id.StartsWith("appoint-",StringComparison.Ordinal))).ToArray();
                DecisionList(panel,n,choices,option=>
                    ActionRow(option.Name,option.Detail+(option.Gold>0?$"   ·   {option.Gold} gold":""),option.Problem,()=>Refresh(Sim.DecideSeat(0,option.Id)),option));
                break;
            }
            case 4:
                Sub("Political interests");
                MenuButton(panel,n.Agenda.Pending!=null?"Resolve a petition":"Petitions and rulings",ShowSeatEvents);
                ShowDivisions(panel,n);
                CoalitionPanel(panel,n,()=>Go(4));
                break;
            case 5 or 8:
            {
                bool reform=page==8;
                var items=SeatLaw.Book.Values.Where(x=>x.Reform==reform).ToArray();
                if(!reform)
                {
                    HearingRecord();
                    Switch("Sponsored legislation",_showProgrammeBills,()=>_showProgrammeBills=!_showProgrammeBills);
                    if(_showProgrammeBills || s.Programme!=null)Programmes(false);
                    if(s.Programme==null)
                    {
                        Switch("Show optional pledges on bills",_showPlayerPledges,()=>_showPlayerPledges=!_showPlayerPledges);
                        if(_showPlayerPledges)Line("Enact with a pledge to put 3 trust at stake. Meet the goal on three of four days to earn six days of benefits. The vote and price are unchanged.",Ui.Muted,14);
                    }
                }
                Sub(reform?"Constitutional reforms":"National statute book");
                Line("One measure per field. Replacing a law removes its effects. Repeal costs trust and reverses the sponsor’s support.",Ui.Muted,14);
                var actions=Ui.Row(panel);
                MenuButton(actions,"Council motions",()=>ShowCouncil());
                MenuButton(actions,"Political interests",()=>Go(4));
                Paged(items.Length,10);
                foreach(var bill in items.Skip(offset).Take(10))
                {
                    bool active=s.Statutes.ContainsKey(bill.Id);
                    var vote=Sim.PredictAct(0,bill.Id);
                    string replaces=vote.Replaces>0 && !active ? "   ·   Replaces "+SeatLaw.Book[vote.Replaces].Name:"";
                    Line(bill.Name+"   ·   "+bill.Domain+(active?"   ·   In force":""),active?Ui.Green:Ui.Gold,16);
                    ActionRow((active?"Repeal":reform?"Adopt":"Enact")+$"   ·   {vote.Gold} gold",
                        (active?"Removes ":"")+bill.Description+(bill.Duration>0?$"   ·   {bill.Duration} days":"")+replaces+"\n"+vote.Forecast,
                        vote.Block,()=>Refresh(Sim.RatifyAct(0,bill.Id,active)));
                    DivisionPreview(panel,n,bill);
                    if(_showHearings && active && !reform)Hearings(bill.Id);
                    if(_showPlayerPledges && !reform && !active && s.Programme==null && Sim.PlayerPledge(0,bill.Id) is {} motion)
                        ActionRow($"Enact with pledge · {vote.Gold} gold",motion.Requirement+"   ·   "+(motion.Ready?"Met":"Unmet")+" today\n"+
                            motion.Reward+$"   ·   {bill.Supporter} +5 / {bill.Opponent} −2 if kept, −5 / +4 if missed.",
                            motion.Block,()=>Refresh(Sim.SponsorProgramme(0,motion.Order)));
                }
                break;
            }
            case 7:
            {
                Sub(rule.LeaderTitle+"   ·   "+rule.Succession);
                Line(Simulation.SuccessionSummary(rule));
                Switch("Preserve charter during forced transitions",s.Protected,()=>s.Protected=!s.Protected);
                MenuButton(panel,"Succession planning",()=>MinistryPage(2));
                if(proposed is {} key)
                {
                    var next=_rules.Nations.Governments[key];
                    Sub("Proposed transition   ·   "+next.Name);
                    Line(next.Mechanic);
                    if(!Simulation.HasSeatMechanics(next.CatalogueNumber))Line("Dedicated mechanic pending.",Ui.Red);
                    var lost=n.Profile!.Traits.Where(t=>!n.Profile.UnrestrictedTraits && _rules.Nations.Traits[t].ExclusiveTo!=null);
                    Line("Exclusive traits removed   ·   "+string.Join(", ",lost.Select(t=>_rules.Nations.Traits[t].Name).DefaultIfEmpty("None")));
                    Line("Nation, incumbent, citizens, army, stores, buildings, laws, promises and treaties remain. Current institutional activity ends. Converted buildings go dormant. Title and succession follow the new charter and active reforms. Authority −12, trust −5. Visits involving this charter end. Signed visits lose their fee and cost two diplomatic trust.");
                    if(s.Read("personalState")==1)
                        Line("Your current personal challenge ends here. Its result will remain in National history.",Ui.Red);
                    if(s.Programme is {} existing)
                        Line($"The current programme will close after {existing.Passed} successful reviews. Its bonus will end.",Ui.Red);
                    int pending=(s.Orders?.Queue.Count??0)+(s.Orders?.Standing?.Count??0)+(s.WorksOrder!=null?1:0);
                    int visits=Sim.State.Nations.Count(t=>t.Seat.Office?.Outgoing is {} v && (t.Id==0 || v.Host==0 || v.Third==0));
                    if(pending+visits>0)Line($"Before confirmation   ·   {pending} pending orders will close. {visits} state visits will end.",Ui.Red);
                    if(s.Project is {Ready:false} works)Line($"Builders can finish work at #{works.Host}. Those rooms will stay dormant under {next.Name}.",Ui.Gold);
                    int available=NationProfile.TraitLimit-n.Profile.Traits.Length+lost.Count();
                    var chosen=selected?.ToList()??new List<NationTrait>();
                    var retained=n.Profile.Traits.Except(lost).ToArray();
                    if(retained.Length>0)
                        Line("Retained   ·   "+string.Join(", ",retained.Select(t=>_rules.Nations.Traits[t].Name)),Ui.Muted);
                    if(available>0) TransitionTraits(panel,n,key,retained,chosen);
                    else TransitionComparison(panel,new NationPolicy(_rules.Nations,n.Profile),
                        new NationPolicy(_rules.Nations,n.Profile with { Government=key }));
                    if(next.CatalogueNumber==736 || s.SingleCity)Line("The single-city founding restriction is permanent, even after another transition.",Ui.Red);
                    ActionRow($"Confirm · {Simulation.TransitionGold} gold","The charter changes immediately.",Sim.CheckCharter(0,key),()=>{
                        var reason=Sim.AdoptCharter(0,key,chosen.ToArray());
                        if(reason==null)GovernmentPage(0);
                        else GovernmentPage(7,offset,reason,key,chosen.ToArray());
                    });
                    MenuButton(panel,"Cancel",()=>GovernmentPage(7,offset));
                }
                else
                {
                    Sub("Review a change of government");
                    CharterDirectory(panel,n,offset);
                }
                break;
            }
            case 9:
                Sub("National programmes");
                Programmes(true);
                Sub($"Active traditions   ·   {n.Profile!.Traits.Length}/{NationProfile.TraitLimit}");
                foreach(var id in n.Profile.Traits)
                {
                    var trait=_rules.Nations.Traits[id];
                    Line(trait.Name,Ui.Gold);Line(trait.Description);
                    Line(NationText.Summary(trait),Ui.Muted,14);
                    if(NationDesigner.InactiveBenefit(_rules.Nations,trait,n.Profile.Government) is {} unavailable)
                        Line(unavailable,Ui.Red,14);
                    if(trait.Conditional is {} condition)
                    {
                        bool active=condition.Active(n);
                        Line((active?"Active":"Inactive")+"   ·   "+NationDesigner.ConditionalText(condition),
                            active?Ui.Green:Ui.Muted,14);
                    }
                }
                if(policy.SignaturePair)Line("Signature pair   ·   "+NationText.Pair(rule),Ui.Green);
                foreach(var synergy in policy.ActiveSynergies)
                    Line("Synergy   ·   "+NationDesigner.SynergyText(synergy),Ui.Green);
                Sub("Combined effects");
                NationText.EffectList(panel,policy);
                break;
            case 10:
                Sub("Public opinion");
                Line("Approval combines household mood and food security at double weight with economic security, defence, regional loyalty, trust, legitimacy, popularity and cabinet performance. One third of the previous poll carries forward.");
                OpinionHistory(panel,s);
                break;
            case 11:
                Sub("Regional mandates");
                MenuButton(panel,"Town administration",ShowSettlements);
                foreach(var t in Sim.State.Settlements.Values.Where(t=>t.Nation==0 && t.AbandonedDay==null))
                    Line($"{t.Name}   ·   {t.Residents} residents   ·   {t.Loyalty:0}% loyalty   ·   {t.Governor?.Name??"No governor"}");
                break;
            case 12:
                Sub("Institutions and commitments");
                MenuButton(panel,"Institutional buildings",ShowSeatProjects,true);
                MenuButton(panel,"Institution decisions",()=>Go(1));
                MenuButton(panel,"Council agenda",()=>ShowCouncil());
                MenuButton(panel,"Petitions",ShowSeatEvents);
                if(s.Statutes.Count==0)Line("No active legislation.");
                foreach(var entry in s.Statutes)
                    Line($"{SeatLaw.Book[entry.Key].Name}   ·   {(entry.Value==0?"Ongoing":$"Ends day {entry.Value}")}");
                break;
            case 13:
                Sub("National history");
                MenuButton(panel,"Leaders and terms",()=>MinistryPage(3));
                if(s.Transitions is {Count:>0} changes)
                {
                    Sub("Constitutional register");
                    foreach(var record in changes.AsEnumerable().Reverse())
                    {
                        var entry=Ui.Row(panel,9);
                        SeatEmblems.Add(entry,record.To);
                        NationText.Paragraph(entry,$"{new CampaignDate(record.Day)}   ·   {record.From:000} → {record.To:000}   ·   {record.Leader}   ·   {record.PriorTitle} → {record.NewTitle}",15,Ui.Gold)
                            .SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
                        Line($"Term {record.Term}   ·   {record.Charges} gold   ·   {record.Ministers} cabinet members   ·   {record.Orders} orders closed"+
                            (record.Project>0?$"   ·   Institution #{record.Project}":"")+
                            (record.Heir>0?$"   ·   Former heir #{record.Heir}":"")+(record.Consort>0?$"   ·   Former consort #{record.Consort}":""),Ui.Muted,14);
                    }
                    Sub("Daily minutes");
                }
                if(s.Careers is {Count:>0} attempts)
                {
                    Sub("Personal challenges");
                    foreach(var result in attempts.AsEnumerable().Reverse())
                    {
                        Line($"#{result.Charter:D3}   ·   term {result.Term}   ·   leader #{result.Owner}   ·   days {result.Start}–{result.End}   ·   trust {result.Trust}",Ui.Muted,14);
                        Line((result.Won?"Won   ·   ":"Ended   ·   ")+result.Reason,result.Won?Ui.Green:Ui.Paper);
                    }
                    Sub("Government minutes");
                }
                if(s.Log.Any(x=>x.Decision!=null))
                    Line("Net gold includes the fee, transfers and refunds. Changes are measured at the decision. Later awards and daily effects appear separately.",Ui.Muted,14);
                foreach(var entry in s.Log.AsEnumerable().Reverse())
                {
                    Line($"Day {entry.Day}   ·   {entry.Subject}   ·   {entry.Text}"+(entry.Trust==0?"":$"   ·   trust {entry.Trust:+0;-0}"));
                    if(entry.Decision is {} receipt)
                        Line($"#{receipt.Government:000}   ·   Term {receipt.Term}   ·   Resident #{receipt.Leader}   ·   "+DecisionAmounts(receipt),Ui.Muted,14);
                }
                break;
            case 14:
                Sub("National register");
                Line($"{s.Census.Adults} adults     {s.Census.Unhoused} without housing     {s.Census.Veterans} veterans");
                Line($"{s.Statutes.Count} active statutes     {m.Cabinet.Count} ministers     {s.Honours.Count} achievements");
                foreach(var honour in s.Honours)Line(honour,Ui.Gold);
                MenuButton(panel,"National overview",ShowOverview);
                break;
            case 15:
                Sub("Delegation");
                DecisionQueue(panel,n);
                Switch("Institution decisions",s.DelegateActions,()=>s.DelegateActions=!s.DelegateActions);
                Switch("Ordinary legislation",s.DelegateLaws,()=>s.DelegateLaws=!s.DelegateLaws);
                Switch("National programmes",s.DelegateProgrammes,()=>s.DelegateProgrammes=!s.DelegateProgrammes);
                Line("Allow funded tradition challenges. Sponsored votes also require ordinary legislation. Both protect the reserve and two paydays.",Ui.Muted,14);
                Switch("Minor petitions",n.Agenda.DelegateMinor,()=>n.Agenda.DelegateMinor=!n.Agenda.DelegateMinor);
                Switch("Cabinet appointments",m.Automatic,()=>m.Automatic=!m.Automatic);
                Line($"Treasury reserve for delegated decisions and laws   ·   {s.Reserve} gold");
                var row=Ui.Row(panel);MenuButton(row,"−10",()=>{s.Reserve=Math.Max(0,s.Reserve-10);Refresh();});
                MenuButton(row,"+10",()=>{s.Reserve=Math.Min(10000,s.Reserve+10);Refresh();});
                var funds=Simulation.InspectPayday(n);
                Sub("Protect wages and upkeep");
                Line($"Last net payday {funds.NetCost:N2} gold   ·   Protected {funds.Protected:N0}   ·   Available for fees {funds.Available:N2}",Ui.Paper,14);
                var floors=Flow(panel);
                foreach(int days in new[]{0,1,2,4})
                {
                    var button=MenuButton(floors,days==0?"Fixed reserve only":days==1?"1 payday":$"{days} paydays",
                        ()=>Refresh(Sim.ProtectPaydays(n.Id,days)));
                    button.Disabled=n.Computer || Spectating || days==s.ProtectedPaydays;
                    button.Name="ProtectPaydays"+days;
                }
                Line("Delegates keep the larger of your fixed reserve and the selected paydays, including shortfalls. This covers listed decision fees, laws, petitions and grants. Direct orders remain available.",Ui.Muted,14);
                Line($"National programmes keep at least two paydays ({funds.ProgrammeFloor:N2} gold protected).",Ui.Muted,14);
                Line("Charter changes, constitutional reforms and major petitions remain under your control.",Ui.Muted);
                break;
        }
        foreach(var item in panel.FindChildren("*","Button",true,false).OfType<Button>())item.FocusMode=Control.FocusModeEnum.All;
        navigation[page].GrabFocus();
    }
}
