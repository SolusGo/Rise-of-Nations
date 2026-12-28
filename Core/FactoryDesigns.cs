namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Alternative production keeps the same output and loading bays. Freight,
    // reservation, power, operator and pollution checks read the installed line.
    private static readonly Dictionary<BuildingKind,ProductionRecipe> FlexibleLines=new()
    {
        [BuildingKind.Toolworks]=new(new(){[Resource.Iron]=4,[Resource.Fuel]=1},Resource.Tools,3,11,.85f),
        [BuildingKind.TextileMill]=new(new(){[Resource.Wood]=4,[Resource.Tools]=.5f},Resource.Textiles,3,8,.35f),
        [BuildingKind.Foundry]=new(new(){[Resource.Iron]=3,[Resource.Tools]=1,[Resource.Fuel]=1},Resource.Steel,3,11,.9f)
    };
    private static readonly ProductionRecipe HeatRecovery=new(new(){[Resource.Iron]=5,[Resource.Fuel]=2},Resource.Steel,4,10,1.35f);
    public ProductionRecipe? Line(Building site,bool preview=false)
    {
        var normal=Rules.Buildings[site.Kind].Recipe;
        if(!HasAges||site.Design==null||normal==null)return normal;
        var tech=State.Nations[site.Nation].Research.Completed;
        if((preview!=site.Design.Flexible)&&tech.Contains("programmable-factories")&&FlexibleLines.TryGetValue(site.Kind,out var alt))return alt;
        return site.Kind==BuildingKind.Foundry&&tech.Contains("efficient-furnaces")?HeatRecovery:normal;
    }
    public string? Retool(int owner,int id)
    {
        if(!HasAges||!State.Buildings.TryGetValue(id,out var site)||!Operable(owner,site)||!FlexibleLines.ContainsKey(site.Kind)||
            !State.Nations[owner].Research.Completed.Contains("programmable-factories"))return "Study Programmable factories and choose a working mill, foundry or toolworks";
        var d=site.Design!;
        if(d.SetupUntil>Day)return "A changeover is already in progress";
        if(!OnDuty(site)||d.Paused||site.Factory is {OperatorPause:true} or {AirPause:true})return "Bring a crew and resume production";
        var known=State.Nations[owner].Research.Completed;
        float tools=known.Contains("adaptive-fabrication")?.5f:1;
        if(!CanPayNearby(owner,new(){{Resource.Tools,tools}},site.Position))return $"Deliver {tools} tools to the workshop";
        SpendNear(owner,Resource.Tools,tools,site.Position);
        var op=site.Factory??=new();
        op.Work*=known.Contains("simulation-labs")?.75f:0;
        op.Working=false;op.PoweredBy=0;
        d.Flexible=!d.Flexible;
        d.SetupUntil=Day+(known.Contains("standard-parts")?1:2);
        return null;
    }
    private void ReviewProduction(Nation n,Building b)
    {
        if(!FlexibleLines.ContainsKey(b.Kind)||!n.Research.Completed.Contains("programmable-factories")||
            n.Amount(Resource.Tools)<5||b.Design!.SetupUntil+4>Day||Day%4!=b.Id%4)return;
        bool Ready(ProductionRecipe line,int batches)=>line.Inputs.All(i=>FactoryStock(b,i.Key)>=i.Value*batches);
        if(!Ready(Line(b)!,1)&&Ready(Line(b,true)!,3))Retool(n.Id,b.Id);
    }
    private float CrewOutput(Building b,FactoryOperation op)
    {
        if(op.PoweredBy==0)
        {
            if(b.Design==null||b.Design.Paused)return 1;
            if(b.Kind==BuildingKind.Toolworks&&b.Design.DriveUntil>Day)return 1.25f;
            return b.Kind is BuildingKind.TextileMill or BuildingKind.Toolworks&&WorkingWheel(b,true)?1.2f:1;
        }
        if(b.Design==null||b.Design.AutomationUntil<=Day)return 1.35f;
        var known=State.Nations[b.Nation].Research.Completed;
        return 1.35f*(known.Contains("automated-industry")?1.55f:1.25f)*(b.Design.TrainedUntil>Day?1.12f:1);
    }
}
