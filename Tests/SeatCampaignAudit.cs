using System.Globalization;
using System.Text.Json;

namespace Sovereign.Core;

public sealed partial class Simulation
{
    private Action<Nation,SeatOption>? _auditDecision;
    partial void ObserveSeatDecision(Nation n,SeatOption option)=>_auditDecision?.Invoke(n,option);

    private sealed class CampaignSample
    {
        public int First,Last,Actions,Fees,CrisisDays,Recoveries,Shortfalls,ShortMeals,UnderReserve,ProjectDays;
        public bool Crisis;
        public readonly HashSet<string> Choices=[];
        public readonly Dictionary<string,int> Holds=[];
        public double Opening;
    }

    // One ordinary year per government. Spread related governments across worlds
    // using a permutation so that they meet unrelated neighbours and different Ages.
    internal static void CheckSeatCampaigns(Balance rules)
    {
        const int seed=16601;
        var roster=rules.Nations.Governments.OrderBy(p=>p.Value.CatalogueNumber*137%765).ToArray();
        var rows=new SortedDictionary<int,string>();
        int worlds=0,decisions=0,repeat=0,crises=0,recovered=0,unpaid=0,active=0,changed=0,awards=0,war=0;
        var silent=new List<int>();
        static string Cell(string value)=>"\""+value.Replace("\"","\"\"").Replace("\r"," ").Replace("\n"," ")+"\"";
        static string StateOf(Nation n)=>JsonSerializer.Serialize(new{n.Leader,n.Seat,n.Ministry,n.Research.Queue,n.Stock,n.TreasuryRemainder});
        foreach(var group in roster.Chunk(20))
        {
            int start=1+worlds%16;
            var profiles=rules.Nations.CampaignProfiles(group.Length,seed+worlds,false);
            for(int i=0;i<profiles.Length;i++)
            {
                var rule=group[i].Value;
                var traits=new List<NationTrait>();
                foreach(var id in rule.SignatureTraits)
                    if(traits.Count<4 && traits.All(t=>rules.Nations.Compatible(t,id)))traits.Add(id);
                if(traits.Count!=4)throw new InvalidOperationException("Could not select four signatures for "+rule.Name);
                profiles[i]=profiles[i] with {Government=group[i].Key,Traits=traits.ToArray()};
            }
            var world=new WorldSettings(MapSize.Huge,group.Length,Diplomacy:true,Seasons:true,LivingPopulation:true,
                Food:new FoodSettings(),Ages:new AgesSettings(Start:start),RoyalLegacy:true,CharterVictories:true);
            var game=New(rules,seed+worlds,profiles,world,true);
            var data=game.State.Nations.Select(n=>new CampaignSample{Opening=n.Treasury}).ToArray();
            for(int half=0;half<2;half++)
            {
                game._auditDecision=(n,choice)=>{
                    if(n.Id>=group.Length)return;
                    var sample=data[n.Id];
                    if(sample.Last>=game.Day)throw new InvalidOperationException("More than one decision in one day.");
                    if(sample.First==0)sample.First=game.Day;
                    sample.Last=game.Day;sample.Actions++;sample.Fees+=choice.Gold;sample.Choices.Add(choice.Id);
                };
                game.OnDecisionHold=(n,reason)=>{
                    if(n.Id>=group.Length)return;
                    var h=data[n.Id].Holds;h[reason]=h.GetValueOrDefault(reason)+1;
                };
                for(int d=0;d<CampaignDate.DaysPerYear/2;d++)
                {
                    int day=game.Day;
                    for(int i=0;i<(int)(rules.TickRate*rules.SecondsPerDay);i++)game.Advance();
                    if(game.Day!=day+1)throw new InvalidOperationException("Day stalled.");
                    foreach(var n in game.State.Nations.Take(group.Length))
                    {
                        var sample=data[n.Id];int id=group[n.Id].Value.CatalogueNumber;
                        n.Seat.Validate(game.Day,id);
                        if(!double.IsFinite(n.Treasury)||n.Treasury<0 || n.Seat.Reviewed<day && n.AbsorbedBy==null)
                            throw new InvalidOperationException($"#{id} invalid treasury or incomplete review on {day}.");
                        if(n.Treasury<n.Seat.Reserve)sample.UnderReserve++;
                        if(n.MissedPay is {Count:>0})sample.Shortfalls++;
                        if(n.MealCoverage<.98f)sample.ShortMeals++;
                        if(n.Seat.Project is {Active:true})sample.ProjectDays++;
                        if(game.SeatOptions(n.Id).Crisis!=null){sample.CrisisDays++;sample.Crisis=true;}
                        else if(sample.Crisis){sample.Recoveries++;sample.Crisis=false;}
                    }
                }
                var copy=Load(rules,game.Save());
                foreach(var n in game.State.Nations.Take(group.Length))
                    if(StateOf(n)!=StateOf(copy.State.Nations[n.Id]) || game.Population(n.Id)!=copy.Population(n.Id) ||
                        game.CurrentAge(n.Id)!=copy.CurrentAge(n.Id))
                        throw new InvalidOperationException($"#{n.Seat.Number} register changed on day {game.Day} after reload.");
                game=copy;
            }
            foreach(var n in game.State.Nations.Take(group.Length))
            {
                var s=data[n.Id];int id=n.Seat.Number;
                decisions+=s.Actions;
                if(s.Actions==0)silent.Add(id);
                if(s.Actions>1)repeat++;
                if(s.CrisisDays>0)crises++;
                if(s.Recoveries>0)recovered++;
                if(s.Shortfalls>0)unpaid++;
                if(n.Leader?.Sequence>1)changed++;
                if(s.ProjectDays>0)active++;
                if(n.Seat.Honours.Count>0)awards++;
                string hold=s.Holds.Count==0?"":s.Holds.MaxBy(x=>x.Value).Key;
                rows.Add(id,string.Join(",",id,Cell(group[n.Id].Value.Name),seed+worlds,n.Id,start,game.CurrentAge(n.Id),
                    Cell(string.Join(" ",profiles[n.Id].Traits.Select(t=>(int)t))),s.Opening.ToString("0.##",CultureInfo.InvariantCulture),
                    n.Treasury.ToString("0.##",CultureInfo.InvariantCulture),game.Population(n.Id),s.Actions,s.First,s.Last,s.Fees,
                    Cell(string.Join(" ",s.Choices.Order(StringComparer.Ordinal))),s.UnderReserve,s.Shortfalls,s.ShortMeals,
                    s.CrisisDays,s.Recoveries,s.ProjectDays,n.Leader?.Sequence??0,n.Seat.Honours.Count,Cell(hold)));
            }
            worlds++;war+=game.State.Wars.Count;
            Console.WriteLine($"Completed {worlds} worlds · {rows.Count} charters.");
        }
        if(rows.Count!=765 || rows.Keys.First()!=1 || rows.Keys.Last()!=765 || repeat<382)
            throw new InvalidOperationException("Coverage or delegation regressed.");
        Console.WriteLine("AUDIT Government,Name,Seed,Nation,StartingAge,FinalAge,Traits,OpeningGold,ClosingGold,Population,Decisions,FirstDay,LastDay,ActionFees,ActionIds,DaysUnderReserve,PayShortfallDays,MealShortfallDays,CrisisDays,CrisisClearances,ActiveProjectDays,Term,Honours,MostFrequentHold");
        foreach(var row in rows.Values)Console.WriteLine("AUDIT "+row);
        Console.WriteLine($"Campaign year · {decisions} decisions, {repeat} repeat, {crises} crises, {recovered} with a clearance, {unpaid} missed payroll, {active} working institutions, {changed} later terms, {awards} honoured, {war} wars.");
        Console.WriteLine($"Quiet ({silent.Count}) · "+string.Join(" ",silent.Order()));
    }
}
