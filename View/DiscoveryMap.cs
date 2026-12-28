using Godot;
using Sovereign.Core;
namespace Sovereign.View;

// The diagram is one clipped canvas. Only on-screen cards are drawn.
internal sealed partial class DiscoveryMap : Control
{
    private readonly Dictionary<Discovery,Vector2> _at=[];
    private readonly HashSet<string> _path=[];
    private readonly AgeBook _book=AgeBook.Current;
    private Simulation _sim=null!;
    private int _owner;
    private Action<Discovery> _pick=null!;
    internal Discovery Choice=null!;
    internal bool Compact;
    internal int Field=-1;
    internal string Query="";
    private Vector2 _origin, _press;
    private float _scale=1, _treeScale=1;
    internal void Recentre()=>Centre(Choice);
    private bool _drag;
    private static readonly Vector2 Card=new(217,52);
    private static readonly Color Lit=new("#87ceb3"), Slate=new("#1b2e38");
    public void Bind(Simulation sim,int id,Action<Discovery> selected)
    {
        _sim=sim;_owner=id;_pick=selected;
        ClipContents=true;FocusMode=FocusModeEnum.All;
        SizeFlagsHorizontal=SizeFlagsVertical=SizeFlags.ExpandFill;
        TooltipText="Drag to pan   ·   Scroll or − / = to zoom   ·   Arrows, Home and End to browse";
        Resized+=()=>{if(Choice!=null)Centre(Choice);};
        Arrange();
    }
    private void Centre(Discovery d)
    {
        if(_at.TryGetValue(d,out var p))_origin=ListMode?new(0,Math.Min(0,60-p.Y)):Size*.5f-(p+Card*.5f)*_scale;
        QueueRedraw();
    }
    private void Arrange()
    {
        _at.Clear();
        var rows=new Dictionary<(int,int),int>();
        var lanes=new int[14];
        foreach(var lane in _book.Technologies.GroupBy(d=>d.Field))
            lanes[(int)lane.Key]=lane.GroupBy(d=>d.Age).Max(g=>g.Count())*58+8;
        foreach(var d in _book.Technologies.OrderBy(t=>t.Age).ThenBy(t=>t.Field))
        {
            if(Field>=0&&Field!=(int)d.Field)continue;
            if(Query.Length>0&&!($"{d.Name} {d.Id} {d.Outcome} {d.Field} "+
                string.Join(" ",_book.Unlocks.Where(x=>x.Value==d.Id).Select(x=>_sim.Rules.Buildings[x.Key].Name)))
                .Contains(Query,StringComparison.OrdinalIgnoreCase))continue;
            int lane=(int)d.Field;
            int slot=rows.GetValueOrDefault((d.Age,lane));rows[(d.Age,lane)]=slot+1;
            _at[d]=ListMode?new(8,_at.Count*59+5):new(239*(d.Age-1)+8, lanes.Take(lane).Sum()+slot*58+5);
        }
    }
    private bool ListMode=>Compact||Query.Length>0||Field>=0;
    public void Filter()
    {
        Arrange();_origin=Vector2.Zero;_scale=ListMode?1:_treeScale;
        if(_at.Keys.FirstOrDefault() is {} first)SelectCard(first,false);
        QueueRedraw();
    }
    public void SelectCard(Discovery d,bool centre=true)
    {
        Choice=d;_path.Clear();
        void Trace(Discovery step)
        {
            if(!_path.Add(step.Id))return;
            foreach(var dep in step.Requires)Trace(_book.ById[dep]);
        }
        Trace(d);
        if(centre)Centre(d);
        _pick(d);QueueRedraw();
    }
    public void Fit()
    {
        if(ListMode||_at.Count==0)return;
        var bounds=new Vector2(_at.Values.Max(p=>p.X),_at.Values.Max(p=>p.Y))+Card+Vector2.One*18;
        _scale=Math.Min(Size.X/bounds.X,Size.Y/bounds.Y);
        _treeScale=_scale;
        _origin=(Size-bounds*_scale)/2;QueueRedraw();
    }
    public void Magnify(float factor,Vector2 pivot)
    {
        if(ListMode)return;
        float before=_scale;
        _scale=Math.Clamp(_scale*factor,.08f,1.65f);
        _treeScale=_scale;
        _origin=pivot-((pivot-_origin)/before)*_scale;QueueRedraw();
    }
    private void LabelAt(Vector2 p,string text,Color colour,int size=13,float width=-1)=>
        DrawString(ThemeDB.FallbackFont,p,text,HorizontalAlignment.Left,width,size,colour);
    public override void _Draw()
    {
        DrawRect(new(Vector2.Zero,Size),new Color("#0d171e"));
        if(_at.Count==0){LabelAt(new(20,40),"No matching discoveries",Ui.Muted);return;}
        var n=_sim.State.Nations[_owner];var r=n.Research;var k=n.Knowledge!;
        var bounds=new Rect2(-_origin/_scale,Size/_scale);
        DrawSetTransform(_origin,0,Vector2.One*_scale);
        if(!ListMode)
        {
            foreach(var era in _book.Ages)
            {
                int x=(era.Number-1)*239;
                var stripe=new Rect2(x,bounds.Position.Y,232,bounds.Size.Y);
                if(!stripe.Intersects(bounds))continue;
                if(era.Number==k.Age)DrawRect(stripe,new Color("#22383a"));

            }
            foreach(var (d,p) in _at)
            foreach(var dep in d.Requires)
            {
                bool lit=_path.Contains(dep)&&(_path.Contains(d.Id)||dep==Choice.Id);
                if(!lit&&(_scale<.65f||d.Age!=Choice.Age))continue;
                var a=_at[_book.ById[dep]]+new Vector2(Card.X,26);
                var b=p+new Vector2(0,26);
                if(!bounds.Intersects(new Rect2(a,b-a).Abs().Grow(4)))continue;
                float axis=(a.X+b.X)/2;
                var ink=lit?(r.Completed.Contains(dep)?Lit:Ui.Gold):new Color("#33474d");
                DrawPolyline([a,new(axis,a.Y),new(axis,b.Y),b],ink,(lit?2:1)/_scale,true);
            }
        }
        foreach(var (d,p) in _at)
        {
            var tile=new Rect2(p,Card);
            if(!tile.Intersects(bounds))continue;
            bool done=r.Completed.Contains(d.Id),active=r.Queue.FirstOrDefault()==d.Id;
            bool planned=k.Plan.Contains(d.Id)||r.Queue.Contains(d.Id);
            bool legal=_sim.Eligible(_owner,d),cap=d.Age>_sim.State.World.Ages!.Ceiling;
            bool available=legal&&!cap&&d.Age<=k.Age&&d.Requires.All(r.Completed.Contains);
            var ink=done?Lit:planned||available?Ui.Gold:Ui.Muted;
            var border=Choice==d?Colors.White:_path.Contains(d.Id)?Ui.Gold:done||planned?ink:new Color("#41535a");
            DrawRect(tile,done?new Color("#183d36"):Choice==d?new Color("#50432d"):planned?new Color("#33312b"):Slate);
            DrawRect(tile,border,false,(Choice==d?2:1)/_scale);
            if(_scale<.36f)continue;
            float angle=(int)d.Field*.4488f;
            var hub=p+new Vector2(21,24);
            int count=3+(int)d.Field%5;
            for(int i=0;i<count;i++)
            {
                Vector2 Vertex(int ix)=>hub+Vector2.FromAngle(angle+Mathf.Tau*ix/count)*12;
                DrawLine(Vertex(i),Vertex(i+1),ink,1.6f,true);
            }
            DrawCircle(hub,d.Foundation?5:2,ink);
            LabelAt(p+new Vector2(41,21),d.Name,done?Lit:Ui.Paper,14,171);
            string state=cap?"CAPPED":!legal?"SPECIALITY":done?"KNOWN":active?"ACTIVE":planned?"PLANNED":available?"OPEN":"LOCKED";
            LabelAt(p+new Vector2(41,41),$"{d.Age:D2}   {state}"+(d.Foundation?"   ◆":"")+(k.Insights.ContainsKey(d.Id)?"   +":"")+(r.Funded.Contains(d.Id)&&!done?"   PAID":""),ink,11);
            if(ListMode)LabelAt(p+new Vector2(232,28),d.Outcome,Ui.Muted,14,Size.X-250);
        }
        DrawSetTransform(Vector2.Zero);
        if(!ListMode&&_scale>.47f)
        {
            DrawRect(new(0,0,Size.X,28),new Color("#10202a"));
            foreach(var era in _book.Ages)
                LabelAt(new(_origin.X+(era.Number-1)*239*_scale+6,19),$"{era.Number:D2}   {era.Name}",era.Number==k.Age?Ui.Green:Ui.Gold,14,224*_scale);
        }
    }
    public override void _GuiInput(InputEvent e)
    {
        if(e is InputEventMouseButton mouse)
        {
            if(mouse.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown && mouse.Pressed)
            {
                int dir=mouse.ButtonIndex==MouseButton.WheelUp?1:-1;
                if(ListMode){_origin.Y=Math.Clamp(_origin.Y+dir*110,Math.Min(0,Size.Y-_at.Count*59-10),0);QueueRedraw();}
                else Magnify(dir>0?1.15f:1/1.15f,mouse.Position);
            }
            if(mouse.ButtonIndex==MouseButton.Left)
            {
                GrabFocus();_drag=mouse.Pressed;
                if(_drag)_press=mouse.Position;
                else if(_press.DistanceTo(mouse.Position)<5)
                    foreach(var (d,p) in _at)
                        if(new Rect2(p,Card).HasPoint((mouse.Position-_origin)/_scale)){SelectCard(d,false);break;}
            }
        }
        if(e is InputEventMouseMotion move&&_drag)
        {
            _origin+=move.Relative;
            if(ListMode)_origin=new(0,Math.Clamp(_origin.Y,Math.Min(0,Size.Y-_at.Count*59-10),0));
            QueueRedraw();
        }
        if(e is InputEventKey {Pressed:true} key&&_at.Count>0)
        {
            if(key.Keycode is Key.Home or Key.End)
            {
                SelectCard(key.Keycode==Key.Home?_at.Keys.First():_at.Keys.Last());AcceptEvent();return;
            }
            if(key.Keycode is Key.Equal or Key.Minus)
            {
                Magnify(key.Keycode==Key.Equal?1.15f:1/1.15f,Size*.5f);AcceptEvent();return;
            }
            int dir=key.Keycode switch{Key.Left or Key.Up=>-1,Key.Right or Key.Down=>1,_=>0};
            if(dir==0)return;
            SelectCard(_at.Keys.ElementAt(Math.Clamp(_at.Keys.ToList().IndexOf(Choice)+dir,0,_at.Count-1)));
        }
        AcceptEvent();
    }
}
