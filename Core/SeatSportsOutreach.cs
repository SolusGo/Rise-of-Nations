namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Only a completed competition or real visitor receipts can fund the
    // following community work. Missed invitations do not accumulate.
    private void SportsOutreach(Nation n,SeatBoard board)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        int earned=SeatSportsRules.Opportunities(s);
        if(earned<=V("outreach"))return;
        var athlete=ScienceFellow(n,V("athlete"));
        void Offer(string id,string title,string detail,int fee,int weight,string? hold,Action deliver)
        {
            board.Offer(id,title,detail,fee,hold,weight,()=>{
                deliver();s.Set("outreach",earned);return detail;
            });
        }
        switch(s.Number)
        {
            case 371:
                Offer("replay","Review a medal routine","Buy a technical review for two gold. Recover three landing practice during rest. The return date does not change.",2,6,
                    athlete==null || V("practice")>6 || V("rest")==0?"Review while the medallist is resting and has room to learn.":null,
                    ()=>{s.Add("practice",3);athlete!.Experience=Math.Min(100,athlete.Experience+1);});
                break;
            case 372:
                var master=ScienceFellow(n,V("teacher"));
                Offer("demonstrate","Demonstrate the new belt","Give one gold each to pupil and teacher. Practise one form together. Both take five fatigue.",2,6,
                    master==null || athlete==null || V("form")>=5 || V("belt")==0?"Need the instructor and a promoted student with a form to learn.":null,()=>{
                        foreach(var c in new[]{master!,athlete!}){c.Wealth+=1;c.Fatigue=Math.Min(100,c.Fatigue+5);}
                        s.Add("form",1);
                    });
                break;
            case 373:
                Offer("physio","Fund a two-class recovery visit","Keep both records. Pay two gold to the lifter and remove up to 15 fatigue without shortening mandatory recovery.",2,9,
                    athlete==null || V("record1")==0 || V("record2")==0?"Set a record in each class first.":null,()=>{
                        athlete!.Fatigue=Math.Max(0,athlete.Fatigue-15);athlete.Wealth+=2;
                    });
                break;
            case 374:
                Offer("marshal","Retain the course marshals","Spend two gold to restock one water station for the next race. The runner recovers eight fatigue.",2,8,
                    athlete==null || V("stops")>=6?"Need the registered runner and space on the course.":null,
                    ()=>{s.Add("stops",1);athlete!.Fatigue=Math.Max(0,athlete.Fatigue-8);});
                break;
            case 375:
                Offer("rescue","Train the dock rescue crew","Keep the break closed an extra day and pay two gold for a drill. Recover three public trust.",2,7,
                    InstitutionSite(n,V("port"))?.Kind!=BuildingKind.Dock || V("closed")==0?"Run the drill at the selected dock between heats.":null,
                    ()=>{s.Add("closed",1);s.Trust=Math.Min(100,s.Trust+3);});
                break;
            case 376:
                Offer("shuttle","Lay on a village shuttle","For every twelve new visitors, spend two gold to clear four crowding and restore two public trust.",2,V("crowding")>0?9:0,
                    V("beds")==0?"Open a lodge.":null,
                    ()=>{s.Set("crowding",Math.Max(0,V("crowding")-4));s.Trust=Math.Min(100,s.Trust+2);});
                break;
            case 377:
                Offer("festival","Host a demonstration for beginners","A showcase adds one wear to a repaired park and brings three public trust. Preserve the festival score.",1,5,
                    V("wear")!=0 || V("score")<6?"Repair the park and hold a festival worth six or more.":null,
                    ()=>{s.Add("wear",1);s.Trust=Math.Min(100,s.Trust+3);});
                break;
            case 378:
                Offer("public-tee","Open the championship course to residents","Exchange three prestige for five trust. Residents play the existing layout during the tournament break.",0,s.Trust<55?9:0,
                    V("prestige")<3 || V("rest")==0?"Need three prestige during a break after a major.":null,
                    ()=>{s.Add("prestige",-3);s.Trust=Math.Min(100,s.Trust+5);});
                break;
            case 379:
                Offer("salvage","Recover a matched arrow set","Salvage one verified set from the previous circuit during a sanctioned pause. Existing faults still require inspection.",1,7,
                    V("pause")==0 || V("sets")>=6?"Salvage during the pause with space on the rack.":null,()=>s.Add("sets",1));
                break;
            case 380:
                Offer("homecoming","Fund a homecoming reception","Spend three gold on a public welcome. Gain four trust and postpone the next selection by a day.",3,5,
                    V("travel") is 0 or >=4?"Arrange the reception after departure and before return.":null,
                    ()=>{s.Add("travel",1);s.Trust=Math.Min(100,s.Trust+4);});
                break;
        }
    }
}
