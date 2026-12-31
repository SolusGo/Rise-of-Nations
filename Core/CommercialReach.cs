namespace Sovereign.Core;

public sealed partial class Navigation
{
    // The merchant only asks whether some route exists. The ordinary land
    // search is exhaustive (int.MaxValue expansions) and smooths every
    // successful chain to at least one waypoint. Roads and open gates may
    // improve that route but cannot erase it. A failed probe proves nothing.
    private readonly PriorityQueue<(int From,int Direction,int To),int> _freightEdges=new();
    private readonly HashSet<int> _freightReached=[];

    internal bool ProveFreightConnection(Point from,Point to,RouteObstacles blocked)
    {
        if(!_terrain.Walkable(to) || blocked.Blocks(to))return false;
        if(Clear(from,to,blocked))return true;
        int start=Anchor(from,blocked),end=Anchor(to,blocked);
        if(start<0 || end<0)return false;
        if(start==end)return true;
        int goalX=end%Size,goalY=end/Size;
        _freightEdges.Clear();
        _freightReached.Clear();
        _freightReached.Add(start);
        int cell=start;
        // Prioritise edges nearest the destination. Test each directed edge
        // only when visiting it, with the same diagonal and escape rules as
        // Route(). No estimated distance or timeout can approve a delivery.
        for(int expanded=0;expanded<384;expanded++)
        {
            int x=cell%Size,y=cell/Size;
            for(int i=0;i<Offsets.Length;i++)
            {
                var (dx,dy)=Offsets[i];
                int nx=x+dx,ny=y+dy;
                if(!Open(nx,ny)||!Open(nx,y)||!Open(x,ny))continue;
                int next=ny*Size+nx;
                if(_freightReached.Contains(next))continue;
                int rx=goalX-nx,ry=goalY-ny;
                _freightEdges.Enqueue((cell,i,next),rx*rx+ry*ry);
            }
            while(true)
            {
                if(!_freightEdges.TryDequeue(out var edge,out _))return false;
                if(_freightReached.Contains(edge.To)||!GridEdge(edge.From,edge.Direction,edge.To,blocked))continue;
                if(edge.To==end)return true;
                cell=edge.To;
                _freightReached.Add(cell);
                break;
            }
        }
        return false;
    }
}
