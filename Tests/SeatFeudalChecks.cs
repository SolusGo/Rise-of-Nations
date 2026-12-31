namespace Sovereign.Core;

internal static class SeatFeudalChecks
{
    public static void Run(Balance rules)=>Simulation.CheckFeudalInstitutions(rules);
}

public sealed partial class Simulation
{
    internal static void CheckFeudalInstitutions(Balance rules)
    {
        Simulation Start(int id,int age=0)
        {
            var profiles=rules.Nations.CampaignProfiles(3,42);
            profiles[0]=profiles[0] with {Government=rules.Nations.Governments.Single(g=>g.Value.CatalogueNumber==id).Key,Traits=[]};
            var sim=New(rules,42,profiles,new WorldSettings(Ages:age==0?null:new AgesSettings(Start:age)));
            sim.State.Nations[0].SetTreasury(500);
            return sim;
        }
        static void Check(bool condition,string text)
        {
            if(!condition)throw new InvalidOperationException(text);
        }
        CheckVassalSuccession(rules);
        CheckEstatePetitions(rules);
        string[] starts=["grant-","house0","indenture","survey","squire","fair","concession","deed1","castle-","moot","timber3","mortgage","nominate-","convoy","diet"];
        for(int id=121;id<=135;id++)
        {
            var sim=Start(id);
            string command=starts[id-121];
            var first=sim.SeatOptions(0).Choices.FirstOrDefault(option=>option.Id.StartsWith(command) && option.Problem==null);
            Check(first!=null && sim.DecideSeat(0,first.Id)==null,$"Opening failed at {id} · {command}.");
            var copy=Load(rules,sim.Save());
            foreach(var game in new[]{sim,copy})
            {
                var n=game.State.Nations[0];var s=n.Seat;
                var town=game.State.Settlements.Values.First(t=>t.Nation==0 && t.Capital);
                int R(string key)=>s.Read(key);
                void Next(int count=1)
                {
                    for(int i=0;i<count;i++)
                    {
                        game.State.Tick+=(long)(game.Rules.SecondsPerDay*game.Rules.TickRate);
                        game.FeudalDay(n);game.CheckInstitution(n,true);SeatFeudalRules.Validate(s);
                    }
                }
                void Act(string action)
                {
                    if(game.DecideSeat(0,action) is {} reason)throw new InvalidOperationException($"{id} · {action} · {reason}");
                    SeatFeudalRules.Validate(s);
                }
                void Crisis(bool expected=true)=>Check((game.SeatOptions(0).Crisis!=null)==expected,$"Unexpected crisis at {id}, day {game.Day}.");
                Citizen Soldier()=>game.TrialRanks(0,1,n.Capital+new Point(0,8),UnitKind.Infantry,1)[0];
                Citizen Child(Citizen parent)
                {
                    var heir=game.AddCitizen(0,n.Capital,23,parent);
                    parent.Health=0;
                    return heir;
                }
                switch(id)
                {
                    case 121:
                        Next(6);Crisis();Act("scutage");Crisis(false);
                        var man=Soldier();Next(3);
                        Check(R("levies")==1 && man.Experience>0,"No trained territorial levy.");break;
                    case 122:
                        Array.Clear(n.Production);Next(6);Crisis();Act("granary");Crisis(false);
                        n.Production[(int)Resource.Food]=2;Next();
                        Check(R("duty")==1 && R("supplied")==1,"Provision duty ignored real output.");break;
                    case 123:
                        Next();Act("service1");Next(6);Crisis();Act("arbitrate");Crisis(false);
                        var successor=Child(game.State.Citizens[R("lord")]);Next();
                        Check(R("lord")==successor.Id && R("inheritances")==1,"Household contract did not pass to child.");
                        Act("service2");n.Production[(int)Resource.Wood]=1;Next(6);Check(R("fulfilled")==1,"Civil contract lapsed.");break;
                    case 124:
                        Next();Act("commission");Next();Act("march2");Next(4);Crisis();Act("limit");Crisis(false);
                        town.Residents+=2;Next();Check(R("grown")==2,"Frontier growth unrecorded.");break;
                    case 125:
                    {
                        var holder=game.State.Citizens[R("lord")];Next(5);Crisis();
                        holder.Unit=UnitKind.Infantry;holder.Field=new(){Weapon=FieldWeapon.ShortSpear};
                        Next();Act("review");Crisis(false);Next(2);
                        Check(R("reviews")==3 && holder.Experience>=1,"Equipped military service not recognised.");break;
                    }
                    case 126:
                        Next();Act("shares3");n.Production[(int)Resource.Food]=3;Next(8);
                        Check(R("harvests")>=1,"Manor labour not counted.");Crisis();Act("rest");Crisis(false);break;
                    case 127:
                    {
                        Next(9);Crisis();Act("restitute");Crisis(false);Next();Act("concession");
                        var merchant=game.State.Citizens[R("lord")];float expected=merchant.Wealth+R("escrow");
                        var road=game.AddBuilding(0,BuildingKind.Road,n.Capital+new Point(0,7),1);road.Settlement=town.Id;
                        Next();Check(R("works")==1 && R("lease")==0 && merchant.Wealth==expected,"Merchant bond was not returned against real works.");break;
                    }
                    case 128:
                        Next(3);Crisis();Act("synod");Crisis(false);Next();Act("deed3");Next(3);
                        Check(R("benefices")==1,"Joint estate income did not settle.");break;
                    case 129:
                    {
                        Next(5);Crisis();Act("truce");Crisis(false);Next();
                        var gate=game.AddBuilding(0,BuildingKind.Gate,n.Capital+new Point(0,12),1);
                        Act("castle-"+gate.Id);Next();
                        Check(R("links")==1 && R("lit")==1,"Two physical posts did not exchange signals.");
                        gate.Health*=.25f;Next();Check(R("links")==0,"Damaged gate kept transmitting.");break;
                    }
                    case 130:
                        for(int j=0;j<3;j++)game.State.Citizens[R("baron"+j)].Happiness=95;
                        n.Tax=.1f;Next();Act("compact1");n.Tax=.24f;Next(2);Crisis();Act("annul");Crisis(false);
                        Check(R("ratified")==1 && R("charter")==0,"Tax guarantee not annulled.");break;
                    case 131:
                        n.Stock[(int)Resource.Wood]=20;Next(9);Crisis();
                        Check(R("deliveries")==3 && n.Amount(Resource.Wood)==11,"Tribute did not consume actual timber.");
                        Act("independent");Crisis(false);Next(3);Check(n.Amount(Resource.Wood)==11,"Collection continued after release.");break;
                    case 132:
                    {
                        n.Production[(int)Resource.Food]=0;Next(4);Crisis();Act("holiday");Crisis(false);
                        var heir=Child(game.State.Citizens[R("lord")]);heir.Wealth=10;double cash=n.Treasury;
                        n.Production[(int)Resource.Food]=3;Next(8);
                        Check(R("lord")==heir.Id && R("redeemed")==1 && n.Treasury==cash+3 && heir.Wealth==7,"Estate debt was not transferred and paid.");break;
                    }
                    case 133:
                    {
                        town.Residents=5;Next(2);Act("patent");town.Residents++;Next();
                        Check(R("settlers")==1,"New residents ignored by title.");
                        var citizen=game.State.Citizens[R("lord")];citizen.Home=0;citizen.Position=town.Center+new Point(35,0);
                        Next(3);Crisis();Act("rescind");Crisis(false);break;
                    }
                    case 134:
                        Next();Act("front2");Next(2);Crisis();Act("separate");Crisis(false);
                        Next();Soldier();Act("front1");Next();Check(R("joint")==1 && R("supply")<8,"Missing joint muster or convoy cost.");break;
                    case 135:
                        Next();Check(game.DecideSeat(0,"elect1")!=null,"Peacetime emergency powers approved.");
                        n.MealCoverage=.5f;Next(6);Crisis();Act("arbitration");Crisis(false);
                        Next();Act("elect1");Next();n.MealCoverage=1;Act("disband");
                        Check(R("releases")==1 && R("term")==0,"Emergency command was not relinquished.");break;
                }
            }
            var left=sim.State.Nations[0].Seat;var right=copy.State.Nations[0].Seat;
            Check(left.Accounts.SequenceEqual(right.Accounts) && left.Log.SequenceEqual(right.Log) &&
                left.Trust==right.Trust && left.Legitimacy==right.Legitimacy,$"Feudal replay diverged for {id}.");
        }
        foreach(int age in new[]{1,5,9,11,14})
        {
            var sim=Start(124,age);
            Check(sim.DecideSeat(0,"survey")==null && sim.State.Nations[0].Seat.Read("survey")==6+sim.MandateEra(sim.State.Nations[0]),
                $"Survey failed at age {age}.");
        }
        var invalid=Start(129).State.Nations[0].Seat;
        invalid.Set("keep0",1);invalid.Set("keep1",1);
        bool rejected=false;
        try{SeatFeudalRules.Validate(invalid);}catch(InvalidDataException){rejected=true;}
        Check(rejected,"Duplicate castle post accepted.");
        Console.WriteLine("Feudal 121–135 · save branches, crisis and recovery, inheritance, staffed posts, armed service, physical construction, tribute and loan conservation, five eras.");
    }
}
