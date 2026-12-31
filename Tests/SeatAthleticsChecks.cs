namespace Sovereign.Core;

internal static class SeatAthleticsChecks
{
    public static void Run(Balance rules)=>Simulation.CheckAthleticsClubs(rules);
}

public sealed partial class Simulation
{
    internal static void CheckAthleticsClubs(Balance rules)
    {
        foreach(int id in new[]{361,362,364,365,366,367,368,369,370})
            RuralReplay(rules,id,"trials",g=>
            {
                int slots=SeatAthleticsRules.Places(id);
                var roster=Enumerable.Range(0,slots).Select(i=>g.R("athlete"+i)).ToArray();
                g.Need(roster.Distinct().Count()==slots&&roster.Min()>0,"Duplicate or empty team.");
                void Play(string action,int rest=1){g.Next(rest);g.Act(action);}
                switch(id)
                {
                    case 361:
                        Play("scrum");g.Need(g.R("power0")>0&&g.R("power3")==0,"Pack drill changed backline.");
                        Play("overlap");g.Need(g.R("speed3")>0,"Backline not trained.");
                        for(int j=0;j<5;j++){Play("scrum",2);Play("overlap",2);}
                        Play("drive",4);g.Need(g.R("tries")==1&&g.R("close")==1,"Prepared pack could not score.");break;
                    case 362:
                        Play("promo");Play("promo");Play("card");
                        int champion=g.R("champion");
                        g.Need(roster.Contains(champion)&&g.R("reigns")==1&&g.R("cards")==1,"No title lineage.");
                        Play("promo");Play("show");g.Need(g.R("cards")==2&&(g.R("defences")==1||g.R("former")==champion),"Lost title history.");break;
                    case 364:
                        for(int i=0;i<4;i++){Play("belay");Play("feet");}
                        Play("qualify",3);g.Need(g.R("qualified")==1,"No qualification.");
                        g.Next(5);g.Warning();g.Act("rest");g.Warning(false);
                        Play("qualify");Play("slab",3);g.Need(g.R("finals")==1&&g.R("qualified")==0,"Final entry not consumed.");break;
                    case 365:
                        Play("clinic");
                        for(int i=0;i<3;i++){Play("train"+i);Play("meet"+i);}
                        g.Need(g.R("best0")>0&&g.R("best1")>0&&g.R("best2")>0&&g.R("starts2")==1,"No separate event results.");break;
                    case 366:
                        g.Next();g.Need(g.Sim.DecideSeat(0,"relay")!=null,"Swimming without a pool.");
                        float stone=g.N.Amount(Resource.Stone);g.Act("lanes");
                        g.Need(g.N.Amount(Resource.Stone)==stone-4,"Lanes built without materials.");
                        Play("legs");Play("legs");Play("baton");Play("baton");Play("relay");
                        g.Need(g.R("best")>0&&g.R("starts3")==1&&g.R("exchanges")==6,"Incomplete medley.");break;
                    case 367:
                        Play("enter1");g.Next(2);g.Warning();g.Act("rest");g.Warning(false);
                        for(int i=0;i<5;i++)Play("coach",3);
                        Play("enter1",3);Play("play");Play("play",2);Play("play",2);
                        g.Need(g.R("titles")==1&&g.R("ranking")==18&&g.R("round")==0,"Incomplete professional draw.");break;
                    case 368:
                        Play("pairs");Play("pairs");Play("swap");g.Need(g.R("sync")==4&&g.R("front")==1,"No role change.");
                        Play("single0");g.Need(g.R("starts1")==0,"Partner played a singles event.");
                        Play("double");g.Need(g.R("starts0")==2&&g.R("starts1")==1,"Doubles did not use both players.");break;
                    case 369:
                        Play("receive");Play("rotate");g.Need(g.R("rotation")==1&&g.R("chemistry")==2,"Early rotation did not cost chemistry.");
                        Play("quick");Play("cover");g.Need(g.R("rotation")==3&&g.R("starts2")==2,"Set rotation failed.");break;
                    case 370:
                        Play("spin");Play("return");g.Next(3);
                        int counter=(g.Sim.Day+g.R("rubbers")+1)%3;g.Act("style"+counter);
                        g.Need(g.R("starts0")==1&&g.R("technique0")>0&&g.R("speed0")>0,"No technical match record.");break;
                }
                string session=g.S.Number switch{361=>"restart",362=>"contender",364=>"reset-wall",365=>"relay-camp",366=>"lifeguard",
                    367=>"wildcard",368=>"rally",369=>"call",_=>"return-board"};
                Play(session);
                g.Need(g.R("debrief")>0 && g.R("debrief")==g.R("wins")+g.R("losses"),"Missing post-match session.");
                g.Next();g.Need(g.Sim.DecideSeat(0,session)!=null,"Repeated a session from one match.");
                var athlete=g.Sim.State.Citizens[roster[0]];var order=athlete.WorkOrder;
                athlete.Happiness=12;g.Next();g.Warning();
                g.Need(g.R("athlete0")==0&&athlete.WorkOrder==order,"Unwilling competitor retained or career overrode orders.");
                g.Act("rest");if(g.R("pressure")>=6)Play("rest");g.Warning(false);
                athlete.Happiness=70;Play("trials");
                g.Need(g.R("athlete0")>0&&g.R("starts0")==0,"Replacement inherited career stats.");
            });
        foreach(int age in new[]{1,5,9,11,14})
        {
            var g=new RuralTrial(RuralStart(rules,370,age:age));g.Act("trials");g.Next();g.Act("spin");
            g.Need(g.R("technique0")==7+g.Sim.MandateEra(g.N)/2,"Training tier not applied.");
        }
        var s=RuralStart(rules,369).State.Nations[0].Seat;s.Set("athlete0",2);s.Set("athlete1",2);
        bool rejected=false;try{SeatAthleticsRules.Validate(s);}catch(InvalidDataException){rejected=true;}
        if(!rejected)throw new InvalidOperationException("Duplicate athlete accepted.");
        Console.WriteLine("Athletics 361–362 and 364–370 · named squads, discipline training, rivalries, fixtures, withdrawals, recovery, reload and Ages.");
    }
}
