namespace Sovereign.Core;

internal static class SeatLegacyChecks
{
    public static void Run(Balance rules){Simulation.CheckRoyalVictoryTracks(rules);Simulation.CheckCharterAwards(rules);}
}

public sealed partial class Simulation
{
    internal static void CheckRoyalVictoryTracks(Balance rules)
    {
        RuralTrial Start(Government type,bool enabled=true,bool computer=false)
        {
            var profiles=rules.Nations.CampaignProfiles(3,42);
            profiles[0]=profiles[0] with {Government=type,Traits=[]};
            var game=New(rules,42,profiles,new WorldSettings(Victory:VictoryMode.Endurance,EnduranceDay:120,RoyalLegacy:enabled));
            var g=new RuralTrial(game);
            g.N.Computer=computer;g.N.SetTreasury(500);g.S.Trust=75;g.S.Legitimacy=80;g.N.Ministry.Approval=70;
            var founder=game.State.Citizens[g.N.Leader!.Citizen];
            var relatives=game.Trials(g.N).Where(c=>c.Id!=founder.Id).ToArray();
            g.Need(relatives.Length>=3,"The fixture needs a family and an unrelated adult.");
            foreach(var person in game.Trials(g.N))
            {
                person.Parent=0;person.Household=person.Id;person.Hunger=0;person.Happiness=80;person.Age=30;
            }
            founder.Age=61;relatives[0].Parent=founder.Id;relatives[0].Age=41;
            relatives[1].Parent=relatives[0].Id;relatives[1].Age=20;
            return g;
        }
        static void DayReview(RuralTrial g,int count=1)
        {
            for(int i=0;i<count;i++)
            {
                g.Next();g.Sim.LegacyDay(g.N);g.Validate();
                int? days=g.S.Legacy?.Days;
                g.Sim.LegacyDay(g.N);
                g.Need(g.S.Legacy?.Days==days,"Two reviews credited one day twice.");
            }
        }
        static void Act(RuralTrial g,params string[] actions)
        {
            foreach(var action in actions){g.Act(action);DayReview(g);}
        }
        static void Succession(RuralTrial g)
        {
            var outgoing=g.N.Leader!;
            if(g.S.Number==2)
            {
                // The inherited Elective Kingdom profile uses parliament.
                // Prior sovereigns withdraw from the next slate so a third
                // household is available to this fixed-duration scenario.
                var retired=g.N.Ministry.History.Select(h=>g.Sim.State.Citizens[h.Citizen]).ToArray();
                foreach(var person in retired)person.Health=0;
                g.Need(g.Sim.RetireLeader(0)==null&&g.N.Leader!.Citizen!=outgoing.Citizen&&
                    retired.All(c=>c.Id!=g.N.Leader!.Citizen),"Electors did not return a new sovereign.");
                foreach(var person in retired)person.Health=100;
            }
            else
            {
                var expected=g.Sim.PresumptiveHeir(0);
                g.Need(expected?.Parent==outgoing.Citizen,"No direct heir in the family.");
                g.Need(g.Sim.RetireLeader(0)==null&&g.N.Leader?.Citizen==expected?.Id,"No orderly transfer.");
            }
            DayReview(g);
            if(g.S.Number==1)Act(g,"funeral");
        }
        static SeatLegacy Ledger(RuralTrial g)=>g.S.Legacy??throw new InvalidOperationException("Missing victory register.");
        static void CheckVictory(RuralTrial g)
        {
            var result=g.Sim.LegacyProgress(0);
            var ledger=Ledger(g);
            g.Need(result is {Complete:true,Count:3}&&ledger.Victories.Count==1&&ledger.Victories[0].Government==g.S.Number,
                $"Goal not met · {result?.Milestones} · {result?.Obstacle} · {ledger.Days} days, {ledger.Roll.Count} reigns, streak {ledger.Streak}");
            int day=ledger.Victories[0].Day;
            g.Need(result!.Days==ledger.Days&&result.Streak==ledger.Streak&&result.ReignDays==ledger.ReignDays&&
                ledger.Victories[0].Qualified==ledger.Days,"The award did not retain its actual qualifying days.");
            DayReview(g,3);
            g.Need(ledger.Victories.Count==1&&ledger.Victories[0].Day==day&&g.Sim.State.History.Count(e=>e.Nation==0&&
                e.Kind==HistoricalEventKind.Honour&&e.Cause.StartsWith("Government victory",StringComparison.Ordinal))==1,
                "Victory notification repeated or was never archived.");
            g.Need(g.Sim.State.VictoryOutcome==null&&g.Sim.State.World.Victory==VictoryMode.Endurance&&day<g.Sim.Day,
                "The optional objective interfered with regular victory or continued play.");
        }
        var off=Start(Government.Monarchy,false);
        DayReview(off,12);off.Need(off.S.Legacy==null&&off.Sim.LegacyProgress(0)==null,"Disabled tracks wrote a ledger.");
        var restoredOff=new RuralTrial(Load(rules,off.Sim.Save()));
        restoredOff.Need(!restoredOff.Sim.State.World.RoyalLegacy&&restoredOff.S.Legacy==null,"An older or disabled campaign opted itself in.");

        var crown=Start(Government.Monarchy);
        crown.First("wed");DayReview(crown);Act(crown,"grant","grant");DayReview(crown,9);
        crown.Need(Ledger(crown).Roll.Count==1&&Ledger(crown).United,"Founding marriage or recognised reign absent.");
        Succession(crown);DayReview(crown,11);
        crown.Need(Ledger(crown).Roll.Count==2&&Ledger(crown).Victories.Count==0,"Victory before the third generation.");
        var copy=new RuralTrial(Load(rules,crown.Sim.Save()));
        foreach(var g in new[]{crown,copy})
        {
            Succession(g);DayReview(g,7);
            g.Need(Ledger(g).Roll.Count==3&&Ledger(g).Victories.Count==0,"Victory before the minimum duration.");
            g.S.Trust=35;DayReview(g);
            g.Need(Ledger(g).Streak==0&&g.Sim.LegacyProgress(0)?.Obstacle!=null,"Low trust did not interrupt the final streak.");
            g.Need(Ledger(g).Transfers.Count==2&&Ledger(g).Interrupted==g.Sim.Day&&Ledger(g).Missed>0&&
                g.Sim.LegacyDiagnostic(0).Contains("trust"),"The interruption or succession report was lost.");
            g.S.Trust=65;DayReview(g,9);g.Need(Ledger(g).Victories.Count==0,"Short final streak was accepted.");
            DayReview(g);CheckVictory(g);
        }
        crown.Need(Ledger(crown).Victories[0].Day==Ledger(copy).Victories[0].Day&&crown.S.Log.SequenceEqual(copy.S.Log)&&
            Ledger(crown).Roll.SequenceEqual(Ledger(copy).Roll),"A restored dynasty ended differently.");
        var laureate=new RuralTrial(Load(rules,crown.Sim.Save()));
        laureate.Need(laureate.Sim.AdoptCharter(0,Government.ElectiveKingdom)==null,"Could not change the victorious charter.");
        laureate.Need(Ledger(laureate).Days==0&&Ledger(laureate).Roll.Count==0&&Ledger(laureate).Victories.Single().Government==1,
            "A charter change kept unfinished progress or discarded a victory.");
        var broken=Start(Government.Monarchy);Act(broken,"grant");DayReview(broken,8);
        foreach(var person in broken.Sim.Trials(broken.N))person.Parent=0;
        broken.Need(broken.Sim.RetireLeader(0)==null,"Unable to break the line.");DayReview(broken);
        broken.Need(Ledger(broken).Roll.Count==0&&Ledger(broken).Days==0,"A collateral accession inherited the old dynasty's progress.");
        broken.Need(Ledger(broken).Transfers.Single().Outcome.Contains("not a recorded descendant"),
            "The collateral accession did not explain the lost progress.");

        var regency=Start(Government.Monarchy);
        Act(regency,"grant");DayReview(regency,8);
        int prior=Ledger(regency).Days;int incumbent=regency.N.Leader!.Citizen;
        var child=regency.Sim.PresumptiveHeir(0)!;
        child.Age=14;child.MaturesOn=regency.Sim.Day+24;
        regency.Need(regency.Sim.DesignateSuccessor(0,child.Id)==null&&regency.Sim.RetireLeader(0)==null,"Could not establish a regency.");
        DayReview(regency,11);
        regency.Need(regency.N.Ministry.RegentFor==child.Id&&Ledger(regency).Holder==incumbent&&
            Ledger(regency).Days==prior&&Ledger(regency).Streak==0&&Ledger(regency).Roll.Count==1,"The regent took credit for the heir's throne.");
        child.Age=16;child.MaturesOn=0;regency.Sim.ReviewLeadership();DayReview(regency);
        regency.Need(regency.N.Leader!.Citizen==child.Id&&Ledger(regency).Holder==child.Id&&Ledger(regency).Roll.Count==1,
            "The heir lost the certified line while growing up.");

        foreach(bool computer in new[]{false,true})
        {
            var electors=Start(Government.ElectiveKingdom,computer:computer);
            for(int reign=0;reign<3;reign++)
            {
                if(reign!=0)Succession(electors);
                Act(electors,"promise","honour","promise","honour","diet");
                if(reign<2)Act(electors,"promise","honour","promise","honour","diet");
                DayReview(electors,5);
            }
            CheckVictory(electors);
            electors.Need(electors.R("mandates")==5,"The registered mandate count was fabricated.");
        }
        var repeated=Start(Government.ElectiveKingdom);
        for(int i=0;i<6;i++)Act(repeated,"promise","honour","promise","honour","diet");
        DayReview(repeated,12);
        repeated.Need(Ledger(repeated).Roll.Count==1&&Ledger(repeated).Victories.Count==0,"One sovereign farmed a multigenerational victory.");
        repeated.Need(repeated.Sim.AdoptCharter(0,Government.ImperialDynasty)==null&&Ledger(repeated).Days==0,"Unfinished mandate carried across a charter.");

        // Let normal institutional priorities make every economic decision.
        // Isolate the two leadership transfers from mortality and combat.
        var automatic=Start(Government.ElectiveKingdom,computer:true);
        for(int review=0;review<48;review++)
        {
            if(review is 14 or 28)Succession(automatic);
            automatic.Next();
            automatic.Sim.RunDelegation(automatic.N,automatic.Sim.SeatOptions(0));
            automatic.Sim.LegacyDay(automatic.N);automatic.Validate();
        }
        CheckVictory(automatic);
        automatic.Need(automatic.R("mandates")==5&&automatic.R("due")==0,
            "Delegation kept funding elections after meeting the objective.");

        var deposit=Start(Government.ImperialDynasty);
        deposit.Sim.Record(HistoricalEventKind.Monument,0,987,"Milestone",deposit.N.Capital,"Completed at court.");
        DayReview(deposit);
        deposit.Need(deposit.R("workRuler")==deposit.N.Leader!.Citizen,"The archivist failed to retain a completed work.");
        for(int i=0;i<100;i++)
            deposit.Sim.Record(HistoricalEventKind.Community,0,i,"Later news",deposit.N.Capital,"Proceedings.");
        var depositCopy=new RuralTrial(Load(rules,deposit.Sim.Save()));
        foreach(var g in new[]{deposit,depositCopy})
        {
            g.Need(g.Sim.ImperialWork(g.N)==null,"The archival fixture did not displace the original entry.");
            Act(g,"annals");g.Need(g.R("evidence")==1,"A work deposited before the news window expired was lost.");
            Succession(g);Act(g,"annals");
            g.Need(g.R("evidence")==1&&!LegacyProof(g.N),"A successor recycled the previous ruler's archived evidence.");
        }

        deposit.S.Set("workKind",(int)HistoricalEventKind.Honour);
        bool badDeposit=false;
        try{deposit.Validate();}catch(InvalidDataException){badDeposit=true;}
        deposit.Need(badDeposit,"An honour was accepted as an imperial work.");
        var records=Start(Government.ImperialDynasty);
        for(int i=0;i<3;i++)
        {
            if(i!=0)Succession(records);
            if(i==1)
            {
                records.Sim.State.History.RemoveAll(e=>e.Nation==0&&e.Day>=records.N.Leader!.SinceDay&&e.Kind is
                    HistoricalEventKind.StructureCompleted or HistoricalEventKind.Technology or HistoricalEventKind.Monument or HistoricalEventKind.SettlementFounded);
                Act(records,"annals");
                records.Need(records.Sim.LegacyProgress(0)?.Certified==false,"Accession without evidence was certified.");
            }
            records.Sim.Record(HistoricalEventKind.Monument,0,100+i,"Royal monument "+i,records.N.Capital,"Dedicated by the ruling house.");
            Act(records,i==1?"annotate":"annals");
            records.Need(records.Sim.DecideSeat(0,"annotate")!=null,"A reign submitted the same evidence twice.");
            DayReview(records,12);
        }
        CheckVictory(records);
        var invalid=Ledger(records);
        invalid.Roll.Add(invalid.Roll[0]);bool blocked=false;
        try{records.Validate();}catch(InvalidDataException){blocked=true;}
        records.Need(blocked,"An overfull or duplicate register was accepted.");

        Console.WriteLine("Royal legacies · three courts, multi-reign victories, AI equality, interruptions, charter changes, replay and continued play passed.");
    }
}
