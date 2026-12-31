using E=Sovereign.Core.NationEffect;
using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] ArtsSites()=>
    [
        new(401,"Pattern cutting room",B.Marketplace,"Establish a regional style","collections",E.Trade),
        new(402,"Soundstage",B.MeetingHouse,"Release a film","films",E.Influence),
        new(403,"Accession gallery",B.University,"Open a successful exhibition","shows",E.Research),
        new(404,"Rehearsal hall",B.School,"Give a public recital","recitals",E.Happiness),
        new(405,"Repertory theatre",B.MeetingHouse,"Stage a successful play","plays",E.Influence),
        new(406,"Writers’ residence",B.School,"Publish an edition","books",E.Research),
        new(407,"Travelling troupe depot",B.Marketplace,"Perform on tour","stops",E.Trade),
        new(408,"Opera stage",B.MeetingHouse,"Produce an opera","operas",E.Happiness),
        new(409,"Communal atelier",B.School,"Present new work","works",E.Industry),
        new(410,"Dance pavilion",B.MeetingHouse,"Stage a regional dance","dances",E.Recovery),
        new(411,"Illustration workshop",B.University,"Complete an animated short","shorts",E.Research),
        new(412,"National darkroom",B.School,"Develop a plate","plates",E.Influence)
    ];
}

internal static class SeatArtsRules
{
    internal static void Validate(SeatState s)
    {
        SeatCulturalWork.Validate(s);
        int R(string key)=>s.Read(key);
        void Check(bool valid){if(!valid)throw new InvalidDataException($"Invalid arts accounts for {s.Number}.");}
        void Limit(string key,int max)=>Check((uint)R(key)<=(uint)max);
        foreach(var entry in s.Accounts)Check(entry.Value>=0);
        Limit("strain",12);Limit("piece",64);
        bool open=R("due")>0;
        void Cast(params string[] keys)
        {
            if(open)Check(keys.All(k=>R(k)>0)&&keys.Select(R).Distinct().Count()==keys.Length);
        }
        void Source(string key)
        {
            Limit(key+"Lo",9999);Check(R(key+"Hi")*10000L+R(key+"Lo")<=int.MaxValue);
        }
        switch(s.Number)
        {
            case 401:Limit("style",3);Limit("samples",2);Limit("adopters",2);Limit("styles",7);for(int i=0;i<4;i++)Limit("preference"+i,3);break;
            case 402:Limit("set",2);Cast("actor","crew");break;
            case 403:Limit("items",4);Limit("active",3);Limit("shown",15);for(int i=0;i<4;i++)Source("case"+i);Check(!open||R("active")<R("items"));break;
            case 404:Limit("tradition",3);Limit("schools",7);Cast("tutor","student");break;
            case 405:Limit("genre",2);Cast("writer","player");break;
            case 406:Limit("school",3);Limit("movements",7);Cast("author");break;
            case 407:Limit("props",3);Limit("appointed",1);Cast("carrier");break;
            case 408:Limit("stage",2);Check(R("grand")<=R("operas"));Cast("role0","role1","role2","role3");break;
            case 409:Limit("work0",24);Limit("work1",24);Check(R("artist0")==0||R("artist0")!=R("artist1")&&R("room0")!=R("room1"));break;
            case 410:Limit("form",3);Limit("forms",7);Cast("dancer0","dancer1","dancer2");break;
            case 411:Limit("phase",3);Check(open==(R("phase")!=0));Cast("director","artist","editor");break;
            case 412:Limit("frames",7);Limit("genres",31);Source("pending");for(int i=0;i<6;i++)Source("photo"+i);Check(R("printed")<=R("plates"));Cast("photographer");break;
        }
    }
}
