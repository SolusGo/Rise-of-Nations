using Godot;
using Sovereign.Core;
using Resource=Sovereign.Core.Resource;

namespace Sovereign.View;

public sealed partial class Game
{
    private static readonly string[] FoodTabs=["Overview","Food inventory","Production","Agriculture","Hunting","Wildlife","Livestock",
        "Fishing","Processing","Storage","Nutrition","Distribution","Military supplies","Trade","Policies","Food security"];
    private static readonly string[] FoodMarks=["Food","market","hammer","wind","tent","compass","home","ship","factory","hall","Food","road","shield","Gold","scroll","tower"];
    private string _foodNotice="";
    private FoodKind? _foodDetail;
    private int _foodPlot;
    private ScrollContainer? _ledgerScroll;
    private string? _lastFoodTab;
    private Action<Point,Point>? _foodArea;
    internal string? FoodAreaLabel {get;private set;}
    private void ResetFoodArea(){_foodArea=null;FoodAreaLabel=null;}
    private void DrawFoodArea(string label,Action<Point,Point> set)
    {
        if(Spectating)return;
        CloseOverlay();
        Placement=null;
        DrawingHousing=true;
        AttackArmed=PatrolArmed=false;
        _housingStart=null;_editHousingDistrict=0;
        _foodArea=set;
        FoodAreaLabel=label;
        _hud?.Log($"Drag the boundary for {label}. Right-click to cancel.");
        _hud?.Refresh(true);
    }
    internal void ShowFood(string tab)
    {
        if(!Sim.HasFood)return;
        int id=Math.Max(0,Sim.ObservationNation);
        var n=Sim.State.Nations[id];
        var plan=Sim.FoodPlan(id);
        int previousScroll=tab==_lastFoodTab && _foodNotice.Length==0 &&
            GodotObject.IsInstanceValid(_ledgerScroll) && _ledgerScroll!.IsInsideTree() ? _ledgerScroll.ScrollVertical : 0;
        _lastFoodTab=tab;
        var body=CampaignPanel("Food and agriculture",614,367);
        var frame=Ui.Row(body,16);
        frame.SizeFlagsVertical=Control.SizeFlags.ExpandFill;
        var nav=Ui.Column(frame,4);
        nav.CustomMinimumSize=new(208,0);
        for(int i=0;i<FoodTabs.Length;i++)
        {
            string label=FoodTabs[i];
            var b=MenuButton(nav,label,()=>ShowFood(label));
            b.Alignment=HorizontalAlignment.Left;
            b.Icon=Heraldry.Icon(FoodMarks[i],21);
            b.ToggleMode=true;
            b.SetPressedNoSignal(label==tab);
            b.AddThemeConstantOverride("h_separation",10);
        }
        var panel=Ui.PanelCard(frame);
        panel.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        var col=Ui.Column(panel,9);
        var heading=Ui.Row(col,8);
        Ui.Text(heading,tab,23,Ui.Gold,true);
        var title=Ui.Text(heading,n.Name,15,Ui.Muted);
        title.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        title.HorizontalAlignment=HorizontalAlignment.Right;
        title.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;
        title.TooltipText=n.Name;
        title.MouseFilter=Control.MouseFilterEnum.Pass;
        Ui.Text(heading,$"·  Day {Sim.Day}  ·  {Sim.FoodRules.Complexity}",15,Ui.Muted);
        if(!Spectating)
        {
            var master=Ui.Button(heading,plan.Automation?"Auto food · On":"Auto food · Off",()=>{
                ToggleFoodAutomation(id); ShowFood(tab);
            },"Pause or resume your current services. Use Policies to replace the settings.");
            master.ToggleMode=true;master.SetPressedNoSignal(plan.Automation);Ui.Accent(master);
        }
        var scroll=new ScrollContainer{HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled,SizeFlagsVertical=Control.SizeFlags.ExpandFill};
        col.AddChild(scroll);
        _ledgerScroll=scroll;
        var content=Ui.Column(scroll,8);
        content.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        if(_foodNotice!=""){NationText.Paragraph(content,_foodNotice,15,Ui.Gold);_foodNotice="";}
        void Say(string note){_foodNotice=note;ShowFood(tab);}
        void Line(string label,Color? c=null)=>NationText.Paragraph(content,label,15,c);
        void Go(Node parent,string label,string next)=>Ui.Button(parent,label,()=>ShowFood(next));
        void Locate(Node parent,Point at)=>Ui.Button(parent,"Locate",()=>{CloseOverlay();Camera.Focus(at);});
        var stores=Sim.Food.Stores.Values.Where(x=>x.Nation==id).ToArray();
        var lots=stores.SelectMany(s=>s.Lots.Select(l=>(store:s,lot:l))).ToArray();
        var workers=Sim.State.Citizens.Values.Where(c=>c.Nation==id&&c.Health>0).ToArray();
        int population=workers.Length;
        float days=Sim.FoodDays(id,population);
        float daily=Sim.Rules.Meal*population*Sim.FoodPortion(id);
        var samples=plan.History;
        var prior=samples.LastOrDefault();
        float balance=n.Production[0]-n.Consumption[0];
        var fields=Sim.Food.Fields.Values.Where(f=>f.Nation==id).ToArray();
        string nextCrop=fields.OrderByDescending(f=>f.Progress).FirstOrDefault() is {} crop?
            $"{FoodCatalog.Get(crop.Crop).Name} · {crop.Stage} {crop.Progress:P0}":"No planted fields";
        string origin(FoodStore s)=>s.Site==0?"National stores":Sim.State.Buildings.TryGetValue(s.Site,out var b)?$"{Sim.Rules.Buildings[b.Kind].Name} #{b.Id}":"Lost depot";
        string expires(float time)=>float.IsFinite(time)?$"{time:0.#} d":"Stable";
        if(tab is "Overview" or "Production" or "Food security" or "Nutrition")
        {
            var stats=Ui.Row(content,7);
            void Stat(string name,string value,Color ink)
            {
                var cell=Ui.PanelCard(stats,true);
                cell.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
                var stack=Ui.Column(cell,1);
                Ui.Text(stack,name,13,Ui.Muted);
                Ui.Text(stack,value,21,ink,true);
            }
            Stat("EDIBLE FOOD",$"{n.Amount(Resource.Food):N1}",Ui.Gold);
            Stat("NET PER DAY",$"{balance:+0.0;-0.0;0}",balance<0?Ui.Red:Ui.Green);
            Stat("DAYS IN STORE",$"{days:0.#} / {plan.ReserveDays}",days<4?Ui.Red:Ui.Paper);
            Stat("PEOPLE",$"{population:N0}",Ui.Paper);
            Line($"{Sim.Nutrition(id)}   ·   {n.MealCoverage:P0} of meals served   ·   {daily:N1} needed per day   ·   Security {(days<3||n.MealCoverage<.8f?"Critical":days<10?"Watch":"Stable")}",Ui.Gold);
            Line($"Produced {n.Production[0]:0.#}   ·   Consumed {n.Consumption[0]:0.#}   ·   Spoiled {plan.Waste:0.#}   ·   Kept fresh {plan.Preserved:0.#}   ·   Imported {prior?.Imports??0:0.#}   ·   Exported {prior?.Exports??0:0.#}");
            Line($"Raw food {lots.Where(x=>!FoodCatalog.Get(x.lot.Kind).Edible&&FoodCatalog.Get(x.lot.Kind).Group!=FoodGroup.Materials).Sum(x=>x.lot.Amount):0.#}   ·   Storage {stores.Sum(s=>s.Bulk):0.#} / {Sim.Storage(id,Resource.Food):0}   ·   Army meals {plan.Service:0.#}   ·   Emergency target {plan.EmergencyDays*daily:0.#}");
            Line($"Next harvest   {nextCrop}   ·   {(Sim.State.World.Seasons?$"{Sim.CurrentSeason} • {Sim.DaysToNextSeason} days left":"Seasons off")}");
            var advice=Ui.Row(content,8);
            Ui.Text(advice,"Advisor",18,Ui.Gold,true);
            string issue;
            if(n.Administration.Paused){issue="Automation is paused. Resume in Overview.";}
            else if(n.MealCoverage<.999f && workers.Any(c=>c.MealDeficit>.01f))
            {
                issue=days>=3?"Check the residents and field units that missed meals.":"Reserves are low. Check the last meal and available stores.";
                Go(advice,"Find shortages","Nutrition");
            }
            else if(plan.Waste>daily){issue="Preserve surplus before it expires.";Go(advice,"Processing","Processing");}
            else if(days<6){issue="Reserves are low. Add gatherers or request supplies.";Go(advice,"Forage","Hunting");Go(advice,"Imports","Trade");}
            else if(fields.Any(f=>f.Workers==0)){issue="A field needs workers.";Go(advice,"Assign","Agriculture");}
            else if(!fields.Any()){issue="Use wild foods until you can plant a field.";Go(advice,"Wild foods","Wildlife");}
            else{issue="Check crops and storage before the next harvest.";Go(advice,"Storage","Storage");}
            Ui.Text(advice,issue,14);
            if(plan.CrisisUntil>=Sim.Day)Line($"{plan.Crisis} until day {plan.CrisisUntil}. Review emergency and export policies.",Ui.Red);
            if(plan.Warning is {} alert && Sim.State.Buildings.TryGetValue(alert.Site,out var threatened) && threatened.Nation==id)
            {
                Line($"{alert.Threat}   ·   {threatened.Kind} #{alert.Site}   ·   Day {alert.Due}   ·   {(alert.Prepared?"Protected":"At risk")}",alert.Prepared?Ui.Gold:Ui.Red);
                var choices=Ui.Row(content);
                Locate(choices,threatened.Position);
                if(!Spectating&&!alert.Prepared)
                    Ui.Button(choices,$"{alert.Measure}   ·   {alert.Cost} {alert.Material}",()=>Say(Sim.ProtectFood(id)));
            }
            if(tab=="Overview" && Sim.Day<=6)
                Line("First steps   ·   Keep Auto food on or mark a boundary in Hunting or Fishing. Raw catches need a hearth. Once you learn cultivation, build a farm and a farmhouse.",Ui.Muted);
            if(tab=="Nutrition")
            {
                Line($"Last menu   ·   {(plan.LastMenu==Diet.None?"No recorded meal":plan.LastMenu)}   ·   Meal policy   ·   {FoodCatalog.Label(plan.Distribution)}");
                var affected=workers.Where(c=>c.MealDeficit>.01f).ToArray();
                var hungry=affected.Where(c=>!Sim.EatsProvisions(c)).GroupBy(c=>c.IslandCamp!=0?c.IslandCamp:c.Home)
                    .OrderByDescending(g=>g.Sum(c=>c.MealDeficit)).ToArray();
                var field=affected.Where(Sim.EatsProvisions).OrderByDescending(c=>c.MealDeficit).ThenBy(c=>c.Id).ToArray();
                Line($"{affected.Length} residents missed part of their last meal. {workers.Count(c=>c.Hunger>56)} are severely hungry.");
                if(field.Length>0)
                {
                    Line($"{field.Length} short on provisions · Locate the unit or traveller, then check its route to a stocked depot.",Ui.Red);
                    Go(content,"Military supplies","Military supplies");
                    foreach(var person in field.Take(4))
                    {
                        var row=Ui.Row(content);
                        Ui.Text(row,$"{person.PersonalName}   ·   {person.Unit?.ToString()??"Traveller"}   ·   {person.Rations:0.#} food carried",15,Ui.Paper);
                        Locate(row,person.Position);
                    }
                }
                if(hungry.Length>0 && Sim.HasLocalInventories)
                {
                    Line("Households need a walkable route to food. Build a farmhouse nearby if no depot is within reach.",Ui.Muted);
                    var links=Ui.Row(content);
                    Go(links,"Supply routes","Distribution");
                    Ui.Button(links,"Send emergency delivery",()=>Say(Sim.RequestFoodRelief(id)));
                }
                foreach(var family in hungry.Take(6))
                {
                    bool housed=Sim.State.Buildings.TryGetValue(family.Key,out var home);
                    var row=Ui.Row(content);
                    string dwelling=housed?$"{home!.Kind} #{home.Id}":"Away from home";
                    Ui.Text(row,$"{dwelling}   ·   {family.Count()} affected   ·   {family.Sum(c=>c.MealDeficit):N1} meals short",15,Ui.Red);
                    Locate(row,home?.Position??family.First().Position);
                }
                Go(content,"Change meal allocation","Policies");
                Line($"Diet diversity   {plan.Variety:P0}   ·   Recent variety adds up to four happiness points. A single staple can sustain life.");
                foreach(var diet in new[]{Diet.Staple,Diet.Protein,Diet.Produce,Diet.Fat})
                    Line($"{diet}   {lots.Where(x=>FoodCatalog.Get(x.lot.Kind) is {Edible:true} def&&def.Diet.HasFlag(diet)).Sum(x=>x.lot.Amount):N1} units in stock");
            }
            if(tab=="Food security")
            {
                Line($"Winter demand   {daily*6:0.#} food for six days   ·   Feed {lots.Where(x=>x.lot.Kind is FoodKind.Fodder or FoodKind.AnimalFeed).Sum(x=>x.lot.Amount):0.#} units");
                foreach(var g in CropRule.All.GroupBy(c=>c.Plant))
                    Line($"{g.Key} planting   ·   {string.Join(", ",g.Select(c=>c.Product.Name))}");
            }
            if(tab=="Production")
            {
                Line($"Wild deliveries {plan.WildDelivered:N1}   ·   {plan.Hunts} kills   ·   {plan.Foraged} gathers   ·   {plan.Landings} catches");
                foreach(var f in fields)Line($"{f.Crop}   {f.Stage}   ·   {f.Progress:P0}   ·   {f.Workers} workers   ·   {f.Harvests} harvests");
                Go(content,"Review recipes and processing orders","Processing");
            }
            var chartHeader=Ui.Row(content);
            Ui.Text(chartHeader,"Daily record",18,Ui.Gold,true);
            var picker=new OptionButton{SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
            foreach(string label in new[]{"Edible stock • population","Production • consumption","Spoilage • edible stock","Imports • exports","Diet diversity (%)"})picker.AddItem(label);
            picker.Select(_foodPlot);chartHeader.AddChild(picker);
            var chart=new FoodChart{Samples=samples,Plot=_foodPlot};
            content.AddChild(chart);
            picker.ItemSelected+=i=>{_foodPlot=chart.Plot=(int)i;chart.QueueRedraw();};
            if(plan.History.Count<2)Line("The graph starts after two daily reports.",Ui.Muted);
        }
        else if(tab=="Food inventory")
        {
            Line("Edible quantities are meal units. Raw goods and materials occupy space but do not add meals. Select a row for details.",Ui.Muted);
            foreach(var group in lots.GroupBy(x=>x.lot.Kind).OrderBy(x=>x.Key))
            {
                var d=FoodCatalog.Get(group.Key);
                var total=group.Sum(x=>x.lot.Amount);
                var row=Ui.Button(content,$"{d.Name}    ·    {total:N2} units    ·    {total*d.Nutrition:N2} edible    ·    {expires(group.Min(x=>Sim.DaysLeft(x.store,x.lot)))}    ·    {d.Preparation}",()=>{
                    _foodDetail=_foodDetail==d.Kind?null:d.Kind;ShowFood(tab);
                });
                row.Icon=Heraldry.Icon(d.Icon,20);row.Alignment=HorizontalAlignment.Left;
                if(_foodDetail!=group.Key)continue;
                Line($"{d.Group}   ·   {d.Diet}   ·   Base price {d.Price:0.##} gold   ·   {(d.Military?"Expedition supply":"Civilian or short journey")}",Ui.Gold);
                foreach(var x in group)
                {
                    var details=Ui.Row(content);
                    Ui.Text(details,$"{origin(x.store)}  ·  {x.lot.Amount:0.##}  ·  {x.lot.Freshness:P0} fresh  ·  {expires(Sim.DaysLeft(x.store,x.lot))}  ·  {Sim.Preservation(id,x.store.Site,d.Kind):0.0}× shelf life",14);
                    if(Sim.State.Buildings.TryGetValue(x.store.Site,out var depot))Locate(details,depot.Position);
                }
                foreach(var recipe in FoodWorks.Recipes.Where(r=>r.Output==d.Kind||r.Inputs.Any(i=>i.Kind==d.Kind)).Take(6))
                    Line($"{recipe.Facility}   ·   {recipe.Label}",Ui.Muted);
            }
            foreach(var c in workers.Where(c=>c.Cargo>0&&c.CargoKind==Resource.Food))
                Line($"In transit   {c.PersonalName}   ·   {c.FoodLoad?.ToString()??c.CargoLots?.FirstOrDefault()?.Kind.ToString()??"Food"}   {c.Cargo:0.#}");
        }
        else if(tab is "Hunting" or "Wildlife" or "Fishing")ShowWildTab(content,tab,id,Spectating);
        else if(tab is "Agriculture" or "Livestock")ShowHusbandryTab(content,tab,id,Spectating);
        else if(tab is "Storage" or "Processing")ShowIndustryTab(content,tab,id,Spectating);
        else ShowFoodOrders(content,tab,n,plan,Say);
        var footer=Ui.Row(body,8);
        var maps=new OptionButton{SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
        foreach(string layer in FoodLayers)maps.AddItem(layer);
        maps.Select(Math.Max(0,Array.IndexOf(FoodLayers,_view.FoodLayer)));
        footer.AddChild(maps);
        MenuButton(footer,"Show on map",()=>ShowFoodMap(FoodLayers[maps.Selected]));
        MenuButton(footer,"Return to campaign",CloseOverlay,true);
        if(previousScroll>0)
            scroll.SetDeferred(ScrollContainer.PropertyName.ScrollVertical,previousScroll);
    }
}

internal sealed partial class FoodChart:Control
{
    public List<FoodSample> Samples=[];
    public int Plot;
    public FoodChart(){CustomMinimumSize=new(0,124);MouseFilter=MouseFilterEnum.Ignore;}
    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero,Size),new Color("#0a1926"));
        if(Samples.Count<2)return;
        for(int i=1;i<4;i++)DrawLine(new(0,Size.Y*i/4),new(Size.X,Size.Y*i/4),new Color("#243b49"));
        float[] first=Samples.Select(s=>Plot switch{1=>s.Made,2=>s.Waste,3=>s.Imports,4=>s.Variety*100,_=>s.Edible}).ToArray();
        float[] second=Samples.Select(s=>Plot switch{1=>s.Eaten,2=>s.Edible,3=>s.Exports,4=>0,_=>s.People}).ToArray();
        float high=Math.Max(1,Math.Max(first.Max(),second.Max()));
        void PlotLine(float[] data,Color ink,int x)
        {
            var path=data.Select((v,i)=>new Vector2(8+(Size.X-16)*i/(data.Length-1),Size.Y-8-(Size.Y-36)*v/high)).ToArray();
            DrawPolyline(path,ink,2,true);
            DrawString(ThemeDB.FallbackFont,new(x,18),$"{data[^1]:0.#}",fontSize:13,modulate:ink);
        }
        PlotLine(first,Ui.Gold,12);
        if(Plot!=4)PlotLine(second,new("#83ddef"),110);
        DrawString(ThemeDB.FallbackFont,new(Size.X-190,18),$"Days {Samples[0].Day} – {Samples[^1].Day}",fontSize:13,modulate:Ui.Muted);
    }
}
