using Godot;
using Sovereign.Core;

namespace Sovereign.View;

// Each order has a distinct silhouette on a 32-unit grid. White masks can be
// tinted at draw time, including when the player changes the colour palette.
internal static class CommandIcons
{
    private static string Solid(string d) => $"<path d='{d}' fill='white' fill-rule='evenodd'/>";
    private static string Line(string d) =>
        $"<path d='{d}' fill='none' stroke='white' stroke-width='3' stroke-linecap='round' stroke-linejoin='round'/>";
    private static string Disc(int x,int y,int r) => $"<circle cx='{x}' cy='{y}' r='{r}' fill='white'/>";

    private static readonly Dictionary<string,string> Artwork = new()
    {
        ["Select"] = Solid("M5 2 L28 17 18 18 24 28 19 30 13 20 6 27 Z"),
        ["Move"] = Solid("M8 4 H28 V24 L21 17 10 28 4 22 15 11 Z"),
        ["Force move"] = Solid("M2 5 H9 L19 16 9 27 H2 L12 16 Z M14 5 H21 L31 16 21 27 H14 L24 16 Z"),
        ["Attack"] = Solid("M29 3 L27 12 15 22 10 17 20 5 Z M5 15 L8 12 20 24 17 27 12 22 6 29 2 25 9 19 Z"),
        ["Attack move"] = Solid("M10 19 L21 5 29 3 27 11 14 23 Z M6 20 L9 17 17 25 14 28 11 25 6 30 2 26 8 22 Z") +
            Line("M3 6 H14 M3 12 H9"),
        ["Focus"] = Line("M16 3 V9 M16 23 V29 M3 16 H9 M23 16 H29 M16 6 A10 10 0 1 1 15.99 6") + Disc(16,16,3),
        ["Patrol"] = Line("M4 12 Q4 7 9 7 H26 M21 2 L27 7 21 12 M28 20 Q28 25 23 25 H6 M11 20 L5 25 11 30"),
        ["Defend"] = Solid("M4 4 H10 V10 H14 V4 H18 V10 H22 V4 H28 V14 L25 17 27 28 H19 V22 Q16 17 13 22 V28 H5 L7 17 4 14 Z"),
        ["Hold"] = Solid("M6 5 H13 V27 H6 Z M19 5 H26 V27 H19 Z"),
        ["Stop"] = Solid("M10 3 H22 L29 10 V22 L22 29 H10 L3 22 V10 Z M10 10 H22 V22 H10 Z"),
        ["Follow"] = Disc(10,9,5) + Solid("M2 26 Q2 17 10 17 Q18 17 18 26 Z M17 7 L23 7 31 16 23 25 H17 L25 16 Z"),
        ["Escort"] = Solid("M16 2 L29 7 V14 Q28 24 16 30 Q4 24 3 14 V7 Z M16 6 L7 10 V14 Q7 21 16 26 Q25 21 25 14 V10 Z") +
            Disc(16,13,3) + Solid("M11 20 Q16 13 21 20 L16 24 Z"),
        ["Retreat"] = Solid("M2 13 L15 2 V9 Q30 9 29 28 Q25 16 15 17 V24 Z"),
        ["Regroup"] = Solid("M4 8 L13 16 4 24 Z M28 8 L19 16 28 24 Z M9 3 H23 L16 11 Z M9 29 H23 L16 21 Z"),
        ["Resupply"] = Solid("M3 8 H29 V27 H3 Z M14 11 H18 V15 H23 V19 H18 V24 H14 V19 H9 V15 H14 Z") +
            Line("M10 9 V4 H22 V9"),
        ["Home"] = Solid("M2 13 L16 2 30 13 H26 V28 H6 V13 Z M8 18 L16 12 V16 H22 V20 H16 V24 Z"),
        ["Explore"] = Solid("M16 2 L20 12 30 16 20 20 16 30 12 20 2 16 12 12 Z M16 11 L11 16 16 21 21 16 Z"),
        ["Rally"] = Line("M7 4 V28 M3 28 H11") + Solid("M8 5 Q13 2 19 5 T29 5 L24 11 29 17 Q24 20 18 17 T8 17 Z"),
        ["Resume march"] = Solid("M4 4 L18 16 4 28 Z M17 4 L31 16 17 28 Z"),
        ["Staff"] = Disc(11,9,6) + Solid("M2 28 Q2 18 11 18 Q20 18 20 28 Z") + Line("M20 13 H29 M24.5 8.5 V17.5"),
        ["Release"] = Line("M14 4 H5 V28 H14 M13 16 H28 M22 10 L28 16 22 22"),
        ["Study"] = Solid("M2 5 Q10 4 15 8 V28 Q10 24 2 25 Z M17 8 Q22 4 30 5 V25 Q22 24 17 28 Z M21 9 H25 V17 L23 15 21 17 Z"),
        ["Build"] = Solid("M3 24 L16 11 21 16 8 29 Z M8 6 L13 1 25 8 30 15 24 21 16 12 Z"),
        ["Repair"] = Solid("M23 3 Q11 2 12 14 L3 23 Q1 26 5 29 Q8 31 10 28 L19 19 Q30 20 29 9 L23 14 18 9 Z M7 23 L10 25 7 28 5 25 Z"),
        ["Residence"] = Solid("M2 14 L16 2 30 14 H26 V28 H19 V18 H13 V28 H6 V14 Z M13 10 H19 V14 H13 Z"),
        ["Hunt"] = Line("M4 4 Q27 16 4 28 L11 16 Z M4 16 H28 M23 11 L28 16 23 21"),
        ["Fish"] = Solid("M2 7 L10 13 Q21 3 31 16 Q21 29 10 19 L2 25 Z M20 14 A2.5 2.5 0 1 0 25 14 A2.5 2.5 0 1 0 20 14"),
        ["Farm"] = Solid("M16 2 Q9 8 16 14 Q23 8 16 2 M4 8 Q4 17 14 18 Q14 10 4 8 M28 8 Q28 17 18 18 Q18 10 28 8 M4 17 Q4 26 14 27 Q14 19 4 17 M28 17 Q28 26 18 27 Q18 19 28 17") +
            Line("M16 12 V29"),
        ["Forage"] = Disc(9,18,5) + Disc(22,17,5) + Disc(16,26,4) +
            Solid("M16 12 Q4 13 4 4 Q14 4 16 12 M17 12 Q17 1 28 2 Q28 10 17 12"),
        ["Wood"] = Solid("M16 1 L26 13 H22 L30 23 H19 V30 H13 V23 H2 L10 13 H6 Z"),
        ["Mine"] = Solid("M4 25 L19 9 24 14 8 29 Z M5 4 Q26 1 29 26 L21 15 16 10 Z"),
        ["Stone"] = Solid("M3 21 L8 10 17 5 26 10 14 16 Z M4 24 L13 20 15 28 Z M16 18 L26 13 30 24 18 28 Z"),
        ["Sail"] = Solid("M14 3 V19 H3 Z M18 6 L29 19 H18 Z M1 22 H31 L25 28 H7 Z"),
        ["Embark"] = Solid("M2 21 H30 L24 28 H8 Z M13 2 H19 V10 H26 L16 19 6 10 H13 Z"),
        ["Disembark"] = Solid("M2 21 H30 L24 28 H8 Z M16 2 L26 11 H19 V18 H13 V11 H6 Z"),
        ["Delivery"] = Solid("M2 6 H7 L10 10 H30 L26 20 H8 L5 10 H2 Z") + Disc(12,26,3) + Disc(24,26,3),
        ["Idle"] = Line("M16 7 V17 L23 20 M16 3 A13 13 0 1 1 15.99 3"),
        ["Rest"] = Solid("M23 2 Q13 16 30 22 A15 15 0 1 1 23 2"),
        ["Wound"] = Solid("M11 3 H21 V11 H29 V21 H21 V29 H11 V21 H3 V11 H11 Z"),
        ["Food"] = Solid("M2 13 H30 Q25 28 16 26 Q7 28 2 13 M10 27 H22 V30 H10 Z") + Line("M13 3 Q9 6 13 9 M21 3 Q17 6 21 9"),
        ["Hungry"] = Line("M3 6 V14 H11 V6 M7 6 V28 M24 6 V28 M24 6 Q15 15 24 18"),
        ["Starving"] = Solid("M16 2 L31 29 H1 Z M14 10 V21 H18 V10 Z M14 23 V27 H18 V23 Z"),
        ["Work"] = Line("M3 11 H29 V26 H3 Z M10 11 V5 H22 V11 M3 17 H29 M16 15 V20"),
        ["Cargo"] = Line("M3 9 L16 3 29 9 V23 L16 29 3 23 Z M3 9 L16 15 29 9 M16 15 V29"),
        ["Waiting"] = Line("M6 3 H26 M6 29 H26 M9 4 Q9 12 16 16 Q23 20 23 28 M23 4 Q23 12 16 16 Q9 20 9 28"),
        ["Blocked"] = Line("M16 3 A13 13 0 1 1 15.99 3 M7 7 L25 25"),
        ["Queue"] = Line("M12 7 H28 M12 16 H25 M12 25 H22") + Disc(5,7,2) + Disc(5,16,2) + Disc(5,25,2),
        ["Invalid"] = Solid("M4 8 L8 4 16 12 24 4 28 8 20 16 28 24 24 28 16 20 8 28 4 24 12 16 Z"),
        ["Restricted"] = Line("M9 14 V10 C9 1 23 1 23 10 V14") + Solid("M5 13 H27 V28 H5 Z M14 17 H18 V24 H14 Z")
    };

