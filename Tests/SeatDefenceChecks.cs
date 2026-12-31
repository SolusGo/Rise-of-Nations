using Sovereign.Core;

internal static class SeatDefenceChecks
{
    public static void Run(Balance rules)
    {
        static void Check(bool ok,string message)
        {
            if(!ok)throw new InvalidOperationException(message);
        }
        string[] first=["charter","breed","tables","liaison","contract","academy","network","admiralty","scarcity","insignia","liaison","shelter"];
        for(int number=179;number<=190;number++)
        {
            var setup=rules.Nations.CampaignProfiles(3,42);
            setup[0]=setup[0] with {Traits=[],Government=rules.Nations.Governments.Single(x=>x.Value.CatalogueNumber==number).Key};
            var game=Simulation.New(rules,42,setup,WorldSettings.Standard with {Diplomacy=true,LocalStores=number is 183 or 190});
            var n=game.State.Nations[0];var s=n.Seat;
            n.SetTreasury(200);
            void Act(string id)
            {
                if(game.DecideSeat(0,id) is {} error)throw new InvalidOperationException($"Defence #{number}, {id}: {error}");
            }
            void Next(int days=1)
            {
                for(int i=0;i<days;i++)game.DefenceFixtureDay();
            }
            void Agree(TreatyKind kind)
            {
                var (offer,problem)=game.ProposeTreaty(0,1,kind,16);
                Check(offer!=null && game.AnswerTreaty(1,offer.Id,true)==null,$"Treaty fixture failed {kind} · {problem}");
            }
            float before=n.Amount(Resource.Wood);
            Act(first[number-179]);
            Check(game.DecideSeat(0,first[number-179])!=null,"Duplicate defence decision.");
            var saved=Simulation.Load(rules,game.Save());
            Check(saved.State.Nations[0].Seat.Accounts.SequenceEqual(s.Accounts) && saved.SeatOptions(0).Briefing==game.SeatOptions(0).Briefing,
                $"Defence #{number} lost state on reload.");
            var citizens=game.State.Citizens.Values.Where(x=>x.Nation==0 && x.Id!=n.Leader!.Citizen && x.Adult).ToArray();
            var a=citizens[0];var z=citizens[1];
            switch(number)
            {
                case 179:
                    a.Unit=z.Unit=UnitKind.Infantry;a.Experience=155;
                    Check(game.FormCompany(0,[a.Id],"Lake")!=null && game.FormCompany(0,[z.Id],"Peak")!=null,"Company fixture.");
                    Next();Act("exercise");Next();Act("exercise");Next();
                    Check(s.Read("victor")==a.Id && s.Read("wins")==2 && game.SeatOptions(0).Crisis!=null,"Company champion or rivalry lost.");
                    Act("standards");
                    Check(s.Read("strain")==0 && game.RetireLeader(0)!=null,"Retirement bypassed the founding day.");
                    while(game.Day==n.Leader!.SinceDay)game.Advance();
                    Check(game.RetireLeader(0)==null && n.Leader!.Citizen==a.Id &&
                        n.Leader.Reason=="Elected by the service delegates.","Champion failed to take office.");
                    break;
                case 180:
                    Next(3);
                    Check(s.Read("strain")==3 && game.DecideSeat(0,"remount")!=null,"Unfunded horse was created.");
                    Act("release");a.Unit=UnitKind.Scout;a.Field=new(){Horse=100};Next();Act("parade");
                    Check(s.Read("tradition")==2 && a.Fatigue>=10,"Mounted parade missing.");
                    break;
                case 181:
                    Next();
                    Check(game.DecideSeat(0,"drill")!=null,"Qualified without gun.");
                    a.Unit=UnitKind.Archer;z.Unit=UnitKind.Infantry;
                    a.Kit=new(){Equipped="field-cannons",LastMove=-1000};
                    game.FieldArmy.Wings[1]=new(){Id=1,Nation=0,Members=[a.Id,z.Id]};
                    a.Field=new(){Wing=1,UnderOrders=true};z.Field=new(){Wing=1,UnderOrders=true};
                    z.Position=a.Position;game.DefenceFixturePositions();
                    Act("drill");
                    Check(a.Field.Drill>0 && z.Field.Drill>0 && s.Read("crews")==1,"Loader drill missing.");
                    break;
                case 182:
                case 189:
                {
                    string id=number==182?"coordinate":"mandate";
                    Next();Check(game.DecideSeat(0,id)!=null,"An unconsented mission was issued.");
                    Agree(TreatyKind.DefensiveAlliance);
                    if(number==189)
                    {
                        Check(game.DecideSeat(0,id)!=null,"Alliance alone admitted foreign troops.");
                        Agree(TreatyKind.MilitaryAccess);
                    }
                    Act(id);
                    if(number==189)
                    {
                        var treaty=game.State.Treaties.Values.Single(t=>t.Kind==TreatyKind.MilitaryAccess);
                        treaty.Ended=game.Day;
                        Next();Check(s.Read("days")==0 && s.Read("missions")==0,"Withdrawal was ignored.");
                    }
                    else
                    {
                        var soldier=citizens.First(c=>c.Id!=s.Read("liaison"));soldier.Unit=UnitKind.Infantry;
                        soldier.Position=game.State.Settlements[s.Read("region")].Center;game.DefenceFixturePositions();
                        Next(3);Check(s.Read("missions")==1 && s.Read("days")==0,"Defence agreement never settled.");
                    }
                    break;
                }
                case 183:
                    n.Production[(int)Resource.Wood]=6;Next();
                    Act("deliver");Check(s.Read("kits")==3 && Math.Abs(before-n.Amount(Resource.Wood)-6)<.01,"Local delivery duplicated or missing.");
                    Next();Check(game.DecideSeat(0,"deliver")!=null,"Double delivery accepted.");
                    break;
                case 184:
                    a.Unit=UnitKind.Infantry;Next();Act("post");
                    float wealth=a.Wealth;n.SetTreasury(s.Reserve);
                    Next();Check(s.Read("arrears")==2 && wealth==a.Wealth,"Career payment crossed the reserve.");
                    n.SetTreasury(50);Act("arrears");Next(3);
                    Act("pension");Next(5);
                    Check(s.Read("retired")==1 && Math.Abs(a.Wealth-wealth-13)<.001 && Math.Abs(n.Treasury-37)<.001,"Pension failed to balance.");
                    break;
                case 185:
                    var region=game.State.Settlements[s.Read("district")];region.Residents=5;
                    Check(game.DeclareWar(1,0,"Disputed border")==null,"Occupation fixture.");
                    region.OccupationDays=3;region.OccupyingNation=1;region.Loyalty=20;
                    Next(2);Check(region.Loyalty==28 && s.Read("aid")==0,"Occupation aid failed.");
                    Next();Act("rest");Check(s.Read("strain")==0,"Coordinator did not recover.");
                    break;
                case 186:
                    var boat=new Vessel{Id=game.State.NextId++,Nation=0,Kind=VesselKind.Warship,Health=80,Crew=[a.Id],Patrolling=true};
                    a.Embarked=boat.Id;game.State.Vessels.Add(boat.Id,boat);
                    Next();Act("flag-"+boat.Id);Next(3);
                    Check(s.Read("seaDays")==3 && boat.Patrolling,"Naval command lost orders.");
                    a.Embarked=0;Next();Check(game.SeatOptions(0).Crisis!=null,"Vacant captain retained command.");
                    Act("relieve");Check(s.Read("captain")==0,"Captain could not be relieved.");
                    break;
                case 187:
                    n.MealCoverage=.7f;Next(3);
                    Check(s.Read("responses")==2 && game.SeatOptions(0).Crisis!=null,"Empty reserve ignored.");
                    Act("supply");Check(s.Read("strain")==0,"Reserve recovery missing.");
                    break;
                case 188:
                    a.Unit=UnitKind.Infantry;Next();Act("investiture");Next(3);
                    Check(s.Read("honours")==1 && a.Experience>=8,"Capital watch failed.");
                    break;
                case 190:
                    Check(Math.Abs(before-n.Amount(Resource.Wood)-4)<.01 && s.Read("layers")==1,"Fallback layer ignored local costs.");
                    Next();Check(game.DecideSeat(0,"evacuate")!=null,"Evacuation allowed outside siege.");
                    Act("dismantle");Check(s.Read("layers")==0 && Math.Abs(before-n.Amount(Resource.Wood)-4)<.01,"Released materials duplicated.");
                    break;
            }
            SeatDefenceRules.Validate(s);
        }
        Simulation.DefenceDepth(rules);
        Console.WriteLine("Twelve defence institutions, physical contracts, command continuity, treaty withdrawal and pensions verified.");
    }
}

namespace Sovereign.Core
{
    public sealed partial class Simulation
    {
        internal void DefenceFixturePositions()=>RefreshPeople();
        internal void DefenceFixtureDay()
        {
            var n=State.Nations[0];
            DefenceDay(n);
            n.Seat.Acted=0;
        }
    }
}
