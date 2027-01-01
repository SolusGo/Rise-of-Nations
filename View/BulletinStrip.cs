using Godot;
using Sovereign.Core;

namespace Sovereign.View;

// One fixed button per channel. No timers, toast nodes or full-width input layer.
internal sealed class BulletinStrip
{
    private readonly Button _all;
    private readonly Game _game;
    private readonly Dictionary<BulletinGroup,Flag> _flags=[];
    private readonly Control _root, _header, _reports;
    private int _day;
    internal Button All => _all;
    internal Button ButtonFor(BulletinGroup group) => _flags[group].Button;
    internal float ReportsTop => _reports.Position.Y;

    internal BulletinStrip(Game game,Control root,Control header,Control reports)
    {
        _game=game;
        _root=root; _header=header; _reports=reports;
        _all=Ui.Button(root,"Alerts",()=>game.OpenBulletins(null),"Review current alerts and preferences");
        _all.AddThemeFontSizeOverride("font_size",14);
        Ui.Emphasize(_all);
        _all.AddThemeColorOverride("font_color",Ui.Gold);
        _all.AddThemeStyleboxOverride("normal",Ui.ButtonSkin(new("#0d1c21"),new("#a88b54"),5,4));
        _all.MouseDefaultCursorShape=Control.CursorShape.PointingHand;
        foreach(var group in Enum.GetValues<BulletinGroup>())
            _flags.Add(group,new(root,group,()=>game.OpenBulletins(group)));
        root.Resized+=Layout;
        header.Resized+=Layout;
        Layout();
    }

    internal void Refresh(Bulletin[] items,int day)
    {
        _day=day;
        _all.Text=items.Length==0?"Alerts":$"Alerts  {items.Length}";
        _all.TooltipText=items.Length==0?"No current alerts. Open alert preferences." :
            $"{items.Count(i=>i.Urgent)} urgent · {items.Length} total\nReview all alerts and preferences.";
        _all.TooltipText+=$"\nNational alerts [{_game.BulletinShortcut}]";
        foreach(var (group,flag) in _flags)
            flag.Set(items.Where(item=>item.Group==group).ToArray(),day);
        Layout();
    }

    private void Layout()
    {
        float y=Mathf.Max(100,_header.Position.Y+_header.Size.Y+7);
        float available=Mathf.Max(96,_root.Size.X-355);
        _all.Position=new(18,y);
        _all.Size=new(92,46);
        float x=18+_all.Size.X+6;
        var shown=_flags.Values.Where(f=>f.First!=null)
            .OrderByDescending(f=>f.First!.Urgent)
            .ThenBy(f=>f.First!.Deadline>0?f.First.Deadline:int.MaxValue)
            .ThenBy(f=>f.Group).ToArray();
        int slots=Math.Min(shown.Length,Math.Max(0,(int)((available-98)/114)));
        float width=Mathf.Min(180,Mathf.Floor((available-98)/Math.Max(1,slots))-6);
        foreach(var flag in _flags.Values)if(flag.First==null)flag.Button.Hide();
        for(int i=0;i<shown.Length;i++)
        {
            var flag=shown[i];
            flag.Button.Visible=i<slots;
            if(i>=slots)continue;
            flag.Place(x,y,width,_day);
            x+=width+6;
        }
        // All remains available on narrow windows and includes hidden categories.
        _reports.OffsetTop=y+54;
        _reports.OffsetBottom=y+94;
    }

    private sealed class Flag
    {
        internal readonly Button Button;
        internal readonly BulletinGroup Group;
        private readonly Label _name,_hint;
        private readonly string _caption;
        private int _count;
        private bool? _urgent;
        private Color _ink;
        internal Bulletin? First {get;private set;}

