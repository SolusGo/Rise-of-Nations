using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private Trigger _extraTrigger;
    private int _extraThreshold=35,_ruleSeconds=8,_temporarySeconds=30;
    private bool _editOfficerOrders;

    private static string RuleText(Trigger trigger,int threshold)=>trigger switch
    {
        Trigger.LowRations=>$"Rations below {threshold} d",
        Trigger.Contact=>$"Contact within {threshold} m",
        Trigger.AreaEntered=>$"Enemy within {threshold} m of station",
        Trigger.Recovered=>$"Strength, resolve and stamina ≥ {threshold}%",
        Trigger.Exhaustion=>$"Stamina below {threshold}%",
        Trigger.Losses=>$"Strength below {threshold}%",
        Trigger.AllyLosses=>$"Ally strength below {threshold}%",
        Trigger.AllyInTrouble=>$"Ally morale below {threshold}%",
        Trigger.LowMorale=>$"Morale below {threshold}%",
        Trigger.LowAmmo=>$"Ammo below {threshold}%",
        Trigger.BrokenRanks=>$"Integrity below {threshold}%",
        _=>Words(trigger)
    };

    private void OfficerSettings(Node section,Wing wing)
    {
        int Seconds(long until)=>(int)Math.Ceiling(Math.Max(0,until-Sim.Tick)*Sim.Step);
        if(Sim.State.Citizens.TryGetValue(wing.Officer,out var officer))
        {
            var f=officer.Field!;
            NationText.Paragraph(section,$"{Sim.OfficerApproach(wing)}   ·   {Sim.CommandRange(officer):0.#} m reach   ·   "+
                $"{f.Appointments} commands held   ·   {f.SignalsGiven} signals   ·   "+
                (f.AbilityReady>Sim.Tick?$"{Seconds(f.AbilityReady)} s recovery":"Ready to signal"),13,Ui.Muted);
        }
        if(wing.Reserve || wing.Relieving>0)
        {
            var active=Sim.FieldArmy.Wings.GetValueOrDefault(wing.Relieving);
            var partner=Sim.FieldArmy.Wings.GetValueOrDefault(wing.Link);
            var progress=Sim.Ranks(wing).Count(c=>!c.Field!.Routed && c.Field.Post is {} post && c.Position.DistanceTo(post)<1.5f);
            NationText.Paragraph(section,$"Reserve   ·   {wing.StrengthPercent}% strength   ·   {wing.Stamina:0}% stamina   ·   "+
                (active!=null?$"Relieving {active.Name}   ·   {progress}/{wing.Members.Count} at posts":
                $"Support {partner?.Name??"priority requests"} below {wing.ReserveThreshold}% strength or on distress"),13,Ui.Gold);
        }

        var leadership=Flow(section);
        Chip(leadership,_editOfficerOrders?"Hide officer orders":"Officer orders",()=>{_editOfficerOrders=!_editOfficerOrders;ArmyDesk();});
        if(wing.ActingFor!=0)
            Chip(leadership,$"Restore officer · {Seconds(wing.ActingUntil)} s",()=>{Sim.RestoreOfficer(wing);ArmyDesk();});
        else if(wing.Deputy!=0)
        {
            NumberSetting(leadership,"Acting command (s)",_temporarySeconds,5,300,v=>_temporarySeconds=v);
            Chip(leadership,"Give deputy command",()=>ArmyDesk(Sim.AssignActingOfficer(wing,wing.Deputy,_temporarySeconds)?
                "Deputy in command":"Choose an available deputy"));
        }
        if(_editOfficerOrders)
        {
            var limits=Flow(section);
            NumberSetting(limits,"Pursuit (m)",wing.Orders.Pursuit,1,160,v=>wing.Orders=wing.Orders with {Pursuit=v});
            NumberSetting(limits,"Strength %",wing.Orders.Strength,0,100,v=>wing.Orders=wing.Orders with {Strength=v});
            NumberSetting(limits,"Morale %",wing.Orders.Morale,0,100,v=>wing.Orders=wing.Orders with {Morale=v});
            NumberSetting(limits,"Stamina %",wing.Orders.Stamina,0,100,v=>wing.Orders=wing.Orders with {Stamina=v});
            NumberSetting(limits,"Rations (d)",wing.Orders.Rations,0,21,v=>wing.Orders=wing.Orders with {Rations=v});
            NumberSetting(limits,"Aggression",wing.Orders.Aggression,0,100,v=>wing.Orders=wing.Orders with {Aggression=v});
            NumberSetting(limits,"Relief priority",wing.Orders.Priority,0,100,v=>wing.Orders=wing.Orders with {Priority=v});
            var permissions=Flow(section);
            Check(permissions,"Break ranks",wing.Orders.BreakRanks,v=>wing.Orders=wing.Orders with {BreakRanks=v});
            Check(permissions,"Request help",wing.Orders.AskForHelp,v=>wing.Orders=wing.Orders with {AskForHelp=v});
            Check(permissions,"Withdraw",wing.Orders.Withdraw,v=>wing.Orders=wing.Orders with {Withdraw=v});
            Check(permissions,"Resume after manual move",wing.Orders.Resume,v=>{
                wing.Orders=wing.Orders with {Resume=v};
                if(!v)wing.ResumeMode=Delegation.Manual;
            });
            NationText.Paragraph(section,"Below the strength, morale or stamina limits an officer can withdraw. Rations set the resupply threshold. Aggression at 20 or less favours caution and 80 or more favours attack in automatic mode. Higher relief priority attracts free reserves first.",13,Ui.Muted);
            var signals=Flow(section);
            foreach(var signal in Enum.GetValues<Sovereign.Core.Signal>())
                Chip(signals,Words(signal),()=>ArmyDesk(Sim.SignalOrder(wing,signal)??"Signal given"),
                    Sim.SignalSummary(wing,signal)).Disabled=Sim.SignalProblem(wing,signal)!=null;
        }

        var status=wing.RuleReady>Sim.Tick?$"{Seconds(wing.RuleReady)} s recovery":"Ready";
        NationText.Paragraph(section,"Standing orders   ·   "+(wing.RulesEnabled?status:"Paused")+
            (wing.LastRule.Length==0?"":$"   ·   {wing.LastRule}, {(Sim.Tick-wing.LastRuleTick)*Sim.Step:0} s ago"),14,Ui.Gold);
        var rule=Flow(section);
        Pick(rule,"When",_condition,v=>_condition=v);
        NumberSetting(rule,"Threshold",_threshold,1,100,v=>_threshold=v);
        Pick(rule,"And",_extraTrigger,v=>_extraTrigger=v);
        NumberSetting(rule,"Threshold",_extraThreshold,1,100,v=>_extraThreshold=v);
        Pick(rule,"Then",_response,v=>_response=v);
        NumberSetting(rule,"Recovery (s)",_ruleSeconds,2,120,v=>_ruleSeconds=v);
        Chip(rule,"Add rule",()=>{
            if(_condition==Trigger.None){ArmyDesk("Choose a trigger");return;}
            wing.Rules.Add(new(_condition,_response,_threshold){And=_extraTrigger,SecondThreshold=_extraThreshold,Cooldown=_ruleSeconds});
            ArmyDesk();
        });
        if(wing.Rules.Count>0)
            NationText.Paragraph(section,"First matching rule wins. Recovery delays the next trigger. Enable Rules active above to resume after a normal campaign order.",13,Ui.Muted);
        for(int j=0;j<wing.Rules.Count;j++)
        {
            int index=j;
            var r=wing.Rules[index];
            var item=Flow(section);
            var title=RuleText(r.When,r.Threshold)+(r.And==Trigger.None?"":" and "+RuleText(r.And,r.SecondThreshold));
            Check(item,$"{index+1}   {title} → {Words(r.Then)}   ·   {r.Cooldown} s",r.Enabled,v=>wing.Rules[index]=wing.Rules[index] with{Enabled=v});
            Chip(item,"Prioritise",()=>{var selected=wing.Rules[index];wing.Rules.RemoveAt(index);wing.Rules.Insert(0,selected);ArmyDesk();}).Disabled=index==0;
            Chip(item,"Remove",()=>{wing.Rules.RemoveAt(index);ArmyDesk();});
        }
    }
}