    // Queue labels carry names and entity IDs. Never cache those strings as keys.
    internal static string Key(string label)
    {
        if (Artwork.ContainsKey(label)) return label;
        if (label.StartsWith("Attack M",StringComparison.Ordinal)) return "Attack move";
        if (label.StartsWith("Deliver ",StringComparison.Ordinal)) return "Delivery";
        if (label.StartsWith("Gather ",StringComparison.Ordinal)) return label[7..] switch
        {
            "Iron"=>"Mine", "Stone"=>"Stone", "Wood"=>"Wood", _=>"Forage"
        };
        int stop=label.IndexOf(' ');
        return stop>0 && Artwork.ContainsKey(label[..stop]) ? label[..stop] : "Queue";
    }

    private static readonly Dictionary<(string,int),Texture2D> Cache=[];

    // Field badges always use the same size and a finite set of palette colours.
    // Bake each symbol, ring and background together so the tactical overlay
    // needs only a single textured rectangle per occupied screen cell.
    private static readonly Dictionary<(string,Color,bool),Texture2D> Badges=[];

    internal static Texture2D FieldBadge(string key,Color tint,bool contrast)
    {
        if (Badges.TryGetValue((key,tint,contrast),out var icon)) return icon;
        string glyph=Artwork[key].Replace("white","#"+(contrast?Colors.White:tint.Lightened(.25f)).ToHtml(false));
        string shapes=$"<circle cx='16' cy='16' r='21' fill='#09171e' fill-opacity='{(contrast?"1":"0.9")}' "+
            $"stroke='#{tint.ToHtml(false)}' stroke-width='{(contrast?5:3)}'/>{glyph}";
        using var image=RasterShapes(shapes,22,"-9 -9 50 50");
        return Badges[(key,tint,contrast)]=ImageTexture.CreateFromImage(image);
    }

