using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void CheckApplications(Balance rules,bool science)
    {
        var tests=new ScholarshipTrial(rules);
        static void Play(RuralTrial g,params string[] choices)=>ScholarshipTrial.Play(g,choices);
        static Citizen Member(RuralTrial g,string key)=>g.Sim.State.Citizens[g.R(key)];
        static void Leave(RuralTrial g){Member(g,"proofB").Happiness=10;g.Next();}
        if(science)
        {
            var circle=tests.Start(241);Play(circle,"fellowship","fellowship");
            tests.Replay(circle,"colloquium",g=>g.Need(g.R("soil")==6 && g.R("structures")==5,"Combined research incorrectly allocated."),fail:Leave);
            var academy=tests.Start(242);Play(academy,"examiner");var house=academy.Sim.ScienceTestSite(B.House,.2f);
            academy.Act("certify");house.Progress=1;academy.Next();
            tests.Replay(academy,"reinspect",g=>g.Need(g.R("certificates")==1 && g.S.Relations[(int)PoliticalInterest.Industry]==5 &&
                g.N.Amount(Resource.Stone)==19,"Inspector manufactured a certificate or ignored materials."),
                fail:g=>{g.Sim.State.Buildings[house.Id].Health=1;g.Next();});
            var sky=tests.Start(243);Play(sky,"observatory","watch");
            tests.Replay(sky,"relief-watch",g=>g.Need(g.R("readings")==3 && g.R("risk")==1,"Night observer generated false readings."),fail:Leave);
            var garden=tests.Start(244);Play(garden,"garden","catalogue","catalogue","tend");
            tests.Replay(garden,"herbarium",g=>g.Need(g.R("days")==4 && g.R("varieties")==2 && g.N.Amount(Resource.Wood)==19,"Protection or samples incorrect."),fail:Leave);
            var maps=tests.Start(245);Play(maps,"survey","survey","verify");
            var offer=maps.Sim.ProposeTreaty(0,1,TreatyKind.ResearchPact,12);
            maps.Need(offer.Offer!=null && maps.Sim.AnswerTreaty(1,offer.Offer.Id,true)==null,"Pact fixture failed.");
            Play(maps,"exchange");
            tests.Replay(maps,"conference",g=>g.Need(g.R("days")==5 && g.R("verified")==0 && g.R("exchanges")==1,"Survey conference duplicated maps."),fail:Leave);
            var licence=tests.Start(246);licence.Sim.ScienceTestSite(B.Quarry,1,true);
            Play(licence,"prototype");licence.Next();Play(licence,"licence");
            tests.Replay(licence,"field-licence",g=>g.Need(g.R("days")==7 && g.R("licences")==1,"Licence audit failed."),
                g=>g.N.Production[(int)Resource.Stone]=1,g=>{g.N.Production[(int)Resource.Stone]=0;g.Next();});
            var expert=tests.Start(247);Play(expert,"register");expert.Sim.ScienceTestSite(B.School,1,true);Play(expert,"appointment");
            tests.Replay(expert,"attachment",g=>g.Need(g.R("days")==3 && g.R("merit")>0,"A working post lost tenure."),
                fail:g=>{Member(g,"expert").LastTrade="Farmer";g.Next();g.Need(g.R("risk")==1,"Mistaken credentials not caught.");});
            var physics=tests.Start(248);Play(physics,"instrument","motion");
            tests.Replay(physics,"blind",g=>g.Need(g.R("motion")==2 && g.R("light")==0,"Wrong observation repeated."),fail:Leave);
            var ruin=tests.Start(249);Play(ruin,"curator");
            int lost=ruin.Sim.State.NextId++;
            var point=Enumerable.Range(0,20).Select(i=>ruin.N.Capital+Point.Polar(i*MathF.Tau/20,12)).First(p=>ruin.Sim.At(p)==null);
            ruin.Sim.State.Ruins[lost]=new RuinedSite(lost,0,B.House,point,1,ArchitectureTheme.Imperial,1);
            Play(ruin,"excavate");
            tests.Replay(ruin,"rubbing",g=>g.Need(g.R("records")==3 && g.R("restored")==0 && g.Sim.State.Ruins[lost].Salvaged==0 &&
                g.Sim.State.History.Any(x=>x.Kind==HistoricalEventKind.Honour && x.Cause.Contains("Preserved the design")),"Architectural record or salvage incorrect."),fail:Leave);
            var ore=tests.Start(250);Play(ore,"office","geology","verify");
            tests.Replay(ore,"assay",g=>g.Need(g.R("deposits")==1 && g.S.Relations[(int)PoliticalInterest.Industry]==4,"Assay invented a deposit."),
                g=>{g.N.Production[(int)Resource.Stone]=2;g.N.Production[(int)Resource.Iron]=2;},g=>g.Next());
            var weather=tests.Start(251);Play(weather,"station");weather.Next();Play(weather,"outlook");
            tests.Replay(weather,"corroborate",g=>g.Need(g.R("forecasts")==1 && g.R("prepared")==0 && g.R("days")>3,
                "Seasonal verification fabricated a disaster response."),fail:Leave);
            var sea=tests.Start(252);Play(sea,"charts");
            var points=Enumerable.Range(-15,31).SelectMany(x=>Enumerable.Range(-15,31).Select(y=>new Point(x*15,y*15))).Where(sea.Sim.Water.Open).Take(2).ToArray();
            var sailor=sea.Sim.Trials(sea.N).First(c=>c.Id!=sea.N.Leader!.Citizen);
            var craft=new Vessel{Id=sea.Sim.State.NextId++,Nation=0,Kind=VesselKind.CoastalScout,Position=points[0],Health=70,Crew=[sailor.Id]};
            sailor.Embarked=craft.Id;sea.Sim.State.Vessels.Add(craft.Id,craft);Play(sea,"expedition");
            tests.Replay(sea,"transect",g=>g.Need(g.R("samples")==2 && g.R("charts")==2 && g.R("voyages")==0,
                "Transect settled without movement or invented a completed voyage."),g=>g.Sim.State.Vessels[craft.Id].Position=points[1],g=>g.Next(2));
            var plans=tests.Start(253);Play(plans,"seminar");
            string correct=plans.Sim.SeatOptions(0).Choices.Single(x=>x.Name==$"{plans.R("width")*plans.R("height")} m²").Id;
            Play(plans,correct,"grant-1");var home=plans.Sim.ScienceTestSite(B.House,.4f);
            tests.Replay(plans,"practicum",g=>g.Need(g.R("credits")==1 && g.R("proofs")==1,"Planning credit not earned."),
                g=>g.Sim.State.Buildings[home.Id].Progress=1,g=>g.Next(3));
        }
        else
        {
            var rig=tests.Start(254);Play(rig,"bench","cycle");rig.Next(3);Play(rig,"handling");
            tests.Replay(rig,"audit-cycle",g=>g.Need(g.R("mode")==1 && g.S.Relations[(int)PoliticalInterest.Industry]==5,
                "Installed controller ignored."),fail:g=>{g.Sim.State.Buildings[g.R("host")].Health=1;g.Next();g.Need(g.R("mode")==0 && g.R("fault")==1,"Unsafe mode retained.");});
            var air=tests.Start(255);Play(air,"monitor");air.Next();
            tests.Replay(air,"inspect-air",g=>g.Need(g.S.Relations[(int)PoliticalInterest.Regional]==4,"No inspection record."),
                fail:g=>{g.Sim.State.Buildings[g.R("post")].Factory=new FactoryOperation{Pollution=4};g.Next();g.Need(g.R("alert")==1,"Inspection suppressed alert.");});
            var patch=tests.Start(256);Play(patch,"sample","timber");patch.Next();Play(patch,"report");
            var damaged=patch.Build(B.House);damaged.Health=10;
            tests.Replay(patch,"patch",g=>g.Need(g.Sim.State.Buildings[damaged.Id].Health>10 && g.N.Amount(Resource.Wood)==17,"Unbacked repair."),
                fail:g=>{g.Sim.State.Buildings[damaged.Id].Health=0;g.Next();});
            var crop=tests.Start(257);Play(crop,"plots");
            var workers=crop.Sim.Trials(crop.N).Where(c=>c.Unit==null).Take(2).ToArray();
            for(int i=0;i<2;i++)crop.Sim.Assign(workers[i],crop.Build(B.Farm,8+i*5));
            crop.Act("start");crop.Sim.State.Buildings[crop.R("a")].CropStock+=5;crop.Next(4);Play(crop,"advice");
            tests.Replay(crop,"repeat-plots",g=>g.Need(g.R("method")==3 && g.S.Relations[(int)PoliticalInterest.Labour]==5,"The advantage was not confirmed."),
                g=>g.Sim.State.Buildings[g.R("a")].CropStock+=2,
                g=>{g.Sim.State.Buildings[g.R("z")].CropStock+=2;g.Next(2);g.Need(g.R("method")==0 && g.R("spoiled")==1,"Reversed advice remained active.");});
            var wildlife=tests.Start(258);Play(wildlife,"watch","track");wildlife.Next(2);Play(wildlife,"record");
            int count=wildlife.Sim.WildById(wildlife.R("wild"))!.Count;
            tests.Replay(wildlife,"recount",g=>g.Need(g.R("records")==1 && g.Sim.WildById(g.R("wild"))?.Count==count,
                "A recount disturbed the observed population."),fail:Leave);
            var ants=tests.Start(259);Play(ants,"survey","locate","protect");
            tests.Replay(ants,"habitat",g=>g.Need(g.R("seasons")==1 && g.R("buffer")==4,"Protection did not carry through the season."),
                fail:g=>{g.Next();g.Act("reopen");});
            var dig=tests.Start(260);ScholarshipTrial.Delegate(dig,"team");dig.Next();
            tests.Replay(dig,"practicum",g=>{
                g.Need(g.R("trained")==g.R("guide") && g.R("find")+g.R("exhibits")==0,"Rehearsal invented an artefact.");
                int loss=g.Sim.State.NextId++;g.Sim.State.Ruins[loss]=new RuinedSite(loss,0,B.House,g.N.Capital,1,ArchitectureTheme.Imperial,1);
                g.Act("dig");g.Next();g.Need(g.R("find")==loss && g.R("packs")==9,"Trained team did not reach documented loss.");
            },fail:Leave,automatic:true);
            var language=tests.Start(261);Play(language,"lexicon","document");
            tests.Replay(language,"bilingual",g=>g.Need(g.R("dialogues")==0 && g.S.Relations[(int)PoliticalInterest.Commerce]==4,
                "Glossary work invented foreign contact."),fail:Leave);
            var lecture=tests.Start(262);Play(lecture,"school","debate","duty");
            tests.Replay(lecture,"opposition",g=>g.Need(g.R("position")==1 && g.S.Relations[(int)PoliticalInterest.Scholarship]==5,
                "Dissent changed the ruling."),fail:Leave);
            var survey=tests.Start(263);Play(survey,"expedition","assign");
            Member(survey,"scout").Position=new(survey.R("east")-10000,survey.R("north")-10000);survey.Next();
            tests.Replay(survey,"traverse",g=>g.Need(g.R("packs")==2 && g.R("returns")==1,"Site verification invented a return."),
                fail:g=>{Member(g,"scout").Position=g.N.Capital;g.Next();});
            var prize=tests.Start(264);Play(prize,"challenge","workshop");
            tests.Replay(prize,"collaborate",g=>g.Need(Member(g,"otherFinalist").Wealth==18 && Member(g,"winner").Wealth==21 &&
                g.N.Treasury==489 && g.N.Amount(Resource.Wood)==19,"Finalist transfer not backed."),fail:Leave);
            var replication=tests.Start(265);Play(replication,"protocol","repeat");replication.Next(3);
            tests.Replay(replication,"independent",g=>{g.Act("adopt");g.Need(g.R("adopted")==1,"Verified finding could not be adopted.");},
                fail:g=>{g.N.MealCoverage=.3f;g.Next();g.Need(g.R("failed")==1 && g.Sim.DecideSeat(0,"adopt")!=null,"Divergence was not enforced.");});
        }
        foreach(int age in new[]{1,5,8,11,14})
        {
            var g=tests.Start(science?241:265,age);
            if(science)
            {
                Play(g,"fellowship","fellowship");
                tests.Replay(g,"colloquium",h=>h.Need(h.R("soil")>=6 && h.R("structures")>=5,"Joint publication age "+age));
            }
            else
            {
                Play(g,"protocol","repeat");
                g.Next(g.R("due")-g.Sim.Day);
                tests.Replay(g,"independent",h=>h.Need(h.R("passed")==1 && h.R("adopted")==0,"Premature adoption in age "+age));
            }
        }
        Console.WriteLine($"Application reviews · {(science?"241–253":"254–265")} controlled cases and five age replays.");
    }
}
