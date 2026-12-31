namespace Sovereign.Core;

public sealed partial class Simulation
{
    private bool HasService(Nation n,string key)=>n.Research.Completed.Contains(key)&&Eligible(n.Id,AgeBook.Current.ById[key]);

    private IEnumerable<Citizen> Neighbours(Building site,float reach=23)=>
        _people.Around(site.Position,reach).Where(c=>c.Health>0&&c.Nation==site.Nation&&c.Embarked==0&&
            c.Position.DistanceTo(site.Position)<=reach&&SameShore(c.Position,site.Position)).OrderBy(c=>c.Id);

    // A depot uses a nearby working civilian. The gate exercise takes place
    // with the soldiers at the gate. Neither needs a permanent new job.
    private bool UnstaffedProgramme(Building site)=>Rules.Buildings[site.Kind].Jobs==0&&
        Neighbours(site,14).Any(c=>site.Kind==BuildingKind.Gate?c.Unit!=null:c.Unit==null&&c.Activity is Activity.Working or Activity.Hauling or Activity.Gathering);

    private IEnumerable<Citizen> Students(Building b,string key)=>Neighbours(b,34)
        .Where(c=>c.Unit==null&&c.CareerStudy?.TrainedDay!=Day&&
            (key=="interactive-models"?c.CareerStudy is {Work:<200}:key=="transition-training"?
                c.Activity==Activity.Working&&State.Buildings.GetValueOrDefault(c.Workplace) is {Factory:{Working:true,PoweredBy:>0},Design:{} design}&&design.AutomationUntil>Day&&design.TrainedUntil<=Day:c.CareerStudy==null));

    private string? ProgrammeProblem(Nation n,Building b,string key,bool started=false)
    {
        if(!Eligible(n.Id,AgeBook.Current.ById[key]))return "Current government or origin cannot run this service";
        var d=b.Design!;
        if(ProjectProblem(n,b,key) is string stall)return stall;
        if(LocalProblem(n,b,key) is string problem)return problem;
        bool Soldiers()=>Neighbours(b).Any(c=>c.Unit!=null&&!c.Moving);
        return key switch
        {
            "travelling-exhibits" when !HasLocalInventories||b.Settlement==0||
                !State.Settlements.Values.Any(t=>t.Nation==n.Id&&t.Id!=b.Settlement&&t.AbandonedDay==null)=>"Needs two towns with local inventories",
            "travelling-exhibits" when d.Exhibition=>"Waiting for a road shipment to another town",
            "assistive-care" or "longevity-care" when d.SupportUntil>Day=>"Care team already equipped",
            "diagnostic-imaging" when d.ImagingUntil>Day=>"Scanners already calibrated",
            "orbital-construction" when d.PlatformUntil>Day=>"Platform already active",
            "orbital-freight" when d.CargoUntil>0=>"Recover or refine the existing pod first",
            "orbital-industry" when d.CargoUntil==0||d.CargoOwner!=n.Id||!started&&d.CargoUntil<=Day=>"Launch a pod of iron first",
            "stellar-collectors" or "orbital-solar" when d.SolarUntil>Day=>"Solar array already active",
            "orbital-industry" or "stellar-collectors" or "orbital-solar" when !started&&d.PlatformUntil<=Day=>"Assemble the service platform here first",
            "public-oaths" when n.Leader?.Citizen is not >0||n.Leader.Citizen==d.LastPatron=>"Wait for a new ruler",
            "public-oaths" or "hidden-markets" when !State.Settlements.TryGetValue(b.Settlement,out var town)||town.Nation!=b.Nation=>"Requires a settled district",
            "reserve-drills" when FightingWar(n.Id)=>"Requires peace",
            "reserve-drills" or "relief-columns" or "replay-analysis" when !Soldiers()=>"Station a formation nearby",
            "replay-analysis" when !State.Battles.Values.Any(battle=>battle.First.Nation==n.Id||battle.Second.Nation==n.Id)=>"Requires a recorded domestic battle",
            "interactive-models" when !State.Buildings.Values.Any(s=>s.Nation==n.Id&&s.Factory!=null&&s.Design?.AutomationUntil>0)=>"Requires recorded automated production",
            "transition-training" when !Students(b,key).Any()=>
                Neighbours(b,34).Any(c=>c.Unit==null&&c.Activity==Activity.Working&&
                    State.Buildings.GetValueOrDefault(c.Workplace) is {Factory:{} factory,Design:{} design}&&
                    design.AutomationUntil>Day&&design.TrainedUntil<=Day&&factory.PoweredBy==0)
                    ?"Restore power and restart the automated line to continue training"
                    :"Requires an untrained worker on a powered automated line within 34 m",
            "public-lectures" or "mass-education" or "interactive-models" when !Students(b,key).Any()=>"No suitable local pupils",
            "supply-bases" or "public-bakeries" or "trail-relays" or "field-kitchens" when d.PreparedFood>6=>"Use the existing rations first",
            "civic-wards" or "emergency-care" when d.ServiceUntil>Day=>"Service already funded",
            "tournament-circuit" when !started&&n.Knowledge!.Contacts.GetValueOrDefault("Tournament/"+b.Settlement)>Day=>"Hold the next tournament in another town",
            "sanctuary-care" or "public-games" or "living-legends" or "tournament-circuit" when !Neighbours(b).Any()=>"Bring residents nearby",
            _=>null
        };
    }

