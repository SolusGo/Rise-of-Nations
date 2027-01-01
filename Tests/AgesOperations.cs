using System.Security.Cryptography;
using System.Text;

namespace Sovereign.Core;
public sealed partial class Simulation
{
    // Operate the same buildings, people and hull on either side of each
    // grant. Only this test assembly has access to these isolated setups.
    internal sealed class KnowledgeTrial
    {
        internal static void VerifySource()
        {
            string[] fields = "AG AD EN CO NA MI IN ME SC CU TR PW CM FS".Split(' ');
            string Row(Discovery d) => string.Join('\t', d.Age.ToString(), fields[(int)d.Field], d.Id, d.Name,
                d.Requires.Length == 0 ? "-" : string.Join(',', d.Requires), d.Foundation ? "yes" : "no",
                d.Eligibility, d.Outcome);
            // Ordered TSV rows from v0.18.2, LF separators, no header or trailing LF.
            // 87fb554 revised the descriptions of drill, horsemanship, regimental
            // command, staff college and digital command after the original brief.
            const string source = "AD5E6EB4F4C7AAB98D1F90A889776F0094E64B848467F1A45270C2A841BBDA41";
            var sourceRows = AgeBook.Current.Technologies.Select(Row).ToArray();
            var bytes = Encoding.UTF8.GetBytes(string.Join('\n',sourceRows));
            if (Convert.ToHexString(SHA256.HashData(bytes)) != source)
                throw new InvalidDataException("The packaged catalogue differs from the 281 authored rows.");
            Console.WriteLine("All 2,248 source values match the released Ages catalogue in order.");
        }

        private readonly Simulation w;
        private readonly Nation n;
        private readonly Building site, market, berries, forge, yard;
        private readonly Citizen mason, dealer, gatherer, scout, recruit, soldier, patient;
        private readonly Vessel boat;
        private readonly Point origin;
        internal float Sight => w.SurveyBonus(0);

        internal KnowledgeTrial(Simulation sim)
        {
            w=sim;
            n=w.State.Nations[0];
            var p=n.Capital;
            Building At(BuildingKind kind,int x,int y,float progress=1)=>w.AddBuilding(0,kind,p+new Point(x,y),progress);
            site=At(BuildingKind.House,9,0,0);
            market=At(BuildingKind.Marketplace,0,10);
            berries=At(BuildingKind.GatheringCamp,0,-10);
            forge=At(BuildingKind.CharcoalKiln,-10,0);
            yard=At(BuildingKind.Barracks,10,10);
            Citizen Staff(Building b)
            {
                var c=w.AddCitizen(0,b.Position,26);
                c.Workplace=b.Id;c.Activity=Activity.Working;c.Position=w.WorkPosition(b,c);
                w._people.Add(c.Position,c);
                return c;
            }
            mason=Staff(site);dealer=Staff(market);gatherer=Staff(berries);Staff(yard);
            scout=w.AddCitizen(0,p,27);scout.Unit=UnitKind.Scout;
            recruit=w.AddCitizen(0,p,23);recruit.Reserved=true;recruit.Position=w.Entrance(yard,recruit.Id);
            yard.Queue.Add(new Training{Citizen=recruit.Id,Kind=UnitKind.Infantry});
            soldier=w.AddCitizen(0,p,26);soldier.Unit=UnitKind.Infantry;
            patient=w.AddCitizen(0,p,28);patient.Health=30;
            origin=new Point(0,0);
            var sailor=w.AddCitizen(0,origin,23);
            boat=new Vessel {Id=w.State.NextId++,Kind=VesselKind.CoastalScout,Nation=0,Position=origin,Health=70,Crew=[sailor.Id]};
            sailor.Embarked=boat.Id;w.State.Vessels.Add(boat.Id,boat);
        }
        internal float Measure(NationEffect effect)
        {
            switch(effect)
            {
                case NationEffect.Storage: return w.Storage(0,Resource.Food);
                case NationEffect.Construction:
                    site.Progress=0;w.BuildAt(mason,site,1);return site.Progress;
                case NationEffect.Food:
                    gatherer.Cargo=0;gatherer.NextAction=0;gatherer.Worked=0;
                    gatherer.Position=w.WorkPosition(berries,gatherer);gatherer.Path.Clear();gatherer.Waypoint=0;
                    var stock=n.Amount(Resource.Food);
                    w.Civilian(gatherer,3);
                    return gatherer.Cargo+(n.Amount(Resource.Food)-stock);
                case NationEffect.Trade:
                    n.Money.MarketReserve=1000;n.Money.MarketIncomeToday=0;
                    dealer.NextAction=0;dealer.Worked=0;w.Civilian(dealer,3);
                    return n.Money.MarketIncomeToday;
                case NationEffect.Training:
                    yard.Queue[0].Progress=0;w.AdvanceTraining();return yard.Queue[0].Progress;
                case NationEffect.Growth:
                    n.BirthProgress=0;w.UpdatePopulation(n,[dealer,mason,patient],1);return n.BirthProgress;
                case NationEffect.Scouting:return w.BaseTravelSpeed(scout);
                case NationEffect.Recovery:return w.RestedHealth(patient,w.Policy(0))-patient.Health;
                case NationEffect.Sailing:
                    boat.Position=origin;boat.Path=[origin+new Point(60,0)];boat.Waypoint=0;
                    w.AdvanceVessels(false);return boat.Position.DistanceTo(origin);
                case NationEffect.Materials:
                case NationEffect.Industry:
                    var batch=new FactoryOperation();
                    w.ProcessBatch(forge,batch,w.Rules.Buildings[forge.Kind].Recipe!, .25f);
                    return batch.Work;
                case NationEffect.Influence:
                    w.Borders.Update();
                    float pressure=0;
                    for(int i=0;i<16;i++)pressure+=w.Borders.Signed(0,n.Capital+Point.Polar(i*MathF.PI/8,24));
                    return pressure;
                case NationEffect.Damage:
                    soldier.EquipmentWear=0;
                    return w.StrikeDamage(soldier,UnitKind.Infantry,false,false);
                case NationEffect.Research:return w.ResearchOutput(0,1);
                default: throw new InvalidOperationException("No game cycle defined for "+effect);
            }
        }
    }
}
