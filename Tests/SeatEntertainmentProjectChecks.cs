namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Continue the actual accepted performance, building or diplomatic pact
    // from each institution scenario, then cross real day boundaries.
    private static void CheckEntertainmentProject(Balance rules,Simulation game)
    {
        var t=new CulturalTrial(rules);var g=new RuralTrial(game);
        if(g.S.Acted>=game.Day)g.Next();
        static Citizen Person(RuralTrial item,string key)=>CulturalTrial.Person(item,key);
        switch(g.S.Number)
        {
            case 413:
                t.Replay(g,"tour",a=>a.Need(a.S.Relations[(int)PoliticalInterest.Property]>0,"Missing architectural recognition."),
                    fail:a=>{a.Sim.State.Buildings[a.R("artistB")].Health=1;a.Next();});
                break;
            case 414:
                float fatigue=Person(g,"artistA").Fatigue;
                t.Replay(g,"study",a=>a.Need(Person(a,"artistA").Fatigue==Math.Min(100,fatigue+6) && a.R("statues")==2,"Carving study."));
                break;
            case 415:
                CheckRest(g);
                foreach(int age in new[]{1,5,8,11,14})
                {
                    var ageCase=t.Start(415,age);
                    CulturalTrial.Play(ageCase,"season","piece-0","melody","pulse");ageCase.Next(2);CheckRest(ageCase);
                }
                break;
            case 416:
                game.Record(HistoricalEventKind.Fiscal,0,0,"Budget",g.N.Capital,"Review");
                CulturalTrial.Play(g,"headline-"+game.State.History.Count,"sharp");
                t.Replay(g,"reply",a=>a.Need(a.R("pressure")<=1 && a.R("shows")==3,"Reply did not lower tension."));
                break;
            case 417:
                float thanks=Person(g,"artistA").Wealth;
                t.Replay(g,"hostfee",a=>a.Need(Person(a,"artistA").Wealth==thanks+2 && a.R("festivals")==1,"Host payment."));
                break;
            case 418:
                float prior=Person(g,"artistA").Wealth;
                t.Replay(g,"residual",a=>a.Need(Person(a,"artistA").Wealth==prior+2 && a.R("roles")==1,"Role paid twice."),
                    fail:a=>{Person(a,"artistA").Health=20;a.Next();a.Need(Person(a,"artistA").Wealth==prior,"Paid after withdrawal.");});
                break;
            case 419:
                t.Replay(g,"openhouse",a=>a.Need(a.S.Relations[(int)PoliticalInterest.Regional]>0 && a.R("conserved")==1,"Heritage open day."),
                    fail:a=>{a.Sim.State.Buildings[a.R("site")].Design!.Protected=false;a.Next();});
                break;
            case 420:
                float before=Person(g,"artistA").Happiness;
                t.Replay(g,"seal",a=>a.Need(Person(a,"artistA").Happiness==Math.Min(100,before+3) && a.R("murals")==1,"Signer morale."));
                break;
            case 421:
                int lift=g.R("lift");
                t.Replay(g,"renew",a=>a.Need(a.R("lift")==lift && a.R("campaigns")==1,"Trade renewal."),
                    before:a=>a.N.Production[(int)Resource.Wood]=4,
                    fail:a=>{a.N.Production[(int)Resource.Wood]=0;a.Next();a.Need(a.R("lift")==0,"Failed claim retained trade.");});
                break;
            case 422:
                t.Replay(g,"puppets",a=>a.Need(a.S.Relations[(int)PoliticalInterest.Regional]>0 && a.R("visits")==1,"Pupil handover."));
                break;
            case 423:
                var revenue=Enumerable.Range(0,3).Select(i=>Person(g,"writer"+i).Wealth).ToArray();
                t.Replay(g,"rights",a=>a.Need(Enumerable.Range(0,3).All(i=>Person(a,"writer"+i).Wealth==revenue[i]+1),"Writer fees."),
                    fail:a=>{Person(a,"writer2").Health=20;a.Next();});
                break;
            case 424:
                if(g.R("wear")==0)g.Next();
                int queue=g.R("queue"),served=g.R("visitors");double till=g.N.Treasury;
                t.Replay(g,"drain",a=>a.Need(a.R("queue")==queue-(a.R("visitors")-served) && a.R("wear")==0 &&
                    a.N.Treasury==till-1+(a.R("visitors")-served),"Maintenance admitted fresh visitors or charged twice."));
                break;
            case 425:
                float royalty=Person(g,"artistA").Wealth;double foreign=game.State.Nations[1].Treasury;
                t.Replay(g,"royalty",a=>a.Need(Person(a,"artistA").Wealth==royalty+2 && a.Sim.State.Nations[1].Treasury==foreign &&
                    a.R("exports")==1,"Double licensing or unapproved foreign charge."),fail:a=>{Person(a,"artistA").Health=20;a.Next();});
                break;
        }
        void CheckRest(RuralTrial trial)
        {
            float old=Person(trial,"rhythm").Fatigue;
            t.Replay(trial,"rest",a=>a.Need(Person(a,"rhythm").Fatigue==Math.Max(0,old-12) && a.R("concerts")==1,"Orchestra rest."));
        }
    }
}
