namespace Sovereign.Core;

internal static class SeatGamingChecks
{
    public static void Run(Balance rules)=>Simulation.CheckGamingInstitutions(rules);
}

public sealed partial class Simulation
{
    internal static void CheckGamingInstitutions(Balance rules)
    {
        CheckGamingProjects(rules);
        string[] first=["puzzle","scout","guild","clock","draw","study","venue","chip","call"];
        string[] account=["releases","promotions","joint","finishes","seasons","studies","sessions","generations","releases"];
        string[] invalid=["plan","count","noise","run","round","problem","games","spec","terms"];
        foreach(int age in new[]{0,1,14})
        for(int id=382;id<=390;id++)
        {
            var profiles=rules.Nations.CampaignProfiles(3,42);
            profiles[0]=profiles[0] with {Government=rules.Nations.Governments.Single(p=>p.Value.CatalogueNumber==id).Key,Traits=[]};
            var sim=New(rules,42,profiles,new WorldSettings(Ages:age==0?null:new AgesSettings(age,age)));
            var n=sim.State.Nations[0];
            n.SetTreasury(300);
            foreach(var c in sim.Trials(n)){c.Fatigue=0;c.Happiness=87;}
            int V(string key)=>n.Seat.Read(key);
            void Require(bool ok,string message)
            {
                if(!ok)throw new InvalidOperationException($"Gaming {id}, age {age} · {message}");
            }
            void Decide(string key)
            {
                var choice=sim.SeatOptions(0).Choices.Single(o=>o.Id==key);
                double cash=n.Treasury;
                var problem=sim.DecideSeat(0,key);
                Require(problem==null && n.Treasury==cash-choice.Gold,$"{key} failed · {problem}");
                Require(sim.DecideSeat(0,key)!=null && n.Treasury==cash-choice.Gold,"Repeat charged twice.");
            }
            void DayReview(int days=1)
            {
                for(int i=0;i<days;i++)
                {
                    sim.State.Tick+=(long)(rules.TickRate*rules.SecondsPerDay);
                    sim.InstitutionDay(n);
                    SeatGamingRules.Validate(n.Seat);
                }
            }
            void Reload()
            {
                string save=sim.Save();
                var copy=Load(rules,save);
                Require(copy.Save()==save && copy.SeatOptions(0).Briefing==sim.SeatOptions(0).Briefing,"Ledger or board changed on reload.");
                sim=copy;n=copy.State.Nations[0];
            }
            Decide(first[id-382]);Reload();DayReview();
            switch(id)
            {
                case 382:
                    Require(sim.DecideSeat(0,"release")!=null,"Unverified original published.");
                    DayReview(5);Decide("test");DayReview();
                    Require(V("bugs")>0 && sim.DecideSeat(0,"release")!=null,"Defects ignored.");
                    Decide("fix");DayReview();
                    int original=V("title");Decide("release");
                    Require(original>0 && V("game0")==original && V("plan")==0 && GamingTitle(original).Length>6,"Release catalogue incorrect.");
                    break;
                case 383:
                    sim.State.Citizens[V("trainee")].Fatigue=70;
                    Require(sim.DecideSeat(0,"aim")!=null,"Exhausted trainee.");
                    Decide("break");DayReview();
                    foreach(string skill in new[]{"aim","pair"})
                    {
                        for(int step=0;step<5 && V(skill)<4;step++)
                        {
                            Decide(sim.State.Citizens[V("trainee")].Fatigue>=65?"break":skill);DayReview();
                        }
                    }
                    int graduate=V("trainee");Decide("promote");
                    Require(V("pro0")==graduate && V("count")==1 && V("trainee")==0,"Invalid promotion.");
                    break;
                case 384:
                    Decide("split");DayReview();Decide("joint");
                    Require(V("peak")>0 && V("repeat")==2,"Audience or rest missing.");
                    DayReview();Require(sim.DecideSeat(0,"joint")!=null,"Second broadcast too soon.");
                    DayReview();Require(V("noise")==4,"Idle audience did not recover.");
                    Decide("solo");Require(V("noise")==0 && V("solo")==1,"Solo recovery missing.");
                    break;
                case 385:
                    n.Production[(int)Resource.Wood]=0;DayReview(3);
                    Require(V("misses")==1 && V("finishes")==0,"Existing inventory counted as production.");
                    Decide("practice");DayReview();Decide("relay");
                    n.Production[(int)Resource.Food]=2;DayReview();
                    n.Production[(int)Resource.Wood]=2;DayReview(2);
                    Require(V("relay")==3 && V("run")==0,"Timed production legs failed.");
                    break;
                case 386:
                    for(int k=0;k<5 && V("bonus2")<30;k++){Decide("camp");DayReview();}
                    Decide("fixtures");DayReview();
                    int premier=V("side"+V("lower")),challenger=V("side"+V("upper"));
                    Decide("playoff");
                    Require(V("up")==1 && V("side"+V("lower"))==challenger && V("side"+V("upper"))==premier,"Division swap failed.");
                    DayReview();Decide("season");Require(V("round")==1,"League failed to retain division places.");
                    break;
                case 387:
                    Decide("answer"+V("problem"));Require(V("losses")==1 && V("duration")==0,"Incorrect tactic succeeded.");
                    DayReview();Decide("study");DayReview();
                    Decide("answer"+(1+V("problem")%3));Require(V("duration")>=5 && V("learned")>0,"Doctrine missing.");
                    Reload();DayReview(10);
                    Require(V("duration")==0,"Doctrine failed to expire.");break;
                case 388:
                    Decide("social");DayReview();
                    int guests=sim.Trials(n).Count(ScienceWilling);Decide("session");
                    Require(V("social")>0 && V("skill")+V("social")==guests,"Double-counted audience.");
                    DayReview();Decide("service");Require(V("wear")==0 && V("crowd")==0,"Wear persisted.");
                    break;
                case 389:
                    float wood=n.Amount(Resource.Wood),stone=n.Amount(Resource.Stone);
                    for(int k=0;k<3;k++){Decide("batch");DayReview();}
                    Require(n.Amount(Resource.Wood)==wood-6 && n.Amount(Resource.Stone)==stone-3,"Hardware inputs not consumed.");
                    Decide("ship");DayReview();Decide("performance");DayReview();Decide("batch");DayReview();
                    Require(sim.DecideSeat(0,"batch")!=null,"Heat limit ignored.");
                    Decide("cool");DayReview();Decide("batch");DayReview();Decide("ship");
                    Require(V("models")==3 && V("shipped")==2,"Product generation mismatch.");
                    break;
                case 390:
                    float Personal()=>sim.Trials(n).Sum(c=>c.Wealth);
                    float prior=Personal();
                    Decide("share");Require(Math.Abs(Personal()-prior-4)<.001,"Unfunded publishing advance.");
                    DayReview(6);Reload();Decide("publish");
                    Require(Math.Abs(Personal()-prior-9)<.001 && V("game0")>0,"Wrong licence payment.");
                    DayReview();Decide("buy");sim.State.Citizens[V("developer")].Fatigue=82;
                    DayReview(13);Require(V("terms")==0 && V("defaults")==1 && V("releases")==1,"Missed deadline created a release.");
                    break;
            }
            Require(V(account[id-382])>0,"Missing completion counter.");Reload();
            n.Seat.Set(invalid[id-382],99);
            bool refused=false;
            try{SeatGamingRules.Validate(n.Seat);}catch(InvalidDataException){refused=true;}
            Require(refused,"Invalid register accepted.");
        }
        Console.WriteLine("Gaming institutions 382–390 · 27 starts, release, promotion, audience, timing, league, tactics, venue, hardware, licence and reload scenarios.");
    }
}