    private void CareShift(Nation n,Building centre,DesignHistory d,Building[] sites)
    {
        d.Patients=0;
        if(!OnDuty(centre)){d.Block="Needs a carer";return;}
        var known=n.Research.Completed;
        bool hospital=centre.Kind==BuildingKind.Hospital;
        bool powered=Connected(centre);
        bool remote=!hospital&&known.Contains("remote-surgery")&&
            sites.Any(s=>s.Kind==BuildingKind.Hospital&&Connected(s)&&OnDuty(s)&&
                !s.Design!.Paused&&s.Position.DistanceTo(centre.Position)<=60);
        bool scanned=hospital&&powered&&d.ImagingUntil>Day;
        int limit=(hospital?(powered?10:5):2)+(d.ServiceUntil>Day?4:0)+(scanned?3:0)+(hospital&&d.ToolUntil>Day?2:0);
        float radius=CareRadius(n,hospital,powered);
        var homes=sites.Where(h=>h.Design!.Pressure>0&&h.Position.DistanceTo(centre.Position)<=radius)
            .OrderByDescending(h=>h.Design!.Pressure).ThenBy(h=>h.Id).Take(limit).ToArray();
        var patients=Neighbours(centre,radius).Where(c=>c.Unit==null&&
            (c.Health<95&&c.Age<76||hospital&&powered&&d.SupportUntil>Day&&c.Age>=76&&c.Home!=0&&
                State.Buildings.GetValueOrDefault(c.Home)?.Design?.CareDay!=Day))
            .OrderBy(c=>c.Health).ThenBy(c=>c.Id).Take(limit-homes.Length).ToArray();
        int count=patients.Length+homes.Length;
        if(count==0){d.Block="No patients";return;}
        var cost=new Dictionary<Resource,float>{{Resource.Food,.25f*count}};
        if(remote&&patients.Length>0)cost[Resource.Tools]=.25f;
        if(n.MealCoverage<.99f||!CanPayNearby(n.Id,cost,centre.Position)){d.Block="Bring food and clinical supplies";return;}
        foreach(var (r,v) in cost)SpendNear(n.Id,r,v,centre.Position);
        foreach(var h in homes)h.Design!.Pressure=Math.Max(0,h.Design.Pressure-(scanned?5:known.Contains("modern-hospitals")?4:2));
        foreach(var c in patients)
        {
            if(c.Age>=76&&State.Buildings.GetValueOrDefault(c.Home) is {Complete:true,Health:>0,Design:{} home} house&&
                house.Nation==n.Id&&Residents(house.Id)<=Capacity(house))
                home.CareDay=Day;
            else if(c.Age<76)c.Health=Math.Min(100,c.Health+(remote?9:!hospital&&d.SupportUntil>Day?6:scanned?5:3));
        }
        if(hospital&&count>=4)Inspire(n.Id,"Emergency care",.18f,"diagnostic-imaging","telemedicine","assistive-care");
        d.Block="";d.Patients=count;d.LastActive=Day;d.Operations+=count;
    }

