namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Retain questions, never a household's purchase decision. Jobs only fill
    // the same revision-, gate- and weather-checked caches used at the till.
    private readonly record struct Visit(int Nation, Point From, Point To, bool Local);
    private const int MaxVisits=4096;
    private readonly HashSet<Visit> _distinctVisits=[];
    private readonly List<Visit> _dailyVisits=[];
    private bool _recordVisits;
    private int _visitRevision=-1, _nextVisit;

    private void StartVisits()
    {
        _dailyVisits.Clear();
        _distinctVisits.Clear();
        _nextVisit=0;
        _recordVisits=HasLocalInventories && ReuseRoutes && PrepareSettlementRoutes &&
            State.Buildings.Count>=512 && State.Nations.Count<=64;
    }

    private void RememberVisit(Visit visit)
    {
        if(_dailyVisits.Count<MaxVisits && _distinctVisits.Add(visit))_dailyVisits.Add(visit);
    }

    private bool CanShop(Point home,Point door,int nation)
    {
        if(_recordVisits)RememberVisit(new(nation,home,door,false));
        return QueryTravelRoute(home,door,nation,nameof(CanShop)).Count!=0;
    }

    private bool PrepareVisits()
    {
        if(!PrepareSettlementRoutes || !ReuseRoutes || _dailyVisits.Count==0 || Tick%Rules.TickRate==0)return false;
        if(_visitRevision!=State.RoadRevision)
        {
            _visitRevision=State.RoadRevision;
            _nextVisit=0;
        }
        if(_nextVisit>=_dailyVisits.Count || FloodAffectsLinks(Day+1))return false;
        int left=(int)Math.Ceiling((double)Day*Rules.TickRate*Rules.SecondsPerDay-Tick);
        int count=Math.Clamp((_dailyVisits.Count-_nextVisit)/Math.Max(1,left/2)+1,8,left <= 16 ? 96 : 64);
        while(count-->0 && _nextVisit<_dailyVisits.Count)
        {
            var visit=_dailyVisits[_nextVisit++];
            if(visit.Local)StoreReachable(visit.Nation,visit.From,visit.To,LocalReach);
            else if(TravelBarrier(visit.Nation).Passage is ulong pass &&
                (_recentRouteRevision!=State.RoadRevision || !_recentRoutes.ContainsKey((visit.From,visit.To,visit.Nation,pass))))
                QueryTravelRoute(visit.From,visit.To,visit.Nation,nameof(PrepareVisits));
            if(SliceDue)break;
        }
        return true;
    }
}
