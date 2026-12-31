using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void PatricianDesk(VBoxContainer panel,Nation n)
    {
        var docket=Sim.PatricianRegister(n.Id);
        var roll=Ui.Column(panel,4);
        roll.Name="PatricianRoll";
        roll.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        SeatLine(roll,"Hall of Tenders",Ui.Gold,17);
        SeatLine(roll,"Silk   ·   "+docket.Silk,Ui.Paper,14);
        SeatLine(roll,"Iron   ·   "+docket.Iron,Ui.Paper,14);
        SeatLine(roll,docket.Terms,Ui.Gold,14);
        var details=Ui.Column(roll,4);
        details.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        details.Visible=n.Seat.Read("contract")>0||n.Seat.Read("bidClose")>0;
        SeatLine(details,$"District   {docket.District}   ·   Inspector   {docket.Inspector}",Ui.Paper,14);
        SeatLine(details,docket.Settlement,Ui.Paper,14);
        SeatLine(details,"Each Silk seat adds 3% trade. Iron adds 3% industry. Keep the gap below three seats to prevent a monopoly.",Ui.Muted,14);
        SeatLine(details,"Choose a direct award for certainty or invite both patrons to post gold. The losing bid goes back immediately. Deliver the wood to collect the winning bid and fill a vacant seat.",Ui.Muted,14);
        SeatLine(details,docket.Succession,Ui.Muted,14);
        SeatLine(details,"An open market   ·   Fulfil a contested award and hold three seats per house with suppliers paid.",Ui.Gold,14);
        string Caption()=>details.Visible?"Hide the tender book":"Open the tender book";
        var toggle=MenuButton(roll,Caption(),()=>{});
        toggle.Name="PatricianToggle";
        toggle.TooltipText="Inspect the contract district, household receipts, seat bonuses and succession rules.";
        toggle.Pressed+=()=>{details.Visible=!details.Visible;toggle.Text=Caption();};
        roll.MoveChild(toggle,details.GetIndex());
    }

    // Mounted only by the isolated runtime smoke check. Use the same buttons,
    // alert routes and simulation calendar as a played contract.
    private void VerifyTenderButtons()
    {
        var n=Sim.State.Nations[0];
        n.SetTreasury(200);
        foreach(var person in Sim.State.Citizens.Values.Where(c=>c.Nation==0))
        {
            person.Wealth=20;person.Household=person.Id;
        }
        foreach(var id in new[]{"silk","iron","auction","awardsilk","deliver"})
        {
            if(id=="deliver")n.Stock[(int)Sovereign.Core.Resource.Wood]=10;
            var board=Sim.SeatOptions(0);
            var option=board.Choices.Single(a=>a.Id==id);
            if(id is "awardsilk" or "deliver")
            {
                string title=id=="deliver"?"Guild contract":"Patrician bids";
                VisitBulletin(Sim.NationalBulletins().Single(item=>item.Title==title));
            }
            else GovernmentPage(1);
            Press(_overlay!,option.Name);
            CloseOverlay();
            if(n.Seat.Acted!=Sim.Day)throw new InvalidOperationException($"Tender button did not commit {id}.");
            if(id!="deliver")
            {
                int elapsed=(int)(_rules.TickRate*_rules.SecondsPerDay);
                for(int i=0;i<elapsed;i++)Sim.Advance();
            }
        }
        if(n.Seat.Read("bidWins")!=1||n.Seat.Read("silk")!=2||
            n.Stock[(int)Sovereign.Core.Resource.Wood]!=6||
            Sim.NationalBulletins().Any(item=>item.Title is "Patrician bids" or "Guild contract"))
            throw new InvalidOperationException("Tender receipt or map alert failed after delivery.");
        GD.Print("Verified tender buttons, both map alerts and one timber delivery over five days.");
    }

    private void VerifyTradingHouses()
    {
        var profiles=_rules.Nations.CampaignProfiles(3,42);
        foreach(var (number,desk,toggle) in new[]{
            (4,"PatricianRoll","PatricianToggle"),(5,"PrerogativeRoll","PrerogativeRollToggle"),
            (6,"PrerogativeRoll","PrerogativeRollToggle"),(9,"DynasticRegister","DynasticToggle"),
            (10,"DynasticRegister","DynasticToggle"),(11,"StandardRegister","StandardToggle"),
            (12,"VotiveRoll","VotiveRollToggle"),(13,"VotiveRoll","VotiveRollToggle"),
            (16,"PalaceRegister","PalaceToggle"),(17,"PalaceRegister","PalaceToggle")})
        {
            profiles[0]=profiles[0] with{Government=_rules.Nations.Governments.Single(g=>g.Value.CatalogueNumber==number).Key,Traits=[]};
            Mount(Simulation.New(_rules,42,profiles,new WorldSettings()),true);
            SetSpeed(0);
            string before=Sim.Save();
            GovernmentPage(1);
            if(_overlay!.FindChild(desk,true,false) is not Control {Visible:true}||
                _overlay.FindChild(toggle,true,false) is not Button button||button.Disabled||button.TooltipText.Length==0)
                throw new InvalidOperationException($"Missing {number} register, help or control.");
            var original=button.Text;
            if(button.ToggleMode)button.ButtonPressed=!button.ButtonPressed;
            else button.EmitSignal(BaseButton.SignalName.Pressed);
            if(original==button.Text)throw new InvalidOperationException($"Register {number} failed to switch.");
            if(button.ToggleMode)button.ButtonPressed=!button.ButtonPressed;
            else button.EmitSignal(BaseButton.SignalName.Pressed);
            bool restored=button.Text==original;
            CloseOverlay();
            if(!restored||before!=Sim.Save())throw new InvalidOperationException($"Inspecting {desk} changed government state.");
            if(number==4)VerifyTenderButtons();
        }
        GD.Print("Verified household, parliamentary, decree, imperial, merchant, field, naval, ritual and palace registers and help without spending or saving.");
    }
}
