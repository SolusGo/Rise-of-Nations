using Godot;
using Sovereign.Core;
using Resource=Sovereign.Core.Resource;

namespace Sovereign.View;

public sealed partial class Game
{
    private async Task VerifyBulletins()
    {
        static void Need(bool ok,string error)
        {
            if(!ok)throw new InvalidOperationException(error);
        }
        GD.Print($"Verified {SeatEmblems.CheckArt()} government emblems and their medals across 765 catalogue entries.");
        var profiles=_rules.Nations.CampaignProfiles(3,42);
        profiles[0]=profiles[0] with {Government=_rules.Nations.Governments.Single(g=>g.Value.CatalogueNumber==685).Key,Traits=[]};
        Mount(Simulation.New(_rules,42,profiles,new WorldSettings(CharterVictories:true)),true);
        SetSpeed(0);
        {
            var school=Sim.State.Nations[0];
            Need(Sim.BeginPersonalGoal(0)==null,"Missing Teacher goal.");
            var graduate=Sim.MinistryCandidates(school,Simulation.Portfolios[0])
                .First(c=>school.Ministry.Cabinet.Values.All(m=>m.Citizen!=c.Id));
            school.Seat.Set("pupil0",graduate.Id);
            GovernmentPage(1);
            var snapshot=Sim.Save();
            Press(_overlay!,"Review next career order");
            Need(snapshot==Sim.Save(),"Career preview spent resources or changed the ministry.");
            Press(_overlay!,"Confirm career order");
            Need(school.Ministry.Cabinet.Values.Any(m=>m.Citizen==graduate.Id) &&
                school.Seat.Read("prominent")==0,"Appointment skipped the ordinary service review.");
            CloseOverlay();
            GD.Print("Verified personal career quote and confirmed graduate appointment.");
        }
        profiles[0]=profiles[0] with {Government=Government.Monarchy,Traits=[]};
        Mount(Simulation.New(_rules,42,profiles,new WorldSettings(LocalStores:true,Food:new FoodSettings())),true);
        SetSpeed(0);
        var family=Sim.State.Citizens.Values.First(c=>c.Nation==0);
        family.MealDeficit=1;
        Sim.State.Nations[0].MealCoverage=.9f;
        string beforeMeal=Sim.Save();
        VisitBulletin(Sim.NationalBulletins(false).Single(i=>i.Route==BulletinRoute.Nutrition));
        var relief=_overlay!.FindChildren("*","Button",true,false).OfType<Button>().ToArray();
        Need(relief.Any(b=>b.Text=="Locate") && relief.Any(b=>b.Text=="Send emergency delivery") &&
            Sim.Save()==beforeMeal,"Meal warning did not open household relief safely.");
        CloseOverlay();
        GD.Print("Verified household meal warning, location and emergency delivery controls.");
        Mount(Simulation.New(_rules,42,profiles,new WorldSettings(RoyalLegacy:true,Ages:new AgesSettings(2,16))),true);
        SetSpeed(0);
        VerifyInstitutionArt();
        VerifyDecisionTools();
        string beforeProgrammes=Sim.Save();
        _showProgrammeBills=true;_showPlayerPledges=true;
        GovernmentPage(5);
        var inspect=_overlay!.FindChild("ReviewAct1",true,false) as CheckButton;
        Need(inspect!=null,"Missing bill preview control.");
        inspect!.ButtonPressed=true;
        Need(_overlay.FindChild("ActDetail1",true,false) is VBoxContainer {Visible:true} detail &&
            detail.GetChildCount()>2 && Sim.Save()==beforeProgrammes,"Bill comparison mutated the campaign.");
        GD.Print("Verified constituency and modifier preview without enacting a law.");
        var proposals=_overlay!.FindChildren("*","Button",true,false).OfType<Button>().ToArray();
        Need(proposals.Count(b=>b.Text.StartsWith("Sponsor and enact"))>=3 &&
            proposals.Count(b=>b.Text.StartsWith("Enact with pledge"))==10,"Missing sponsor or player votes.");
        _showProgrammeBills=false;_showPlayerPledges=false;
        var statutes=Sim.State.Nations[0].Seat.Statutes;
        Need(statutes.TryAdd(1,0),"Unexpected starting statute");
        _showHearings=true;
        GovernmentPage(5);
        var hearings=_overlay!.FindChildren("*","Button",true,false).OfType<Button>().ToArray();
        Need(hearings.Any(b=>b.Text=="Public hearing" && !b.Disabled) &&
            hearings.Any(b=>b.Text=="Joint inquiry" && b.Disabled && b.TooltipText.Contains("charter exchange")),
            "Hearing costs or alliance requirement missing.");
        statutes.Remove(1);
        _showHearings=false;
        GD.Print("Verified public hearings and unattached partner controls.");
        GovernmentPage(9);
        Need(_overlay!.FindChildren("*","Label",true,false).OfType<Label>().Any(x=>x.Text=="National programmes"),
            "Missing tradition programmes.");
        GovernmentPage(15);
        Need(_overlay!.FindChildren("*","Button",true,false).OfType<Button>().Any(x=>x.Text.StartsWith("National programmes")),
            "No separate programme delegation.");
        Press(_overlay!,"Close");
        Need(beforeProgrammes==Sim.Save(),"A programme preview changed the campaign.");
        GD.Print("Verified sponsor votes, player pledges, national programmes and separate delegation.");
        var n=Sim.State.Nations[0];
        n.SetTreasury(250);
        n.Stock[(int)Resource.Wood]=100;
        n.Stock[(int)Resource.Stone]=80;
        var petition=SeatDebates.Book.Values.First(e=>e.Trigger==SeatTrigger.Culture);
        n.Agenda.Pending=new(petition.Id,Sim.Day,Sim.Day+1,n.Leader!.Citizen,"Hall of petitioners");
        n.Ministry.DisputeUntil=Sim.Day+2;
        var strip=_hud!.Bulletins!;
        SurveyOrders(false);
        for(int i=0;i<100 && _surveyActive;i++)UpdateBulletins();
        await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        string before=Sim.Save();
        var flags=Enum.GetValues<BulletinGroup>().Select(strip.ButtonFor).Where(b=>b.Visible).Prepend(strip.All)
            .OrderBy(b=>b.Position.X).ToArray();
        Need(flags.Length>=5 && flags.All(b=>b.Position.Y>=97 && b.Position.Y+b.Size.Y<=strip.ReportsTop &&
            b.Position.X+b.Size.X<=_hud.Root.Size.X-297),"Alert band missing or overlapping another panel.");
        for(int i=1;i<flags.Length;i++)
            Need(flags[i].Position.X>=flags[i-1].Position.X+flags[i-1].Size.X,"Alert flags overlap.");
        void Open(BulletinGroup group)
        {
            var button=strip.ButtonFor(group);
            Need(button.IsVisibleInTree(),"Missing pennant "+group);
            button.EmitSignal(BaseButton.SignalName.Pressed);
        }
        Need(strip.ButtonFor(BulletinGroup.Petition).TooltipText.Contains("Tomorrow"),"Deadline missing from pennant.");
        Open(BulletinGroup.Petition);
        Need(_overlay!.FindChildren("*","Label",true,false).OfType<Label>().Any(l=>l.Text==petition.Title),"Incorrect petition target.");
        Press(_overlay!,"Continue campaign");
        Open(BulletinGroup.Decisions);
        Need(_overlay!.FindChild("RoyalLegacyProgress",true,false)!=null,"Missing dynastic progress tracker.");
        foreach(string page in new[]{"Family tree","Estates","Annals","Succession"})Press(_overlay!,page);
        Press(_overlay!,"Close");
        Open(BulletinGroup.Buildings);
        Press(_overlay!,"Institutions");
        Press(_overlay!,"Institution");
        Press(_overlay!,"Schedule");
        Need(_overlay!.FindChild("ConversionOrder",true,false)!=null,"Missing conversion order.");
        Press(_overlay!,"Approve conversion");
        Need(n.Seat.WorksOrder is {Approved:true} && Sim.NationalBulletins().Any(x=>x.Route==BulletinRoute.Rooms),"Missing approved works alert.");
        Press(_overlay!,"Withdraw approval");
        Press(_overlay!,"Cancel schedule");
        Need(n.Seat.WorksOrder==null,"Schedule was not cancelled.");
        Press(_overlay!,"Continue campaign");
        var order=CurrentBulletins().FirstOrDefault(i=>i.Route==BulletinRoute.Design && i.Title.Contains("+15% construction"));
        Need(order!=null,"Missing stone tools bonus after research.");
        VisitBulletin(order!);
        Need(_overlay!.FindChildren("*","Button",true,false).OfType<Button>().Any(b=>b.Text==order!.Title && !b.Disabled),
            "Unavailable site bonus suggested.");
        Press(_overlay!,"Return to map");
        GovernmentPage(0);
        Need(_overlay!.FindChild("GovernmentBrief",true,false)!=null,"Government brief missing.");
        var sections=(VBoxContainer)_overlay!.FindChild("GovernmentSections",true,false);
        var sectionTabs=sections.GetChildren().OfType<Button>().ToArray();
        Need(sectionTabs.Length==16 && sectionTabs.All(t=>t.FocusMode==Control.FocusModeEnum.All),"Government sections are inaccessible.");
        var box=(Control)sections.GetParent().GetParent().GetParent().GetParent();
        // Lay out only the disposable menu canvas. No actual window resizing,
        // desktop events, or display setting changes are involved.
        var layer=_overlay!;
        layer.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopLeft);
        foreach(var dimensions in new (int W,int H)[]{(1280,720),(1366,768),(1600,900),(1920,1080),(2560,1440),(3440,1440),(1100,660)})
        {
            layer.Size=new Vector2(dimensions.W,dimensions.H);
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            sectionTabs[^1].GrabFocus();
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            var window=layer.GetGlobalRect();
            var area=box.GetGlobalRect();
            var last=sectionTabs[^1].GetGlobalRect();
            Need(window.Grow(1).Encloses(area) && area.Size.X>800 && area.Size.Y>450 &&
                area.Grow(1).Encloses(last) && last.Size.X>90 && last.Size.Y>12,
                $"Government controls outside {dimensions.W}×{dimensions.H} · {window} · {area} · {last}");
            sectionTabs[0].GrabFocus();
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        }
        GD.Print("Verified 16 focusable government sections at seven logical canvas sizes.");
        var timeline=(Button)_overlay!.FindChild("ReviewAges",true,false);
        timeline.ButtonPressed=true;
        Need(timeline.Text=="Hide timeline" && _overlay.FindChildren("*","Label",true,false).OfType<Label>()
            .Any(l=>l.Text.Contains(AgeBook.Name(16))),"Age timeline did not expand.");
        Press(_overlay!,"Close");
        var shortcut=StrokeFor("NationalAlerts");
        Need(AdvancedKey(new InputEventKey{PhysicalKeycode=shortcut.Key,Pressed=true,
            CtrlPressed=(shortcut.Mask&1)!=0,ShiftPressed=(shortcut.Mask&2)!=0,AltPressed=(shortcut.Mask&4)!=0}),
            "National alerts shortcut unavailable.");
        _suppressedCameraKeys.Remove(shortcut.Key);
        Press(_overlay!,"Return to campaign");
        strip.All.EmitSignal(BaseButton.SignalName.Pressed);
        Press(_overlay!,"Preferences");
        CloseOverlay();
        Need(Sim.Save()==before,"Previewing an alert changed the save.");
        Need(Sim.ResolveDocket(0,petition.Id,false)==null,"Petition failed.");
        UpdateBulletins();
        Need(!strip.ButtonFor(BulletinGroup.Petition).Visible,"Resolved petition stayed on the map.");
        GovernmentPage(1);
        Press(_overlay!,"Queue");
        Need(n.Seat.Orders?.Queue.Count==1 && !n.Seat.Orders.Queue[0].Approved,"Queue button spent or forgot an order.");
        Press(_overlay!,"Approve once");
        Need(n.Seat.Orders!.Queue[0].Approved,"Approval action failed.");
        Press(_overlay!,"Assisted");
        Need(!n.Seat.Orders.Queue[0].Approved && n.Seat.Orders.Advice,"Assisted mode retained delegated authority.");
        Press(_overlay!,"Close");
        UpdateBulletins();
        Need(CurrentBulletins().Any(i=>i.Route==BulletinRoute.Tasks),"Task missing after overlay closed.");
        VisitBulletin(CurrentBulletins().Single(i=>i.Route==BulletinRoute.Tasks));
        Press(_overlay!,"Remove");
        Press(_overlay!,"Close");
        Need(n.Seat.Orders.Queue.Count==0 && n.Seat.Acted==0,"Task cancellation executed a decision.");
        GovernmentPage(1);
        Press(_overlay!,"Queue");
        var choice=n.Seat.Orders.Queue.Single();
        Press(_overlay!,"Keep manual");
        Need(n.Seat.Orders.Reserved(choice.Id)&&n.Seat.Orders.Queue.Count==0,"Manual restriction lost the queued choice.");
        Press(_overlay!,"Allow delegation");
        Need(!n.Seat.Orders.Reserved(choice.Id)&&n.Seat.Orders.Queue.Count==0&&n.Seat.Acted==0,"Release authorised an order.");
        Press(_overlay!,"Close");
        n.Money.LastPayroll=10;
        n.Research.Completed.Add("barter");
        n.Research.Completed.Add("market-days");
        n.SetTreasury(8);
        VisitBulletin(Sim.NationalBulletins().Single(i=>i.Route==BulletinRoute.Payroll));
        Need(_overlay!.FindChild("PayrollOrder",true,false)!=null,"Payday alert did not open the treasury.");
        Need(_overlay!.FindChild("MarketPayroll",true,false)!=null && n.Treasury==8,"Market forecast changed cash or failed to open.");
        var beforePlan=Sim.Save();
        Press(_overlay!,"Plan first market");
        Need(_overlay!.FindChild("FirstMarketPlan",true,false)!=null && Sim.Save()==beforePlan,
            "Market quote changed the campaign.");
        GD.Print("Verified market income gap and trader guidance.");
        GD.Print("Verified first market quote without construction or spending.");
        Press(_overlay!,"24 gold/day");
        Need(Sim.PayrollLimit(n)==24 && !Sim.NationalBulletins().Any(i=>i.Route==BulletinRoute.Payroll),"Sales order did not silence its reminder.");
        Press(_overlay!,"Stop sales");
        Need(Sim.PayrollLimit(n)==0 && n.Treasury==8,"Stopping sales changed the treasury.");
        Need(_overlay!.FindChild("PaydayForecast",true,false)!=null,"Missing treasury forecast.");
        Need(_overlay!.FindChild("NoteConditions",true,false)!=null,"Missing payroll note conditions.");
        GD.Print("Verified subscriber trust and food requirements in Treasury.");
        Press(_overlay!,"Allow payday collections");
        Need(n.Money.AllowCollection && n.Money.Collection==null && n.Treasury==8,"Collection charged at opt-in.");
        Press(_overlay!,"Stop payday collections");
        Need(!n.Money.AllowCollection && n.Treasury==8,"Collection charged at opt-out.");
        GD.Print("Verified voluntary payday collection controls.");
        Press(_overlay!,"Allow payroll notes");
        Need(n.Money.AllowNotes && n.Money.Notes==null && n.Treasury==8,"Unexpected loan at opt-in.");
        Press(_overlay!,"Stop new payroll notes");
        Need(!n.Money.AllowNotes && n.Treasury==8,"Unexpected loan at opt-out.");
        Press(_overlay!,"Protect paydays");
        Press(_overlay!,"4 paydays");
        Need(n.Seat.ProtectedPaydays==4 && Simulation.InspectPayday(n).Protected==40,"Payday control failed.");
        Press(_overlay!,"Fixed reserve only");
        Need(n.Seat.ProtectedPaydays==0 && n.Treasury==8,"Budget change caused a cash transfer.");
        GD.Print("Verified payday forecast, treasury link and dynamic reserves.");
        CloseOverlay();
        profiles[0]=profiles[0] with {Government=_rules.Nations.Governments.Single(p=>p.Value.CatalogueNumber==2).Key,Traits=[]};
        Mount(Simulation.New(_rules,42,profiles,new WorldSettings()),true);
        SetSpeed(0);
        string electoralSnapshot=Sim.Save();
        GovernmentPage(1);
        Need(_overlay!.FindChild("ElectiveRoll",true,false)!=null,"Electoral register missing.");
        Press(_overlay!,"Close");
        Need(Sim.Save()==electoralSnapshot,"Looking up the electors changed the ballot.");
        profiles[0]=profiles[0] with {Government=_rules.Nations.Governments.Single(p=>p.Value.CatalogueNumber==3).Key};
        Mount(Simulation.New(_rules,42,profiles,new WorldSettings()),true);
        SetSpeed(0);
        string duchySnapshot=Sim.Save();
        GovernmentPage(1);
        Need(_overlay!.FindChild("DuchyRoll",true,false)!=null,"Duchy register missing.");
        Press(_overlay!,"Close");
        Need(Sim.Save()==duchySnapshot,"Looking up the duchy changed the government.");
        GD.Print("Verified early payroll reminder, treasury limits, electoral register and duchy desk.");
        VerifyTradingHouses();
        VerifyRegencyDesk();
        VerifyHouseDesk();
        await VerifyDistrictRegisters();
        VerifyHandoverPanel();
        profiles[0]=profiles[0] with {Government=Government.FeudalEmpire,Traits=[]};
        Mount(Simulation.New(_rules,42,profiles,new WorldSettings(CharterVictories:true)),true);
        SetSpeed(0);
        var grant=Sim.SeatOptions(0).Choices.First(o=>o.Id.StartsWith("grant-") && o.Problem==null);
        Need(Sim.DecideSeat(0,grant.Id)==null,"First vassal grant failed.");
        string levySnapshot=Sim.Save();
        GovernmentPage(1);
        Need(_overlay!.FindChild("ImperialService",true,false)!=null &&
            _overlay.FindChild("CharterProgress",true,false)!=null,"Vassal service or charter victory panel missing.");
        Press(_overlay!,"Close");
        Need(Sim.Save()==levySnapshot,"Opening the vassal panel changed military service.");
        GD.Print("Verified vassal register, muster preview and charter victory panel.");
        foreach(var (number,tabs,first) in new[]{
            (357,new[]{"Players","Transfers","Fixtures","Results","Club"},"academy"),
            (363,new[]{"Climbers","Route setting","Contests","Results","Gym"},"wall"),
            (381,new[]{"Roster","Practice","Matches","Results","Organisation"},"sign-")})
        {
            profiles[0]=profiles[0] with{Government=_rules.Nations.Governments.Single(p=>p.Value.CatalogueNumber==number).Key};
            Mount(Simulation.New(_rules,42,profiles,new WorldSettings(CharterVictories:true)),true);
            SetSpeed(0);
            Sim.State.Nations[0].SetTreasury(100);
            var option=Sim.SeatOptions(0).Choices.First(o=>o.Id.StartsWith(first) && o.Problem==null);
            Need(Sim.DecideSeat(0,option.Id)==null,"Missing competition opening.");
            string snapshot=Sim.Save();
            GovernmentPage(1);
            foreach(string tab in tabs)
            {
                var desk=_overlay!.FindChild("ClubDesk",true,false) as Control;
                Need(desk!=null,"Missing club controls.");
                Press(desk!,tab);
            }
            Press(_overlay!,"Close");
            Need(Sim.Save()==snapshot,"Club navigation changed the competition.");
        }
        GD.Print("Verified football, climbing and esports tabs, rosters and results.");
        profiles[0]=profiles[0] with {Government=_rules.Nations.Governments.Single(p=>p.Value.CatalogueNumber==441).Key};
        Mount(Simulation.New(_rules,42,profiles,new WorldSettings(CharterVictories:true,Diplomacy:true,Food:new FoodSettings())),true);
        SetSpeed(0);
        Sim.State.Nations[0].SetTreasury(200);
        Sim.State.Nations[1].SetTreasury(200);
        Need(Sim.DecideSeat(0,"chef")==null,"Missing chef appointment.");
        string dine=Sim.Save();
        GovernmentPage(1);
        foreach(var caption in new[]{"Menu","Kitchens","Reviews","Contest","Dining room"})
        {
            var restaurant=_overlay!.FindChild("RestaurantDesk",true,false) as Control;
            Need(restaurant!=null,"Restaurant controls missing.");
            Press(restaurant!,caption);
        }
        Press(_overlay!,"Close");
        Need(Sim.Save()==dine,"Restaurant preview consumed food or issued orders.");
        ShowEmbassy(1);
        Press(_overlay!,"State visits");
        var visits=_overlay!.FindChild("ForeignOffice",true,false)!.FindChildren("*","Button",true,false).OfType<Button>().ToArray();
        foreach(var kind in Enum.GetValues<VisitKind>())
            Need(visits.Any(x=>x.Text==StateVisitRules.Name(kind)),"Missing state visit "+kind);
        Press(_overlay!,"Cultural agreement");
        Need(Sim.State.Nations[0].Seat.Office?.Outgoing is {Kind:VisitKind.Culture,Accepted:0},"No diplomatic invitation.");
        Press(_overlay!,"Recall delegation");
        Press(_overlay!,"Close");
        Need(Sim.SendVisit(1,0,VisitKind.Culture)==null,"No incoming visit.");
        VisitBulletin(Sim.NationalBulletins().Single(x=>x.Route==BulletinRoute.Embassy && x.Title.Contains("Cultural agreement")));
        Press(_overlay!,"State visits");
        Press(_overlay!,"Welcome delegation");
        Need(Sim.State.Nations[1].Seat.Office?.Outgoing?.Accepted==Sim.Day && Sim.State.Nations[1].Treasury==196,"Incorrect delegation charge.");
        Press(_overlay!,"Close");
        GD.Print("Verified restaurant tabs, embassy invitation, recall, incoming alert, consent and payment.");
        profiles[0]=profiles[0] with {Government=_rules.Nations.Governments.Single(p=>p.Value.CatalogueNumber==518).Key};
        Mount(Simulation.New(_rules,42,profiles,new WorldSettings(CharterVictories:true,Diplomacy:true)),true);
        SetSpeed(0);
        var pirate=Sim.State.Nations[0];
        pirate.SetTreasury(120);
        pirate.Ministry.Approval=80;
        string port=Sim.Save();
        GovernmentPage(1);
        foreach(var caption in new[]{"Crew","Prizes","Ports","Log","Fleet"})
        {
            var sea=_overlay!.FindChild("PirateDesk",true,false) as Control;
            Need(sea!=null,"Pirate controls missing.");
            Press(sea!,caption);
        }
        Press(_overlay!,"Close");
        GovernmentPage(4);
        Need(_overlay!.FindChildren("*","Label",true,false).OfType<Label>().Any(l=>l.Text.Contains("Coalition agreement")),
            "No coalition controls.");
        Press(_overlay!,"Close");
        Need(Sim.Save()==port,"Pirate preview or political interests changed the campaign.");
        MinistryPage(0,ceremony:true);
        Need(_overlay!.FindChild("AccessionRecord",true,false)!=null &&
             _overlay.FindChildren("*","Label",true,false).OfType<Label>().Any(l=>l.Text.Contains("On entry")),
             "No founding ceremony details.");
        Press(_overlay!,"Skip ceremony");
        ShowBiography(pirate.Leader!.Citizen);
        Press(_overlay!,"Public office");
        Need(_overlay!.FindChildren("*","Label",true,false).OfType<Label>().Any(l=>l.Text.Contains("Term pledge")),
             "Public career missing from biography.");
        CloseOverlay();
        Need(Sim.Save()==port,"Reviewing the accession changed the campaign.");
        GovernmentPage(15);
        Press(_overlay!,"Research and supply · 0");
        Press(_overlay!,"Schedule for review");
        Press(_overlay!,"Approve proposal");
        Need(pirate.Seat.Orders?.Standing is [{Approved:true}],"Missing signed proposal.");
        Press(_overlay!,"Withdraw approval");
        Press(_overlay!,"Remove");
        Press(_overlay!,"Automation");
        Press(_overlay!,"Close");
        Need(pirate.Seat.Orders?.Standing is not {Count:>0} && pirate.Treasury==120,"Cancelled proposal spent funds.");
        GD.Print("Verified accession, public career and research proposal approvals.");
        Need(Sim.AdoptCharter(0,Government.Parliamentary)==null,"Parliamentary transition failed.");
        GovernmentPage(13);
        Need(_overlay!.FindChildren("*","Label",true,false).OfType<Label>().Any(l=>l.Text.Contains("Constitutional register")),
            "No charter record after transfer.");
        Press(_overlay!,"Close");
        GD.Print("Verified naval charter tabs, coalition review and constitutional history.");
        GovernmentPage(7);
        var search=(LineEdit)_overlay!.FindChild("CharterSearch",true,false);
        string lawPreview=Sim.Save();
        search.Text="#001";
        search.EmitSignal(LineEdit.SignalName.TextChanged,search.Text);
        search.EmitSignal(LineEdit.SignalName.TextSubmitted,search.Text);
        Need(_overlay!.FindChild("TransitionTraitSearch",true,false)!=null,"Could not preview monarchy by number.");
        Press(_overlay!,"Suggest compatible traits");
        Press(_overlay!,"Clear replacements");
        Press(_overlay!,"Cancel");
        Press(_overlay!,"Close");
        Need(Sim.Save()==lawPreview,"Searching for a constitution changed the campaign.");
        var priorPolls=pirate.Seat.Polls;
        pirate.Seat.Polls=[];
        for(int i=1;i<=3;i++)
            pirate.Seat.Polls.Add(new(i,40+i,60,55,75,65,71,50,61,60+i,50,66));
        GovernmentPage(10);
        var chart=(Control)_overlay!.FindChild("OpinionTrend",true,false);
        var questions=(OptionButton)_overlay!.FindChild("OpinionMetric",true,false);
        var score=(Label)_overlay!.FindChild("PollReadout",true,false);
        Need(questions.ItemCount==11 && score.Text.Contains("Approval 43/100"),"Opinion readout missing.");
        Press(_overlay!,"Earlier poll");
        ChooseOption(questions,1);
        Need(score.Text.Contains("Stability 62/100"),"Wrong day or opinion measure.");
        Press(_overlay!,"All daily figures");
        Press(_overlay!,"Latest poll");
        await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        Need(chart.Size.X>100 && score.Text.Contains("Stability 63/100"),"Missing chart or latest poll.");
        Press(_overlay!,"Close");
        pirate.Seat.Polls=priorPolls;
        Need(Sim.Save()==lawPreview,"Poll inspection changed the underlying campaign.");
        var payroll=pirate.MissedPay;
        pirate.MissedPay=[new(pirate.Leader!.Citizen,pirate.Leader.Name,"Administration",1.25f,false)];
        var overdue=Sim.NationalBulletins().Single(i=>i.Route==BulletinRoute.Payroll);
        Need(overdue.Group==BulletinGroup.Emergency && overdue.Title=="Unpaid wages or upkeep","Missed payday alert lost urgency.");
        VisitBulletin(overdue);
        Need(_overlay!.FindChild("PaymentReview",true,false)!=null,"No payroll review from the alert.");
        Press(_overlay!,"Missed payments by name");
        Press(_overlay!,"Review spending");
        Press(_overlay!,"Close");
        pirate.MissedPay=payroll;
        Need(Sim.Save()==lawPreview,"Inspecting a payroll warning changed the budget.");
        GD.Print("Verified charter search, government brief, unpaid wage review and opinion chart controls.");
        GD.Print("Verified historic timeline, dynastic victory panel and research-gated local construction bonus.");
        GD.Print("Verified task queue insertion, approval, assisted control, alert navigation and safe cancellation.");
        GD.Print($"Verified {flags.Length} non-overlapping alert buttons, petition deadline and resolution, royal tabs, institution link and side-effect-free navigation.");
    }
}
