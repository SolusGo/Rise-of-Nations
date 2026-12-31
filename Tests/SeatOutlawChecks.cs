using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

internal static class SeatOutlawChecks
{
    public static void Run(Balance rules)=>Simulation.CheckOutlaws(rules);
}

public sealed partial class Simulation
{
    internal static void CheckOutlaws(Balance rules)
    {
        RuralReplay(rules,466,"camp",g=>{
            g.Next();g.First("district");g.Next();g.Act("compact");g.N.MealCoverage=.5f;g.Deadline();
            g.Warning();g.N.MealCoverage=1;g.Act("renew");g.Warning(false);g.Next();g.Act("compact");g.Deadline();
            g.Need(g.R("pacts")==1&&g.R("quiet")==g.R("term")&&g.R("loyalty")>=60,"Camp compact failed to renew.");
            g.Act("mutual");g.Next();g.N.MealCoverage=.5f;g.Next();
            g.Need(g.R("councils")==0 && g.R("mutual")==0 && g.R("stress")>=3,"Council accepted missing meals.");
        });
        RuralReplay(rules,467,"writ",g=>{
            g.Deadline();g.Warning();g.Act("withdraw");g.Warning(false);g.Next();g.Act("writ");
            var subject=g.Sim.State.Citizens[g.R("subject")];var witness=g.Sim.State.Citizens[g.R("witness")];
            float wealth=witness.Wealth;var original=subject.Position;
            g.Next();g.First("hearing");subject.Position=g.N.Capital+new Point(40,20);g.Next(2);
            g.Need(g.Sim.DecideSeat(0,"return")!=null&&g.R("sightings")==0,"Confirmed an absent witness.");
            subject.Position=original;g.Next(2);
            var registry=witness.Position;witness.Position=subject.Position+new Point(32,0);
            g.Need(g.Sim.DecideSeat(0,"return")!=null,"Paid an absent registrar.");witness.Position=registry;g.Act("return");
            g.Need(witness.Wealth==wealth+2&&g.R("returns")==1&&subject.Position==original,"Witness or registrar mishandled.");
            g.Next();g.Act("appeal");g.Next(2);
            g.Need(g.R("reviews")==1 && g.R("reader")!=subject.Id && g.R("reader")!=witness.Id,"Hearing was not independently reviewed.");
        });
        RuralReplay(rules,468,"articles",g=>{
            g.Next();g.Act("sail");g.Deadline();g.Warning();g.Act("arbitrate");g.Warning(false);
            g.Next();g.Act("sail");g.N.Money.LastTrade=new(){Exports=7};g.Next();
            var a=g.Sim.State.Citizens[g.R("first")];var b=g.Sim.State.Citizens[g.R("second")];
            double treasury=g.N.Treasury;float one=a.Wealth,two=b.Wealth;g.Act("equal");
            g.Need(g.R("shares")==1&&g.R("purse")==0&&g.N.Treasury==treasury-6&&a.Wealth==one+3&&b.Wealth==two+3,
                "Crew distribution did not conserve gold.");
            g.Next();g.Act("sail");g.Next();double old=g.N.Treasury;float personal=g.Sim.Trials(g.N).Sum(x=>x.Wealth);
            g.Act("pool");g.Need(g.R("reliefRounds")==1 && old-g.N.Treasury==4 && g.Sim.Trials(g.N).Sum(x=>x.Wealth)-personal==4,
                "Community shares failed to balance.");
        });
        RuralReplay(rules,469,"licence",g=>{
            var state=g.Sim.State;
            int own=state.NextId++,other=state.NextId++;
            var point=Enumerable.Range(0,40).Select(i=>g.N.Capital+Point.Polar(i*2.35f,18+i%5))
                .First(p=>g.Sim.Terrain.Walkable(p)&&g.Sim.At(p)==null);
            state.Ruins[own]=new RuinedSite(own,0,B.House,point,1,ArchitectureTheme.Imperial,1);
            state.Ruins[other]=new RuinedSite(other,1,B.House,point+new Point(12,0),1,ArchitectureTheme.Imperial,1);
            g.Next();g.Need(g.Sim.DecideSeat(0,"claim"+other)!=null,"Foreign ruins were offered.");
            g.Act("claim"+own);g.Next();g.Act("match");g.Deadline();g.Warning();
            g.Act("release");g.Warning(false);g.Next();g.Act("claim"+own);g.Next();g.Act("match");
            float before=g.N.Amount(Resource.Wood);
            var source=g.Sim.SalvageSource(0,own)!.Value;
            float salvaged=g.Sim.LoadSalvage(g.Sim.Trials(g.N)[0],source,1);g.Next();
            g.Need(g.R("claims")==1&&state.Ruins[own].Salvaged==salvaged&&salvaged>0&&g.N.Amount(Resource.Wood)==before,
                "Certification duplicated or overlooked a physical salvage pickup.");
            g.Act("record");g.Next();g.Need(g.R("publications")==1 && state.Ruins[own].Salvaged==salvaged &&
                g.N.Amount(Resource.Wood)==before-2 && g.Sim.DecideSeat(0,"record")!=null,"Publishing duplicated salvage.");
        });
        RuralReplay(rules,470,"broker",g=>{
            g.Next();g.Act("domestic");g.Deadline();g.Warning();g.Act("restore");g.Warning(false);
            g.Next();g.Act("domestic");g.Next(2);g.Act("settle");
            g.Need(g.R("settlements")==1&&g.R("dispute")==0,"Charter arbitration failed.");
            g.Next();g.Act("reopen");g.Next();g.Need(g.Sim.DecideSeat(0,"domestic")!=null,"Opened overlapping hearing.");
            g.Next();g.Need(g.R("reviewedClaims")==1,"Public review missing.");
        });
        RuralReplay(rules,471,"oath",g=>{
            g.Next();g.Act("seal1");g.Deadline();g.Warning();g.Act("reconcile");g.Warning(false);
            g.Next();g.Act("seal2");g.Next(3);g.Act("submit");
            g.Need(g.R("seals")==2&&g.R("standing")==3&&g.R("tasks")==1,"Guild assignment did not confer standing.");
            g.Next();g.Act("patronage");g.Next();g.Need(g.R("standing")==1 && g.R("introductions")==1 && g.Sim.DecideSeat(0,"patronage")!=null,
                "Newcomer sponsorship reused standing.");
        });
        RuralReplay(rules,472,"summit",g=>{
            g.Deadline();g.Warning();g.Act("mediate");g.Warning(false);g.Next();g.Act("summit");
            g.Next();g.Act("pine");g.Next();g.Need(g.Sim.DecideSeat(0,"sign")!=null,"One-sided agreement ratified.");
            g.Act("river");g.Next();g.Act("sign");g.Need(g.R("truces")==1&&g.R("terms")==2,"Balanced agreement failed.");
            g.Next();g.Act("observe");g.Next();g.Need(g.Sim.DecideSeat(0,"summit")!=null,"Observation interrupted by summit.");
            g.Next(2);g.Need(g.R("lasting")==1,"Mutual observation failed.");
        });
        RuralReplay(rules,473,"permit",g=>{
            g.Next();g.Act("volume3");g.Deadline();g.Warning();g.Act("reset");g.Warning(false);
            g.Next();g.Act("volume3");g.Next(2);g.Act("control");g.Deadline();
            g.Need(g.R("sessions")==1&&g.R("volume")==2&&g.R("strain")<5,"Price intervention did not stabilise trade.");
            g.Act("volume3");g.Next();g.Act("voucher");g.Next();g.Need(g.R("trade")==4 && g.Sim.DecideSeat(0,"voucher")!=null,
                "Voucher did not reduce prospective turnover.");
        });
        RuralReplay(rules,474,"flags",g=>{
            var sim=g.Sim;
            var coast=Enumerable.Range(0,3000).Select(i=>g.N.Capital+Point.Polar(i*2.399963f,22+MathF.Sqrt(i)*3))
                .Where(p=>sim.Terrain.Walkable(p)&&sim.Berth(p)!=null).ToArray();
            var start=coast.First();var origin=sim.Berth(start)!.Value;
            var end=coast.First(p=>p.DistanceTo(start)>50&&sim.Water.Route(origin,sim.Berth(p)!.Value).Count>0);
            var home=sim.AddBuilding(0,B.Dock,start,1);var next=sim.AddBuilding(0,B.Dock,end,1);
            Vessel Crew()
            {
                var sailor=sim.AddCitizen(0,start,27);
                var ship=new Vessel{Id=sim.State.NextId++,Nation=0,Kind=VesselKind.CoastalScout,HomePort=home.Id,
                    Health=80,Position=origin,Crew=[sailor.Id]};
                sailor.Embarked=ship.Id;sim.State.Vessels.Add(ship.Id,ship);return ship;
            }
            void SailCrew(Vessel ship)
            {
                g.Need(sim.Sail(0,ship.Id,sim.Berth(end)!.Value),"Rendezvous unreachable.");
                for(int i=0;i<3600&&ship.Moving;i++)sim.AdvanceVessels(false);
                g.Need(sim.Docked(ship,next.Id)!=null,"Crew failed to reach the second port.");
            }
            var a=Crew();var z=Crew();g.Next();g.Act("home"+home.Id);g.Next();g.Act("next"+next.Id);
            g.Next();g.Act("call");g.Deadline();g.Warning();g.Act("return");g.Warning(false);g.Next();g.Act("call");
            SailCrew(a);g.Next();g.Need(g.R("convoys")==0&&g.R("first")>0,"Credited a single ship.");
            SailCrew(z);g.Next();g.Need(g.R("convoys")==1&&g.R("port")==next.Id,"The second crew arrival was not registered.");
            var crew=g.Sim.State.Citizens[a.Crew[0]];float balance=crew.Wealth;g.Act("base");g.Next();
            g.Need(crew.Wealth==balance+1 && g.R("bases")==1 && g.Sim.DecideSeat(0,"base")!=null,"Paid crew twice.");
        });
        RuralReplay(rules,475,"rules",g=>{
            g.Next();g.Act("book");var finalist=g.Sim.State.Citizens[g.R("holder")];
            float old=finalist.Health;finalist.Health=60;g.Next();g.Warning();g.Act("review");g.Warning(false);
            finalist.Health=old;g.Next();g.Act("book");g.Next();g.Act("practice1");g.Next();g.Act("judge");
            g.Need(g.R("bouts")==1&&g.R("title")>0&&finalist.Health==old,"Unsafe exhibition or missing champion.");
            g.Next();g.Need(g.Sim.DecideSeat(0,"book")!=null,"Ignored recovery time.");
            g.Act("coach");g.Next(2);g.Need(g.R("classes")==1 && finalist.Health==old,"Coaching changed health.");
        });
        var profiles=rules.Nations.CampaignProfiles(3,42);
        profiles[0]=profiles[0] with{Government=rules.Nations.Governments.Single(p=>p.Value.CatalogueNumber==470).Key,Traits=[]};
        var border=new RuralTrial(New(rules,42,profiles,new WorldSettings(Diplomacy:true)));
        border.N.SetTreasury(500);border.Act("broker");border.Next();border.Act("case1");
        float originalTrust=border.Sim.Attitude(1,0).Trust;border.Deadline();border.Warning();
        border.Need(border.Sim.Attitude(1,0).Trust<originalTrust,"Foreign censure did not affect diplomatic memory.");
        foreach(int age in new[]{1,5,9,11,14})
        {
            var g=new RuralTrial(RuralStart(rules,466,age:age));g.Act("camp");g.Next();g.First("district");g.Next();
            g.Act("compact");g.Deadline();g.Act("mutual");g.Next();
            foreach(var t in new[]{g,new RuralTrial(Load(rules,g.Sim.Save()))})
            {
                t.Next(2);int term=4+t.Sim.MandateEra(t.N);
                t.Need(t.R("councils")==1 && t.R("charterDays")==term,"Council review lost on reload.");
                t.Next(term);t.Need(t.R("charterDays")==0 && t.Sim.DecideSeat(0,"mutual")!=null,"Pact reused after expiry.");
                t.S.Set("mutual",4);
                try{SeatOutlawRules.Validate(t.S);throw new InvalidOperationException("Unbounded term accepted.");}
                catch(InvalidDataException){}
            }
        }
    }
}