        internal Flag(Node parent,BulletinGroup group,Action open)
        {
            Group=group;
            _caption=group switch
            {
                BulletinGroup.Emergency=>"Urgent", BulletinGroup.Petition=>"Petition",
                BulletinGroup.Decisions=>"Decisions", BulletinGroup.Diplomacy=>"Diplomacy",
                BulletinGroup.Buildings=>"Buildings", _=>"Orders"
            };
            Button=Ui.Button(parent,"",open);
            Button.Name="Notice"+group;
            Button.MouseDefaultCursorShape=Control.CursorShape.PointingHand;
            Button.Draw+=DrawSeal;
            _name=Ui.Text(Button,"",14,Ui.Paper);
            Ui.Emphasize(_name);
            _hint=Ui.Text(Button,"",12,Ui.Muted);
            foreach(var line in new[]{_name,_hint})
            {
                line.ClipText=true;
                line.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;
            }
            Button.Hide();
        }
        internal void Set(Bulletin[] rows,int day)
        {
            First=rows.FirstOrDefault();
            _count=rows.Length;
            if(First==null)return;
            Button.TooltipText=string.Join("\n\n",rows.Take(3).Select(i=>
                i.Title+(i.Deadline>0?$" · {i.Timing(day)} ({new CampaignDate(i.Deadline)})":"")+"\n"+i.Detail))+
                (_count>3?$"\n+{_count-3} more":"")+"\n\nClick to review.";
            if(_urgent==First.Urgent)return;
            _urgent=First.Urgent;
            bool green=Group==BulletinGroup.Buildings;
            bool blue=Group==BulletinGroup.Dispatches;
            _ink=First.Urgent?new("#ffbc9d"):green?Ui.Green:blue?new("#a7d6f5"):Ui.Gold;
            Color fill=First.Urgent?new("#70252a"):green?new("#102d28"):blue?new("#112b39"):new("#2c261f");
            Button.AddThemeStyleboxOverride("normal",Ui.ButtonSkin(fill,_ink.Darkened(.3f),2,2));
            Button.AddThemeStyleboxOverride("hover",Ui.ButtonSkin(fill.Lightened(.15f),_ink,2,2));
            Button.AddThemeStyleboxOverride("pressed",Ui.ButtonSkin(fill.Darkened(.25f),_ink,2,2));
            _hint.AddThemeColorOverride("font_color",_ink);
            Button.QueueRedraw();
        }
        internal void Place(float x,float y,float width,int day)
        {
            Button.Position=new(x,y);
            Button.Size=new(width,46);
            _name.Position=new(37,3); _name.Size=new(width-42,20);
            _hint.Position=new(37,23); _hint.Size=new(width-42,18);
            string name = width<121 && Group==BulletinGroup.Diplomacy?"Foreign":_caption;
            _name.Text = _count > 1 && width >= 145 ? $"{name}   {_count}" : name;
            string detail=First!.Deadline>0?First.Timing(day):First.Title;
            _hint.Text=(_count>1 && width<145?$"{_count} · ":"")+detail;
        }

        private void DrawSeal()
        {
            if(First==null)return;
            Color cloth=_ink.Darkened(.68f);
            Vector2[] pennant=[new(5,1),new(29,1),new(29,38),new(17,33),new(5,38)];
            Button.DrawColoredPolygon(pennant,cloth);
            Button.DrawPolyline([..pennant,pennant[0]],_ink,1,true);
            void Stroke(params Vector2[] path)=>Button.DrawPolyline(path,_ink,1.65f,true);
            switch(Group)
            {
                case BulletinGroup.Emergency:
                    Stroke(new(17,8),new(17,20));
                    Button.DrawCircle(new(17,26),2,_ink); break;
                case BulletinGroup.Petition:
                    Stroke(new(9,13),new(25,13),new(25,24),new(9,24),new(9,13),new(17,20),new(25,13));
                    Button.DrawCircle(new(17,20),2.4f,Ui.Red); break;
                case BulletinGroup.Decisions:
                    Stroke(new(9,15),new(13,11),new(20,18),new(16,22),new(9,15));
                    Stroke(new(16,15),new(25,24)); Stroke(new(9,26),new(18,26)); break;
                case BulletinGroup.Diplomacy:
                    Stroke(new(12,28),new(12,9),new(25,12),new(20,16),new(25,20),new(12,18)); break;
                case BulletinGroup.Buildings:
                    Stroke(new(8,16),new(17,9),new(26,16),new(8,16));
                    for(int x=11;x<=23;x+=6)Stroke(new(x,18),new(x,25));
                    Stroke(new(8,27),new(26,27));break;
                default:
                    Stroke(new(9,17),new(17,11),new(25,17));
                    Stroke(new(9,25),new(17,19),new(25,25));break;
            }
        }
    }
}
