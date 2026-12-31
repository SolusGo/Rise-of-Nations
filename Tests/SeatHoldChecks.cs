namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void CheckHold(Balance rules)
    {
        foreach(int age in new[]{1,5,9,11,14,0})
        {
            var g=new RuralTrial(RuralStart(rules,122,age:age,local:age is 1 or 9 or 14));
            Array.Clear(g.N.Production);
            g.Output(.5f);
            g.Need(g.Sim.SeatOptions(0).Choices.Single(x=>x.Id=="house0").Priority<9,"Fractional shift forecast.");
            g.Act("house0");g.Next();
            g.Need(g.R("duty")==0&&g.R("holdMissed")==1&&g.R("strain")==1,"Fractional production provided full credit.");
            g.Need(g.Sim.NationalBulletins(false).Any(x=>x.Title=="Unpaid household duty"&&x.Deadline==g.Sim.Day),
                "Unpaid duty missing from petitions.");
            g.Output(1);g.Act("house1");g.Next();
            g.Need(g.R("duty")==1&&g.R("holdMissed")==2,"Mining covered without production.");
            g.N.Production[(int)Resource.Stone]=.5f;g.N.Production[(int)Resource.Iron]=.5f;
            g.Act("house2");g.Next();
            g.Need(g.R("duty")==3&&g.R("holdMissed")==4,"Guard covered without a soldier.");
            g.Act("granary");
            int amount=4+g.Sim.MandateEra(g.N);
            g.Need(g.R("stores")==amount,"Wrong Age allowance.");
            g.Next();
            g.Need(g.R("holdCovered")==4&&g.R("stores")==amount-1&&g.R("complete")==0,
                "Compensated guard earned service or debited twice.");
            g.Act("priority2");Array.Clear(g.N.Production);g.S.Set("stores",1);
            float Mood(int role)=>g.Sim.State.Citizens[g.R("house"+role)].Happiness;
            float food=Mood(0),watch=Mood(2);g.Next();
            g.Need(g.R("holdMissed")==3&&g.R("holdCovered")==4&&g.R("stores")==0&&
                Mood(2)==watch&&Mood(0)==Math.Max(0,food-2),"Reserve protected the wrong speaker.");
            g.Next(2);g.Warning();g.Act("granary");g.Warning(false);
            g.Output(1);g.N.Production[(int)Resource.Stone]=1;
            var guard=g.Sim.TrialRanks(0,1,g.N.Capital+new Point(0,8),UnitKind.Infantry,1)[0];
            g.Next(4);
            g.Need(g.R("duty")==7&&g.R("complete")==4&&g.Sim.SeatOptions(0).Earned&&
                !g.Sim.NationalBulletins(false).Any(x=>x.Title=="Unpaid household duty"),"Four complete reviews or alert clearance.");
            guard.UnpaidServiceDays=1;g.Next();
            g.Need(g.R("complete")==4&&g.R("holdCovered")==4,"Unpaid soldier covered the watch.");
            guard.UnpaidServiceDays=0;
            var roll=g.Sim.Trials(g.N).ToDictionary(c=>c.Id,c=>c.Wealth);
            double treasury=g.N.Treasury;
            g.Act("relief-family");int spare=g.R("holdStandby");
            int fee=g.S.Log.Last(x=>x.Decision!=null).Decision!.Fee;
            g.Need(spare>0&&g.N.Treasury==treasury-fee&&g.Sim.State.Citizens[spare].Wealth==roll[spare]+fee,
                "Relief fee was lost or created.");
            string live=g.Sim.Save();
            var copy=new RuralTrial(Load(rules,live));
            foreach(var t in new[]{g,copy})
            {
                t.Sim.State.Citizens[t.R("house1")].Health=0;
                t.Next();
                t.Need(t.R("house1")==spare&&t.R("holdStandby")==0&&t.R("holdSuccessions")==1,
                    "Relief speaker did not take over.");
                t.Sim.State.Citizens[t.R("house2")].Health=0;t.Next();
                t.Need(t.R("house2")==0&&t.R("holdSuccessions")==1,"One oath covered two vacancies.");
            }
            g.Need(g.Sim.Save()==copy.Sim.Save(),"Hold replay diverged.");
            var crown=new RuralTrial(Load(rules,live));var founder=crown.N.Ministry.Current!.Register!.Handover;
            crown.N.Leader=crown.N.Leader! with{NextDay=crown.Sim.Day};crown.Sim.ReviewLeadership();
            var term=Load(rules,crown.Sim.Save()).State.Nations[0].Ministry;
            crown.Need(term.Current!.Register!.Handover!.Commitments.Contains("Relief #"+spare)&&
                term.History[^1].Register!.Handover==founder,"New ruler lost the household oath.");
            var merged=new RuralTrial(Load(rules,live));
            var first=merged.Sim.State.Citizens[merged.R("house0")];var second=merged.Sim.State.Citizens[merged.R("house1")];
            first.Household=second.Household=500000;merged.Next();
            merged.Need(merged.R("house0")==first.Id&&merged.R("house1")==spare,"Merged family served twice.");
            // Start both sides with the same active oath after a reload.
            // Restore output after five days of shortages with a mid-crisis save.
            var direct=new RuralTrial(Load(rules,live));
            var delegated=new RuralTrial(Load(rules,live));
            int authorised=0;
            for(int review=0;review<8;review++)
            {
                foreach(var side in new[]{direct,delegated})
                {
                    Array.Clear(side.N.Production);
                    if(review>=5){side.Output(1);side.N.Production[(int)Resource.Iron]=1;}
                    side.Next();
                }
                var pick=direct.Sim.RecommendDecision(direct.N,direct.Sim.SeatOptions(0),out _);
                if(pick!=null){direct.Act(pick.Id);authorised++;}
                delegated.S.DelegateActions=true;
                delegated.Sim.RunDelegation(delegated.N,delegated.Sim.SeatOptions(0));
                delegated.S.DelegateActions=false;
                string state=direct.Sim.Save();
                direct.Need(state==delegated.Sim.Save(),"Household delegation diverged on review "+review);
                if(review!=2)continue;
                direct=new RuralTrial(Load(rules,state));delegated=new RuralTrial(Load(rules,state));
            }
            direct.Need(authorised>0,"No shortage response in paired hold trial.");
            Console.WriteLine($"Mountain Hold · age {age} · shift thresholds, compensation, succession, recovery and eight matched reviews with {authorised} decisions passed.");
        }
        foreach(var bad in new[]{"holdFirst","holdCovered","holdStandby"})
        {
            var trial=new RuralTrial(RuralStart(rules,122));trial.Act("house0");
            trial.S.Set(bad,bad=="holdStandby"?trial.R("house0"):bad=="holdFirst"?3:2);
            bool refused=false;
            try{Load(rules,trial.Sim.Save());}catch(InvalidDataException){refused=true;}
            trial.Need(refused,"Invalid "+bad+" accepted.");
        }
        Console.WriteLine("Invalid reserve priority, unassigned compensation and duplicate relief speaker rejected.");
    }
}
