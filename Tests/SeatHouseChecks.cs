namespace Sovereign.Core;

internal static class SeatHouseChecks
{
    public static void Run(Balance rules)=>Simulation.CheckHouseCharters(rules);
}

public sealed partial class Simulation
{
    internal static void CheckHouseCharters(Balance rules)
    {
        RuralTrial Start(int number,int age=0)
        {
            var g=new RuralTrial(RuralStart(rules,number,age:age));
            foreach(var c in g.Sim.Trials(g.N))
            {
                c.Household=c.Id;c.Happiness=75;c.Health=90;c.Hunger=0;c.Age=32;c.Parent=0;c.Wealth=9;
            }
            Town(g).Loyalty=60;Town(g).Residents=5;g.N.Stock[(int)Resource.Wood]=20;
            return g;
        }
        static Settlement Town(RuralTrial g)=>g.Sim.VotingTowns(g.N).Single(t=>t.Capital);
        static Citizen Person(RuralTrial g,string key)=>g.Sim.State.Citizens[g.R(key)];
        static void Play(RuralTrial g,params string[] choices)
        {
            foreach(string id in choices){g.Act(id);g.Next();}
        }
        RuralTrial Copy(RuralTrial g)=>new(Load(rules,g.Sim.Save()));
        static void Reject(RuralTrial g,string order)
        {
            var before=g.S.Accounts.ToArray();var stock=g.N.Stock.ToArray();int acted=g.S.Acted;double treasury=g.N.Treasury;
            g.Need(g.Sim.DecideSeat(0,order)!=null&&before.SequenceEqual(g.S.Accounts)&&stock.SequenceEqual(g.N.Stock)&&
                acted==g.S.Acted&&treasury==g.N.Treasury,"Blocked order changed the household · "+order);
        }
        static void Invalid(RuralTrial g,string key,int value)
        {
            g.S.Set(key,value);
            try{g.Validate();}
            catch(InvalidDataException){return;}
            g.Need(false,"Accepted invalid household entry · "+key);
        }
        static void Compare(RuralTrial a,RuralTrial b)
        {
            a.Need(a.S.Accounts.SequenceEqual(b.S.Accounts)&&a.N.Leader==b.N.Leader&&a.S.Log.SequenceEqual(b.S.Log)&&
                a.N.Treasury==b.N.Treasury&&a.N.Stock.SequenceEqual(b.N.Stock)&&Town(a).Loyalty==Town(b).Loyalty,
                "Restored household produced a different result.");
        }
        static void Elect(RuralTrial g)
        {
            Play(g,"convene");int old=g.N.Leader!.Citizen;
            g.Sim.ReviewLeadership();
            g.Need(g.N.Leader!.Citizen!=old,"The assembly kept the outgoing ruler.");
            Reject(g,"pact");g.Next();
        }

        int stage=0;
        foreach(int age in new[]{1,5,8,11,14})
        {
            var family=Start(14,age);
            Play(family,"lineage");family.Warning();Reject(family,"marry");Play(family,"hearing","marry");family.Warning(false);
            family.Act("hearth");
            int wood=6-stage;
            family.Need(family.R("inheritWood")==wood&&family.R("inheritDue")==family.Sim.Day+3+stage,"Filing quote or deadline missed the age.");
            var copy=Copy(family);
            foreach(var g in new[]{family,copy})
            {
                g.Next(g.R("inheritDue")-g.Sim.Day);
                int heir=g.R("line"),spouse=g.R("spouse");
                g.N.Stock[(int)Resource.Wood]=wood-1;Reject(g,"witness");
                g.N.Stock[(int)Resource.Wood]=wood;Play(g,"witness");Reject(g,"witness");Reject(g,"lineage");
                float before=g.Sim.Policy(0).Adjustment(NationEffect.Housebuilding);
                Play(g,"invest");
                g.Need(g.N.Amount(Resource.Wood)==0&&g.N.Leader?.Citizen==heir&&g.R("inheritSpouse")==spouse&&g.R("inheritRight")==1&&
                    g.R("inheritSeal")==0&&g.R("inheritances")==1&&g.R("line")==0&&g.Sim.Policy(0).Adjustment(NationEffect.Housebuilding)>before,
                    "The trust failed to follow the eligible household.");
                Reject(g,"invest");g.Next();
                g.Need(g.R("inheritances")==1,"Review repeated an inheritance.");
            }
            Compare(family,copy);

            var rotation=Start(15,age);
            rotation.Act("pact");
            rotation.Need(rotation.R("rotationDay")==rotation.Sim.Day+6+stage&&rotation.N.Ministry.Deputy==rotation.R("partner"),
                "Rotation did not appoint a representative or scale with the age.");
            rotation.Next();rotation.N.Stock[(int)Resource.Wood]=wood-1;Reject(rotation,"circuit");
            rotation.N.Stock[(int)Resource.Wood]=wood;rotation.Act("circuit");
            var restored=Copy(rotation);
            foreach(var g in new[]{rotation,restored})
            {
                g.Next();Reject(g,"archive");Reject(g,"circuit");
                float before=g.Sim.Policy(0).Adjustment(NationEffect.Roadworks);
                int target=g.R("nextHouse");Elect(g);
                g.Need(g.R("accords")==1&&g.R("deliveredTerms")==1&&g.R("houseOffice")==1&&Town(g).Loyalty==69&&
                    g.R("partner")==0&&g.R("lastClan")==target&&g.N.Amount(Resource.Wood)==0&&g.Sim.Policy(0).Adjustment(NationEffect.Roadworks)>before,
                    "A district did not receive the promised transfer.");
                Play(g,"pact","archive");
                int clerk=g.R("circuitClerk");Elect(g);
                g.Need(g.R("houseOffice")==2&&g.R("circuits")==1&&g.R("accords")==2&&g.R("deliveredTerms")==2&&
                    g.Sim.State.Citizens[clerk].Happiness>=79&&g.Sim.Policy(0).Adjustment(NationEffect.Roadworks)==before&&
                    g.Sim.SeatOptions(0).Earned,"A three-house rotation failed to replace the benefit or recognise the clerk.");
            }
            Compare(rotation,restored);
            stage++;
        }

        var direct=Start(14);
        var natural=direct.Sim.Trials(direct.N).First(c=>c.Id!=direct.N.Leader!.Citizen);
        natural.Parent=direct.N.Leader!.Citizen;
        Play(direct,"lineage");direct.Warning(false);
        direct.Need(direct.R("line")==natural.Id,"The court skipped a direct descendant.");
        Play(direct,"marry","caravan");
        var spousePerson=Person(direct,"spouse");int signer=direct.R("inheritWitness");
        Invalid(Copy(direct),"inheritWitness",spousePerson.Id);
        Invalid(Copy(direct),"spouseB0",natural.Id);
        double wallet=direct.N.Treasury;float total=natural.Wealth+spousePerson.Wealth;
        direct.Sim.State.Citizens[signer].Hunger=25;Reject(direct,"witness");
        direct.Sim.State.Citizens[signer].Hunger=0;Play(direct,"witness");Reject(direct,"witness");
        direct.Need(direct.N.Treasury==wallet-4&&natural.Wealth+spousePerson.Wealth==total+4&&direct.R("inheritSeal")==2,
            "Caravan grant failed double-entry accounting.");
        var alternate=direct.Sim.Trials(direct.N).First(c=>c.Id!=direct.N.Leader!.Citizen&&c.Id!=natural.Id&&c.Id!=spousePerson.Id);
        direct.Need(direct.Sim.DesignateSuccessor(0,alternate.Id)==null,"Could not test an overridden nomination.");
        Reject(direct,"invest");
        direct.Need(direct.Sim.RetireLeader(0)==null,"Could not transfer the disputed title.");
        direct.Next();direct.Warning();
        direct.Need(direct.R("inheritRight")==0&&direct.R("inheritSeal")==0,"An unrelated appointment inherited a caravan franchise.");
        direct.Act("hearing");direct.Warning(false);

        var missed=Start(14);
        Play(missed,"lineage","hearing","marry","hearth");
        missed.Next(missed.R("inheritDue")-missed.Sim.Day+1);
        missed.Warning();Reject(missed,"witness");Play(missed,"hearing","caravan","release");missed.Warning(false);
        missed.Need(missed.R("inheritDue")==0&&missed.R("inheritWitness")==0&&missed.N.Amount(Resource.Wood)==20,"Expired settlement spent timber.");
        int paired=missed.R("line");Play(missed,"lineage","hearing");
        missed.Need(missed.R("line")!=paired&&CrownPartner(missed.S,paired)!=0,"A nomination erased the recorded marriage.");
        var legacy=Start(14);Play(legacy,"lineage","hearing","marry");
        legacy.S.Accounts.Remove("spouseA0");legacy.S.Accounts.Remove("spouseB0");
        var recovered=Copy(legacy);recovered.Next();
        recovered.Need(CrownPartner(recovered.S,recovered.R("line"))==recovered.R("spouse"),"Legacy marriage failed to migrate.");
        Reject(recovered,"marry");

        var contested=Start(15);Play(contested,"pact","archive");
        contested.Need(contested.Sim.NationalBulletins(false).Any(i=>i.Group==BulletinGroup.Petition&&
            i.Title=="Promised rotation"&&i.Deadline==contested.R("rotationDay")-1),"Missing house petition deadline.");
        Invalid(Copy(contested),"circuitClerk",contested.R("partner"));
        Person(contested,"circuitClerk").Happiness=20;contested.Warning();Play(contested,"unburden");contested.Warning(false);
        Elect(contested);
        contested.Need(contested.R("accords")==1&&contested.R("deliveredTerms")==0,"A withdrawn archive earned an office.");
        var occupation=Start(15);Play(occupation,"pact","circuit");
        var occupied=Town(occupation);
        occupied.OccupyingNation=1;occupied.OccupationDays=2;
        occupation.Warning();Elect(occupation);occupation.Warning();
        occupation.Need(occupation.R("houseOffice")==0&&occupation.R("lostTerms")==1&&occupied.Loyalty==60,
            "An occupied district received the crown circuit.");
        occupation.Act("redress");occupation.Warning(false);

        var vacancy=Start(15);Play(vacancy,"pact");
        int targetId=vacancy.R("partner");
        var relative=vacancy.Sim.Trials(vacancy.N).First(c=>c.Id!=targetId&&c.Id!=vacancy.N.Leader!.Citizen);
        relative.Parent=targetId;
        vacancy.Sim.State.Citizens[targetId].Health=0;
        vacancy.Warning();Reject(vacancy,"convene");Play(vacancy,"substitute");vacancy.Warning(false);
        vacancy.Need(vacancy.R("partner")==relative.Id&&vacancy.N.Ministry.Deputy==relative.Id,"Missing elder was not replaced from the same lineage.");
        var late=Start(15);Play(late,"pact");
        var chosen=late.Sim.Trials(late.N).First(c=>c.Id!=late.R("partner")&&c.Id!=late.N.Leader!.Citizen);
        late.Need(late.Sim.DesignateSuccessor(0,chosen.Id,true)==null,"Could not replace the assembly's deputy.");
        late.Next(late.R("rotationDay")-late.Sim.Day+1);late.Warning();Play(late,"redress");
        late.Need(late.N.Ministry.Deputy==chosen.Id&&late.R("nextHouse")==0,"Redress overwrote a ministry appointment.");

        foreach(int id in new[]{14,15})
        {
            var ai=Start(id);ai.N.Computer=true;
            for(int i=0;i<15;i++)
            {
                ai.Sim.ReviewLeadership();ai.Sim.InstitutionDay(ai.N);
                ai.Sim.RunDelegation(ai.N,ai.Sim.SeatOptions(0));ai.Next();
            }
            ai.Need(id==14?ai.R("inheritances")>0:ai.R("deliveredTerms")>0,"The automated court never delivered a commitment.");
        }
    }
}
