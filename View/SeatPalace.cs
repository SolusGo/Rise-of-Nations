using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void PalaceDesk(VBoxContainer panel,Nation n)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        bool cabinet=s.Number==16;
        string Person(int id)
        {
            if(id==0)return "Vacant";
            if(Sim.State.Citizens.TryGetValue(id,out var c)&&c.Nation==n.Id)return c.PersonalName;
            return Sim.KnownArchive(n.Id,id)?.Name??"Former resident";
        }
        string Town(int id)=>Sim.State.Settlements.TryGetValue(id,out var town)&&town.Nation==n.Id?town.Name:"Former district";
        int due=V(cabinet?"palaceDue":"reviewDue");
        var box=Ui.Column(Ui.PanelCard(panel),5);
        box.Name="PalaceRegister";box.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        SeatLine(box,cabinet?"The appointments chamber":"Academy field office",Ui.Gold,16);
        string summary=cabinet
            ?due==0?$"Favourite   ·   {Person(V("client"))}   ·   Mandate {V("palaceService")} days"
                :$"{Simulation.PalaceProcedure(V("palaceTier"))}   ·   {Person(V("palaceInc"))} vs {Person(V("palaceRival"))}"
            :due==0?$"{V("localPilots")} local reports   ·   {V("enactedPilots")} directives   ·   {Simulation.PilotProgramme(V("pilotLaw"))}"
                :$"{Simulation.PilotProgramme(V("pilotKind"))}   ·   {Town(V("pilotTown"))}   ·   {V("pilotWork")} dawns remaining";
        SeatLine(box,summary,Ui.Paper,14);
        if(due>0)SeatLine(box,$"Last decision   ·   {new CampaignDate(due-1)}",due<=Sim.Day+2?Ui.Red:Ui.Gold,14);
        string label=cabinet?"appointment record":"pilot register";
        var toggle=MenuButton(box,"Show "+label,()=>{});
        toggle.Name="PalaceToggle";
        toggle.TooltipText=cabinet?"Inspect the two households, minister loyalty, hearing rules and last ruling.":
            "Review the study team, consent and district requirements, temporary directives and publication history.";
        var detail=Ui.Column(box,5);
        detail.Name="PalaceDetails";detail.Visible=false;
        void Line(string text,Color? colour=null)=>SeatLine(detail,text,colour,14);
        void Details()
        {
            if(cabinet)
            {
                if(due>0)
                {
                    var office=(Portfolio)(V("palaceOffice")-1);
                    Line(SeatPersonalities.Label(office)+"   ·   "+(n.Ministry.Cabinet.TryGetValue(office,out var job)?
                        $"{Person(job.Citizen)}   ·   Loyalty {job.Loyalty}":"Vacant"),Ui.Gold);
                    if(V("palaceTown")>0)Line($"District   ·   {Town(V("palaceTown"))}   ·   Maintain 40 loyalty");
                    if(V("palaceWitness")>0)Line("Independent witness   ·   "+Person(V("palaceWitness")));
                    if(V("palaceTier")==4)Line($"Public approval   ·   {n.Ministry.Approval}%   ·   45% required");
                    Line("A positive margin favours the challenger. The panel weighs ability, current workloads and incumbent loyalty. Confidence hearings also weigh approval.");
                    Line(V("palaceTest")>0?"The practical test added eight points.":"One practical test can add eight points. A tie favours the incumbent.");
                }
                else Line("Sponsor a minister, then invite a willing civilian from another household to contest that portfolio. Each contender must remain eligible.");
                Line("A ruling against the panel raises rivalry by four. A ruling in accord grants +8% civic building while the winner holds office, until the mandate expires.",Ui.Muted);
                Line($"{V("palaceRulings")} rulings   ·   {V("palaceRotations")} transfers   ·   {V("palaceOverrides")} overrides   ·   {V("palaceLapses")} lapses");
                if(V("lastRuling")>0)Line($"{new CampaignDate(V("lastRuling"))}   ·   {Person(V("lastWinner"))} defeated {Person(V("lastLoser"))} for {SeatPersonalities.Label((Portfolio)(V("lastOffice")-1))}.",Ui.Gold);
            }
            else
            {
                if(due>0)
                {
                    Line($"{Person(V("pilotFellow"))}   ·   Working with {Person(V("pilotPerson"))}",Ui.Gold);
                    if(V("pilotPeer")>0)Line("Second researcher   ·   "+Person(V("pilotPeer")));
                    Line(Simulation.PilotProtocol(V("pilotTier")));
                    Line("Keep both parties willing and near the district through publication. Resistance above four stops the trial. Consult the estates or guarantee privileges.");
                }
                else Line("Charter an academy. A volunteer with low health or high fatigue can try rest breaks. An unhoused resident can test a grant without changing their housing assignment.");
                Line("Local publication improves loyalty and eases resistance. A national directive adds three resistance and trades influence for faster recovery or housebuilding.",Ui.Muted);
                if(V("pilotDays")>0)Line($"{V("pilotDays")} days remaining   ·   +12% {(V("pilotLaw")==1?"recovery":"housebuilding")}   ·   −5% influence",Ui.Green);
                if(V("pilotDelay")>Sim.Day)Line($"Next trial from {new CampaignDate(V("pilotDelay"))}");
                if(V("lastPilotDay")>0)Line($"{new CampaignDate(V("lastPilotDay"))}   ·   {Person(V("lastFellow"))} published {Simulation.PilotProgramme(V("lastPilot"))} in {Town(V("lastPilotTown"))}.",Ui.Gold);
            }
            var links=Flow(detail);
            MenuButton(links,"Cabinet",()=>MinistryPage(1));
            MenuButton(links,"Accession",()=>MinistryPage(0,ceremony:true));
            MenuButton(links,"Prior reigns",()=>MinistryPage(3));
        }
        toggle.Pressed+=()=>{
            detail.Visible=!detail.Visible;
            toggle.Text=(detail.Visible?"Hide ":"Show ")+label;
            if(detail.Visible&&detail.GetChildCount()==0)Details();
        };
    }
}
