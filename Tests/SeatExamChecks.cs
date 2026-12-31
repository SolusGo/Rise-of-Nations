namespace Sovereign.Core;

internal static class SeatExamChecks
{
    public static void Run(Balance rules)=>Simulation.CheckExamInstitutions(rules);
}

public sealed partial class Simulation
{
    internal static void CheckExamInstitutions(Balance rules)
    {
        static void Check(bool valid,string why){if(!valid)throw new InvalidOperationException("Civil service · "+why);}
        var profiles=rules.Nations.CampaignProfiles(3,42);
        profiles[0]=profiles[0] with {Government=Government.Meritocracy,Traits=[]};
        foreach(int era in new[]{0,1,5,9,12,16})
        {
            var sim=New(rules,42,profiles,new WorldSettings(Ages:era==0?null:new AgesSettings(era,era)));
            var n=sim.State.Nations[0];n.SetTreasury(200);var s=n.Seat;
            int R(string key)=>s.Read(key);
            void Act(string action)
            {
                double gold=n.Treasury;
                var option=sim.SeatOptions(0).Choices.Single(o=>o.Id==action);
                Check(sim.DecideSeat(0,action)==null && n.Treasury==gold-option.Gold,$"{action} · {option.Problem}");
                Check(sim.DecideSeat(0,action)!=null,"repeated sitting");
            }
            void Dawn(int days=1)
            {
                while(days-->0)
                {
                    sim.State.Tick+=(long)(rules.SecondsPerDay*rules.TickRate);
                    sim.InstitutionDay(n);SeatExamRules.Validate(s);
                }
            }
            var role=Portfolio.GovernmentAffairs;
            var voters=sim.ReviewRoster(0).Where(c=>AvailableMinister(n,c)).ToArray();
            Check(voters.Length>1,"need multiple applicants");
            Check(sim.AssignMinister(0,role,voters[0].Id,true)!=null,"interim bypass");
            sim.FillCabinet(n,true);Check(n.Ministry.Cabinet.Count==0,"automatic bypass");
            Act("papers");Dawn();Act("tuition");Dawn();Act("sit-"+(int)role);
            string saved=sim.Save();
            var restored=Load(rules,saved);Check(restored.Save()==saved,"exam ranking lost on reload");
            var id=R("candidate0");
            Check(id>0 && R("mark0")>=50 && R("mark0")>=R("mark1"),"invalid shortlist");
            Check(sim.AssignMinister(0,Portfolio.Education,id)!=null,"wrong portfolio accepted");
            var clone=restored.State.Nations[0];
            if(clone.Seat.Read("tied")==1)
            {
                restored.State.Tick+=(long)(rules.SecondsPerDay*rules.TickRate);
                Check(restored.DecideSeat(0,"appeal")==null,"review failed");
            }
            restored.FillCabinet(clone,true);
            Check(clone.Ministry.Cabinet.ContainsKey(role) && clone.Seat.Read("appointments")==1,"automatic appointment");
            Dawn(R("expires")-sim.Day);Check(sim.AssignMinister(0,role,id)!=null && R("lapses")==1,"expired result");
            Check(sim.SeatOptions(0).Crisis!=null,"vacancy failed to cause backlog");
            Act("sit-"+(int)role);Dawn();
            Check(R("candidate1")>0,"two finalists needed");
            s.Set("mark1",R("mark0"));s.Set("tied",1);
            Check(sim.AssignMinister(0,role,R("candidate0"))!=null,"tie bypass");
            Act("appeal");Dawn();
            int winner=R("candidate0");Act("appoint-"+winner);
            Check(n.Ministry.Cabinet[role].Citizen==winner && R("unfilled")==0 && R("subject")==0 && R("appointments")==1,"commission");
            sim.FillCabinet(n,true);
            Check(n.Ministry.Cabinet[role].Citizen==winner,"a reshuffle displaced a qualified incumbent");
            var probation=new RuralTrial(Load(rules,sim.Save()));
            probation.Sim.State.Citizens[winner].Fatigue=80;
            probation.Next();probation.Need(probation.R("service")==0,"Fatigued service counted.");
            probation.Act("supervision");
            var replay=new RuralTrial(Load(rules,probation.Sim.Save()));
            foreach(var side in new[]{probation,replay})
            {
                var office=side.N.Ministry.Cabinet[role];side.Next(3);side.Act("reviewService");
                side.Need(side.R("auditRole")==0&&side.R("audits")==1&&side.N.Ministry.Cabinet[role].Experience>office.Experience,
                    "Supervised practice did not finish.");
            }
            Check(probation.S.Accounts.SequenceEqual(replay.S.Accounts)&&probation.N.Ministry.Cabinet[role]==replay.N.Ministry.Cabinet[role],"Probation diverged.");
            Dawn();foreach(var c in voters)c.AgentMission=123;
            Act("sit-"+(int)role);Check(R("vacancy")==1 && R("subject")==0,"empty register");
            foreach(var c in voters)c.AgentMission=0;
            Dawn();Act("papers");Dawn();Act("route");Dawn();Act("tuition");Dawn();Act("sit-"+(int)role);
            Check(R("candidate0")>0 && R("mark0")>=60 && R("vacancy")==0,"practical retest");
            if(R("tied")!=0){Dawn();Act("appeal");}
            Check(sim.AssignMinister(0,role,R("candidate0"),true)==null && R("appointments")==2,"qualified interim");
            Check(Load(rules,sim.Save()).State.Nations[0].Ministry.Cabinet[role].InterimUntil>sim.Day,"lost interim term");
            s.Set("subject",26);
            bool rejected=false;
            try{SeatExamRules.Validate(s);}catch(InvalidDataException){rejected=true;}
            Check(rejected,"invalid office accepted");
        }
        Console.WriteLine("Examination State · six starts, selection, challenged marks, interim and automatic appointments, vacancies, expiry and persistence.");
    }
}