    private void CommunityShift(Nation n,Building site,DesignHistory d)
    {
        if(d.PreparedFood>0)
        {
            foreach(var soldier in Neighbours(site,12).Where(c=>c.Unit!=null).OrderBy(c=>c.Rations))
            {
                float served=Math.Min(d.PreparedFood,HasLocalInventories?RationCapacity-soldier.Rations:soldier.Hunger);
                if(served<=0)continue;
                if(HasLocalInventories)
                {
                    soldier.Rations+=served;
                    BattleDelivery(soldier,Resource.Food,served);
                }
                else soldier.Hunger-=served;
                d.PreparedFood-=served;
                if(d.PreparedFood<=0)break;
            }
        }
        if(d.ServiceUntil>Day&&site.Kind==BuildingKind.CivicOffice&&OnDuty(site))
            foreach(var c in Neighbours(site,32).Where(c=>c.Happiness<70).OrderBy(c=>c.Happiness).Take(8))
                c.Happiness=Math.Min(70,c.Happiness+2);
    }

    private void ConcludeProgramme(Nation n,Building b,DesignHistory d)
    {
        var key=d.Order;
        CompleteLocal(n,b,d);
        var k=n.Knowledge!;
        switch(key)
        {
            case "supply-bases":case "trail-relays":case "field-kitchens":case "public-bakeries":
                d.PreparedFood+=6;
                break;
            case "travelling-exhibits":
                d.Exhibition=true;
                break;
            case "emergency-care":case "civic-wards":
                d.ServiceUntil=Day+12;
                break;
            case "public-oaths":case "hidden-markets":
                var town=State.Settlements[b.Settlement];
                if(key=="public-oaths")d.LastPatron=n.Leader!.Citizen;
                town.Loyalty=Math.Clamp(town.Loyalty+(key=="public-oaths"?8:-4),0,100);
                break;
            case "reserve-drills":case "replay-analysis":case "relief-columns":
                var troops=Neighbours(b).Where(c=>c.Unit!=null&&!c.Moving).OrderBy(c=>c.Experience).ToArray();
                var group=troops[0].Company;
                foreach(var c in troops.Where(c=>c.Company==group).Take(8))
                    AddExperience(c,key=="replay-analysis"?4:2);
                break;
            case "public-lectures":case "mass-education":case "transition-training":case "interactive-models":
                foreach(var c in Students(b,key).Take(key=="public-lectures"?1:3))
                {
                    var career=c.CareerStudy??=new(){Field=key=="transition-training"?ResearchField.Industry:ResearchField.Scholarship};
                    career.Work+=key=="interactive-models"?24:12;
                    career.TrainedDay=Day;
                    if(key=="transition-training"&&State.Buildings.TryGetValue(c.Workplace,out var job)&&job.Design!=null)
                        job.Design.TrainedUntil=Day+24;
                    Record(HistoricalEventKind.Technology,n.Id,c.Id,c.PersonalName,b.Position,Rules.Technologies[key].Name,b.Id);
                }
                break;
            case "tournament-circuit":case "public-games":case "sanctuary-care":case "living-legends":
                var entrants=Neighbours(b).OrderBy(c=>c.Home==0?0:1).ThenBy(c=>c.Happiness).Take(8).ToArray();
                if(key=="tournament-circuit")k.Contacts["Tournament/"+b.Settlement]=Day+24;
                if(key=="living-legends")
                {
                    var hero=entrants.OrderByDescending(c=>c.Experience+(c.CareerStudy?.Work??0)).First();
                    Record(HistoricalEventKind.Technology,n.Id,hero.Id,hero.PersonalName,b.Position,"The ballad of "+hero.PersonalName,b.Id);
                    Tell(n.Id,"The ballad of "+hero.PersonalName+" was performed at the Meeting House.");
                }
                foreach(var c in entrants)
                {
                    c.Happiness=Math.Min(100,c.Happiness+6);
                    if(key=="sanctuary-care")c.Health=Math.Min(c.Unit is {} role?Rules.Units[role].Health:100,c.Health+4);
                    if(key=="tournament-circuit")
                    {
                        c.Wealth+=1;
                        if(c.Unit!=null)AddExperience(c,2);
                    }
                }
                break;
        }
    }
}
