using E=Sovereign.Core.NationEffect;
using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] HealthSites()=>
    [
        new(281,"Teaching Ward",B.School,"Invite a supervising tutor","tutor",E.Research),
        new(282,"Referral Office",B.MeetingHouse,"Register an intake facility","source",E.Recovery),
        new(283,"Preventative Care Desk",B.CivicOffice,"Fund district visits","officer",E.Happiness),
        new(284,"Incident Coordination Office",B.Watchtower,"Staff a response team","chief",E.Repairs),
        new(285,"Return to Work Centre",B.School,"Open a supported placement","programme",E.Recovery),
        new(286,"Rural Clinic Store",B.Marketplace,"Stock the mobile clinic","clinic",E.Hauling),
        new(287,"Volunteer Ambulance Post",B.MeetingHouse,"Organise a volunteer team","team",E.Recovery),
        new(288,"Animal Welfare Office",B.Pasture,"Invite a welfare steward","vet",E.Harvest),
        new(289,"Neighbourhood Rest House",B.MeetingHouse,"Fund a support circle","circles",E.Happiness),
        new(290,"Universal Care Secretariat",B.CivicOffice,"Negotiate coverage","proposals",E.Recovery)
    ];
}

internal static class SeatHealthRules
{
    public static void Validate(SeatState seat)
    {
        if(seat.Number is <281 or >290)return;
        int V(string k)=>seat.Read(k);
        void Check(bool valid)
        {
            if(!valid)throw new InvalidDataException($"Invalid care register #{seat.Number}.");
        }
        Check(seat.Accounts!=null && seat.Accounts.Values.All(x=>x is >=0 and <=1000000) && V("risk")<=6 && V("days")<=14);
        switch(seat.Number)
        {
            case 281:Check(V("credits")<=8 && V("risk")<=3 && (V("student")==0 || V("student")!=V("tutor") && V("days")>0));break;
            case 282:Check(V("days")<=2 && (V("days")==0 || V("patient")>0 && V("source")>0 && V("specialist")>0 && V("source")!=V("specialist")));break;
            case 283:Check(V("visits")<=12 && V("risk")<=5 && V("priority")<=V("rounds"));break;
            case 284:Check(V("teams")<=6);break;
            case 285:Check(V("programme")<=1 && V("days")<=8 && (V("days")==0 || V("client")>0));break;
            case 286:Check(V("extended")<=1&&V("clinic")<=1 && V("visitsLeft")<=9 && V("districts")<=2 && (V("days")==0 || V("worker")>0 && V("stop")>0));break;
            case 287:Check(V("kits")<=6 && V("team")<=1 && (V("team")==0 || V("lead")>0 && V("partner")>0 && V("lead")!=V("partner")) &&
                (V("days")==0 || V("team")==1 && V("centre")>0 && V("patient")>0 && V("patient")!=V("lead") && V("patient")!=V("partner")));break;
            case 288:Check(V("grants")<=9 && V("reviews")==Math.Min(1000000,V("herd")+V("wild")));break;
            case 289:Check(V("formats")<=3&&V("meetings")<=2&&(V("meetings")==0||V("buddy")>0&&V("participant")>0&&V("buddy")!=V("participant")));break;
            case 290:Check(V("coverage") is 0 or 1 or 3 or 5 && V("days")<=6 && V("honoured")<=6 && V("risk")<=3 &&
                (V("days")==0)==(V("coverage")==0));break;
        }
    }
}
