namespace Sovereign.Core;

public sealed partial class Simulation
{
    // A civil commission can organise loose ranks. It must never cancel a
    // reinforcement, convoy, tactical formation, player order or retreat.
    private bool CommissionCandidate(Nation n,Citizen c)
    {
        if(!FieldFit(c,n.Id)||!c.Adult||c.Company!=0||c.JoiningCompany!=0||c.AwaitingDeployment||
            c.DeploymentRally!=null||c.RallySource!=0||c.ReturningToSafety||c.ManualMilitaryOrder||
            c.Field is {Wing:>0} or {UnderOrders:true} or {Routed:true} or {Training:>0} or {WeaponTicks:>0}||
            c.Field is {} f&&(f.Stagger>Tick||f.SalvoDue>Tick||f.LoaderUntil>Tick||f.Resting>Tick)||
            c.Orders.Count!=0||c.PauseOrders||c.LoopRoute||c.PatrolReturn!=null||c.SavedRoute!=null||
            c.Order!=Order.Hold||c.Moving||c.CombatAim!=null||c.Objective!=null||c.NextAttack>Time||
            c.Activity is not (Activity.Guarding or Activity.Idle)||c.Kit?.Seconds>0||c.GuardDestination!=0||
            c.Resupply!=null||c.PausedDelivery!=null||c.Freight!=null||c.Supply!=null||c.AgentMission!=0||
            c.PendingTasks is {Count:>0}||c.PausedWorkQueue||c.Cargo>0||c.Tactics!=null||c.RamBlows>0||
            c.Health<40||c.Fatigue>=65||c.UnpaidServiceDays>0||c.ShortMeals>0||c.Hunger>=25||c.Happiness<45||
            HasLocalInventories&&FieldDays(c)<1)return false;
        return !_people.Around(c.Position,12).Any(other=>other.Unit!=null&&other.Nation!=n.Id&&other.Health>0&&
            other.Position.DistanceTo(c.Position)<=12&&MayFight(n.Id,other.Nation)&&VisibilityAt(n.Id,other.Position)==Sight.Visible);
    }

    private void OfferCompanyMuster(Nation n,SeatBoard b)
    {
        int number=n.Seat.Number;
        if(number is not (167 or 169 or 170 or 172 or 176 or 177 or 179))return;
        int target=number is 167 or 179?2:1;
        int existing=State.Companies.Values.Count(co=>co.Nation==n.Id&&!co.Archived&&co.Members.Length>0);
        if(existing>=target)return;
        var company=new List<int>(4);
        Point? anchor=null;
        foreach(var c in ReviewRoster(n.Id))
        {
            if(c.Nation!=n.Id||c.Unit==null||c.Company!=0||anchor is {} p&&p.DistanceTo(c.Position)>12||
                !CommissionCandidate(n,c))continue;
            anchor??=c.Position;company.Add(c.Id);
            if(company.Count>=4)break;
        }
        if(company.Count==0)return;
        // Leave a second eligible nucleus for exercises/relief. Actual duties
        // still need the ordinary command, equipment and placement checks.
        if(target==2&&existing==0&&company.Count>1)company.RemoveAt(company.Count-1);
        string title=(number==167?"Frontier":number==179?"Federation":"Service")+" company "+State.NextCompanyId;
        if(!ValidCompanyName(n.Id,title,0))return;
        var names=string.Join(", ",company.Select(id=>State.Citizens[id].PersonalName));
        b.Offer("muster-"+company[0],"Organise a service company",
            $"Form {title} from willing, unassigned soldiers on hold together · {names}. No deployment or recruitment.",0,null,
            n.Computer?100:0,()=>{
                if(company.Any(id=>!State.Citizens.TryGetValue(id,out var person)||!CommissionCandidate(n,person)))
                    return "The ranks are no longer available.";
                return FormCompany(n.Id,company,title) is {} formed?$"{formed.Name} formed with {formed.Members.Length} soldiers.":"The company could not be formed.";
            });
    }

    private sealed partial class MilitaryCouncil
    {
        private void Detail(string text)=>board!.Describe(board.Title,board.Briefing+"\n"+text);
        private void Record(Citizen c,string subject,string text,int trust=0)
        {
            Report(subject,c.PersonalName+" · "+text,trust);
            sim.Record(HistoricalEventKind.Organisation,n.Id,c.Id,c.PersonalName,c.Position,subject+" · "+text);
        }
        private bool Civic(Citizen c)=>CanServe(c,n.Id)&&MandateCivilian(c)&&c.Happiness>=45&&c.Hunger<20&&
            c.Health>=45&&c.ShortMeals==0&&c.Court==null&&c.Migration==null&&c.StrikeUntilDay<=Day;
        private bool Patron(Citizen c)=>Civic(c)&&c.Id!=n.Leader?.Citizen;
        private Citizen? Clerk()=>sim.Trials(n).Where(c=>Patron(c)&&c.Position.DistanceTo(n.Capital)<=24)
            .OrderByDescending(c=>c.ServiceDays).ThenBy(c=>c.Id).FirstOrDefault();
        private bool SoundBudget=>n.MealCoverage>=.95f&&n.MissedPay is not {Count:>0}&&
            n.Amount(Resource.Food)>=sim.Rules.Meal*sim.Population(n.Id)&&n.SeatLostDay==0;
        private bool FreeRank(Citizen c)=>Ready(c)&&!c.Moving&&c.Activity!=Activity.Fighting&&
            c.Field is not ({Routed:true} or {Training:>0} or {WeaponTicks:>0})&&
            c.CombatAim==null&&c.NextAttack<=sim.Time&&c.Fatigue<70;
        private bool Threatened(int sector)=>sector!=0&&World.Settlements.Values.Any(t=>t.Nation==n.Id&&
            t.AbandonedDay==null&&Sector(t.Center)==sector&&sim.UnderSiege(t));

        public void OperationalDecisions()
        {
            switch(s.Number)
            {
                case 166:Challenge();break;
                case 167:FrontierOffice();break;
                case 168:GatePost();break;
                case 169:VowRoll();break;
                case 170:Patronage();break;
                case 171:FamilyAllowance();break;
                case 172:Escort();break;
                case 173:SiegeInspection();break;
                case 174:MandateBudget();break;
                case 175:Surveyors();break;
                case 176:Lectures();break;
                case 177:FieldStation();break;
                case 178:SettlementBond();break;
            }
        }
    }
}