    internal static Texture2D Icon(string key,int size)
    {
        if (Cache.TryGetValue((key,size),out var icon)) return icon;
        using var image=Raster(key,size);
        return Cache[(key,size)]=ImageTexture.CreateFromImage(image);
    }

    private static Image Raster(string key,int size) => RasterShapes(Artwork[key],size,"0 0 32 32");

    private static Image RasterShapes(string shapes,int size,string viewBox)
    {
        var image=new Image();
        string svg=$"<svg xmlns='http://www.w3.org/2000/svg' width='{size}' height='{size}' viewBox='{viewBox}'>{shapes}</svg>";
        if (image.LoadSvgFromString(svg,3)!=Error.Ok)
        {
            image.Dispose();
            throw new InvalidOperationException("Cannot draw command icon");
        }
        image.Resize(size,size,Image.Interpolation.Lanczos);
        return image;
    }

    internal static int CheckArt()
    {
        foreach(int size in new[]{14,40})
        {
            var distinct=new HashSet<string>();
            foreach(string key in Artwork.Keys)
            {
                using var image=Raster(key,size);
                var bounds=image.GetUsedRect().Size;
                if (bounds.X<size/3 || bounds.Y<size/3 || !distinct.Add(Convert.ToBase64String(image.GetData())))
                    throw new InvalidOperationException($"Empty or duplicate command icon {key} at {size}px");
            }
        }
        return Artwork.Count;
    }
}

