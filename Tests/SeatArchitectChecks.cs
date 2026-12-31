using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void CheckArchitects(Balance rules)
    {
        // Exercise the real jury, review, deadline and transfer paths. Use
        // a fresh settlement for each comparison, with no added tax income.
        RuralTrial Start(int age=0,bool local=false)
        {
            var g=new RuralTrial(RuralStart(rules,191,age:age,local:local));
            g.N.Stock[(int)Resource.Wood]=32;
            Prepare(g);
            return g;
        }
        static void Prepare(RuralTrial g)
        {
            g.First("site-");g.Next();
            while(g.R("jury")<g.R("threshold")){g.Act("blueprint");g.Next();}
        }
        static Building Add(RuralTrial g,B kind,int x,float progress=1)
        {
            var site=g.Sim.AddBuilding(0,kind,g.N.Capital+new Point(x,2),progress);
            site.Settlement=g.R("town");
            return site;
        }
        static string? Pick(RuralTrial g)=>g.Sim.RecommendDecision(g.N,g.Sim.SeatOptions(0),out _)?.Id;
        static void Pair(RuralTrial g,string id)
        {
            string seed=g.Sim.Save();
            var auto=new RuralTrial(Load(g.Sim.Rules,seed));
            g.Need(Pick(g)==id && Pick(auto)==id,"Unexpected jury advice "+Pick(g)+" instead of "+id);
            g.Act(id);
            auto.S.DelegateActions=true;auto.Sim.RunDelegation(auto.N,auto.Sim.SeatOptions(0));auto.S.DelegateActions=false;
            g.Need(g.Sim.Save()==auto.Sim.Save(),"Jury advice differed after reload.");
        }
        foreach(var (age,days) in new[]{(1,8),(5,9),(9,10),(11,11),(14,12),(0,10)})
        {
            var g=Start(age,local:age is 1 or 9 or 14);
            var prior=Add(g,B.House,10);var hidden=Add(g,B.House,12);
            hidden.Health=0;
            var work=Add(g,B.House,14,.96f);
            g.S.Census.Unhoused=1;
            Pair(g,"bid1");
            int due=g.Sim.Day+days-1;
            g.Need(g.R("days")==days && g.Sim.NationalBulletins(false).Any(x=>x.Title=="Architectural commission"&&x.Deadline==due),
                "Wrong commission deadline.");
            hidden.Health=10;g.Next();
            g.Need(g.R("commissions")==0 && g.Sim.InspectGuild(0)!.Delivered==0,"Repair counted as a new building.");
            prior.Health=0;
            work.Progress=1;g.Sim.NoteGuildWork(work);g.Sim.NoteGuildWork(work);
            g.Need(g.Sim.InspectGuild(0)!.Delivered==1,"Demolition cancelled a new delivery.");
            int oldTerm=g.N.Leader!.Sequence;
            g.N.Leader=g.N.Leader with{NextDay=g.Sim.Day};g.Sim.ReviewLeadership();
            g.Need(g.N.Leader!.Sequence>oldTerm && g.S.Guild?.First==work.Id,"Receipt lost on accession.");
            var copy=new RuralTrial(Load(rules,g.Sim.Save()));
            foreach(var side in new[]{g,copy})
            {
                side.Next();
                side.Need(side.R("commissions")==1 && side.S.Guild==null &&
                    !side.Sim.NationalBulletins(false).Any(x=>x.Title=="Architectural commission"),"Acceptance or alert removal failed.");
                Prepare(side);side.Act("bid2");side.Next(days-1);
                side.Need(side.R("days")==1 && side.Sim.NationalBulletins(false).Any(x=>x.Title=="Architectural commission" && x.Deadline==side.Sim.Day),"Final intervention day missing.");
                side.Next();side.Warning();side.Act("revise");side.Warning(false);
                side.Next();Prepare(side);side.S.Census.Unhoused=1;
                side.Need(Pick(side)!="bid1","Repeated an advance bid after a failed delivery.");
                Add(side,B.House,17,.5f);
                side.Need(Pick(side)=="bid1","Failed plan blocked an actual building job.");
            }
            g.Need(g.Sim.Save()==copy.Sim.Save(),"Accession replay changed the result.");
            Console.WriteLine($"Architects · age {age} · {days} days, completion, handover, expiry and recovery.");
        }

        var roads=Start();int town=roads.R("town");
        var a=Add(roads,B.Road,5,.5f);var b=Add(roads,B.Road,7,.5f);
        roads.S.Census.Unhoused=0;
        Pair(roads,"bid2");
        a.Progress=1;roads.Sim.NoteGuildWork(a);roads.Sim.NoteGuildWork(a);
        var wrong=Add(roads,B.Road,9,.7f);wrong.Settlement=town+12345;wrong.Progress=1;roads.Sim.NoteGuildWork(wrong);
        roads.Need(roads.Sim.InspectGuild(0)!.Delivered==1,"Duplicate or foreign delivery accepted.");
        roads.Sim.State.Buildings.Remove(wrong.Id);
        var damaged=new RuralTrial(Load(rules,roads.Sim.Save()));
        damaged.Sim.State.Buildings[a.Id].Health=0;
        Add(damaged,B.Road,11);damaged.Next();
        damaged.Need(damaged.R("commissions")==0,"Destroyed road received credit.");
        Add(damaged,B.Road,13);damaged.Next();
        damaged.Need(damaged.R("commissions")==1,"Replacement road failed.");
        b.Progress=1;roads.Sim.NoteGuildWork(b);roads.Next();
        roads.Need(roads.R("commissions")==1,"Two distinct segments were rejected.");

        var office=Start();var school=Add(office,B.School,9,.9f);
        office.S.Census.Unhoused=0;Pair(office,"bid3");office.Next();
        office.S.Census.Unhoused=1;int remaining=office.R("days"),trust=office.S.Trust;
        office.Act("amend");office.Need(office.R("days")==remaining && office.S.Trust==trust-3,"Amendment renewed the clock or avoided its cost.");
        school.Progress=1;office.Sim.NoteGuildWork(school);office.Next();
        office.Need(office.R("commissions")==0,"Original civic work counted for a housing petition.");
        Add(office,B.House,13);office.Next();office.Need(office.R("commissions")==1,"Amended brief did not settle.");
        var occupied=Start();occupied.Act("bid1");Add(occupied,B.House,9);
        occupied.Sim.State.Settlements[occupied.R("town")].OccupyingNation=1;occupied.Next();
        occupied.Need(occupied.R("commissions")==0 && occupied.S.Guild==null,"Occupied jury awarded the commission.");

        // A ruler protecting payroll can qualify by spending five daily
        // decisions with a local volunteer. Approval alone is not an award.
        var frugal=new RuralTrial(RuralStart(rules,191,age:1));
        frugal.First("site-");frugal.Next();
        frugal.S.Reserve=500;
        double purse=frugal.N.Treasury;
        int threshold=frugal.R("threshold");
        for(int score=0;score<threshold;score++)
        {
            Pair(frugal,"walk");
            frugal.Need(frugal.R("jury")==score+1 && frugal.R("commissions")==0 && frugal.N.Treasury==purse,
                "A voluntary visit charged money or awarded unearned work.");
            frugal.Next();
        }
        frugal.Need(Pick(frugal)!="walk" && frugal.R("walks")==threshold &&
            frugal.Sim.SeatOptions(0).Choices.Single(c=>c.Id=="walk").Problem!=null,
            "Survey remained available after qualification.");

        var patient=new RuralTrial(RuralStart(rules,191,age:1));
        patient.First("site-");patient.Next();
        patient.Need(Pick(patient)=="walk","Paid for drawings without a job in progress.");
        Add(patient,B.Marketplace,15,.5f);
        patient.Need(Pick(patient)=="blueprint","Ignored a real civic opportunity.");

        var transfer=Start();
        var eastBank=transfer.Sim.AddSettlement(0,transfer.N.Capital+new Point(45,0),0,"East Bank");
        var tender=transfer.Sim.AddBuilding(0,B.House,eastBank.Center,.4f);
        tender.Settlement=eastBank.Id;
        transfer.Need(Pick(transfer)=="site-"+eastBank.Id,"Delegate ignored a new district with real work.");
        transfer.Act("bid1");transfer.Next();
        transfer.Need(Pick(transfer)!="site-"+eastBank.Id && transfer.R("town")!=eastBank.Id,
            "An active contract was abandoned for a different district.");

        var original=Start();original.Act("bid1");original.S.Guild=null;
        // Use exactly the old save representation and its original baseline.
        original.S.Set("base",original.Sim.ReviewSites(0).Count(x=>x.Nation==0&&x.Kind==B.House&&x.Complete));
        var legacy=new RuralTrial(Load(rules,original.Sim.Save()));
        legacy.Need(legacy.Sim.InspectGuild(0)!.Legacy,"Old save lost its counting rule.");
        Add(legacy,B.House,10);legacy.Next();legacy.Need(legacy.R("commissions")==1,"Old baseline never completed.");
        var invalid=Start();invalid.Act("bid2");
        foreach(var bad in new[]{new GuildWorks(-1),new GuildWorks(0,5),new GuildWorks(7,7)})
        {
            invalid.S.Guild=bad;bool refused=false;
            try{Load(rules,invalid.Sim.Save());}catch(InvalidDataException){refused=true;}
            invalid.Need(refused,"Invalid delivery IDs accepted.");
        }
        Console.WriteLine("Architects · paid tenders, distinct roads, competition, destroyed sites, emergency amendments, legacy and invalid saves.");
    }
}
