using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void UsePreset(CommandPreset preset)
    {
        var old=_options;
        if(preset==CommandPreset.Custom) {old.Preset=preset; return;}
        _options=new CommandOptions
        {
            Battlefield=old.Battlefield, Preset=preset, Keys=old.Keys, Mouse=old.Mouse, ReducedMotion=old.ReducedMotion,
            ReducedFlash=old.ReducedFlash, Colourblind=old.Colourblind, HighContrast=old.HighContrast,
            Voice=old.Voice, ArmyVoice=old.ArmyVoice, WorkerVoice=old.WorkerVoice,
            Warnings=old.Warnings, Feedback=old.Feedback, MutedAlerts=old.MutedAlerts
        };
        var o=_options;
        switch(preset)
        {
            case CommandPreset.Classic:
                o.Drag=o.Workplace=o.Preview=o.Portraits=o.Rings=o.Waypoints=false;
                o.Paths=RouteStyle.Off;
                o.Markers=MarkerStyle.Disabled;
                o.Health=Bars.Held;
                o.Navigation.MinimapOrders=false;
                break;
            case CommandPreset.CompetitiveRTS:
                o.Acknowledgements=Responses.Reduced;
                o.Duration=1250; o.Notice=2; o.Hover=140; o.Threshold=5;
                o.WarnFood=false; o.Paths=RouteStyle.Minimal; o.Navigation.Smooth=false;
                break;
            case CommandPreset.TacticalCommander:
                o.Paths=RouteStyle.Detailed; o.Tactical=o.Persistent=true;
                o.Markers=MarkerStyle.OutlineAndDots; o.Names=Labels.Important;
                o.Plan=o.Plan with { Shape=Formation.MixedArms, Cohesion=Cohesion.Standard };
                ApplyLayers(LayerPreset.Military);
                break;
            case CommandPreset.Cinematic:
                o.Health=Bars.Held; o.Markers=MarkerStyle.Centre; o.Paths=RouteStyle.Off;
                o.Preview=o.Waypoints=o.Portraits=o.Rings=false;
                o.Navigation.Strip=false; o.Navigation.Detail=MapDetail.Terrain;
                o.Acknowledgements=Responses.Minimal;
                break;
        }
        Formation=o.Plan.Shape;
    }

    private void ApplyLayers(LayerPreset preset)
    {
        var o=_options;
        o.Layers=preset;
        if(preset==LayerPreset.Custom) return;
        o.ShowEnemies=o.ShowHealth=preset is LayerPreset.Military or LayerPreset.Standard or LayerPreset.Detailed;
        o.ShowPaths=o.ShowRallies=o.ShowOrders=preset is not (LayerPreset.Minimal or LayerPreset.Economic);
        o.ShowSupply=preset is LayerPreset.Logistics or LayerPreset.Detailed;
        o.ShowWork=preset is LayerPreset.Economic or LayerPreset.Detailed;
        o.ShowVision=preset==LayerPreset.Detailed;
        o.ShowRanges=preset is LayerPreset.Detailed or LayerPreset.Military;
    }

    private void CommandSettings(int section=0)
    {
        var o=_options;
        var panel=CampaignPanel("Command & Control",435,270);
        var head=Flow(panel);
        string[] sections=["Presets","Selection","Orders","Tactical","Workers","Display","Sound"];
        for(int i=0;i<sections.Length;i++)
        {
            int index=i;
            Chip(head,sections[i],()=>CommandSettings(index),"Configure "+sections[i].ToLowerInvariant(),index==section);
        }
        Chip(head,"Shortcuts",ShowCommandKeys,"Search, bind and reset commands");
        var rows=AdministrationRows(panel);
        void Section(string title,string text)
        {
            Ui.Text(rows,title,17,Ui.Gold);
            NationText.Paragraph(rows,text);
        }
        HFlowContainer Options()
        {
            var row=Flow(rows);
            row.AddThemeConstantOverride("h_separation",16);
            row.AddThemeConstantOverride("v_separation",9);
            return row;
        }
        switch(section)
        {
            case 0:
                Section("Play style","Presets apply immediately. Your keyboard bindings, mouse modifiers, accessibility colours and audio levels carry over.");
                string[] notes=["Recommended · direct staffing, formation dragging, paths and individual destinations.",
                    "Familiar inspection and construction with traditional gathering and minimal indicators.",
                    "Brief signals, fewer voices, rapid camera transitions and no low-ration confirmation.",
                    "Mixed arms, standard cohesion, detailed paths, ranges and persistent endpoints.",
                    "Reduce permanent labels, groups, paths and ground detail.",
                    "Keep the current settings and tailor each tab."];
                foreach(var preset in Enum.GetValues<CommandPreset>())
                {
                    var row=Ui.Row(rows);
                    var b=Chip(row,Words(preset),()=>{UsePreset(preset);CommandSettings();},notes[(int)preset],o.Preset==preset);
                    b.CustomMinimumSize=new(172,31);
                    Ui.Text(row,notes[(int)preset],13);
                }
                break;
            case 1:
                Section("Selection",$"{KeyLabel("Cycle")} cycles military and civilians. Restore retrieves surviving members of your original selection. {ModText(Mod("Add"))}click adds or removes one member.");
                var choices=Options();
                Check(choices,"Prefer military in mixed boxes",o.SmartArmy,x=>o.SmartArmy=x);
                Check(choices,"Double-click visible equivalents",o.DoubleSelect,x=>o.DoubleSelect=x);
                Check(choices,"Selection sounds",o.SelectionSound,x=>o.SelectionSound=x);
                Check(choices,"Interactive portraits",o.Portraits,x=>o.Portraits=x);
                Check(choices,"Extra selection rings",o.Rings,x=>o.Rings=x);
                NumberSetting(choices,"Drag threshold (px)",o.Threshold,3,26,x=>o.Threshold=x);
                NumberSetting(choices,"History depth",o.HistoryDepth,0,32,x=>o.HistoryDepth=x);
                NumberSetting(choices,"Wounded below %",o.Wounded,5,100,x=>o.Wounded=x,5);
                NumberSetting(choices,"Food warning (days)",o.FoodDays,1,5,x=>o.FoodDays=x);
                Chip(rows,"Control groups and camera settings",ShowChartSettings);
                break;
            case 2:
                Section("Movement",$"Right-drag from centre to flank. Esc cancels. Waypoints show requests. Groups of 100+ share nearby paths. Hold [{KeyLabel("Paths")}] or use Individual paths to see every route.");
                var orders=Options();
                Pick(orders,"Destinations",o.Markers,x=>o.Markers=x);
                Pick(orders,"Paths",o.Paths,x=>o.Paths=x);
                Pick(orders,"Response",o.Acknowledgements,x=>o.Acknowledgements=x);
                Check(orders,"Right-drag formation",o.Drag,x=>o.Drag=x);
                Check(orders,"Number pending orders",o.Waypoints,x=>o.Waypoints=x);
                Check(orders,"Individual paths",o.PathsSeparate,x=>o.PathsSeparate=x);
                Check(orders,"Persistent destinations",o.Persistent,x=>o.Persistent=x);
                Check(orders,"Report adjustments",o.Adjustments,x=>o.Adjustments=x);
                Check(orders,"Confirm targeted attack",o.ConfirmAttack,x=>o.ConfirmAttack=x);
                Check(orders,"Warn before low-food march",o.WarnFood,x=>o.WarnFood=x);
                NumberSetting(orders,"Recent orders",o.Reports,1,80,x=>o.Reports=x);
                Chip(rows,"Formation, cohesion, retreat, escort and defence",ShowFormation);
                break;
            case 3:
                Section("Tactical display",$"Toggle [{KeyLabel("Tactical")}] or hold [{KeyLabel("TacticalHold")}]. Ranges show nominal reach. Terrain, visibility and ammunition still apply.");
                var layers=Options();
                Check(layers,"Enabled",o.Tactical,x=>o.Tactical=x);
                Pick(layers,"Preset",o.Layers,x=>{ApplyLayers(x);CommandSettings(3);});
                Pick(layers,"Ranges",o.RangeScope,x=>o.RangeScope=x);
                void Layer(string text,bool state,Action<bool> set)=>Check(layers,text,state,x=>{o.Layers=LayerPreset.Custom;set(x);});
                Layer("Weapons and support",o.ShowRanges,x=>o.ShowRanges=x);
                Layer("Sight",o.ShowVision,x=>o.ShowVision=x);
                Layer("Paths",o.ShowPaths,x=>o.ShowPaths=x);
                Layer("Health",o.ShowHealth,x=>o.ShowHealth=x);
                Layer("Enemies",o.ShowEnemies,x=>o.ShowEnemies=x);
                Layer("Rally flags",o.ShowRallies,x=>o.ShowRallies=x);
                Layer("Depots",o.ShowSupply,x=>o.ShowSupply=x);
                Layer("Workplaces",o.ShowWork,x=>o.ShowWork=x);
                Layer("Orders",o.ShowOrders,x=>o.ShowOrders=x);
                var info=Options();
                Pick(info,"Health",o.Health,x=>o.Health=x);
                Pick(info,"Labels",o.Names,x=>o.Names=x);
                Pick(info,"Supply",o.Supply,x=>o.Supply=x);
                Check(info,"Company summaries at distance",o.CompanyBars,x=>o.CompanyBars=x);
                Check(info,"Status icons",o.StatusIcons,x=>o.StatusIcons=x);
                break;
            case 4:
                Section("Workplace orders","Right-click a finished workplace to fill real vacancies. Manual jobs take priority over ordinary automation. Eating and resting preserve the job. Auto work covers new construction and upgrades you order.");
                var work=Options();
                Check(work,"Direct workplace assignment",o.Workplace,x=>o.Workplace=x);
                Pick(work,"After manual construction",o.FinishBuilding,x=>o.FinishBuilding=x);
                Ui.Text(rows,"Queued orders come first. Returning builders need a vacant, accessible former post.",14,Ui.Muted)
                    .AutowrapMode=TextServer.AutowrapMode.WordSmart;
                Check(work,"Resource gathering",o.Gathering,x=>o.Gathering=x);
                Check(work,"Vacancy previews",o.Preview,x=>o.Preview=x);
                Check(work,"Distribute across similar workplaces",o.AutoDistribute,x=>o.AutoDistribute=x);
                Check(work,"Worker alerts",o.WorkerAlerts,x=>o.WorkerAlerts=x);
                Check(work,"Army alerts",o.ArmyAlerts,x=>o.ArmyAlerts=x);
                NumberSetting(work,"Alert cooldown (seconds)",o.Cooldown,5,240,x=>o.Cooldown=x,5);
                if(!Spectating)
                {
                    Chip(rows,"National automation",ShowAutomation);
                    Chip(rows,"Alert rules and idle workers",DispatchCentre);
                }
                break;
            case 5:
                Section("Accessibility","Sizes use logical pixels at the current interface scale. Commands use shapes as well as colour.");
                var display=Options();
                Check(display,"High contrast",o.HighContrast,x=>o.HighContrast=x);
                Check(display,"Colourblind palette",o.Colourblind,x=>o.Colourblind=x);
                Check(display,"Reduced motion",o.ReducedMotion,x=>o.ReducedMotion=x);
                Check(display,"Reduced flashes",o.ReducedFlash,x=>o.ReducedFlash=x);
                NumberSetting(display,"Cursor",o.Cursor,14,40,x=>o.Cursor=x);
                NumberSetting(display,"Ring width",o.Ring,1,6,x=>o.Ring=x);
                NumberSetting(display,"Marker %",o.Marker,50,220,x=>o.Marker=x,5);
                NumberSetting(display,"Formation %",o.FormationSize,50,220,x=>o.FormationSize=x,5);
                NumberSetting(display,"Duration (ms)",o.Duration,600,6000,x=>o.Duration=x,50);
                NumberSetting(display,"Opacity %",o.Opacity,15,100,x=>o.Opacity=x,5);
                NumberSetting(display,"Path width",o.PathWidth,1,6,x=>o.PathWidth=x);
                NumberSetting(display,"Path opacity %",o.PathOpacity,10,100,x=>o.PathOpacity=x);
                NumberSetting(display,"Labels",o.Label,10,22,x=>o.Label=x);
                NumberSetting(display,"Health bars",o.Bar,20,72,x=>o.Bar=x);
                NumberSetting(display,"Feedback (s)",o.Notice,1,15,x=>o.Notice=x);
                NumberSetting(display,"Hover delay (ms)",o.Hover,0,1500,x=>o.Hover=x,10);
                Chip(rows,"Resolution and UI scale",ShowDisplaySettings);
                break;
            case 6:
                Section("Acknowledgements","Voice and feedback gains are relative to your sound mix. One speaker acknowledges each group order.");
                var sounds=Options();
                Pick(sounds,"Mode",o.Acknowledgements,x=>o.Acknowledgements=x);
                NumberSetting(sounds,"Commands",o.Feedback,0,100,x=>o.Feedback=x);
                NumberSetting(sounds,"All voices",o.Voice,0,100,x=>o.Voice=x);
                NumberSetting(sounds,"Military",o.ArmyVoice,0,100,x=>o.ArmyVoice=x);
                NumberSetting(sounds,"Workers",o.WorkerVoice,0,100,x=>o.WorkerVoice=x);
                NumberSetting(sounds,"Alerts",o.Warnings,0,100,x=>o.Warnings=x);
                Chip(rows,"Interface, effects and ambience",ShowSoundMix);
                break;
        }
        var footer=Ui.Row(panel);
        Chip(footer,"Camera & map",ShowChartSettings);
        Chip(footer,"Original keyboard setup",ShowSpeedKeys);
        Ui.Space(footer);
        Chip(footer,"Save & return",()=>{SaveCommandOptions();CloseOverlay();_hud?.Refresh(true);}, "Save to this device without changing campaign saves",true);
    }
}
