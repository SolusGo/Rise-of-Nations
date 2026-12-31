namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void CheckImperialDocket(Balance rules)
    {
        foreach(int age in new[]{1,5,8,11,14,0})
        {
            var g=new RuralTrial(RuralStart(rules,56,age:age,local:age is 1 or 8 or 14));
            var site=g.Sim.AddBuilding(0,BuildingKind.House,g.N.Capital+new Point(12,0),.2f);
            g.Act("registry");g.Next();
            int day=g.R("due0");
            g.S.Set("processed",20);g.S.Set("clearDays",3);
            g.Need(!g.Sim.SeatOptions(0).Earned&&g.R("parcel0")==site.Id,"Open appeal counted as an empty docket.");
            g.Need(g.Sim.NationalBulletins().Any(b=>b.Title.StartsWith("Site appeal")&&b.Deadline==day-1),"Missing last playable day.");
            g.Act("stay-site-"+site.Id);
            g.Need(g.R("clerkDays")==2&&g.R("due0")==day+2,"Evidence window wrong.");
            var before=g.N.Ministry.Current!.Register!.Handover;
            g.N.Leader=g.N.Leader! with{NextDay=g.Sim.Day};
            g.Sim.ReviewLeadership();
            g.Need(g.N.Ministry.Current!.Register!.Handover?.Commitments.Contains("Clerk away 2 days")==true&&
                g.N.Ministry.History[^1].Register!.Handover==before,"Handover lost docket or rewrote prior term.");
            var copy=new RuralTrial(Load(rules,g.Sim.Save()));
            foreach(var trial in new[]{g,copy})
            {
                int total=trial.R("processed");trial.Next();
                trial.Need(trial.R("processed")-total==2&&trial.R("clerkDays")==1,"Absent clerk counted at the counter.");
                trial.Need(trial.Sim.DecideSeat(0,"stay-site-"+site.Id)!=null,"Repeated a stay.");
                trial.Act("survey-"+site.Id);
                trial.Need(trial.R("adjourned0")==0&&trial.R("due0")==0&&trial.R("inspectionDays")==2,"Survey left a live appeal.");
                trial.Next();
                trial.Need(trial.R("clerkDays")==0,"Clerk lost on succession.");
            }
            g.Need(g.Sim.Save()==copy.Sim.Save(),"Resumed docket diverged.");
            g.S.Set("adjourned0",1);
            bool rejected=false;
            try{Load(rules,g.Sim.Save());}catch(InvalidDataException){rejected=true;}
            g.Need(rejected,"Orphaned extension accepted.");
            Console.WriteLine($"Imperial docket · Age {age} · action, succession, alerts, cost, rejection and reload passed.");
        }
        var family=new RuralTrial(RuralStart(rules,56));
        family.Act("registry");family.Next();family.Act("route");
        foreach(var c in family.Sim.Trials(family.N))c.Hunger=35;
        family.Next(2);family.Need(family.R("person0")>0,"Missing relief appeal.");
        family.Act("stay-family-"+family.R("person0"));
        var cancel=new RuralTrial(Load(rules,family.Sim.Save()));
        cancel.N.Ministry.Approval=88;
        double cash=cancel.N.Treasury;
        cancel.Need(cancel.Sim.AdoptCharter(0,Government.Parliamentary)==null&&Math.Abs(cancel.N.Treasury-(cash-TransitionGold))<.001&&
            cancel.R("due0")==0&&cancel.S.Log.Any(x=>x.Subject=="Imperial registry closed"),"Charter change paid or retained a file.");
        int expiry=family.R("due0");
        family.Next(expiry-family.Sim.Day-1);
        int first=family.R("person0"),second=family.R("person1");
        family.Need(first!=0&&second!=0&&first!=second&&family.R("due1")==expiry&&family.R("overdue")==0,
            "Expected two distinct applications on the same last day.");
        var a=family.Sim.State.Citizens[first];var b=family.Sim.State.Citizens[second];
        float paidA=a.Happiness,paidB=b.Happiness;
        family.Next();
        family.Need(family.R("overdue")==2&&family.R("adjourned0")==0&&
            Math.Abs(a.Happiness-Math.Max(0,paidA-4))<.001f&&Math.Abs(b.Happiness-Math.Max(0,paidB-4))<.001f,
            "A claimant was missed or penalised twice.");
        family.S.Set("permits",0);family.S.Set("claims",13);family.Warning();family.Act("overtime");family.Warning(false);
        Console.WriteLine("Imperial docket · expired family appeal, recovery and charter transfer passed.");
    }
}
