namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void ProbationReview(Nation n)
    {
        var s=n.Seat;
        int role=s.Read("auditRole");
        if(role==0)return;
        int id=s.Read("commissioner");
        var post=n.Ministry.Cabinet.GetValueOrDefault((Portfolio)(role-1));
        if(post?.Citizen!=id||post.Day!=s.Read("appointed")||!State.Citizens.TryGetValue(id,out var official)||!AvailableMinister(n,official))
        {
            s.Set("auditRole",0);s.Add("closedAudits",1);
            Minute(n,"Commission review","The official left the portfolio before confirmation.",-1);
            return;
        }
        if(s.Read("service")<3&&official.Hunger<20&&official.Fatigue<70&&post.Loyalty>=45)
            s.Add("service",1);
        if(Day>s.Read("auditEnd"))
        {
            s.Set("auditRole",0);s.Add("closedAudits",1);
            Minute(n,"Probation expired","The minister remains in office without an additional professional award.",-2);
        }
    }
    private void ProbationBoard(Nation n,SeatBoard b)
    {
        var s=n.Seat;
        if(s.Read("auditRole")==0)return;
        var role=(Portfolio)(s.Read("auditRole")-1);
        var post=n.Ministry.Cabinet.GetValueOrDefault(role);
        if(post==null||post.Citizen!=s.Read("commissioner")||post.Day!=s.Read("appointed")||
            !State.Citizens.TryGetValue(post.Citizen,out var officer)||!AvailableMinister(n,officer))return;
        int service=s.Read("service"),rating=MinistryScore(n,role,officer);
        b.Describe(b.Title,b.Briefing+$"\nReview {officer.PersonalName} · {SeatPersonalities.Label(role)} · examination {s.Read("entryMark")} · current aptitude {rating} · service {service}/3 by day {s.Read("auditEnd")}. The next appointment replaces this review.");
        b.Offer("supervision","Fund supervised practice",
            "Once during probation, give the official a rest period, add six loyalty and extend the review by two days. Qualifying days still require loyalty of 45, low fatigue and adequate meals.",2,
            s.Read("supervised")>0?"Already supervised.":service>=3?"Review the official’s performance.":null,
            officer.Fatigue>=60||post.Loyalty<45?20:0,()=>{
                officer.Fatigue=Math.Max(0,officer.Fatigue-18);
                n.Ministry.Cabinet[role]=post with{Loyalty=Math.Min(100,post.Loyalty+6)};
                s.Set("supervised",1);s.Add("auditEnd",2);return officer.PersonalName+" received supervised practice.";
            });
        int experience=rating>=s.Read("entryMark")?4:2;
        b.Offer("reviewService","Publish the probation report",
            $"Award {experience} ministerial experience for three qualifying reviews. Matching the original mark earns three trust. Falling short costs two trust.",1,
            service<3?"Wait for three qualifying days.":null,21,()=>{
                n.Ministry.Cabinet[role]=post with{Experience=Math.Min(20,post.Experience+experience)};
                s.Set("auditRole",0);s.Add("audits",1);
                s.Trust=Math.Clamp(s.Trust+(experience==4?3:-2),0,100);
                return officer.PersonalName+" completed probation. Existing duties continue.";
            });
    }
}
