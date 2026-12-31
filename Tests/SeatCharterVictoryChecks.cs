namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void CheckCharterAwards(Balance rules)
    {
        RuralTrial Start(int id,bool enabled=true,bool computer=false)
        {
            var profiles=rules.Nations.CampaignProfiles(3,42);
            profiles[0]=profiles[0] with{Government=rules.Nations.Governments.Single(p=>p.Value.CatalogueNumber==id).Key,Traits=[]};
            var sim=New(rules,42,profiles,new WorldSettings(Diplomacy:true,Food:id==441?new FoodSettings():null,
                Victory:VictoryMode.Endurance,EnduranceDay:180,CharterVictories:enabled));
            var g=new RuralTrial(sim);
            g.N.Computer=computer;g.N.SetTreasury(500);g.N.MealCoverage=1;
            g.S.Trust=75;g.S.Legitimacy=75;g.N.Ministry.Approval=70;
            return g;
        }
        static void Dawn(RuralTrial g,int count,bool service=false)
        {
            for(int i=0;i<count;i++)
            {
                g.Sim.State.Tick+=(long)(g.Sim.Rules.TickRate*g.Sim.Rules.SecondsPerDay);
                if(service)g.Sim.InstitutionDay(g.N);
                g.Sim.ReviewCharterVictory(g.N);
                int? days=g.S.Distinctions?.Standing;
                g.Sim.ReviewCharterVictory(g.N);
                g.Need(days==g.S.Distinctions?.Standing,"Duplicate victory credit.");
                g.Validate();
            }
        }

        var capital=Start(736);
        var home=capital.Build(BuildingKind.House,4,4);
        capital.Sim.RefreshSettlementLinks();
        capital.Act("build");
        int idOfHouse=capital.R("tier0");
        capital.Need(idOfHouse>0 && capital.Sim.State.Buildings[idOfHouse].HousingCapacity>0,"Unmapped storey.");
        var legacy=new RuralTrial(Load(rules,capital.Sim.Save()));
        legacy.S.Accounts.Remove("tier0");
        Dawn(legacy,1,true);
        legacy.Need(legacy.R("towers")==1,"An older save lost an unattributed residential tier.");
        var rebuilt=new RuralTrial(Load(rules,capital.Sim.Save()));
        foreach(var g in new[]{capital,rebuilt})
        {
            g.Need(g.Sim.Demolish(0,idOfHouse)==null && g.R("towers")==0 && g.R("tier0")==0,"Demolished house still earned a tier.");
            if(idOfHouse==home.Id)g.Build(BuildingKind.House,6,4);
            g.Sim.RefreshSettlementLinks();
            Dawn(g,1,true);g.Act("build");
            g.Need(g.R("towers")==1 && g.R("tier0")!=idOfHouse,"Missing replacement tier.");
            Dawn(g,1,true);g.Act("transit");Dawn(g,1,true);g.Act("campus");Dawn(g,1,true);
            g.Act("lecture");
            var speaker=g.R("lastTutor");
            Dawn(g,1,true);
            g.Need(g.Sim.DecideSeat(0,"lecture")!=null,"Lecturer bypassed the interval.");
            Dawn(g,3,true);g.Act("street");Dawn(g,1,true);g.Act("lecture");
            g.Need(g.R("lastTutor")!=speaker && g.R("lectures")==2,"Lecturer rotation failed.");
            g.Validate();
        }
        capital.Need(capital.Sim.Save()==rebuilt.Sim.Save(),"Residential replacement replay diverged.");
        var disabled=Start(121,false);
        Dawn(disabled,38);disabled.Need(disabled.S.Distinctions==null,"Disabled record created.");
        var ids=Enumerable.Range(1,765).Where(id=>CharterRecord.Title(id)!=null).ToArray();
        disabled.Need(ids.Length==23 && ids.Select(CharterRecord.Title).Distinct().Count()==23,"Charter objective roster.");
        foreach(int id in ids)
        {
            var g=Start(id);
            string before=g.Sim.Save();
            g.Need(g.Sim.CharterTargets(0).Any(x=>!x.Met) && g.Sim.Save()==before,"A fresh board won or inspection mutated the campaign.");
            Dawn(g,37);
            g.Need(g.S.Distinctions is {Awards.Count:0,Streak:0},"Victory without objectives.");
            g.Need(g.Sim.AdoptCharter(0,Government.Parliamentary)==null && g.S.Distinctions==null,"Unfinished progress carried across charters.");
        }
        foreach(bool computer in new[]{false,true})
        {
            var g=Start(121,computer:computer);
            var house=g.Build(BuildingKind.House,4,5);house.Settlement=g.Sim.AddSettlement(0,house.Position,house.Id,"Hill").Id;
            g.Sim.TrialRanks(0,2,g.N.Capital+new Point(0,8),UnitKind.Infantry,2);
            g.First("grant-");Dawn(g,1,true);g.First("grant-");Dawn(g,31,true);
            g.Need(g.S.Distinctions is {Standing:32,Streak:4,Awards.Count:0},"Premature empire award.");
            g.N.MealCoverage=.7f;Dawn(g,1,true);
            g.Need(g.S.Distinctions is {Streak:0,Standing:32},"Food crisis did not interrupt the final run.");
            g.N.MealCoverage=1;Dawn(g,7,true);
            var saved=new RuralTrial(Load(rules,g.Sim.Save()));
            foreach(var game in new[]{g,saved})
            {
                game.Need(game.S.Distinctions!.Awards.Count==0,"Premature restart win.");
                Dawn(game,1,true);
                game.Need(game.S.Distinctions!.Awards.Single().Number==121,"No award after eight restored days.");
                Dawn(game,3,true);game.Need(game.S.Distinctions.Awards.Count==1,"Victory repeated.");
                game.Need(game.Sim.AdoptCharter(0,Government.Parliamentary)==null && game.S.Distinctions is {Number:0,Awards.Count:1},
                    "Charter erased victory history.");
                var copy=Load(rules,game.Sim.Save());
                game.Need(copy.State.Nations[0].Seat.Distinctions?.Awards.Count==1 && copy.State.World.Victory==VictoryMode.Endurance,
                    "Save lost award or changed campaign victory.");
            }
        }
        // Score proofs are prepared for these checks. The separate family fixtures exercise the underlying actions.
        foreach(int number in ids.Where(id=>id!=121))
        {
            var g=Start(number);int person=g.N.Leader!.Citizen;
            void Set(string key,int value)=>g.S.Set(key,value);
            switch(number)
            {
                case 122:
                {
                    // The hold must qualify through the real duty wheel. No
                    // achievement credit for a vacant or compensated shift.
                    g.N.Stock[(int)Resource.Stone]=15;
                    g.Output(1);g.N.Production[(int)Resource.Stone]=1;
                    g.Sim.TrialRanks(0,1,g.N.Capital+new Point(0,8),UnitKind.Infantry,1);
                    g.Act("house0");g.Next();g.Act("house1");g.Next();g.Act("house2");g.Next();
                    g.Act("stonebank");g.Next(5);g.Act("stonebank");g.Next(5);g.Act("stonebank");g.Next();
                    g.Need(g.R("complete")==12&&g.R("vaults")==3&&g.R("duty")==7&&g.N.Amount(Resource.Stone)==6,
                        "No real qualifying hold service.");
                    break;
                }
                case 123:Set("fulfilled",5);Set("inheritances",1);Set("lord",person);break;
                case 124:
                    var outpost=g.Build(BuildingKind.House);var named=g.Sim.AddSettlement(0,outpost.Position,outpost.Id,"Hill");
                    named.Loyalty=75;Set("land",named.Id);Set("grown",10);Set("hearings",2);break;
                case 125:Set("reviews",18);Set("handovers",1);Set("retainer",6);break;
                case 126:Set("harvests",8);Set("gleaned",3);Set("load",1);break;
                case 127:Set("works",8);break;
                case 128:Set("benefices",6);Set("compromises",2);break;
                case 129:Set("lit",18);Set("exchanges",2);Set("links",2);break;
                case 130:Set("honoured",24);Set("ratified",2);Set("charter",1);break;
                case 131:Set("deliveries",10);Set("waived",2);Set("rate",1);break;
                case 132:Set("redeemed",3);Set("acres",3);Set("lord",person);break;
                case 133:Set("settlers",8);Set("freeholds",2);Set("residence",5);Set("lord",person);break;
                case 134:Set("joint",15);Set("depots",2);Set("districts",2);Set("posts",2);Set("posture",1);break;
                case 135:Set("service",10);Set("releases",3);break;
                case 168:Set("ready",24);Set("readiness",5);break;
                case 194:
                    Set("journeys",6);Set("backed1",1);Set("backed2",1);
                    for(int receiver=1;receiver<=2;receiver++)
                        g.Sim.State.Treaties.Add(receiver,new(){Id=receiver,Proposer=0,Receiver=receiver,
                            Kind=TreatyKind.IronSupply,Since=1,Expires=70,Tribute=3});
                    break;
                case 241:
                    Set("projects",8);Set("fellows",4);Set("split",2);
                    int index=0;foreach(var c in g.Sim.Trials(g.N).Take(4))Set("scholar"+index++,c.Id);
                    break;
                case 357:Set("league",2);Set("cups",1);Set("graduates",2);Set("fans",80);Set("homegrown0",1);Set("member0",person);break;
                case 363:case 381:
                    int j=0;foreach(var c in g.Sim.Trials(g.N).Take(3)){Set("player"+j,c.Id);Set("ends"+j++,70);}
                    if(number==363){Set("cups",3);Set("flashes",3);Set("bestGrade",6);Set("members",12);}
                    else{Set("fans",80);Set("titles",3);Set("international",4);Set("sponsorsKept",2);}
                    break;
                case 441:
                    Set("branches",3);Set("reviews",5);Set("skill",3);Set("stars",5);Set("chef",person);
                    g.N.Stock[(int)Resource.Food]=500;PrepareRestaurantKitchens(g.Sim,g.N);break;
                case 736:
                    Set("towers",5);Set("works",5);Set("college",4);Set("lectures",4);
                    for(int k=0;k<24;k++)g.Sim.AddCitizen(0,g.N.Capital,26);
                    g.Sim.RefreshAssignments();break;
            }
            for(int i=0;i<36;i++)
            {
                if(number==194)foreach(var t in g.Sim.State.Treaties.Values)t.LastDeliveryDay=g.Sim.Day;
                Dawn(g,1,number==122);
            }
            g.Need(g.S.Distinctions?.Awards.Count==1,"Prepared objective failed "+g.Sim.CharterObstacle(0)+
                string.Join(", ",g.Sim.CharterTargets(0).Where(t=>!t.Met).Select(t=>t.Label)));
        }
        Console.WriteLine("Charter victories · 23 enabled objectives, initial and prepared scores, disabled mode, cross-charter history, AI parity and vassal service interruptions.");
    }
}
