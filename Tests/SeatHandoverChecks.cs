namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void CheckHandovers(Balance rules)
    {
        int actions=0,abstentions=0;
        int warnings=0,finalDays=0;
        var records=new HashSet<string>();
        var words=new HashSet<string>();
        for(int id=18;id<=765;id++)
        {
            var first=RuralStart(rules,id,local:id%2==0);
            var country=first.State.Nations[0];var term=country.Ministry.Current!;
            var entry=term.Register!;
            if(entry?.Handover is not {} start||start.Invalid()||!records.Add(start.Commitments)||start.Commitments=="")
                throw new InvalidOperationException($"Missing or repeated handover for #{id}.");
            if(id>=121)
            {
                var book=OfficeBook.For(id)!;
                if(book.Number!=id||book.Government!=country.Profile!.Government||book.Ceremony!=term.Ceremony||
                    book.Fields.Count is <3 or >6||book.Fields.Select(f=>f.Key).Distinct().Count()!=book.Fields.Count||
                    string.IsNullOrWhiteSpace(book.Vow)||book.Succession!=rules.Nations.Governments[book.Government].Succession)
                    throw new InvalidOperationException($"Office book mismatch #{id} ({term.Ceremony}, {book.Ceremony}, {book.Succession}).");
            }
            string seed=first.Save();
            var manual=Load(rules,seed);var auto=Load(rules,seed);
            int count=0;
            for(int i=0;i<8;i++)
            {
                // Give only one side authority to apply the recommended action.
                // Both campaigns otherwise use the same civilian and economic rules.
                var a=manual.State.Nations[0];var b=auto.State.Nations[0];
                if(id>=225 && OfficeBook.For(id) is {} form && form.LastOrderDay(a.Seat)>=manual.Day)
                {
                    int due=form.LastOrderDay(a.Seat);
                    var alert=manual.NationalBulletins(false).Single(x=>x.Title=="Review · "+form.Title);
                    if(alert.Route!=BulletinRoute.Government||alert.Deadline!=due||
                        alert.Group!=(due<=manual.Day+1?BulletinGroup.Petition:BulletinGroup.Dispatches))
                        throw new InvalidOperationException($"Deadline misrouted #{id}.");
                    warnings++;if(due==manual.Day)finalDays++;
                }
                var board=manual.SeatOptions(0);var pick=manual.RecommendDecision(a,board,out _);
                if(pick!=null)
                {
                    if(manual.DecideSeat(0,pick.Id)!=null)throw new InvalidOperationException($"Manual decision rejected #{id}.");
                    count++;actions++;
                }
                else abstentions++;
                b.Seat.DelegateActions=true;auto.RunDelegation(b,auto.SeatOptions(0));b.Seat.DelegateActions=false;
                if(manual.Save()!=auto.Save())throw new InvalidOperationException($"Delegated decision differs #{id}, day {manual.Day}, {pick?.Id}.");
                for(int step=0;step<(int)(rules.TickRate*rules.SecondsPerDay);step++){manual.Advance();auto.Advance();}
                if(i%4!=3)continue;
                string state=manual.Save();
                if(auto.Save()!=state)throw new InvalidOperationException($"Daily replay differs #{id}, day {manual.Day}.");
                manual=Load(rules,state);auto=Load(rules,state);
            }
            // Replace the founder on a controlled census and compare both term records.
            var cabinet=country.Ministry;
            if(id==29)country.Seat.Set("service",27);
            country.Seat.Census.Begin();country.Seat.Census.Add(first.Trials(country).First(),PoliticalInterest.Commerce);
            country.Leader=country.Leader! with{NextDay=first.Day};
            if(id==29)
            {
                first.ReviewLeadership();
                var registered=cabinet.Current!.Register!;
                if(registered.Handover is not {Adults:1,Interests.Commerce:1} arrived||
                    !arrived.Commitments.Contains("27 days")||cabinet.History[^1].Register!.Handover!=start)
                    throw new InvalidOperationException("Transition lost the inherited service or electorate.");
                country.Seat.Set("service",0);country.Seat.Census.Begin();
                if(Load(rules,first.Save()).State.Nations[0].Ministry.Current!.Register!=registered)
                    throw new InvalidOperationException("Historical census changed with the live population.");
            }
            if(id>=56)
            {
                // Move the term forward with outstanding business, including an
                // unpaid contract, two inclusive hearings and a dawn collection.
                var g=new RuralTrial(first);
                string? label=null,deadline=null,summary=null;
                int offset=0;
                switch(id)
                {
                    case 81:
                        g.First("sign-");g.S.Reserve=500;g.Next();
                        summary="Settlement pressure 1";
                        break;
                    case 101:
                        g.Act("feast");label="Family negotiations";deadline="meeting";
                        summary="Feast closes day "+g.R(deadline);
                        break;
                    case 112:
                        g.Act("archive");label="Household vow";deadline="vow";
                        summary="Vow due day "+g.R(deadline);
                        break;
                    case 120:
                        g.Act("envoy");g.Next();g.Act("give");label="Reciprocal gift";deadline="due";offset=1;
                        summary="Return due day "+g.R(deadline);
                        break;
                    case 155:
                        g.Act("assembly");label="Council adjournment";deadline="meeting";
                        summary="Meeting ends day "+g.R(deadline);
                        break;
                    case 122:
                        g.Act("house0");g.Output(1);g.Next();g.Act("relief-family");
                        summary="Relief #"+g.R("holdStandby");
                        break;
                    default:
                        g.First("");
                        break;
                }
                var expected=OfficeHandover.Capture(g.S,id).Commitments;
                g.Need(summary==null||expected.Contains(summary),"Unrecorded obligation "+summary);
                country.Leader=country.Leader! with{NextDay=first.Day};
                first.ReviewLeadership();
                var restored=new RuralTrial(Load(rules,first.Save()));
                foreach(var t in new[]{g,restored})
                {
                    t.Need(t.N.Ministry.Current!.Register!.Handover?.Commitments==expected&&
                        t.N.Ministry.History[^1].Register!.Handover==start,"Transition altered active or archived business.");
                    if(label==null)continue;
                    string before=t.Sim.Save();
                    var warning=t.Sim.NationalBulletins(false).Single(x=>x.Title==label);
                    t.Need(warning.Route==BulletinRoute.Government&&warning.Deadline==t.R(deadline!)-offset&&
                        warning.Group==BulletinGroup.Petition&&before==t.Sim.Save(),"Incorrect deadline after succession.");
                    t.Next(warning.Deadline-t.Sim.Day);
                    t.Need(t.Sim.NationalBulletins(false).Any(x=>x.Title==label&&x.Deadline==t.Sim.Day),"Missing final day.");
                    t.Next();
                    t.Need(!t.Sim.NationalBulletins(false).Any(x=>x.Title==label),"Expired hearing still visible.");
                }
                g.Need(first.Save()==restored.Sim.Save(),"Resumed transfer diverged.");
            }
            var rule=rules.Nations.Governments[country.Profile!.Government];
            if(!words.Add(term.Ceremony))throw new InvalidOperationException("Repeated accession ceremony for #"+id);
            Console.WriteLine(string.Join("|","Office",id,rule.Name,term.Title,rule.Succession,term.Ceremony,count,
                string.Join(" · ",rule.SignatureTraits.Select(x=>rules.Nations.Traits[x].Name))));
        }
        foreach(var (number,key) in new[]{(225,"integration"),(390,"terms"),(393,"turn"),(398,"selected")})
        {
            var book=OfficeBook.For(number)!;
            var seat=RuralStart(rules,number).State.Nations[0].Seat;
            seat.Set("due",17);seat.Set(key,1);
            if(book.LastOrderDay(seat)!=17)throw new InvalidOperationException("Lost inclusive closing date.");
            seat.Set(key,0);
            if(book.LastOrderDay(seat)!=0)throw new InvalidOperationException("Stale closing date.");
        }
        if(warnings==0||finalDays==0)throw new InvalidOperationException("Closing reminders never observed.");
        Console.WriteLine($"Government reminders · {warnings} dated reviews, {finalDays} final days.");
        var migration=RuralStart(rules,34);
        var termToCheck=migration.State.Nations[0].Ministry.Current!;
        var original=termToCheck.Register!;
        termToCheck.Register=original with{Handover=null};
        if(Load(rules,migration.Save()).State.Nations[0].Ministry.Current!.Register?.Handover!=null)
            throw new InvalidOperationException("Missing historical handover was reconstructed.");
        foreach(var bad in new[]{original.Handover! with{Adults=-1},original.Handover! with{Coalition=9},
            original.Handover! with{Laws=21},original.Handover! with{Commitments=new string('A',201)}})
        {
            termToCheck.Register=original with{Handover=bad};
            bool refused=false;
            try{Load(rules,migration.Save());}catch(InvalidDataException){refused=true;}
            if(!refused)throw new InvalidOperationException("Invalid accession evidence was accepted.");
        }
        Console.WriteLine($"Handover · {records.Count} snapshots, {words.Count} ceremonies, 710 transfers, {actions} decisions, {abstentions} abstentions. Matched eight days each.");
    }
}
