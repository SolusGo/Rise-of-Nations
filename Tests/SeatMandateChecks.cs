namespace Sovereign.Core;

internal static class SeatMandateChecks
{
    public static void Run(Balance rules)=>Simulation.CheckMandateInstitutions(rules);
}

public sealed partial class Simulation
{
    internal static void CheckMandateInstitutions(Balance rules)
    {
        Simulation Start(int id,int age=0)
        {
            var profiles=rules.Nations.CampaignProfiles(3,42);
            profiles[0]=profiles[0] with {Government=rules.Nations.Governments.Single(x=>x.Value.CatalogueNumber==id).Key,Traits=[]};
            var game=New(rules,42,profiles,new WorldSettings(Ages:age==0?null:new AgesSettings(Start:age)));
            game.State.Nations[0].SetTreasury(500);
            return game;
        }
        // The campaign-wide suite exercises the live tick. Isolate just the
        // dawn review here so arrivals, tax receipts and shortages are known.
        static void Dawn(Simulation sim,int days=1)
        {
            for(int i=0;i<days;i++)
            {
                sim.State.Tick+=(long)(sim.Rules.TickRate*sim.Rules.SecondsPerDay);
                var country=sim.State.Nations[0];
                sim.MandateDay(country);
                sim.CheckInstitution(country,true);
                SeatMandateRules.Validate(country.Seat);
            }
        }
        static void Check(bool ok,string message)
        {
            if(!ok)throw new InvalidOperationException(message);
        }
        string[] opening=["cadres","chair1","watch","charter-","ward-","waive","convention","ration",
            "consult","install-","ballot","pledge1","drill","power1"];
        for(int id=67;id<=80;id++)
        {
            var game=Start(id);
            string act=opening[id-67];
            if(act.EndsWith('-'))act=game.SeatOptions(0).Choices.First(o=>o.Problem==null && o.Id.StartsWith(act)).Id;
            string? issue=game.DecideSeat(0,act);
            Check(issue==null,$"Opening {id} {act} · {issue}");
            var duplicate=Load(rules,game.Save());
            foreach(var sim in new[]{game,duplicate})
            {
                var n=sim.State.Nations[0];
                var s=n.Seat;
                int R(string key)=>s.Read(key);
                void Act(string action)
                {
                    if(sim.DecideSeat(0,action) is {} reason)throw new InvalidOperationException($"{id} {action} · {reason}");
                    SeatMandateRules.Validate(s);
                }
                void Next(int count=1)=>Dawn(sim,count);
                void Crisis(bool expected=true)=>Check((sim.SeatOptions(0).Crisis!=null)==expected,$"Unexpected crisis state in {id} on day {sim.Day}");
                switch(id)
                {
                    case 67:
                        Next();Check(R("settled")==1,"Bureau did not consolidate under popular support.");
                        n.MealCoverage=0;Next(8);Crisis();Act("dissolve");Crisis(false);
                        Check(R("cadres")==0 && R("fervour")>25,"Dissolution failed to restore backing.");break;
                    case 68:
                        Next(2);Act("chair2");Check(R("rotations")==1 && R("served")==1,"Army term not handed to the navy.");
                        Next(10);Crisis();Act("summit");Crisis(false);break;
                    case 69:
                        Next();Act("watch");Next();Act("watch");Next(3);Crisis();
                        int before=s.Trust;Act("close");Check(s.Trust>before && R("protests")<6,"Coverage rollback failed.");Crisis(false);break;
                    case 70:
                    {
                        var t=sim.State.Settlements[R("mandateTown0")];
                        t.Loyalty=40;Next();Check(t.Loyalty==42,"Chartered settlement received no local authority.");
                        Act("charter-"+t.Id);t.Tier=SettlementTier.Megacity;t.CapitalAccess=false;Next(5);
                        Crisis();Act("defer");Crisis(false);Next();Act("charter-"+t.Id);
                        Check(R("autonomy")==1,"Restored charter was not recorded.");break;
                    }
                    case 71:
                    {
                        var town=sim.State.Settlements[R("mandateWard")];
                        town.Loyalty=65;Next(5);Crisis();Act("relief");Next(2);Act("return");Crisis(false);
                        Check(R("mandateWard")==0 && R("aid")==0,"Relief payments survived release.");break;
                    }
                    case 72:
                        Next(4);Crisis();Act("seals");Next();Act("forms");Next(4);Crisis(false);
                        Check(R("clean")>0 && R("delays")==0,"Civil service did not process pending work.");break;
                    case 73:
                        Next();Act("reject");Next();Crisis();Act("talks");Crisis(false);
                        Next();Act("convention");Next();Act("concession");Next();
                        Check(R("unions")==1 && R("member")==0,"Funded settlement did not integrate opposition.");break;
                    case 74:
                        n.Production[(int)Resource.Food]=2;Next();Act("stone");Next(2);
                        Check(R("deliveries")==1 && R("shift")==3,"Distribution failed to advance a successful schedule.");
                        n.Production[(int)Resource.Stone]=0;Act("stone");Next(6);Crisis();Act("release");Crisis(false);
                        Check(R("shift")==0 && R("deliveries")==1,"Unproduced goods counted as delivered.");break;
                    case 75:
                    {
                        Next(2);n.Ministry.Approval=100;s.Trust=100;Array.Fill(s.Relations,30);
                        int Bill()=>SeatLaw.Book.Keys.First(k=>k<=100 && !s.Statutes.ContainsKey(k) && sim.PredictAct(0,k) is {Block:null,Replaces:0});
                        for(int i=0;i<3;i++)
                        {
                            if(R("writs")<2){Act("petition");Next();}
                            int law=Bill();
                            Check(sim.RatifyAct(0,law,false)==null && sim.PredictAct(0,law).Block!=null,"Regular legislative limit missing.");
                            Act("sitting");
                            Check(sim.RatifyAct(0,Bill(),false)==null,"Additional sitting did not unlock a vote.");
                            Next(2);
                        }
                        Check(R("expedited")==3,"Presidency failed to count actual extra votes.");
                        Crisis();Act("apology");Crisis(false);break;
                    }
                    case 76:
                    {
                        var official=sim.State.Citizens[R("mandateViceroy")];
                        official.Wealth=2;double cash=n.Treasury;Next(7);Crisis();
                        Check(n.Treasury==cash+1 && official.Wealth==1 && R("arrears")==6,"Tribute was not conserved.");
                        official.Wealth=5;Act("audit");Check(official.Wealth==1 && R("receipts")==5,"Estate audit failed.");
                        Next();Act("remit");Crisis(false);Check(R("arrears")==0,"Unforgiven debt.");break;
                    }
                    case 77:
                    {
                        int rival=R("mandateRival");Array.Clear(s.Census.Mood);n.Ministry.Approval=0;
                        Next(4);Check(n.Ministry.Deputy==rival && R("contests")==1,"Challenger failed to take office.");
                        Next(13);Crisis();Act("access");Crisis(false);break;
                    }
                    case 78:
                        n.MealCoverage=1;Next(4);Check(R("kept")==1 && R("stakes")==1,"Pledge failed to raise expectations.");
                        Act("pledge2");Next(4);Crisis();Act("own");Crisis(false);break;
                    case 79:
                    {
                        var citizen=sim.State.Citizens[R("mandateTrainee")];float xp=citizen.Experience;
                        Next(2);Check(citizen.Unit==null && citizen.Experience>xp && R("graduates")==1,"Civilian drill changed employment or awarded no experience.");
                        for(int i=0;i<3;i++){Act("drill");Next(2);}
                        Crisis();Act("furlough");Next(3);Crisis(false);break;
                    }
                    case 80:
                        Next(4);Crisis();Act("trustees");Crisis(false);
                        Next();Act("school");Next();Act("school");Next();Act("power2");Next();Act("school");Next();Act("power4");Next(6);
                        Check(R("civilDays")>=6 && sim.SeatOptions(0).Earned,"Incomplete civilian transfer.");break;
                }
            }
            var a=game.State.Nations[0].Seat;var d=duplicate.State.Nations[0].Seat;
            Check(a.Accounts.SequenceEqual(d.Accounts) && a.Log.SequenceEqual(d.Log) && a.Trust==d.Trust &&
                a.Legitimacy==d.Legitimacy && a.Relations.SequenceEqual(d.Relations),$"Institution {id} diverged after save.");
        }
        foreach(int age in new[]{1,5,9,11,14})
        {
            var sim=Start(67,age);
            Check(sim.DecideSeat(0,"forum")==null && sim.State.Nations[0].Seat.Read("forum")==4+sim.MandateEra(sim.State.Nations[0]),
                $"No forum at age {age}.");
        }
        var corrupt=Start(74);corrupt.State.Nations[0].Seat.Set("shift",8);
        bool rejected=false;
        try{SeatMandateRules.Validate(corrupt.State.Nations[0].Seat);}catch(InvalidDataException){rejected=true;}
        Check(rejected,"A malformed resource index passed validation.");
        CheckMandateReviews(rules);
        Console.WriteLine("Institutions 67–80 · opening save branches, measurable outcomes, crises and recovery, five administration eras and malformed accounts.");
    }
}
