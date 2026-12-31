namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static void CloseDecree(SeatState s)
    {
        s.Set("previousSupervisor",s.Read("foreman"));s.Set("edict",0);s.Set("foreman",0);
        s.Set("orderTerm",0);s.Set("sealNeeded",0);s.Set("detail",0);s.Set("target",0);
    }

    private void RoyalOpposition(Nation n,int count)
    {
        var s=n.Seat;
        s.Set("opposition",Math.Clamp(count,0,1000000));
        if(count<6)
        {
            if(s.Read("petitionDue")>0||s.Read("resistance")>0)
            {
                s.Set("petitionDue",0);s.Set("petitionName",0);s.Set("resistance",0);
                Minute(n,"Remonstrance withdrawn","Opposition fell below six. The workforce returned to duty.");
            }
            return;
        }
        if(s.Read("petitionDue")!=0||s.Read("resistance")!=0)return;
        var resident=Trials(n).Where(c=>c.Id!=n.Leader?.Citizen&&c.Id!=s.Read("foreman")&&MandateCivilian(c))
            .MinBy(c=>c.Happiness);
        s.Set("petitionName",resident?.Id??0);
        s.Set("petitionDue",Day+2+RoyalStage(n));
        Minute(n,"Petition against personal rule",
            $"{resident?.PersonalName??"The workforce"} seeks redress by day {s.Read("petitionDue")}. Resistance can outlast this order.");
    }

    private void DecreeReview(Nation n)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        if(V("opposition")>=6&&V("resistance")==0)
        {
            // An older save with opposition gets a full petition window.
            if(V("petitionDue")==0)RoyalOpposition(n,V("opposition"));
            else if(Day>V("petitionDue"))
            {
                s.Set("petitionDue",0);s.Set("resistance",1);s.Add("refusals",1);
                RoyalMood(Competitor(n,V("petitionName")),-5);
                MandateRelation(s,(int)PoliticalInterest.Labour,-5);
                Minute(n,"Orders refused","The court ignored a petition. Decree bonuses cease and influence falls 8% until opposition falls below six.",-5);
            }
        }
        if(V("edict")==0)return;
        if(V("orderTerm")!=0&&V("orderTerm")!=n.Leader?.Sequence&&V("sealNeeded")==0)
        {
            s.Set("sealNeeded",1);
            Minute(n,"Seal of the new sovereign","The inherited decree is suspended until confirmed. The original deadline stands.");
        }
        if(Day<V("expires"))return;
        var supervisor=Competitor(n,V("foreman"));
        if(supervisor!=null&&V("resistance")==0&&V("sealNeeded")==0)
        {
            s.Add("fulfilled",1);
            RoyalHonour(n,supervisor,V("edict")==1?"Supervised the royal works.":"Completed the royal mobilisation.");
            Minute(n,"Decree completed",$"{supervisor.PersonalName} returned the seal after the full term.");
        }
        else
        {
            s.Add("lapsed",1);
            Minute(n,"Order lapsed",V("sealNeeded")!=0?"The successor withheld confirmation.":
                V("resistance")!=0?"Resistance continued to the end of the term.":"No supervisor returned the order.");
        }
        CloseDecree(s);
    }

    // Look at a few long-established and recent sites, then rotate a small
    // middle sample. A damaged town hall is useful even in a young settlement.
    private Building? DecreeRepairSite(Nation n)
    {
        var buildings=State.Buildings;
        int count=buildings.Count;
        if(count==0)return null;
        bool NeedsWork(Building site)=>site.Nation==n.Id&&site.Complete&&site.Health>0&&site.Improvement==null&&
            site.Design?.Paused!=true&&site.Health<MaxStructureHealth(site)-1&&
            (SettlementOf(site) is not {} t||Occupant(t)==null);
        for(int i=0;i<Math.Min(32,count);i++)
        {
            int index=count<=32||i<12?i:i<24?count-1-(i-12):(int)(((long)Day*8+n.Id*37+i)%count);
            var site=buildings.Values[index];
            if(NeedsWork(site))return site;
        }
        return null;
    }
    private static bool NeedsConfirmation(Nation n)=>n.Seat.Read("sealNeeded")!=0||
        n.Seat.Read("orderTerm")!=0&&n.Seat.Read("orderTerm")!=n.Leader?.Sequence;
    private static string DecreeSubject(int order)=>order switch{1=>"Royal works",2=>"Military drill",_=>"No active order"};

    private void DecreeBoard(Nation n,SeatBoard board)
    {
        var s=n.Seat;
        int V(string k)=>s.Read(k);
        void Set(string k,int value)=>s.Set(k,value);
        void Offer(string id,string name,string detail,int price,int priority,Action action,string? reason=null)=>
            board.Offer(id,name,detail,price,reason,priority,()=>{action();return detail;});

        int stage=RoyalStage(n),term=3+stage,against=V("opposition"),order=V("edict"),issued=V("issued");
        int due=V("petitionDue");
        bool suspended=NeedsConfirmation(n),strike=V("resistance")!=0,active=order!=0&&Day<V("expires");
        var population=Trials(n).Where(c=>c.Id!=n.Leader?.Citizen).ToArray();
        var foreman=population.OrderBy(c=>c.Id==V("previousSupervisor")).ThenBy(c=>c.Fatigue).ThenByDescending(c=>c.Happiness).FirstOrDefault();
        var officer=Competitor(n,V("foreman"));
        var petitioner=Competitor(n,V("petitionName"));
        bool unpaid=active&&V("paidDecree")!=issued;
        bool recovering=against>=6,crisis=against>=6||suspended;
        string petition=strike?"Open resistance":due>0?$"Petition due day {due}":"No petition";
        board.Describe("Decree book",$"{DecreeSubject(order)}{(active?$" · expires day {V("expires")}":"")} · Opposition {against} · {petition}\n"+
            $"Supervisor {officer?.PersonalName??"Vacant"} · Completed {V("fulfilled")}/{issued} · Term {term} days\n"+
            $"Authority {s.Legitimacy} · Trust {s.Trust} · {n.Leader?.Name??"Vacant"} · {CourtPeriod(stage,HasAges)}");
        board.Badge("An obedient court",issued>=4&&against==0);
        if(strike)board.Warn("The workforce refuses royal orders. Reduce opposition below six to restore authority and influence.");
        else if(recovering)board.Warn("Opposition has petitioned the crown. Hear the petition, lower opposition or revoke the order.");
        else if(suspended)board.Warn("An inherited decree awaits confirmation. Reapply the seal or suspend the order.");
        else if(active&&officer==null&&V("foreman")!=0)board.Warn("The order lost its supervisor. Appoint a replacement or suspend it.");

        var damage=order==2?null:DecreeRepairSite(n);
        var soldier=population.FirstOrDefault(c=>DefenceFit(c,n)&&!c.Moving&&c.Fatigue<=65&&
            c.Activity!=Activity.Fighting&&c.Field is {Drill:<20}&&c.Id!=V("foreman"));
        bool initialGoal=issued<4;
        bool ready=foreman!=null&&foreman.Fatigue<=65&&foreman.Hunger<20&&n.MealCoverage>=.95f&&
            n.MissedPay is not {Count:>0}&&n.Treasury>=s.Reserve+7;
        bool recent=V("latestOrder")>0&&Day<V("latestOrder")+term+3;
        bool reserveFood=n.Amount(Resource.Food)>=2+Math.Max(LockedReserve(n.Id),Rules.Meal*s.Census.Adults*2);
        bool productive=damage!=null||soldier!=null;
        for(int i=1;i<=2;i++)
        {
            int code=i;
            bool preferred=damage!=null?code==1:soldier!=null?code==2:code==(n.Tax>.15f?1:2);
            int priority=ready&&!recent&&against<3&&(initialGoal||productive&&reserveFood&&s.Legitimacy>=55)?preferred?7:4:0;
            Offer("edict"+code,code==1?"Compel construction":"Command military drill",
                $"+18% {(code==1?"construction":"training")} for {term} days. Opposition +3. {foreman?.PersonalName??"The court"} bears the workload and loses 3 happiness.",3,priority,()=>{
                    Set("edict",code);Set("expires",Day+term);Set("foreman",foreman?.Id??0);
                    Set("orderTerm",n.Leader!.Sequence);Set("latestOrder",Day);s.Add("issued",1);
                    RoyalMood(foreman,-3);RoyalOpposition(n,against+3);
                },order!=0||recovering?"Resolve the current decree or opposition first.":null);
        }

        bool food=CanPayNearby(n.Id,new(){[Resource.Food]=2},n.Capital);
        Offer("wages","Pay the decree workforce","Use two local food and pay the workforce. The supervisor gains 4 happiness. Remove two opposition once per decree.",4,
            against>=3&&reserveFood?23:0,()=>{
                SpendNear(n.Id,Resource.Food,2,n.Capital);RoyalMood(officer,4);
                Set("paidDecree",issued);RoyalOpposition(n,Math.Max(0,against-2));
            },!unpaid||officer==null||!food?"Needs an unpaid active supervisor and two food.":null);
        Offer("suspend","Suspend the mobilisation","Revoke the active decree and halve resistance. Lose 2 authority. A revoked decree receives no completion credit.",0,
            recovering?18:suspended||officer==null?15:0,()=>{
                CloseDecree(s);RoyalOpposition(n,against/2);RoyalAuthority(s,-2);s.Add("revoked",1);
            },!active?"No active edict.":null);
        Offer("amnesty","Proclaim amnesty","Clear opposition by surrendering 6 authority. The active order stays in force.",0,
            strike?24:recovering?16:!active&&(against>=3||issued>=4)?9:0,()=>{
                RoyalOpposition(n,0);RoyalAuthority(s,-6);s.Add("amnesties",1);
            },against==0?"No opposition.":null);
        if(active)
        {
            Offer("seal","Confirm the inherited order","Spend 3 authority to restore the remaining term. Wages and completed details cannot be repeated.",0,
                officer!=null?26:0,()=>{
                    Set("orderTerm",n.Leader!.Sequence);Set("sealNeeded",0);RoyalAuthority(s,-3);s.Add("confirmed",1);
                },!suspended?"No change of sovereign.":strike?"Resolve the resistance first.":null);
            Offer("successor","Replace the supervisor",$"Appoint {foreman?.PersonalName??"a new supervisor"} for the remaining term. Opposition +1. Previous payments stand.",1,21,()=>{
                Set("foreman",foreman!.Id);RoyalMood(foreman,-1);RoyalOpposition(n,against+1);
            },officer!=null||foreman==null?"Requires a missing supervisor and an available replacement.":null);
        }

        if(crisis&&against>=6)
        {
            Offer("memorial","Hear the remonstrance",$"{petitioner?.PersonalName??"The petitioner"} receives 3 gold in relief and regains 5 happiness. Concede 2 authority. Reduce opposition by four.",3,28,()=>{
                petitioner!.Wealth+=3;RoyalMood(petitioner,5);RoyalAuthority(s,-2);
                MandateRelation(s,(int)PoliticalInterest.Labour,3);s.Add("petitions",1);
                RoyalOpposition(n,against-4);
            },petitioner==null||!MandateCivilian(petitioner)||petitioner.Id==n.Leader?.Citizen?
                "The original civilian petitioner must be available. Amnesty remains possible.":null);
        }

        if(!active)return;
        string? block=V("detail")!=0?"One detail per decree.":suspended||strike?"Restore the order first.":
            officer==null||officer.Fatigue>70||officer.Hunger>=20?"Needs a present, fed supervisor with at most 70 fatigue.":null;
        void Detail(int type,int target)
        {
            Set("detail",type);Set("target",target);s.Add("details",1);
            officer!.Fatigue=Math.Min(100,officer.Fatigue+12);RoyalOpposition(n,against+1);
        }
        if(order==1)
        {
            int timber=3;
            int gain=18+stage*6;
            Offer("dispatch","Dispatch the royal builders",$"Spend {timber} nearby timber for up to {gain} health at {damage?.Kind.ToString()??"a damaged site"} #{damage?.Id??0}. Supervisor fatigue +12. Opposition +1.",0,
                against<5?14:0,()=>{
                    SpendNear(n.Id,Resource.Wood,timber,BuildingEntrance(damage!));
                    damage!.Health=Math.Min(MaxStructureHealth(damage),damage.Health+gain);Detail(1,damage.Id);
                    RoyalHonour(n,officer,$"Directed emergency repairs at {damage.Kind} #{damage.Id}.");
                },block??(damage==null||!WorksLocal(damage,Resource.Wood,timber)?"Needs a damaged accessible building and three timber nearby.":null));
        }
        else
        {
            int gain=2+stage;
            var pupil=population.Where(c=>c.Id!=V("foreman")&&MandateCivilian(c)&&c.Fatigue<=60&&
                c.Hunger<20&&c.Experience<160).MinBy(c=>c.Experience);
            bool ration=CanPayNearby(n.Id,new(){[Resource.Food]=1},n.Capital)&&n.Amount(Resource.Food)>=1+LockedReserve(n.Id);
            Offer("muster","Run a field inspection",$"{soldier?.PersonalName??"A soldier"} gains up to {gain} drill and 10 fatigue. Use one food. Supervisor fatigue +12. Opposition +1.",0,
                reserveFood&&against<5?14:0,()=>{
                    SpendNear(n.Id,Resource.Food,1,n.Capital);
                    soldier!.Field!.Drill=Math.Min(20,soldier.Field.Drill+gain);soldier.Fatigue+=10;Detail(2,soldier.Id);
                },block??(soldier==null||!ration?"Needs a fed, halted field soldier below 20 drill and one unreserved food.":null));
            Offer("cadre","Teach a civilian reserve",$"{pupil?.PersonalName??"A civilian"} gains up to two experience and eight fatigue without enlisting. Use one food. Supervisor fatigue +12. Opposition +1.",0,
                initialGoal&&reserveFood&&against<5?8:0,()=>{
                    SpendNear(n.Id,Resource.Food,1,n.Capital);pupil!.Experience=Math.Min(160,pupil.Experience+2);
                    pupil.Fatigue+=8;Detail(3,pupil.Id);
                },block??(pupil==null||!ration?"Needs a rested civilian and one unreserved food.":null));
        }
    }
}
