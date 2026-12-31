using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void EditorialDesk(Nation n,SeatBoard b,int grade)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        Citizen? Person(string key)=>ScienceFellow(n,V(key));
        IEnumerable<Citizen> Staff()=>Trials(n).Where(c=>ScienceWilling(c)&&c.Fatigue<60);
        IEnumerable<Citizen> Nearby(Point at)=>Staff().Where(c=>c.Position.DistanceTo(at)<=22+grade*6&&SameShore(c.Position,at));
        void Note(string message)=>b.Describe(b.Title,b.Briefing+"\n"+message);
        HistoricalEvent? RecordAt(int index)=>index>0&&index<=State.History.Count&&State.History[index-1].Nation==n.Id?State.History[index-1]:null;
        switch(s.Number)
        {
            case 426 when V("debate")>0:
            {
                var reader=Nearby(n.Capital).MinBy(c=>c.Happiness);
                b.Offer("letters","Print readers’ letters",
                    $"Give {reader?.PersonalName??"a resident"} a voice on the last edition. End the debate early, gain five happiness and resolve one outstanding correction.",1,
                    reader==null||RecordAt(V("last"))==null?"Needs an open issue and a local reader.":null,
                    V("errors")>0?12:0,()=>{
                        reader!.Happiness=Math.Min(100,reader.Happiness+5);s.Set("debate",0);
                        s.Set("errors",Math.Max(0,V("errors")-1));s.Add("letters",1);return reader.PersonalName+" answered the front page.";
                    });
                break;
            }
            case 427 when Person("creator") is {} creator:
                b.Offer("residual","Pay for a repeat airing",
                    $"Pay {creator.PersonalName} two gold during the active show. Retain the slot for an extra day and rest the creator for ten fatigue. One repeat per contract.",2,
                    V("slot")==0||V("repeat")>0||V("contract")<2?"Needs a live show with two contract days left and no prior repeat.":null,
                    creator.Fatigue>40||V("booked")==0?10:0,()=>{
                        creator.Wealth+=2;creator.Fatigue=Math.Max(0,creator.Fatigue-10);s.Add("slot",1);s.Set("repeat",1);s.Add("repeats",1);
                        return "A repeat airing protects the audience without using a new booking.";
                    });
                break;
            case 428 when V("charter")>0:
            {
                var speaker=Staff().MinBy(c=>c.Happiness);
                b.Offer("hearing","Hold a listener hearing",
                    $"Spend two programme hours on {speaker?.PersonalName??"a listener"} and retire one bias complaint. This closes the schedule without earning a balanced cycle.",1,
                    V("hours")!=2||V("bias")==0||speaker==null?"Needs an existing complaint, one unused slot and an available listener.":null,
                    V("bias")>1?14:0,()=>{
                        s.Set("hours",0);s.Add("bias",-1);s.Add("hearings",1);speaker!.Happiness=Math.Min(100,speaker.Happiness+4);
                        return speaker.PersonalName+" spoke at the hearing.";
                    });
                break;
            }
            case 429 when InstitutionSite(n,V("tower")) is {} site:
            {
                var engineer=Nearby(site.Position).MinBy(c=>c.Fatigue);int radius=24+grade*12+V("boost")*16;
                var outpost=State.Settlements.Values.Where(t=>MissionStop(n,t.Id)!=null&&t.Center.DistanceTo(site.Position)>radius&&
                    t.Center.DistanceTo(site.Position)<=radius+26+4*grade).MinBy(t=>t.Center.DistanceTo(site.Position));
                if(V("line")>0)Note($"Portable link to {MissionStop(n,V("relayTown"))?.Name??"vacant"} · {V("line")} days.");
                b.Offer("portable","Build a directional relay",
                    $"Use three timber at the mast. {engineer?.PersonalName} gains eight fatigue. Reach {outpost?.Name??"one nearby uncovered district"} for {4+grade} reviews.",0,
                    V("line")>0||outpost==null||engineer==null?"Needs a rested engineer and a district just beyond range.":
                    !CanPayNearby(n.Id,new(){[R.Wood]=3},site.Position)?"Supply three local timber.":null,9,()=>{
                        SpendNear(n.Id,R.Wood,3,site.Position);engineer!.Fatigue+=8;s.Set("line",4+grade);s.Set("relayTown",outpost!.Id);
                        return outpost.Name+" acquired a temporary connection.";
                    });
                break;
            }
            case 430 when RecordAt(V("story")) is {} story:
            {
                var respondent=story.Kind switch
                {
                    HistoricalEventKind.LeftOffice=>ScienceFellow(n,story.Subject),
                    HistoricalEventKind.Fiscal=>ScienceFellow(n,n.Leader?.Citizen??0),
                    HistoricalEventKind.IndustrialAir=>Staff().FirstOrDefault(c=>c.Workplace==story.Subject),
                    _=>MissionStop(n,story.Subject) is {} region?Staff().FirstOrDefault(c=>AtHomeIn(c,region)):null
                };
                b.Offer("respond","Invite an on-the-record response",
                    $"Record a willing statement from {respondent?.PersonalName??"the subject"}. The respondent gains five happiness. The statement cannot serve as independent evidence.",1,
                    V("response")!=0||respondent==null?"One response by a local resident, employee, fiscal leader or former official.":null,
                    V("evidence")==1?10:0,()=>{
                        respondent!.Happiness=Math.Min(100,respondent.Happiness+5);s.Set("response",respondent.Id);s.Add("replies",1);
                        Minute(n,"Right of reply",respondent.PersonalName+" replied to "+story.Name+".",1);return "The evidence requirement remains unchanged.";
                    });
                break;
            }
            case 431 when Person("director") is {} director:
            {
                var editor=Nearby(director.Position).Where(c=>c!=director).MaxBy(c=>Creativity(c.Id));
                b.Offer("editor","Hire a second editor",
                    $"Pay {editor?.PersonalName??"a local editor"} two gold and eight fatigue to save a day on {director.PersonalName}’s film.",2,
                    V("edit")==0||V("editor")!=0||editor==null?"Needs unfinished work and an available second editor.":null,
                    V("edit")>=2?11:0,()=>{
                        editor!.Wealth+=2;editor.Fatigue+=8;s.Add("edit",-1);s.Set("editor",editor.Id);s.Add("cuts",1);return "The assembly cut is one day closer to release.";
                    });
                break;
            }
            case 432 when V("bid")>0:
            {
                var buyer=State.Nations.FirstOrDefault(x=>x.Id+1==V("buyer")&&ValidParties(n.Id,x.Id)&&x.Computer&&!MayFight(n.Id,x.Id)&&
                    !TradeRestricted(n.Id,x.Id)&&LiveTreaties(n.Id,x.Id,TreatyKind.ResearchPact).Any()&&Attitude(x.Id,n.Id).Trust>=40);
                var dispatch=RecordAt(V("story"));
                b.Offer("courtesy","Waive the subscription fee",
                    $"Give the agreed dispatch to {buyer?.Name??"a consenting partner"} for three diplomatic trust. Waive all proceeds and sales credit.",0,
                    buyer==null||dispatch==null?"The partner must still be willing to receive this dispatch.":null,
                    buyer!=null&&buyer.Treasury<24?13:0,()=>{
                        Minute(buyer!,"Courtesy dispatch",dispatch!.Name+" · "+dispatch.Cause,1);
                        ChangeRelation(buyer!.Id,n.Id,3,0,"Licensed courtesy dispatch");
                        s.Set("last",V("story"));s.Set("story",0);s.Set("buyer",0);s.Set("bid",0);s.Add("gifts",1);
                        return "The report was shared free of charge.";
                    });
                break;
            }
            case 433 when V("topic")!=0:
            {
                var facilitator=Staff().MaxBy(c=>c.Happiness);
                b.Offer("chair","Appoint a discussion chair",
                    $"Pay {facilitator?.PersonalName??"a volunteer"} two gold. For each remaining discussion day they reduce heat by two at six fatigue while rested.",2,
                    V("chair")!=0||facilitator==null?"One willing chair per thread.":null,
                    V("topic")==2&&V("days")>=2?13:0,()=>{
                        facilitator!.Wealth+=2;s.Set("chair",facilitator.Id);return facilitator.PersonalName+" took the chair.";
                    });
                break;
            }
            case 434 when V("guest")>0:
            {
                var guest=Person("guest");var host=Person("host");
                b.Offer("preview","Arrange a joint preview",
                    "Both contributors review their recording together at five fatigue each. Save one day of editing.",0,
                    guest==null||host==null||V("edit")==0||V("preview")>0||guest.Fatigue>=55||host.Fatigue>=55||
                    guest.Position.DistanceTo(host.Position)>18+4*grade||!SameShore(guest.Position,host.Position)?"Needs both rested contributors together during the edit.":null,
                    8,()=>{guest!.Fatigue+=5;host!.Fatigue+=5;s.Add("edit",-1);s.Set("preview",1);s.Add("previews",1);return "The contributors approved an early release.";});
                b.Offer("shelve","Shelve the recording","Clear the guest and edit. Neither participant receives an episode credit.",0,null,
                    guest==null||host==null?14:0,()=>{s.Set("guest",0);s.Set("edit",0);s.Add("shelved",1);return "The recording was shelved.";});
                break;
            }
            case 435 when V("control")>0:
            {
                var reader=Staff().Where(c=>c.Wealth>=12&&c.Happiness>=75).MaxBy(c=>c.Wealth);
                b.Offer("buyout","Fund a subscriber buyout",
                    $"{reader?.PersonalName??"A subscriber"} contributes two private gold to settle one sponsor claim. The paper spends three operating credits and relinquishes no further editorial control.",0,
                    V("reserve")<3||reader==null?"Needs three credits and a willing subscriber with twelve gold and 75 happiness.":null,
                    V("reserve")>=6?11:0,()=>{
                        reader!.Wealth-=2;s.Add("reserve",-3);s.Add("control",-1);s.Add("buyouts",1);return reader.PersonalName+" settled a sponsor claim.";
                    });
                break;
            }
            case 436 when Person("player") is {} athlete:
            {
                var opponent=Nearby(athlete.Position).Where(c=>c!=athlete).MaxBy(c=>c.Experience);
                int gain=opponent==null?0:Math.Max(2,12+grade-(int)((opponent.Fatigue+athlete.Fatigue)/12));
                b.Offer("duel","Stage a paired exhibition",
                    $"Pay {opponent?.PersonalName??"an opponent"} two gold. Both athletes spend ten fatigue for {gain} subscribers. Use this appearance and an extra rights day.",2,
                    V("rights")<2||opponent==null||athlete.Fatigue>=60?"Two rights days and two rested local competitors required.":null,
                    gain>9?12:0,()=>{
                        opponent!.Wealth+=2;opponent.Fatigue+=10;athlete.Fatigue+=10;s.Add("rights",-1);s.Add("subscribers",gain);
                        s.Add("events",1);s.Add("pairs",1);s.Set("player",0);return athlete.PersonalName+" met "+opponent.PersonalName+" at the exhibition.";
                    });
                break;
            }
            case 437 when MissionStop(n,V("town")) is {} district:
            {
                var classList=Nearby(district.Center).ToArray();
                var tutor=classList.MaxBy(c=>c.CareerStudy?.Work??Aptitude(c.Id));
                var student=classList.Where(c=>c!=tutor).MinBy(c=>c.CareerStudy?.Work??0);
                b.Offer("workshop","Follow up a broadcast lesson",
                    $"Use one remaining lesson and six tutor fatigue. {tutor?.PersonalName} helps {student?.PersonalName} earn {4+grade} study and five happiness.",1,
                    V("class")==0||V("stock")==0||tutor==null||student==null?"A recent lesson, one teaching slot and two volunteers must be available.":null,
                    10,()=>{
                        tutor!.Fatigue+=6;student!.Happiness=Math.Min(100,student.Happiness+5);s.Add("class",-1);s.Add("stock",-1);
                        if(HasAges){var career=student.CareerStudy??=new(){Field=ResearchField.Scholarship};career.Work=Math.Min(1000000,career.Work+4+grade);career.TrainedDay=Day;}
                        s.Add("study",4+grade);s.Add("tutorials",1);return student.PersonalName+" completed a local lesson.";
                    });
                break;
            }
            case 438 when MissionStop(n,V("town")) is {} town:
            {
                var writer=Nearby(town.Center).Where(c=>AtHomeIn(c,town)).MinBy(c=>c.Wealth);
                b.Offer("byline","Publish a resident’s column",
                    $"Pay {writer?.PersonalName??"a resident"} two gold for a local column. Raise district loyalty by three and hold the bureau here one additional day.",2,
                    V("byline")!=0||V("rotation")==0||writer==null?"One local writer while the bureau is settling in.":null,
                    town.Loyalty<65?10:0,()=>{
                        writer!.Wealth+=2;s.Set("byline",writer.Id);s.Add("rotation",1);s.Add("columns",1);MandateLoyalty(town,3);
                        return writer.PersonalName+" reported from "+town.Name+".";
                    });
                break;
            }
            case 439 when V("live")>0:
            {
                var hungry=Trials(n).Where(c=>CareReceiver(n,c)&&c.Hunger>=12).MaxBy(c=>c.Hunger);
                var meal=CollectiveMeal(n,hungry,2);
                b.Offer("outreach","Follow up a food warning",
                    $"Use one prepared message to reach {hungry?.PersonalName??"a hungry household"} with a local serving above a two-day reserve. No new warning credit.",0,
                    V("ready")==0||V("urgentNotice")==0?"Needs an emergency notice and a spare message.":meal.Reason,
                    12,()=>{s.Add("ready",-1);return CollectiveServe(n,hungry!,meal.Store,meal.Kind,"visits");});
                break;
            }
            case 440 when V("histories")>0:
            {
                int index=(V("histories")-1)%6;
                var earlier=RecordAt(V("start"+index));var later=RecordAt(V("end"+index));
                var audience=Nearby(n.Capital).OrderBy(c=>c.Happiness).Take(2+grade).ToArray();
                b.Offer("exhibit","Read the latest volume in public",
                    $"Use two timber at the seat. {audience.Length} residents hear {earlier?.Name} and {later?.Name}. Gain three happiness each, five for accounts separated by a year.",0,
                    V("shown")>=V("histories")||earlier==null||later==null||audience.Length<2?"Needs an unseen volume, both records and two listeners.":
                    !CanPayNearby(n.Id,new(){[R.Wood]=2},n.Capital)?"Two timber required.":null,
                    10,()=>{
                        SpendNear(n.Id,R.Wood,2,n.Capital);int amount=later!.Day-earlier!.Day>=24?5:3;
                        foreach(var c in audience)c.Happiness=Math.Min(100,c.Happiness+amount);
                        s.Set("shown",V("histories"));s.Add("readers",audience.Length);return "The chronicle was read aloud.";
                    });
                break;
            }
        }
    }
}
