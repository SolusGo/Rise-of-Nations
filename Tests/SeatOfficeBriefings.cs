namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Read each founding board twice across a reload before any order is
    // placed. Report real recommendations, including abstention. No funding,
    // free resources, accelerators or hand-picked candidates.
    internal static void CheckOfficeBriefings(Balance rules)
    {
        static string Cell(string value)=>value.Replace('|','/').Replace('\r',' ').Replace('\n',' ').Trim();
        int cases=0,held=0,distinct=0,worlds=0;
        int[] ages=[1,5,8,11,14,0];
        foreach(var batch in rules.Nations.Governments.OrderBy(x=>x.Value.CatalogueNumber).Chunk(20))
        {
            var opening=batch.Select(_=>new List<string>()).ToArray();
            foreach(int age in ages)
            {
                var setup=rules.Nations.CampaignProfiles(batch.Length,321,false);
                for(int i=0;i<setup.Length;i++)
                {
                    var selected=new List<NationTrait>();
                    foreach(var trait in batch[i].Value.SignatureTraits)
                        if(selected.Count<NationProfile.TraitLimit && selected.All(t=>rules.Nations.Compatible(t,trait)))
                            selected.Add(trait);
                    setup[i]=setup[i] with{Government=batch[i].Key,Traits=selected.ToArray()};
                }
                var settings=new WorldSettings(MapSize.Huge,batch.Length,Diplomacy:true,Food:new FoodSettings(),
                    Seasons:true,LivingPopulation:true,Ages:age==0?null:new AgesSettings(Start:age));
                var game=New(rules,2412,setup,settings,true);
                string original=game.Save();
                var copy=Load(rules,original);
                worlds++;
                for(int i=0;i<batch.Length;i++)
                {
                    int id=batch[i].Value.CatalogueNumber;
                    var board=game.SeatOptions(i);var resumed=copy.SeatOptions(i);
                    var pick=game.RecommendDecision(game.State.Nations[i],board,out var why);
                    var replay=copy.RecommendDecision(copy.State.Nations[i],resumed,out var reason);
                    static string Summary(SeatOption? o)=>o==null?"Hold":Cell(o.Name)+" ("+o.Gold+")";
                    static (string,string,string,int,int,string?) Describe(SeatOption x)=>
                        (x.Id,x.Name,x.Detail,x.Gold,x.Priority,x.Problem);
                    if(game.State.Nations[i].Seat.Number!=id || board.Title!=resumed.Title ||
                        board.Achievement!=resumed.Achievement || !board.Choices.Select(Describe).SequenceEqual(resumed.Choices.Select(Describe)) ||
                        pick?.Id!=replay?.Id || why!=reason || pick?.Problem!=null || string.IsNullOrWhiteSpace(why))
                        throw new InvalidOperationException($"Opening advice changed after load #{id} at Age {age}.");
                    if(pick==null)held++;
                    opening[i].Add(Summary(pick));
                    cases++;
                    if(age==0)
                    {
                        var examples=board.Choices.OrderByDescending(o=>o==pick).ThenBy(o=>o.Problem!=null)
                            .ThenByDescending(o=>o.Priority).Select(o=>Cell(o.Name)).Distinct().Take(3);
                        Console.WriteLine(string.Join("|","Brief",id,string.Join("|",opening[i]),Cell(why),
                            string.Join(" · ",examples)));
                        if(opening[i].Distinct().Count()>1)distinct++;
                    }
                }
                if(game.Save()!=original)throw new InvalidOperationException("Reading the opening advice changed the campaign.");
            }
        }
        if(cases!=765*ages.Length)throw new InvalidOperationException("Incomplete recommendation survey.");
        Console.WriteLine($"Founding advice · {cases} positions in {worlds} worlds, {held} holds, {distinct} governments with a different order or fee.");
    }
}
