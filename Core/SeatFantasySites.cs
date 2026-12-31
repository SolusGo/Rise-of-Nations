using E=Sovereign.Core.NationEffect;
using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] FantasySites()=>
    [
        new(596,"Quest map room",B.School,"Complete a two-person expedition","quests",E.Scouting),
        new(597,"Hall of glimmer",B.School,"Discover a transformation","discoveries",E.Research),
        new(598,"Guardian tribute court",B.CivicOffice,"Conclude a guardian agreement","pacts",E.Fortification),
        new(599,"Ancestral forge",B.Marketplace,"Install a masterwork","masterworks",E.Industry),
        new(600,"Grove embassy",B.CivicOffice,"Honour a woodland covenant","compacts",E.Influence),
        new(601,"Warband trial grounds",B.MeetingHouse,"Resolve a service challenge","victories",E.Training),
        new(602,"Summit supply station",B.School,"Deliver retreat provisions","deliveries",E.Research),
        new(603,"Memorial lantern gallery",B.MeetingHouse,"Preserve an ancestral echo","echoes",E.Happiness),
        new(604,"Hall of three schools",B.University,"Record a discipline","disciplines",E.Research),
        new(605,"Great arch yard",B.CivicOffice,"Dedicate a monumental arch","monuments",E.Construction),
        new(606,"Hedgerow court",B.MeetingHouse,"Keep a woodland promise","bargains",E.Harvest),
        new(607,"Chamber of magical law",B.CivicOffice,"Issue a supervised licence","licences",E.Recovery),
        new(608,"Listening garden",B.School,"Sustain a forest covenant","cycles",E.Foraging),
        new(609,"Champions’ lodge",B.MeetingHouse,"Complete a guild assignment","deeds",E.Recovery),
        new(610,"Court of ember seals",B.CivicOffice,"Settle an ember agreement","settled",E.Research)
    ];
}

internal static class SeatFantasyRules
{
    internal static void Validate(SeatState s)
    {
        int R(string key)=>s.Read(key);
        void Check(bool valid){if(!valid)throw new InvalidDataException($"Invalid fantasy accounts for {s.Number}.");}
        void Limit(string key,int max)=>Check((uint)R(key)<=(uint)max);
        foreach(var entry in s.Accounts)Check(entry.Value>=0);
        Limit("stress",12);Limit("delay",12);
        if(s.Number is 596 or 602)
        {
            Limit("charter",1);Limit("reserve",2);Check(R("appointed")== (R("until")>0?1:0));
            if(R("until")>0)Check(R("carrier")>0&&R("to")>0&&R("charter")>0&&R("carrier")!=R("rider"));
        }
        switch(s.Number)
        {
            case 596:Limit("bivouac",1);Limit("story",4);Limit("stories",15);Limit("difficulty",3);Check(R("until")==0||R("rider")>0&&R("story")>0&&R("difficulty")>0);break;
            case 597:Limit("gloss",1);Limit("rune",3);Limit("book",7);Limit("light",12);Check(R("discoveries")==System.Numerics.BitOperations.PopCount((uint)R("book")));break;
            case 598:Limit("oath",1);Limit("dragon",3);Limit("dragons",7);Limit("ward",12);Check(R("tribute") is 0 or 3 or 5);break;
            case 599:Limit("registered",1);Limit("depth",3);break;
            case 600:Limit("renewal",1);Check(R("limit") is 0 or 4 or 8);Limit("partner",WorldSettings.MaximumNations);Limit("term",16);break;
            case 601:Limit("score0",7);Limit("score1",7);Check(R("due")==0||R("first")!=R("second"));break;
            case 602:Limit("sledge",1);Limit("stores",18);Limit("load",9);break;
            case 603:Limit("hall",1);Limit("light",10);Limit("memory",10);break;
            case 604:Limit("topic",3);Limit("rivalry",6);Limit("mastered",7);Check(R("disciplines")==System.Numerics.BitOperations.PopCount((uint)R("mastered")));break;
            case 605:Limit("stone",3);Limit("timber",2);Limit("work",3);break;
            case 606:Limit("spirit",3);Limit("visitors",7);Limit("appeal",1);Limit("demand",8);Limit("favour",10);break;
            case 607:Limit("rotated",1);Limit("statute",2);Limit("codes",3);Limit("permit",10);Limit("hearings",4);break;
            case 608:Limit("guard",2);Check(R("guard")==0||R("warden")>0);Limit("limit",15);Limit("bonding",12);break;
            case 609:Limit("level",4);Limit("task",3);Limit("deedsMask",7);break;
            case 610:Limit("pact",2);Check(R("price") is 0 or 6 or 9);Check(R("paid")==0||R("paid")==R("price"));break;
        }
    }
}
