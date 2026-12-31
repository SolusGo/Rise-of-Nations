namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static void CheckVassalSuccession(Balance rules)
    {
        static Citizen At(RuralTrial g,string label)=>g.Sim.State.Citizens[g.R(label)];
        static Settlement Land(RuralTrial g)=>g.Sim.State.Settlements[g.R("land0")];
        static Citizen Recruit(RuralTrial g)=>g.Sim.TrialRanks(0,1,g.N.Capital+new Point(0,8),UnitKind.Infantry,1)[0];
        foreach(int age in new[]{0,1,5,9,11,14,16})
        {
            var g=new RuralTrial(RuralStart(rules,121,age:age));
            g.First("grant-");
            int land=g.R("land0");
            var holder=At(g,"lord0");holder.Wealth=9;
            var heir=g.Sim.AddCitizen(0,g.N.Capital,29,holder);
            g.Sim.AddCitizen(0,g.N.Capital,21,holder);
            var soldier=Recruit(g);
            soldier.Wealth=0;
            g.Next();g.Act("retinue-"+land);
            g.Need(soldier.Wealth==0&&g.Sim.NationalBulletins(false).Any(a=>a.Title.StartsWith("Muster ·")&&a.Urgent),
                "Muster alert missing or advance paid.");
            var before=new RuralTrial(Load(rules,g.Sim.Save()));
            before.Sim.State.Citizens[soldier.Id].UnpaidServiceDays=2;
            before.Next(2);
            before.Need(before.R("levies")==0 && before.R("arrearsF0")==1 && At(before,"lord0").Wealth==9,
                "Unpaid soldier counted.");
            before.Act("amends-"+land);before.Need(At(before,"lord0").Wealth==7 && before.R("default")==0,"Incorrect redress.");
            g.Next(2);
            g.Need(g.R("met0")==1 && g.R("retained")==1 && holder.Wealth==8 && soldier.Wealth==1,"Retainer not paid on attendance.");
            holder.Health=0;g.Next();
            g.Need(g.R("lord0")==heir.Id && g.R("start0")==1 && g.R("homage0")==g.Sim.Day+3+g.Sim.MandateEra(g.N),
                "Inheritance reset the calendar or skipped the eldest adult.");
            var delayed=new RuralTrial(Load(rules,g.Sim.Save()));
            delayed.Next(delayed.R("homage0")-delayed.Sim.Day);
            delayed.Need(delayed.R("lord0")==0 && delayed.R("default")>=3,"Lapsed oath retained land.");
            var paired=new RuralTrial(Load(rules,g.Sim.Save()));
            foreach(var test in new[]{g,paired})
            {
                test.Need(test.Sim.NationalBulletins(false).Any(x=>x.Group==BulletinGroup.Petition && x.Deadline==test.R("homage0")-1),
                    "Oath did not advertise its last playable date.");
                test.Sim.SetDecisionControl(0,DecisionControl.Delegated);
                test.Sim.RunDelegation(test.N,test.Sim.SeatOptions(0));
                test.Need(test.R("homage0")==0 && test.R("ratifications")==1,"Delegated oath failed.");
                test.N.Leader=test.N.Leader! with {Sequence=test.N.Leader.Sequence+1};
                test.Next();test.Need(test.R("homage0")>0,"A new liege inherited sworn allegiance.");
                test.Act("homage-"+land);test.Next();
                test.Need(test.R("met0")==2 && test.R("ratifications")==2,"Original muster missed on accession.");
                test.Act("release-"+land);
                test.Need(!test.Sim.VassalRoll(0).Any() && test.R("met0")==0,"Recall retained the obligation.");
                test.Next();test.First("grant-");Land(test).OccupyingNation=1;test.Next();
                test.Need(test.R("land0")==0 && test.R("lord0")==0,"Occupied territory stayed on roll.");
            }
            g.Need(g.S.Accounts.SequenceEqual(paired.S.Accounts)&&g.S.Log.SequenceEqual(paired.S.Log)&&g.N.Treasury==paired.N.Treasury,"Restored fief diverged.");
        }
        RuralTrial Court()
        {
            var realm=new RuralTrial(RuralStart(rules,121));
            var outpost=realm.Build(BuildingKind.House,6,5);
            var town=realm.Sim.AddSettlement(0,outpost.Position,outpost.Id,"West court");outpost.Settlement=town.Id;
            realm.First("grant-");return realm;
        }
        var empire=Court();empire.Next(3);empire.First("grant-");
        Recruit(empire);empire.Next(3);
        empire.Need(empire.R("levies")==1,"Two provinces presented the same soldier.");
        var priority=Court();priority.Next(3);priority.First("grant-");
        var promised=Recruit(priority);promised.Wealth=0;
        var patron=At(priority,"lord1");patron.Wealth=6;
        priority.Next();priority.Act("retinue-"+priority.R("land1"));priority.Next(2);
        priority.Need(priority.R("met0")==0 && priority.R("met1")==1 && priority.R("retained")==1 &&
            promised.Wealth==1 && patron.Wealth==5,"A local muster took another fief's promised soldier.");
        foreach(bool replacement in new[]{false,true})
        {
            var realm=Court();var student=Recruit(realm);student.Wealth=0;
            var grantor=At(realm,"lord0");grantor.Wealth=3;
            realm.Next();realm.Act("retinue-"+realm.R("land0"));grantor.Wealth=1;
            if(replacement)Recruit(realm);
            realm.Next(2);
            realm.Need(realm.R("met0")== (replacement?1:0)&&realm.R("retained")==0&&realm.R("retainer0")==0&&
                grantor.Wealth==1&&student.Wealth==0&&student.Experience==0,"Unfunded pledge bypassed payment or blocked the substitute.");
        }
        var offices=Court();var man=Recruit(offices);man.ServiceDays=300;
        At(offices,"lord0").Wealth=6;offices.Next();offices.Act("retinue-"+offices.R("land0"));offices.Next();offices.First("grant-");
        offices.Need(offices.R("lord1")!=man.Id&&offices.R("retainer0")==man.Id,"A pledged retainer received the second title.");
        var ranks=Court();ranks.Next(3);ranks.First("grant-");
        foreach(var person in new[]{At(ranks,"lord0"),At(ranks,"lord1"),ranks.Sim.State.Citizens[ranks.N.Leader!.Citizen]})
        {person.Unit=UnitKind.Infantry;person.Position=ranks.N.Capital;person.Wealth=9;}
        ranks.Sim.RefreshPeople();ranks.Next();
        ranks.Need(ranks.Sim.DecideSeat(0,"retinue-"+ranks.R("land0"))!=null,"Another titleholder was pledged.");
        ranks.Next(2);ranks.Need(ranks.R("levies")==0,"The ruler or a territorial lord answered a local levy.");
        var cap=new RuralTrial(RuralStart(rules,134));
        var house=cap.Build(BuildingKind.House,6,5);house.Settlement=cap.Sim.AddSettlement(0,house.Position,house.Id,"East court").Id;
        Recruit(cap);Recruit(cap);cap.Act("convoy");cap.Next();cap.Act("front1");cap.S.Set("supply",1);cap.Next();
        cap.Need(cap.R("districts")==1 && cap.R("joint")==0,"One supply share supported multiple provinces.");
        cap.S.Set("supply",2);cap.Next();
        cap.Need(cap.R("districts")==2 && cap.R("joint")==1,"Distinct soldiers did not qualify for a joint exercise.");
        Console.WriteLine("Vassal succession, loss, arrears, retained soldiers, occupied land, alerts, supply limits, seven starts and replay passed.");
    }
}
