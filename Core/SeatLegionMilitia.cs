namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void CloseMilitia(Nation n)
    {
        // On a change of charter the ordinary fixed service register will
        // honour outstanding terms, including normal wartime extensions.
        var s=n.Seat;
        for(int i=0;i<3;i++)
            if(State.Citizens.TryGetValue(s.Read("levy"+i),out var p) && p.Nation==n.Id &&
                p.Company==s.Read("corps") && p.Unit==UnitKind.Militia && p.ServiceUntil==0)
                p.ServiceUntil=Day+Math.Max(1,s.Read("call"));
    }

    private sealed partial class MilitaryCouncil
    {
        // Voluntary local service draws only on healthy, willing residents
        // with no employer, active tasks, reserved load or pending orders.
        private bool Eligible(Citizen c,int heir)=>sim.CanOrder(c,n.Id) && c.Id!=n.Leader?.Citizen &&
            c.Id!=heir && c.Id!=n.Ministry.CrownHeir && c.Id!=n.Ministry.Deputy && c.Health>50 &&
            c.Activity==Activity.Idle && c.Happiness>=55 && c.Hunger<15 && c.Cargo==0 &&
            c.StrikeUntilDay<=Day && c.ReenlistAfter<=Day && c.Workplace==0 && !c.Moving &&
            c.WorkOrder==WorkerOrder.Automatic && c.Court==null && c.Migration==null &&
            c.RescuedFrom==0 && c.AgentMission==0 && c.IslandCamp==0 && c.Supply==null &&
            c.Resupply==null && c.PausedDelivery==null && c.Freight==null && c.PendingTasks is not {Count:>0} &&
            !c.PausedWorkQueue && c.Position.DistanceTo(n.Capital)<=18 && c.Orders.Count==0 &&
            !c.ManualMilitaryOrder && !c.ReturningToSafety && c.Company==0 && c.JoiningCompany==0;

        private void Militia()
        {
            bool open=R("registered")>0;
            int heir=open && R("corps")==0 ? sim.PresumptiveHeir(n.Id)?.Id??0 : 0;
            var available=open && R("corps")==0 ? sim.Trials(n).Where(c=>Eligible(c,heir)).Take(3).ToArray():Array.Empty<Citizen>();
            Show("Voluntary ward companies",$"Registered {(open?"yes":"no")} · {Force()?.Name??"no active company"} · {R("call")} days left · returned {R("returned")}\n"+
                "Only willing, healthy, idle adults within 18 tiles can volunteer. Their labour is lost during service. Combat, deployment and queued orders defer release. Moving a soldier to another company ends the temporary arrangement.",
                "A shield and a plough",R("returned")>=6 && R("corps")==0,"Release overdue. Return volunteers to the capital and finish active orders.");
            Offer("register","Open the reserve register","Invite local volunteers. No resident changes occupation until a call is approved.",3,8,
                ()=>Set("registered",1),open?"Register open.":null);
            foreach(int size in new[]{1,2,3})
            {
                var group=available.Take(size).ToArray();
                var kit=sim.Rules.Units[UnitKind.Militia].Cost.ToDictionary(k=>k.Key,k=>k.Value*size);
                string title=$"Ward reserve #{World.NextCompanyId}";
                int term=3+era;
                string? problem=!open?"Register volunteers first.":R("corps")>0?"One active call at a time.":
                    group.Length<size?"Insufficient eligible volunteers.":!sim.ValidCompanyName(n.Id,title,0)?"Company name already used.":
                    !sim.CanPayNearby(n.Id,kit,n.Capital)?"Insufficient nearby equipment.":null;
                Offer("call"+size,"Muster "+size+" volunteer"+(size==1?"":"s"),
                    $"{string.Join(", ",group.Select(p=>p.PersonalName))} · {term} days. Issue {string.Join(", ",kit.Select(p=>$"{p.Value} {p.Key}"))} from local stores. Hold at home.",
                    0,n.Computer && sim.FightingWar(n.Id) && n.MealCoverage>.95f && s.Census.Adults>10 && n.Amount(Resource.Food)>s.Census.Adults*2?10-size:0,
                    ()=>{
                        foreach(var (resource,amount) in kit)sim.SpendNear(n.Id,resource,amount,n.Capital);
                        foreach(var p in group)
                        {
                            p.Unit=UnitKind.Militia;p.Health=Math.Max(1,p.Health*sim.Rules.Units[UnitKind.Militia].Health/100);
                            p.Activity=Activity.Guarding;p.Order=Order.Hold;p.OrderPoint=p.Position;
                            p.ShotsUsed=p.EquipmentWear=0;p.ServiceUntil=0;
                            sim.Record(HistoricalEventKind.Enlistment,n.Id,p.Id,p.PersonalName,p.Position,$"Volunteer for {term} days.");
                        }
                        var force=sim.FormCompany(n.Id,group.Select(p=>p.Id),title)!;
                        Set("corps",force.Id);Set("call",term);
                        for(int i=0;i<group.Length;i++)Set("levy"+i,group[i].Id);
                    },problem);
            }
            Offer("standdown","End the call early","Release eligible volunteers. Anyone on active orders remains in service until safely returned. Lose two legitimacy.",0,0,
                ()=>{Set("call",0);Leg(-2);ReleaseVolunteers();},R("call")==0?"No active term.":null);
            Offer("respite","Pay families during extensions","Clear six strain from overdue releases. The service term stays unchanged.",4,R("strain")>=6?14:0,
                ()=>Move("strain",-6),R("strain")==0?"No release delay.":null);
        }
        private void ReleaseVolunteers()
        {
            var due=new List<int>(3);
            int held=0;
            for(int i=0;i<3;i++)
            {
                string key="levy"+i;
                if(!World.Citizens.TryGetValue(R(key),out var p) || p.Nation!=n.Id || p.Unit!=UnitKind.Militia ||
                    p.Health<=0 || p.Company!=R("corps"))
                {Set(key,0);continue;}
                if(!FieldFit(p,n.Id) || p.Moving || p.Activity==Activity.Fighting || p.Position.DistanceTo(n.Capital)>22 ||
                    p.PauseOrders || p.Orders.Count>0 || p.Order!=Order.Hold || p.Field is {UnderOrders:true} ||
                    p.Field is {Wing:>0} || p.CombatAim!=null || p.Objective!=null || p.ReturningToSafety)
                {held++;continue;}
                due.Add(p.Id);Set(key,0);
            }
            if(due.Count>0)
            {
                int released=sim.Discharge(n.Id,due,completed:true);
                Add("returned",released);Report("Ward relief",$"{released} reservists returned to civilian life.",2);
            }
            if(held>0){Move("strain",2);return;}
            if(Force() is {Members.Length:0} company)sim.ArchiveCompany(n.Id,company.Id);
            Set("corps",0);Set("strain",0);
        }
        private void ReviewMilitia()
        {
            if(R("corps")==0)return;
            Move("call",-1,8);
            if(R("call")==0)ReleaseVolunteers();
        }
    }
}
