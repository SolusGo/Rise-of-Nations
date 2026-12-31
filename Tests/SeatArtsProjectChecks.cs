namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static void CheckArtsProjects(Balance rules)
    {
        var t=new CulturalTrial(rules);
        static void Play(RuralTrial g,params string[] ids)=>CulturalTrial.Play(g,ids);
        static Citizen Person(RuralTrial g,string key)=>CulturalTrial.Person(g,key);
        static int RecordSource(RuralTrial g)
        {
            g.Sim.Record(HistoricalEventKind.Monument,0,707,"Site 707",g.N.Capital,"Dedicated");
            return g.Sim.State.History.Count-1;
        }
        var a=t.Start(401);a.N.Stock[(int)Resource.Textiles]=3;Play(a,"region*","design","cut","fit","fit");
        t.Replay(a,"alter",g=>g.Need(g.N.Amount(Resource.Textiles)==0 && g.Sim.Trials(g.N).Count(c=>c.LastClothedDay>0)>=3,"Third fitting."));
        var b=t.Start(402);Play(b,"script","set2");b.Next(3);Play(b,"release");
        t.Replay(b,"matinee",g=>g.Need(Person(g,"crew").Fatigue==6,"Crew screening cost."),
            fail:g=>{Person(g,"crew").Health=20;g.Next();});
        var c=t.Start(403);Play(c,"gallery*");int record=RecordSource(c);Play(c,"acquire"+record,"curate");c.Deadline();
        t.Replay(c,"docent",g=>g.Need(g.S.Relations[(int)PoliticalInterest.Scholarship]>0,"No gallery support."),
            fail:g=>{g.N.MealCoverage=.5f;g.Next();});
        var d=t.Start(404);Play(d,"school1","lesson");d.Next(2);Play(d,"recital");
        float xp=Person(d,"student").Experience;
        t.Replay(d,"duet",g=>g.Need(Person(g,"student").Experience==Math.Min(100,xp+2),"Missing teaching credit."));
        var e=t.Start(405);Play(e,"commission");e.Next(4);Play(e,"stage");
        t.Replay(e,"standin",g=>g.Need(Person(g,"player").Fatigue==8,"No cost for coaching."));
        var f=t.Start(406);Play(f,"salon","patron*");f.Next(4);Play(f,"publish");float old=Person(f,"author").Wealth;
        t.Replay(f,"annotate",g=>g.Need(Person(g,"author").Wealth==old+2 && g.R("books")==1,"Writer grant."));
        var h=t.Start(407);Play(h,"tour");
        var at=Enumerable.Range(0,80).Select(i=>h.N.Capital+Point.Polar(i*2.4f,18+i%10))
            .First(x=>h.Sim.Terrain.Walkable(x)&&h.Sim.Terrain.Slope(x)<.34f&&h.Sim.Navigation.Route(h.N.Capital,x).Count>0);
        var stage=h.Sim.AddBuilding(0,BuildingKind.School,at,1);
        h.Act("visit"+stage.Id);var performer=Person(h,"carrier");
        for(int i=0;i<240&&performer.Moving;i++)h.Sim.Move(performer,h.Sim.Step);
        h.Next();int reputation=h.R("reputation");
        t.Replay(h,"residence",g=>g.Need(g.R("reputation")==reputation+3 && g.R("props")==1,"Residency reputation or props."));
        var j=t.Start(408);Play(j,"score","stage1");j.Next(3);Play(j,"premiere");
        t.Replay(j,"salvage",g=>{
            float timber=g.N.Amount(Resource.Wood);Play(g,"score","stage1");
            g.Need(g.N.Amount(Resource.Wood)==timber-4 && g.R("scenery")==0,"Reused scenery incorrect.");
        });
        var k=t.Start(409);Play(k,"studio");var room=k.Build(BuildingKind.School);Play(k,"space"+room.Id);k.Next(4);Play(k,"movement");
        int relation=k.S.Relations[(int)PoliticalInterest.Labour];
        t.Replay(k,"exchange",g=>g.Need(g.S.Relations[(int)PoliticalInterest.Labour]==relation+2 && g.R("works")==2,"Studio exchange."));
        var m=t.Start(410);Play(m,"region*","rehearse");m.Next(3);Play(m,"dance");
        float mood=Person(m,"dancer0").Happiness;
        t.Replay(m,"danceclass",g=>g.Need(Person(g,"dancer0").Happiness==Math.Min(100,mood+3),"District class."));
        var p=t.Start(411);Play(p,"board");p.Next();Play(p,"step1");p.Next();Play(p,"step2");p.Next();Play(p,"step3");
        t.Replay(p,"credits",g=>g.Need(Person(g,"editor").Fatigue==4 && Person(g,"artist").Fatigue==4 && Person(g,"director").Fatigue==4,"Incomplete credits."));
        foreach(int age in new[]{0,1,5,9,11,14})
        {
            var photo=t.Start(412,age);Play(photo,"album");int frames=photo.R("frames");
            Play(photo,"expose"+RecordSource(photo),"develop");
            t.Replay(photo,"proof",g=>g.Need(g.R("frames")==frames && g.R("plates")==1,"Source verification."),fail:g=>{Person(g,"encoreB").Health=20;g.Next();});
        }
    }
}
