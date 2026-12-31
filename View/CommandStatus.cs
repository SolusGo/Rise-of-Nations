using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private struct CompanySummary
    {
        public int Count, Distress;
        public Vector2 Centre;
        public float Health, Days;
        public bool ShowHealth, ShowFood;
    }

    private readonly Dictionary<int,CompanySummary> _summaries=[];
    private readonly List<Rect2> _summaryBounds=[];
    private readonly HashSet<(int,int)> _statusCells=[];
    private int _statusCount;

    private string StatusSymbol(Citizen c,bool injured)
    {
        if (c.RouteFailures>0 || c.TrafficWait>8) return "Blocked";
        if (c.RouteDeferredAt>0) return "Waiting";
        if (c.Hunger>=90) return "Starving";
        if (c.Hunger>=65) return "Hungry";
        if (injured && Match(c,UnitFilter.Wounded)) return "Wound";
        if (c.Activity==Activity.Fighting) return "Attack";
        if (c.Activity==Activity.Resting) return "Rest";
        if (c.Resupply!=null || c.Freight!=null) return "Delivery";
        if (c.Cargo>0) return "Cargo";
        if (c.Wild!=null) return c.Wild.Role switch
        {
            WildRole.Fish=>"Fish", WildRole.Hunt=>"Hunt",_=>"Forage"
        };
        if (c.Tactics!=null) return CommandIcons.Key(Words(c.Tactics.Action));
        if (c.Unit!=null) return CommandIcons.Key(Words(c.Order));
        return c.Activity switch
        {
            Activity.Gathering=>c.GatherTarget?.Resource switch
            {
                Sovereign.Core.Resource.Wood=>"Wood",Sovereign.Core.Resource.Stone=>"Stone",
                Sovereign.Core.Resource.Iron=>"Mine",_=>"Forage"
            },
            Activity.Building=>"Build", Activity.Working or Activity.Training=>"Work",
            Activity.Hauling=>"Delivery", Activity.GoingHome=>"Home",
            Activity.Idle when c.WorkOrder==WorkerOrder.Build=>"Waiting",
            Activity.Idle=>"Idle", _=>"Move"
        };
    }

    private string MapStatusLabel(Citizen c,bool inspect)
    {
        string role=c.Unit==null?Sim.Occupation(c):Simulation.UnitRole(c);
        string name=$"{role}  ·  {StateLabel(c)}";
        if (!inspect || c.Unit==null) return name;
        string provisions=Sim.HasLocalInventories && _options.Supply!=Supplies.Off?$"  {Sim.FieldDays(c):0.#}d":"";
        string ammo=c.Unit==UnitKind.Archer?$"  {Simulation.Arrows(c)} shots":"";
        return $"{name}  ·  {Sim.Rank(c)}  M{Sim.Morale(c):0}{provisions}{ammo}"+(c.Company==0?"":$"  #{c.Company}");
    }

    // Only visible, friendly field members contribute. Offscreen detachments
    // and troops still aboard a ship cannot create a phantom company flag.
    private void CountCompany(Citizen c,Vector2 at,float health,bool bars,bool supply,bool danger, int wing=0)
    {
        // Company and battlefield group IDs are independent positive sequences.
        int id=wing>0?-wing:c.Company;
        _summaries.TryGetValue(id,out var group);
        group.Count++;
        group.Centre+=at;
        group.Health+=health;
        group.ShowHealth|=bars;
        group.ShowFood|=supply;
        if (Sim.HasLocalInventories && _options.Supply!=Supplies.Off) group.Days+=Sim.FieldDays(c);
        if (danger) group.Distress++;
        _summaries[id]=group;
    }

    private void CompanyLabels(CommandCanvas d)
    {
        _summaryBounds.Clear();
        var font=ThemeDB.FallbackFont;
        var viewport=d.GetViewportRect().Grow(-6);
        var meter=_meterCard is {Visible:true}?_meterCard.GetGlobalRect().Grow(3):default;
        foreach(var (id,group) in _summaries)
        {
            string title;
            if(id<0)
            {
                if(!Sim.FieldArmy.Wings.TryGetValue(-id,out var wing)||wing.Nation!=0)continue;
                title=$"{wing.Number}  {wing.Name}";
            }
            else
            {
                if(!Sim.State.Companies.TryGetValue(id,out var company)||company.Archived||company.Nation!=0)continue;
                title=company.Name;
            }
            var anchor=group.Centre/group.Count;
            float ratio=Math.Clamp(group.Health/group.Count,0,1);
            if(title.Length>18)title=title[..17]+"…";
            string line=$"{title}  ·  {group.Count}";
            if (group.ShowHealth) line+=$"  {ratio:P0}";
            if (group.ShowFood) line+=$"  {group.Days/group.Count:0.#}d";
            if (group.Distress>0) line+=$"  !{group.Distress}";
            int size=Math.Clamp(_options.Label,12,19);
            var area=font.GetStringSize(line,fontSize:size)+new Vector2(18,14);
            var top=anchor-new Vector2(area.X*.5f,area.Y+18);
            top.X=Math.Clamp(top.X,viewport.Position.X,Math.Max(viewport.Position.X,viewport.End.X-area.X));
            for(int i=0;i<9;i++)
            {
                // Prefer the space over this rank, then either shoulder. Keep
                // neighbouring flags and the optional frame display readable.
                int side=i%3;
                var pos=top+Vector2.Up*(i/3)*(area.Y+3);
                if(side!=0)pos.X+=(side==1?-1:1)*(area.X+8);
                var rect=new Rect2(pos,area);
                if (!viewport.Encloses(rect) || meter.Intersects(rect) || _summaryBounds.Any(r=>r.Intersects(rect))) continue;
                _summaryBounds.Add(rect);
                var p=rect.Position;
                d.DrawLine(anchor,p+new Vector2(Math.Clamp(anchor.X-p.X,5,area.X-5),area.Y),Ui.Gold,1.5f);
                d.DrawRect(rect,new Color(Ink,.94f));
                d.DrawRect(rect,Ui.Gold,false,1);
                d.DrawString(font,p+new Vector2(9,4+font.GetAscent(size)),line,HorizontalAlignment.Left,-1,size,Ui.Paper);
                if (group.ShowHealth)
                {
                    var bar=p+new Vector2(6,area.Y-7);
                    d.DrawRect(new Rect2(bar,new Vector2(area.X-12,3)),new Color(Ui.Muted,.4f));
                    d.DrawRect(new Rect2(bar,new Vector2((area.X-12)*ratio,3)),ratio<.4f?Ui.Red:Jade);
                }
                break;
            }
        }
    }
}
