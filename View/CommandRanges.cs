using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private readonly record struct RangeDisc(int Id,Point Origin,float Radius);
    private readonly List<RangeDisc>[] _discs=[[],[],[],[]];
    private readonly List<(int Layer,Point[] Arc)> _rangeArcs=[];
    private readonly SpatialIndex<RangeDisc> _rangeIndex=new(12);
    private int _rangeKey;
    private static readonly Color[] RadiusTints=[Ui.Red,Ui.Gold,Jade,Frost];
    private static readonly Point[] Bearings=Enumerable.Range(0,64).Select(i=>Point.Polar(i*MathF.Tau/64,1)).ToArray();

    // Subtract angular intervals covered by neighbours. A hull over all units
    // would incorrectly show protected ground between separated companies.
    private void CombinedRanges(CommandCanvas canvas)
    {
        var hash=new HashCode();
        foreach(var layer in _discs)
        {
            hash.Add(layer.Count);
            foreach(var entry in layer) hash.Add(entry);
        }
        int key=hash.ToHashCode();
        if(key!=_rangeKey)
        {
            _rangeKey=key;
            _rangeArcs.Clear();
            for(int layer=0;layer<_discs.Length;layer++)
            {
                var items=_discs[layer];
                if(items.Count==0) continue;
                _rangeIndex.Clear();
                float largest=0;
                foreach(var disc in items)
                {
                    _rangeIndex.Add(disc.Origin,disc);
                    largest=Math.Max(largest,disc.Radius);
                }
                foreach(var disc in items)
                {
                    ulong hidden=0;
                    float r=disc.Radius;
                    foreach(var other in _rangeIndex.Around(disc.Origin,r+largest))
                    {
                        if(other.Id==disc.Id) continue;
                        var delta=other.Origin-disc.Origin;
                        float d2=delta.LengthSquared;
                        if(d2>=(r+other.Radius)*(r+other.Radius)) continue;
                        float distance=MathF.Sqrt(d2);
                        if(distance+r<=other.Radius)
                        {
                            if(distance>0 || r<other.Radius || disc.Id>other.Id) { hidden=ulong.MaxValue; break; }
                            continue;
                        }
                        if(distance+other.Radius<=r) continue;
                        float center=MathF.Atan2(delta.Y,delta.X)*64/MathF.Tau;
                        float half=MathF.Acos(Math.Clamp((d2+r*r-other.Radius*other.Radius)/(2*distance*r),-1,1))*64/MathF.Tau;
                        int first=(int)MathF.Ceiling(center-half-.5f);
                        int length=(int)MathF.Ceiling(center+half-.5f)-first;
                        if(length>=64) { hidden=ulong.MaxValue; break; }
                        if(length>0) hidden|=System.Numerics.BitOperations.RotateLeft((1UL<<length)-1,first);
                        if(hidden==ulong.MaxValue) break;
                    }
                    for(int i=0;i<64;)
                    {
                        if(((hidden>>i)&1)!=0) {i++;continue;}
                        int start=i;
                        while(i<64 && ((hidden>>i)&1)==0) i++;
                        var arc=new Point[i-start+1];
                        for(int j=0;j<arc.Length;j++) arc[j]=disc.Origin+Bearings[(start+j)%64]*r;
                        _rangeArcs.Add((layer,arc));
                    }
                }
            }
        }
        foreach(var (layer,arc) in _rangeArcs)
        {
            var points=new Vector2[arc.Length];
            for(int j=0;j<arc.Length;j++) points[j]=Project(arc[j]);
            canvas.DrawPolyline(points,new Color(Ink,.65f),3,true);
            canvas.DrawPolyline(points,RadiusTints[layer],1.65f,true);
        }
    }
}
