using Sovereign.Core;

internal static class SeatEvolutionChecks
{
    public static void Run(Balance rules)
    {
        static void Expect(bool ok,string detail)
        {
            if(!ok)throw new InvalidOperationException(detail);
        }
        var forms=new HashSet<string>();
        int rows=0;
        foreach(var (id,rule) in rules.Nations.Governments)
        {
            int sequence=rule.CatalogueNumber;
            forms.Clear();
            for(int age=0;age<=16;age++)
            {
                string context=InstitutionalHistory.Form(rule,age,true);
                string explanation=InstitutionalHistory.Interpretation(rule,age,true);
                Expect(context.Length>0 && explanation.Length>0 && InstitutionalHistory.Form(rule,age,false)==rule.Name &&
                    InstitutionalHistory.Interpretation(rule,age,false)==rule.Mechanic,$"Invalid context #{sequence}, Age {age}.");
                if(age>0)forms.Add(context);
            }
            Expect(forms.Count==(sequence==381?16:5),$"Insufficient periods for #{sequence}.");
            var options=InstitutionalHistory.StudiesFor(id,rule).ToArray();
            Expect(options.Length>0 && options.All(d=>d.Eligibility=="group/"+rule.Group || d.Eligibility=="government/"+id),
                $"Wrong research preview for #{sequence}.");
            var site=SeatFacilities.All[sequence];
            Expect(InstitutionalHistory.ResearchFor(site)?.Id==AgeBook.Current.Unlocks.GetValueOrDefault(site.Host),
                $"Wrong site prerequisite for #{sequence}.");
            rows++;
        }
        Expect(rows==765,"Incomplete roster.");
        var cap=new AgesSettings(5,8);
        Expect(InstitutionalHistory.Range(4,cap)=="Before start" && InstitutionalHistory.Range(5,cap)=="" &&
            InstitutionalHistory.Range(8,cap)=="" && InstitutionalHistory.Range(9,cap)=="Beyond ceiling" &&
            InstitutionalHistory.Range(16,null)=="Illustration","Invalid timeline boundaries.");
        Expect(InstitutionalHistory.DesignPreview(4)=="" && InstitutionalHistory.DesignPreview(5).Length>0 &&
            InstitutionalHistory.DesignPreview(10).Length>0 && InstitutionalHistory.DesignPreview(15)=="","Unsupported design bonus.");

        var identity=Government.EsportOrganization;
        var team=rules.Nations.Governments[identity];
        Expect(InstitutionalHistory.Form(team,1,true)=="Tribal competitive games" &&
            InstitutionalHistory.Form(team,13,true)=="Professional digital esports" &&
            InstitutionalHistory.Form(team,16,true)=="Civilisation-wide virtual competition","Circuit history changed.");
        foreach(var options in new AgesSettings?[]{null,new(1,1),new(1,16),new(13,16),new(16,16)})
        {
            Simulation Start(bool modern)
            {
                var profiles=rules.Nations.CampaignProfiles(3,42);
                profiles[0]=profiles[0] with {Government=identity,Traits=[],Anachronistic=modern};
                return Simulation.New(rules,42,profiles,WorldSettings.Standard with {Ages=options});
            }
            var game=Start(false);
            var other=Start(true);
            var n=game.State.Nations[0];
            string before=game.Save();
            var plan=SeatFacilities.All[381];
            if(game.HasAges)
            {
                var gate=game.Availability(0,"",plan.Host);
                var required=InstitutionalHistory.ResearchFor(plan)!;
                if(required.Age>options!.Ceiling)
                    Expect(gate.State==AccessState.AboveCeiling,"Project bypassed the Age ceiling.");
                else if(!n.Research.Completed.Contains(required.Id))
                    Expect(!gate.Allowed,"Timeline unlocked a modern facility.");
                foreach(var study in InstitutionalHistory.StudiesFor(identity,team))
                    Expect(game.Eligible(0,study) && game.Availability(0,study.Id).State!=AccessState.Unavailable,
                        "Timeline suggested an ineligible discovery.");
            }
            Expect(before==game.Save(),"Preview altered the saved simulation.");
            static string[] Orders(Simulation s)=>s.SeatOptions(0).Choices.Select(c=>$"{c.Id} {c.Gold} {c.Problem}").ToArray();
            Expect(Orders(game).SequenceEqual(Orders(other)) &&
                n.Research.Completed.SequenceEqual(other.State.Nations[0].Research.Completed),"Presentation changed capabilities.");
            var signing=game.SeatOptions(0).Choices.First(x=>x.Id.StartsWith("sign-",StringComparison.Ordinal) && x.Problem==null);
            string? result=game.DecideSeat(0,signing.Id);
            Expect(result==null && n.Seat.Read("player0")>0,"Circuit failed to sign an opening player.");
            var replay=Simulation.Load(rules,other.Save());
            Expect(replay.State.Nations[0].Profile?.Anachronistic==true && replay.CurrentAge(0)==(options?.Start??0) &&
                replay.State.Nations[0].Seat.Number==381,"Reload changed the selected identity or Age.");
        }
        Console.WriteLine($"Institutional previews checked {rows} governments, five historical periods, all circuit Ages and Classic mode.");
    }
}
