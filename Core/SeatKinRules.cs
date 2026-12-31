using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

internal static class SeatKinRules
{
    internal static void Validate(SeatState s)
    {
        foreach(var pair in s.Accounts)
            if(pair.Value<0)throw new InvalidDataException("Negative clan obligation.");
        void Limit(string key,int maximum)
        {
            if(s.Read(key)>maximum)throw new InvalidDataException($"Invalid {key} for {s.Number}.");
        }
        Limit("kinService",8);
        int V(string key)=>s.Read(key);
        bool Pair(string a,string b)=>V(a)>0 && V(b)>0 && V(a)!=V(b);
        bool valid=s.Number switch
        {
            101=>V("concessions")<=3 && (V("meeting")==0 || Pair("left","right")),
            102=>V("watchUntil")==0 || Pair("watchA","watchB") && V("post")>0 && V("reach") is >=30 and <=50,
            104=>V("channel")==0 || V("grower")>0 && V("allotment")>0,
            105=>V("oath")==0 || V("pledge")>0 && Pair("oath","otherClan"),
            106=>V("lesson")<=1 && V("notes")<=V("wisdom"),
            108=>V("awardedTrial")<=V("trials") && (V("standard")==0 || V("standard")==V("winner")),
            109=>V("surveyLoss")<=1 && (V("censusEnd")==0 || V("observed")>0 && V("observedCount")>0 && V("warden")>0),
            110=>V("restKeeper")==0 || V("restEnd")>0,
            111=>V("missed")<=1 && (V("voyage")==0 || V("port")>0 && V("expected")>0),
            112=>V("succeeded")<=1 && (V("successor")==0 || V("vow")>0 && Pair("successor","custodian")),
            114=>V("kinTownA")==0 && V("kinTownB")==0 || Pair("kinTownA","kinTownB") && V("pledged")>0,
            115=>V("broken")<=1 && (V("programmeEnd")==0 || V("author")>0 && V("planSeason") is >=1 and <=4),
            118=>V("lookoutA")==0 && V("lookoutB")==0 || Pair("lookoutA","lookoutB"),
            119=>V("memory")<=2 && V("memory")<=V("verses"),
            120=>V("supperGifts")<=V("gifts") && (V("due")==0 || V("recipient")>0),
            _=>true
        };
        if(!valid)throw new InvalidDataException($"Invalid household register for {s.Number}.");
        switch(s.Number)
        {
            case 101: Limit("harvest",1);break;
            case 103: Limit("fuel",32);Limit("exposed",10);break;
            case 104: Limit("irrigate",1);Limit("levees",6);Limit("water",18);break;
            case 105: Limit("guard",8);break;
            case 106: Limit("wisdom",12);Limit("notes",12);break;
            case 107: Limit("divided",1);Limit("visits",7);break;
            case 108: Limit("dispute",1);Limit("honour",7);break;
            case 109: Limit("patrol",8);Limit("quota",1);Limit("rest",3);break;
            case 110: Limit("permit",8);Limit("east",1);break;
            case 111: Limit("maintenance",10);Limit("boats",3);break;
            case 113: Limit("buffer",9);break;
            case 114: Limit("breach",1);break;
            case 115: Limit("season",4);break;
            case 116: Limit("radius",50);Limit("postponed",1);break;
            case 117: Limit("transit",1);Limit("supplies",12);break;
            case 118: Limit("watch",6);Limit("closure",3);break;
            case 119: Limit("forgotten",1);Limit("verses",6);break;
        }
    }
}

public sealed partial class NationPolicy
{
    private static void KinEffects(SeatState s,Action<E,float> change)
    {
        int V(string key)=>s.Read(key);
        if(s.Number==108 && V("standard")>0 && V("honour")>0 && V("dispute")==0)change(E.Fortification,.08f);
        if(V("kinService")>0)
        {
            switch(s.Number)
            {
                case 102:change(E.Fortification,.1f);break;
                case 104:change(E.Harvest,.06f);break;
                case 109:change(E.Scouting,.08f);break;
                case 110:change(E.Recovery,.08f);break;
                case 111:change(E.Trade,.08f);break;
                case 113:change(E.Influence,.09f);break;
                case 114:change(E.Roadworks,.1f);break;
            }
        }
        switch(s.Number)
        {
            case 101: change(E.Harvest,.08f*V("harvest"));change(E.Happiness,-Math.Min(8,V("feud")));break;
            case 102: change(E.Roadworks,-.04f*V("disputes"));break;
            case 103: change(E.Recovery,-.02f*V("exposed"));break;
            case 104: change(E.Harvest,.12f*V("irrigate")-.02f*V("dry"));change(E.Roadworks,-.04f*V("flood"));break;
            case 105: change(E.Fortification,V("guard")>0?.12f:0);change(E.Harvest,-.02f*V("auxiliaries"));change(E.Influence,-.05f*V("arrears"));break;
            case 106: change(E.Research,.015f*V("wisdom"));break;
            case 107: change(E.Housebuilding,V("visits")>0?.12f:0);change(E.Happiness,-4*V("divided"));break;
            case 108: change(E.Training,V("dispute")>0?-.12f:V("honour")>0?.1f:0);break;
            case 109: change(E.Scouting,V("patrol")>0?.12f:0);break;
            case 110: change(E.Foraging,(V("permit")>0?.14f:0)-V("exhaustion")*.04f);break;
            case 111: change(E.Hauling,V("boats")>0 && V("maintenance")>0?.1f:0);break;
            case 112: change(E.Influence,-.04f*V("obligations"));break;
            case 113: change(E.Recovery,V("grove")>0 && V("damage")==0?.12f:0);change(E.Happiness,-V("damage"));break;
            case 114: change(E.Trade,V("pledged")>0?.1f:0);break;
            case 115 when V("speaker")>0:
                change(V("season") switch {1=>E.Harvest,2=>E.Trade,3=>E.Industry,_=>E.Recovery},.12f);break;
            case 116: change(E.Influence,.03f*Math.Min(4,V("gatherings"))-.05f*V("misses"));break;
            case 117: change(E.Hauling,.12f*V("transit")-.03f*V("closures"));break;
            case 118: change(E.Sailing,(V("watch")>0?.1f:0)-.04f*V("pressure"));break;
            case 119: change(E.Research,.02f*V("verses"));break;
            case 120: change(E.Trade,.02f*Math.Min(6,V("returns"))-.04f*V("breaches"));break;
        }
    }
}
