using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    // The roll is an inspection. Decisions still go through the shared board,
    // so its price, reason, once-per-day rule and confirmation always agree.
    private static VBoxContainer RoyalRoll(VBoxContainer panel,string name,string title,string heading,string summary,string hint)
    {
        var box=Ui.Column(panel,4);
        box.Name=name;
        box.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        SeatLine(box,heading,Ui.Gold,17);
        SeatLine(box,summary,Ui.Paper,14);
        var details=Ui.Column(box,4);
        details.Name="Entries";
        details.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        details.Visible=false;
        string Label()=>(details.Visible?"Hide ":"Inspect ")+title;
        var toggle=MenuButton(box,Label(),()=>{});
        toggle.Name=name+"Toggle";
        toggle.TooltipText=hint;
        toggle.Pressed+=()=>{details.Visible=!details.Visible;toggle.Text=Label();};
        box.MoveChild(toggle,details.GetIndex());
        return details;
    }

    private void RegencyDesk(VBoxContainer panel,Nation n)
    {
        var s=n.Seat;var m=n.Ministry;
        int V(string key)=>s.Read(key);
        string Person(int id)=>id<=0?"Vacant":Sim.State.Citizens.GetValueOrDefault(id) is {} c&&c.Nation==n.Id&&c.Health>0?
            $"{c.PersonalName} · age {(int)c.Age}":"Unavailable";
        if(s.Number==7)
        {
            int gap=Math.Abs(V("river")-V("hill"));
            bool frozen=gap>=3||V("default")>0;
            string advice=V("default")>0?"Repay or dissolve the commission to release joint credit.":
                gap>=3?"Close the budget gap to resume the joint charter.":V("unionDue")>0?
                $"Vote by {new CampaignDate(V("unionDue"))}. Keep one share on each side and 2 wood near the capital.":
                V("loan")>0?"Reconcile the advance before opening the diets.":V("unionKind")>0?
                $"{Simulation.DietCharter(V("unionKind"))} ends on {new CampaignDate(V("unionUntil"))}.":"Match a pair of shares for public works or convene the diets.";
            var details=RoyalRoll(panel,"TwinRoll","the two diets",
                $"River   {V("river")}/6      Hill   {V("hill")}/6      Matched   {Math.Min(V("river"),V("hill"))}",
                advice,"Check the guarantor, voting delegates and each diet’s share of relief.");
            SeatLine(details,$"River voice   {Person(V("riverVoice"))}   ·   Grants {V("riverGrants")}",Ui.Paper,14);
            SeatLine(details,$"Hill voice   {Person(V("hillVoice"))}   ·   Grants {V("hillGrants")}",Ui.Paper,14);
            if(V("loan")>0)
                SeatLine(details,$"{(V("loan")==1?"River":"Hill")} lent one share   ·   {Person(V("guarantor"))}   ·   Due {new CampaignDate(V("repay"))}",Ui.Gold,14);
            SeatLine(details,$"Public construction +{V("common")*5}%   ·   Charters signed {V("ratified")}   ·   Lapsed {V("lapsedDiets")}",Ui.Paper,14);
            int chosen=Math.Max(V("unionKind"),V("unionDraft"));
            if(chosen!=0)
            {
                string effects=chosen switch{1=>"Trade +10% and roadworks +8%",2=>"Repairs +15% and training +8%",_=>"Research +10% and hauling +8%"};
                SeatLine(details,(V("unionDraft")!=0?"Proposed":frozen?"Suspended":"Active")+"   ·   "+effects,frozen?Ui.Red:Ui.Green,14);
            }
            SeatLine(details,"A relief grant pays 3 personal gold from one funded share. Joint charters favour their sponsor at a cost of 3 regional support.",Ui.Muted,14);
            return;
        }
        var ward=Sim.State.Citizens.GetValueOrDefault(V("ward"));
        string next=V("regent")>2?"Call the transfer council to clear entrenched influence.":V("orphan")>0?"Dissolve the old wardship or nominate another candidate.":
            V("guardianDue")>0?$"Audit the accounts by {new CampaignDate(V("guardianDue"))} or discharge the guardian.":
            m.RegentFor>0?"The protected heir takes office at 16, even if the curriculum is incomplete.":
            V("accessionActive")>0?"A new wardship will replace the current graduate’s course benefits.":
            V("sealedWard")>0?"Check the succession charter and heir before retiring.":
            ward==null?"Nominate a courtier. Hereditary rulers can raise a designated child.":ward.Adult?
            $"Earliest transfer on {new CampaignDate(V("majority"))} with two lessons and at most two influence.":"The ward must reach age 16 before taking the seal.";
        var roll=RoyalRoll(panel,"WardRoll","the royal household",
            $"Lessons   {V("lessons")}/4      Influence   {V("regent")}      Handovers   {V("handover")}",next,
            "Review the legal successor, practical course and transfer conditions.");
        SeatLine(roll,"Ruler   "+Person(n.Leader?.Citizen??0)+"   ·   Protected heir   "+Person(m.RegentFor),Ui.Paper,14);
        SeatLine(roll,"Deputy   "+Person(m.Deputy)+"   ·   Designated heir   "+Person(m.CrownHeir),Ui.Paper,14);
        SeatLine(roll,"Ward   "+Person(V("ward"))+"   ·   Guardian   "+Person(V("guardian")),Ui.Paper,14);
        SeatLine(roll,$"Published audits {V("wardAudits")}   ·   Missed {V("missedAudits")}   ·   Graduate reigns {V("regencyReigns")}",Ui.Paper,14);
        string course=V("heirStudy") switch{1=>"District works · housebuilding +9%",2=>"Protocol · national influence +9%",_=>"Choose works or protocol under a guardian"};
        SeatLine(roll,$"Recovery +{V("lessons")*3}%   ·   {course}"+(V("heirStudy")>0&&V("accessionActive")==0?" once the graduate rules":""),Ui.Gold,14);
        SeatLine(roll,"Transferring the seal appoints a deputy. Giving a guardian the regency or yielding the crown retires the current ruler.",Ui.Muted,14);
    }

    private void VerifyRegencyDesk()
    {
        VerifyRoyalRoll(Government.DualMonarchy,"TwinRoll","the two diets","river");
        VerifyRoyalRoll(Government.RegencyKingdom,"WardRoll","the royal household","ward");
    }

    private void VerifyRoyalRoll(Government government,string name,string title,string opening)
    {
        var profiles=_rules.Nations.CampaignProfiles(3,42);
        profiles[0]=profiles[0] with {Government=government,Traits=[]};
        Mount(Simulation.New(_rules,42,profiles,new WorldSettings()),true);
        SetSpeed(0);
        if(opening.EndsWith('*'))
        {
            string prefix=opening[..^1];
            opening=Sim.SeatOptions(0).Choices.FirstOrDefault(x=>x.Problem==null&&x.Id.StartsWith(prefix,StringComparison.Ordinal))?.Id
                ??throw new InvalidOperationException(name+" · Missing action "+prefix);
        }
        if(Sim.DecideSeat(0,opening) is {} reason)throw new InvalidOperationException(name+" · "+reason);
        string before=Sim.Save();
        GovernmentPage(1);
        if(_overlay!.FindChild(name,true,false)?.FindChild("Entries",true,false) is not VBoxContainer entries||entries.Visible)
            throw new InvalidOperationException("Missing or expanded roll · "+name);
        Press(_overlay!,"Inspect "+title);
        if(!entries.Visible||entries.GetChildCount()<3)throw new InvalidOperationException("Empty roll · "+name);
        Press(_overlay!,"Hide "+title);
        if(entries.Visible)throw new InvalidOperationException("Roll did not fold · "+name);
        Press(_overlay!,"Close");
        if(before!=Sim.Save())throw new InvalidOperationException("Inspection changed the campaign · "+name);
    }
}
