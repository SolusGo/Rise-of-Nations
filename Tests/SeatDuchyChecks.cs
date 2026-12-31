namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void CheckDucalPatents(Balance rules)
    {
        RuralTrial Start(int age=0)
        {
            var g=new RuralTrial(RuralStart(rules,3,age:age));
            foreach(var c in g.Sim.Trials(g.N))
            {
                c.Household=c.Id;c.Happiness=75;c.Health=90;c.Hunger=0;c.Wealth=9;c.Age=32;c.Parent=0;
            }
            var capital=g.Sim.VotingTowns(g.N).Single(t=>t.Capital);
            capital.Loyalty=60;capital.Residents=5;
            g.N.Stock[(int)Resource.Wood]=20;
            return g;
        }
        RuralTrial Copy(RuralTrial g)=>new(Load(rules,g.Sim.Save()));
        static void Play(RuralTrial g,params string[] orders)
        {
            foreach(string order in orders){g.Act(order);g.Next();}
        }
        static void Reject(RuralTrial g,string id)
        {
            var accounts=g.S.Accounts.ToArray();double gold=g.N.Treasury;int day=g.S.Acted;
            g.Need(g.Sim.DecideSeat(0,id)!=null&&g.S.Accounts.SequenceEqual(accounts)&&
                g.N.Treasury==gold&&g.S.Acted==day,"Rejected ducal action mutated state · "+id);
        }
        static Settlement Town(RuralTrial g)=>g.Sim.VotingTowns(g.N).Single(t=>t.Capital);

        int stage=0;
        foreach(int age in new[]{1,5,8,11,14})
        {
            var g=Start(age);
            Play(g,"grant","compact");
            int timber=7-stage++;
            g.Need(g.R("timber")==timber&&g.R("county1")==Town(g).Id&&g.R("duke1")!=0&&g.R("privileges")==1,
                "Missing district estate, charter or Age-specific contract.");
            var backup=Copy(g);
            foreach(var x in new[]{g,backup})
            {
                Reject(x,"buy");x.N.Stock[(int)Resource.Wood]=timber-1;Reject(x,"deliver");
                x.N.Stock[(int)Resource.Wood]=timber;x.Act("deliver");x.Next();
                x.Need(x.N.Amount(Resource.Wood)==0&&x.R("privileges")==0&&
                    x.R("works")==1&&x.R("duchies")==1&&Town(x).Loyalty==70,"The contract changed title count or lost district benefits.");
                var holder=x.Sim.State.Citizens[x.R("duke1")];
                double before=x.N.Treasury;float wealth=holder.Wealth;
                Play(x,"customs");Reject(x,"customs");
                x.Need(x.N.Treasury==before+2&&holder.Wealth==wealth-2&&Town(x).Loyalty==68&&
                    holder.Happiness==76,"Customs did not balance between the titleholder and crown.");
            }
            g.Need(g.S.Accounts.SequenceEqual(backup.S.Accounts)&&g.S.Log.SequenceEqual(backup.S.Log)&&
                g.N.Treasury==backup.N.Treasury,"Restored district works diverged.");
        }
        var missed=Start();
        Play(missed,"grant","compact");
        missed.Next(missed.R("workDue")-missed.Sim.Day+1);
        missed.Need(missed.R("failedWorks")==1&&missed.R("privileges")==1&&Town(missed).Loyalty==58,
            "An unfunded compact cleared a franchise.");
        Reject(missed,"deliver");missed.Act("buy");missed.Need(missed.R("privileges")==0,"Could not recover the charter.");

        var secondary=Start();
        Play(secondary,"entail","witness");
        int principal=secondary.R("steward"),witness=secondary.R("witness");
        var saved=Copy(secondary);
        foreach(var g in new[]{secondary,saved})
        {
            g.Sim.State.Citizens[principal].Health=0;
            g.Next(g.R("inherit")-g.Sim.Day);
            g.Need(g.R("duke1")==witness&&g.R("rescued")==1&&g.R("privileges")==0&&g.R("contested")==0,
                "A valid second seal failed to carry the claim.");
            var holder=g.Sim.State.Citizens[witness];holder.Age=57;
            var child=g.Sim.Trials(g.N).First(c=>c.Id!=witness&&c.Id!=g.N.Leader!.Citizen);
            child.Parent=witness;holder.Health=0;g.Next();g.Warning();
            g.Need(g.R("suspended")==1,"A vacant title kept hauling rights.");
            g.Act("descendant");g.Warning(false);
            g.Need(g.R("duke1")==child.Id&&g.R("lines")==1&&g.R("duchies")==1&&g.R("suspended")==0,
                "Ducal succession duplicated a title or lost its citizen heir.");
        }
        secondary.Need(secondary.S.Log.SequenceEqual(saved.S.Log)&&secondary.S.Accounts.SequenceEqual(saved.S.Accounts),
            "A saved witness or descendant changed after reload.");

        var transfer=Start();Play(transfer,"entail");
        transfer.Need(transfer.Sim.RetireLeader(0)==null,"Could not change sovereign during probate.");
        transfer.Next(transfer.R("inherit")-transfer.Sim.Day);transfer.Warning();
        transfer.Act("mediate");transfer.Warning(false);
        transfer.Need(transfer.R("privileges")==1&&transfer.R("duchies")==1,"New sovereign bypassed the missing seal.");

        var occupied=Start();Play(occupied,"grant","compact");var town=Town(occupied);
        // A siege becomes an occupation only after three days of control.
        town.OccupyingNation=1;town.OccupationDays=2;occupied.Next();occupied.Warning(false);
        occupied.Need(occupied.R("suspended")==0,"A siege suspended a title before occupation.");
        town.OccupationDays=3;
        occupied.Need(occupied.Sim.Occupant(town)==1,"Fixture did not establish control of the district.");
        occupied.Next();occupied.Warning();Reject(occupied,"deliver");
        occupied.Act("releaseTitle");occupied.Warning(false);
        occupied.Need(town.Nation==0&&town.OccupyingNation==1&&occupied.R("bridge")==0&&
            occupied.R("privileges")==0&&occupied.R("duchies")==0,"A title release affected sovereignty or left orphan works.");

        var old=Start();old.S.Set("duchies",2);old.S.Set("privileges",1);
        old=Copy(old);Play(old,"survey","survey");
        old.Need(old.R("duchies")==2&&old.R("privileges")==1&&old.Sim.DuchyRoll(0).Titles.Count(t=>t.Chartered)==1,
            "Registering legacy titles duplicated a concession.");
        var invalid=Start();invalid.S.Set("bridge",1);invalid.S.Set("workDue",5);invalid.S.Set("timber",3);
        bool refused=false;
        try{invalid.Validate();}catch(InvalidDataException){refused=true;}
        invalid.Need(refused,"An ownerless works contract passed validation.");
        var auto=Start();auto.N.Computer=true;
        for(int i=0;i<32;i++){auto.Next();auto.Sim.RunDelegation(auto.N,auto.Sim.SeatOptions(0));}
        auto.Need(auto.R("duchies")==4&&auto.R("privileges")==0&&auto.R("inherit")==0&&auto.S.Honours.Contains("United lands"),
            "Delegated unification failed or continued issuing titles after unification.");
        Console.WriteLine("Grand Duchy · witness and heir transfer, change of sovereign, five ages of district works, matched customs, occupation, old titles, automated union and replay.");
    }
}