public sealed partial class Game
{
    // The system pointer remains the exact click target. Place its badge on
    // the other side when necessary, keeping the pointer and label unobstructed.
    private static Rect2 CursorBounds(Vector2 cursor,Vector2 viewport,float radius,Vector2 label)
    {
        float width=radius*2+7+label.X;
        float height=Math.Max(radius*2,label.Y);
        return new Rect2(cursor.X+width+12<=viewport.X ? cursor.X+8 : cursor.X-8-width,
            cursor.Y+height+12<=viewport.Y ? cursor.Y+8 : cursor.Y-8-height, width,height);
    }

    private void DrawBadge(CommandCanvas d,string key,Vector2 centre,Color tint,int size,float fade)
    {
        float radius=size*.66f;
        d.DrawCircle(centre,radius+1,new Color(Ink,fade*(_options.HighContrast?1:.9f)));
        d.DrawArc(centre,radius,0,Mathf.Tau,28,new Color(tint,fade),_options.HighContrast?2:1.4f,true);
        Color glyph=_options.HighContrast?Colors.White:tint.Lightened(.25f);
        var bounds=new Rect2((centre-Vector2.One*size*.5f).Round(),Vector2.One*size);
        d.DrawTextureRect(CommandIcons.Icon(key,size),bounds,false,new Color(glyph,fade));
    }

    private Vector2? DrawCommandCursor(CommandCanvas d,Request hover,out Color tint)
    {
        var mouse=GetViewport().GetMousePosition();
        var viewport=d.GetViewportRect().Size;
        string key=hover.Block==null ? CommandIcons.Key(hover.Action) :
            hover.Contact!=null || hover.Block.Contains("protected",StringComparison.OrdinalIgnoreCase) ? "Restricted" : "Invalid";
        int size=Math.Clamp(_options.Cursor,14,40);
        float radius=size*.66f;
        var font=ThemeDB.FallbackFont;
        int points=Math.Clamp(_options.Label,12,22);
        string label=hover.Block==null ? hover.Action : key=="Restricted" ? "Restricted" : $"{hover.Action} blocked";
        var textSize=font.GetStringSize(label,fontSize:points);
        var bounds=CursorBounds(mouse,viewport,radius,textSize);
        bool left=bounds.Position.X<mouse.X;
        float y=bounds.GetCenter().Y;
        var spot=new Vector2(left?bounds.End.X-radius:bounds.Position.X+radius,y);
        tint=Tint(key);
        DrawBadge(d,key,spot,tint,size,1);
        var origin=new Vector2(left?bounds.Position.X:spot.X+radius+7,y+(font.GetAscent(points)-font.GetDescent(points))*.5f);
        d.DrawStringOutline(font,origin,label,HorizontalAlignment.Left,-1,points,4,Ink);
        d.DrawString(font,origin,label,HorizontalAlignment.Left,-1,points,_options.HighContrast?Colors.White:tint);
        if (_hint=="" || _clock<_hintAt) return null;
        float height=29+19*_hint.Count(ch=>ch=='\n');
        float top=bounds.End.Y+height+16<=viewport.Y ? bounds.End.Y+7 : bounds.Position.Y-height-7;
        return new Vector2(mouse.X,top-14);
    }

    private static void CommandIconChecks()
    {
        int count=CommandIcons.CheckArt();
        foreach(var action in Enum.GetNames<Tactic>().Concat(Enum.GetNames<Order>()))
            if (CommandIcons.Key(Words(action))=="Queue") throw new InvalidOperationException("Missing order art "+action);
        var viewport=new Rect2(0,0,1280,720);
        foreach(var p in new Vector2[]{new(0,0),new(1279,0),new(0,719),new(1279,719)})
        {
            var area=CursorBounds(p,viewport.Size,40*.66f,new Vector2(250,28));
            if (!viewport.Encloses(area) || area.HasPoint(p)) throw new InvalidOperationException("Cursor badge clipped or covered target");
        }
        GD.Print($"PASS {count} distinct command icons at 14 and 40 px, tactic coverage and cursor bounds");
    }
}
