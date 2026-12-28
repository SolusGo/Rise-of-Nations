namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static readonly string[] Exhibits=["civic-patronage","cave-painting","monuments","scriptoria","photography","cultural-archives","generative-design","living-memory"];
    private static readonly string[] FieldGrants=["academies","applied-science","experimental-method","research-labs","specialist-models","atomic-science","frontier-theory"];
    private static readonly string[] LocalClasses=["geometry","civic-training","translation","technical-colleges","guilds","oral-tradition","remote-teaching"];
    private static readonly string[] News=["gazettes","broadcasting","television","digital-media"];

    private bool DistrictLoad(Building b)=>b.Kind switch
    {
        BuildingKind.Dock=>HasService(State.Nations[b.Nation],"ocean-arcologies"),
        BuildingKind.Farm=>HasService(State.Nations[b.Nation],"closed-farms"),
        BuildingKind.CivicOffice=>HasService(State.Nations[b.Nation],"disaster-planning")||HasService(State.Nations[b.Nation],"television")||HasService(State.Nations[b.Nation],"telephone"),
        BuildingKind.PrintingHouse=>HasService(State.Nations[b.Nation],"broadcasting"),
        BuildingKind.Watchtower=>HasService(State.Nations[b.Nation],"radio"),
        BuildingKind.Observatory=>HasService(State.Nations[b.Nation],"frontier-theory"),
        _=>false
    };

    // Mechanical drives supply work to an adjacent line. They never create
    // grid capacity, power electric equipment or recharge a district cell.
    private bool WorkingWheel(Building consumer,bool shaft) =>
        State.Nations[consumer.Nation].Research.Completed.Contains("waterwheels") &&
        _sites.Around(consumer.Position,16).Any(b=>b.Kind==BuildingKind.Windmill&&b.Nation==consumer.Nation&&
            b.Complete&&b.Health>0&&b.Design is {Paused:false} d&&d.DriveUntil>Day&&(!shaft||d.ToolUntil>Day)&&
            consumer.Position.DistanceTo(b.Position)<=16&&SameShore(consumer.Position,b.Position)&&OnDuty(b));

    private bool BuilderTools(Building site)=>_sites.Around(site.Position,26).Any(b=>
        b.Kind is BuildingKind.TownHall or BuildingKind.Forge&&b.Nation==site.Nation&&b.Complete&&b.Health>0&&
        b.Design is {Paused:false} d&&d.ToolUntil>Day&&site.Position.DistanceTo(b.Position)<=26&&
        SameShore(site.Position,b.Position));

    public float ExtractionFactor(Building b)
    {
        if(b.Design is not {} d)return 1;
        bool equipped=d.ToolUntil>Day&&!d.Paused;
        if(b.Kind==BuildingKind.Quarry)return equipped?1.25f:1;
        if(b.Kind is not (BuildingKind.HuntingCamp or BuildingKind.IronMine))return 1;
        if(equipped)return 1.1f;
        return Math.Clamp(CropWeather(b.Position),.65f,1);
    }
    private bool WorkCrew(Building b) => OnDuty(b)||UnstaffedProgramme(b)||
        b.Kind==BuildingKind.CivicOffice&&State.Buildings.Values.Any(h=>h.Nation==b.Nation&&
            h.Kind==BuildingKind.ComputingCentre&&h.Health>0&&h.Complete&&h.Design is {Paused:false} d&&
            d.ToolUntil>Day&&Connected(h)&&OnDuty(h))||
        b.Kind is BuildingKind.Quarry or BuildingKind.IronMine && _people.Around(b.Position,16).Any(c=>
            c.Nation==b.Nation&&c.Health>0&&c.Embarked==0&&c.Workplace==b.Id&&
            c.Activity is Activity.Gathering or Activity.Hauling&&c.Position.DistanceTo(b.Position)<=16);

    public float LocalGrowth(Building field)=>FieldConditions(field);
    private float FieldConditions(Building field)
    {
        float weather=CropWeather(field.Position);
        if(field.Design is not {} d||d.Paused)return weather;
        if(d.IndoorUntil>Day&&Connected(field))return 1.45f;
        if(d.ToolUntil>Day)weather*=1.2f;
        if(d.DriveUntil>Day)weather*=1.15f;
        if(WorkingWheel(field,false))weather*=1.2f;
        if(d.WaterUntil>Day)weather=Math.Max(weather,1)*1.15f;
        if(d.OrchardUntil>Day)weather+=.24f;
        return weather;
    }

    private float CivilProtection(Citizen c,float damage)
    {
        if(c.Unit!=null||damage<=0)return damage;
        if(State.Buildings.GetValueOrDefault(c.Home) is {Health:>0,Design:{} design} home&&home.Nation==c.Nation&&
            design.ShelterUntil>Day&&c.Position.DistanceTo(home.Position)<6)damage*=.65f;
        foreach(var b in _sites.Around(c.Position,20).Where(b=>b.Kind==BuildingKind.Substation&&b.Nation==c.Nation&&
            b.Design is {Shield:>0,Paused:false} d&&d.ShieldReady<=Tick&&b.Health>0&&b.Position.DistanceTo(c.Position)<=20&&Connected(b))
            .OrderBy(b=>b.Id))
        {
            b.Design!.Shield--;b.Design.ShieldReady=Tick+Rules.TickRate*2;
            return damage*.35f;
        }
        return damage;
    }

    private IEnumerable<Building> District(Building source,float range=26)=>_sites.Around(source.Position,range)
        .Where(s=>s.Nation==source.Nation&&s.Complete&&s.Health>0&&s.Design!=null&&s.Position.DistanceTo(source.Position)<=range&&
            SameShore(source.Position,s.Position)).OrderBy(s=>s.Id);
    private IEnumerable<Building> Audience(Building b,string key)
    {
        var homes=key is "broadcasting" or "digital-media" or "television"?
            State.Buildings.Values.Where(s=>s.Nation==b.Nation&&s.Health>0&&s.Complete).OrderBy(s=>s.Id):District(b);
        return homes.Where(h=>h.Kind==BuildingKind.House&&(key!="digital-media"||Connected(h)));
    }
    private IEnumerable<Citizen> Candidates(Building b,string key)
    {
        var people=key=="remote-teaching"?State.Citizens.Values.Where(c=>c.Health>0&&c.Nation==b.Nation&&c.Embarked==0&&
            c.Position.DistanceTo(b.Position)>26).OrderBy(c=>c.Id):Neighbours(b,26);
        return key switch
        {
            "field-dressings"=>people.Where(c=>c.Unit is {} u&&c.Health<Rules.Units[u].Health),
            "herbal-lore"=>people.Where(c=>c.Unit==null&&c.Health<100),
            "welfare-services"=>people.Where(c=>c.Home==0&&c.Unit==null).OrderBy(c=>c.Wealth),
            "theatres"=>people.Where(c=>c.Happiness<70).OrderBy(c=>c.Happiness),
            "organisation"=>people.Where(c=>c.Unit!=null&&c.Fatigue>0).OrderByDescending(c=>c.Fatigue),
            "tally-sticks"=>people.Where(c=>c.Adult&&c.Unit==null&&c.Activity is Activity.Working or Activity.Building or Activity.Gathering)
                .OrderBy(c=>c.Wealth).ThenBy(c=>c.Id),
            "drill" or "staff-college"=>people.Where(c=>c.Unit!=null).OrderByDescending(c=>c.Experience),
            "regimental-command"=>people.Where(c=>c.Unit!=null).OrderBy(c=>c.Experience),
            "scriptoria" or "photography"=>people.Where(c=>c.CareerStudy?.Work>0).OrderByDescending(c=>c.CareerStudy!.Work),
            _ when LocalClasses.Contains(key)=>people.Where(c=>c.Adult&&c.Unit==null&&c.CareerStudy==null),
            _=>people.Where(c=>c.Adult&&c.Unit==null).OrderByDescending(c=>c.Age)
        };
    }
    private string? LocalProblem(Nation n,Building b,string key)
    {
        var d=b.Design!;
        if(d.Order==""&&key is ("chartered-companies" or "joint-stock")&&!LocalInvestors(b).Any())
            return "At least one local adult needs four gold in savings to subscribe";
        if(key=="standards-of-measure"&&d.IndexedBins)return "Already indexed";
        if(key=="boroughs"&&!District(b).Any(s=>s.Health<MaxStructureHealth(s)))return "No damaged buildings within 26 m";
        if(key=="telegraph"&&!District(b,46).Any(s=>s.Kind==BuildingKind.CivicOffice))return "Build a Civic Office within 46 m";
        if(key=="telephone"&&!State.Buildings.Values.Any(s=>s.Nation==n.Id&&s.Kind==BuildingKind.House&&s.Complete&&s.Health>0))
            return "No homes to receive calls";
        if(key=="networking"&&n.Knowledge!.ComputeUntil>Day)return "Network study already active";
        if(key=="mapmaking"&&n.Knowledge!.MappingUntil>Day)return "Survey in progress";
        if(key=="atmospheric-observation"&&n.Knowledge!.WarningUntil>Day)return "Warning service in progress";
        if(key is "reckoning" or "anatomy" or "blast-furnaces" or "digital-administration" or "telephone"&&d.ToolUntil>Day)
            return "Service already active";
        if(key is "waterwheels" or "wind-power" && Berth(b.Position)==null)return "Requires an open shoreline within 14 m";
        if(key is "waterwheels" or "draft-power" or "wind-power" && d.DriveUntil>Day)return "Local drive already installed";
        if(key is "stone-tools" or "precision-tools" or "hideworking" or "mine-pumps" or "quarry-tools" or "mill-gearing" or "iron-ploughs" && d.ToolUntil>Day)
            return "The current equipment is still in use";
        if(key=="mill-gearing"&&d.DriveUntil<=Day)return "Install a working waterwheel first";
        if(Exhibits.Contains(key)&&d.Exhibit==key)return "Already exhibited here";
        if(FieldGrants.Contains(key))
        {
            if(n.Knowledge!.GrantUntil>Day)return "Finish the current research grant";
            if(n.Research.Queue.Count==0&&key is not ("atomic-science" or "frontier-theory"))return "Queue a subject to specialise in first";
        }
        if((Exhibits.Contains(key)||LocalClasses.Contains(key)||key is "herbal-lore" or "field-dressings" or "staff-college" or
            "regimental-command" or "theatres" or "welfare-services" or "drill" or "tally-sticks" or "organisation")&&!Candidates(b,key).Any())
            return key switch
            {
                "herbal-lore" or "field-dressings"=>"No wounded patients within 26 m",
                "remote-teaching"=>"Requires a new civilian pupil more than 26 m away",
                "scriptoria" or "photography"=>"Bring a credited scholar within 26 m",
                "welfare-services"=>"No displaced households within 26 m",
                _=>"No eligible participants within 26 m"
            };
        if((News.Contains(key)||key is "hearthcraft" or "aqueducts" or "disaster-planning" or "glassmaking" or "midwifery")&&!Audience(b,key).Any())
            return key=="digital-media"?"Connect a residential tower to the grid":"No housing within reach";
        return key switch
        {
            "beacon-lines" when !District(b,46).Any(t=>t.Kind==BuildingKind.Watchtower&&t!=b)=>"Requires another tower within 46 m",
            "seed-exchanges" when !District(b).Any(f=>f.Kind==BuildingKind.Farm && (HasFood
                ? Food.Fields.TryGetValue(f.Id,out var plot) && plot.Stage==CropStage.Sow && plot.SavedSeeds<CropRule.For(plot.Crop).Seed
                : f.CropStock<Rules.Buildings[f.Kind].Crops*.5f))=>"No depleted farms nearby",
            "ecological-restoration" when !District(b).Any(s=>s.Kind==BuildingKind.HuntingCamp||s.Factory!=null)=>"Requires local industrial or hunting grounds",
            "irrigation" when d.WaterUntil>Day=>"Channels already maintained",
            "orchards" when d.OrchardUntil>Day=>"Orchard is bearing fruit",
            "closed-farms" when d.IndoorUntil>Day=>"Beds already installed",
            "civil-shields" when d.Shield>0=>"Charge still available",
            "disaster-planning" when !Audience(b,key).Any(h=>h.Design!.ShelterUntil<=Day)=>"Nearby homes already sheltered",
            "orbital-warning" when n.Knowledge!.WarningUntil>Day=>"Early warning already active",
            "autonomous-probes" when d.SignalUntil>Day=>"Probe still operational",
            "planetary-relay" when n.Knowledge!.RelayUntil>Day+12=>"Relay still operating",
            _=>null
        };
    }
    private IEnumerable<Citizen> LocalInvestors(Building b) =>
        Neighbours(b,26).Where(c=>c.Adult&&c.Unit==null&&c.Wealth>=4&&c.Hunger<30)
            .OrderByDescending(c=>c.Wealth).ThenBy(c=>c.Id).Take(4);

    // The subscriber locks one gold. The half-gold dividend is funded
    // by the up-front public appropriation (at most four subscribers).
    private void SettleShares(Building b,DesignHistory d,bool delivered)
    {
        foreach(int id in d.Subscribers)
        {
            float due=delivered?1.5f:1;
            if(!State.Citizens.TryGetValue(id,out var holder))
            {
                State.Nations[b.Nation].Store(Resource.Gold,due,float.PositiveInfinity);
                continue;
            }
            holder.Wealth+=due;
            Record(HistoricalEventKind.Technology,holder.Nation,id,holder.PersonalName,holder.Position,
                Rules.Technologies[d.Order].Name+(delivered?" · principal returned with 0.5 gold dividend":" · subscription refunded"));
        }
        d.Subscribers=[];
    }

    private void CompleteLocal(Nation n,Building b,DesignHistory d)
    {
        var key=d.Order;var k=n.Knowledge!;
        if(Exhibits.Contains(key))
        {
            var elder=Candidates(b,key).First();
            d.Exhibit=key;d.Subject=elder.PersonalName;d.Patron=elder.Id;
            var title=Rules.Technologies[key].Name;
            Record(HistoricalEventKind.Technology,n.Id,elder.Id,d.Subject,b.Position,title,b.Id);
            if(k.Chronicle.Count(e=>e.Id=="exhibit")>=24)k.Chronicle.RemoveAt(k.Chronicle.FindIndex(e=>e.Id=="exhibit"));
            k.Chronicle.Add(new(){Day=Day,Id="exhibit",Era=k.Age,Site=b.Id,Lead=elder.Id,Name=d.Subject,Source=title});
            foreach(var c in Neighbours(b).OrderBy(c=>c.Happiness).Take(12))c.Happiness=Math.Min(100,c.Happiness+4);
            return;
        }
        if(FieldGrants.Contains(key))
        {
            k.Grant=key=="atomic-science"?ResearchField.Power:key=="frontier-theory"?ResearchField.FrontierScience:
                Rules.Technologies[n.Research.Queue[0]].Field;
            k.GrantUntil=Day+(key switch{"experimental-method"=>4,"research-labs"=>10,"specialist-models"=>14,_=>18});
            Tell(n.Id,$"{k.Grant} study gains 18% until day {k.GrantUntil}.");
            Record(HistoricalEventKind.Technology,n.Id,b.Id,Rules.Technologies[key].Name,b.Position,"Research grant for "+k.Grant);
            return;
        }
        if(LocalClasses.Contains(key))
        {
            var field=key switch{"geometry"=>ResearchField.Engineering,"civic-training"=>ResearchField.Administration,
                "translation"=>ResearchField.Communications,"technical-colleges"=>ResearchField.Power,"guilds"=>ResearchField.Industry,_=>ResearchField.Scholarship};
            if(key=="translation")d.ToolUntil=Day+12;
            foreach(var pupil in Candidates(b,key).Take(key=="oral-tradition"?1:key=="remote-teaching"?3:2))
            {
                pupil.CareerStudy=new(){Field=field,Work=10,TrainedDay=Day};
                Record(HistoricalEventKind.Technology,n.Id,pupil.Id,pupil.PersonalName,b.Position,"Apprenticeship in "+field,b.Id);
            }
            return;
        }
        if(News.Contains(key))
        {
            foreach(var home in Audience(b,key))
            {
                var duration=key=="digital-media"?14:key=="broadcasting"?10:8;
                home.Design!.NewsUntil=Math.Max(home.Design.NewsUntil,Day+duration);
            }
            Tell(n.Id,"Published "+Rules.Technologies[key].Name+" · "+Population(n.Id)+" residents, "+n.Research.Completed.Count+" discoveries");
            return;
        }
        switch(key)
        {
            case "herbal-lore":case "field-dressings":
                foreach(var c in Candidates(b,key).OrderBy(c=>c.Health).Take(key=="herbal-lore"?4:6))
                    c.Health=Math.Min(c.Unit is {} u?Rules.Units[u].Health:100,c.Health+(c.Unit==null?12:20));
                break;
            case "chartered-companies": case "joint-stock":
                SettleShares(b,d,true);
                break;
            case "reckoning": case "blast-furnaces": case "digital-administration": case "telephone":d.ToolUntil=Day+12;break;
            case "anatomy":d.ToolUntil=Day+16;break;
            case "standards-of-measure":d.IndexedBins=true;break;
            case "mapmaking":k.MappingUntil=Day+9;break;
            case "atmospheric-observation":k.WarningUntil=Day+12;break;
            case "organisation":
                foreach(var member in Candidates(b,key).Take(8)){member.Fatigue=Math.Max(0,member.Fatigue-25);AddExperience(member,2);}
                break;
            case "boroughs":
                foreach(var site in District(b).Where(s=>s.Health<MaxStructureHealth(s)).OrderBy(s=>s.Health/MaxStructureHealth(s)).Take(4))
                    site.Health=Math.Min(MaxStructureHealth(site),site.Health+30);
                break;
            case "networking":k.ComputeUntil=Day+8;break;
            case "telegraph":
                foreach(var site in District(b,46).Where(s=>s.Kind is BuildingKind.FreightStation or BuildingKind.CivicOffice))
                    site.Design!.SignalUntil=Math.Max(site.Design.SignalUntil,Day+18);
                break;
            case "stone-tools": d.ToolUntil=Day+8; break;
            case "precision-tools": case "quarry-tools": case "hideworking": case "mill-gearing": d.ToolUntil=Day+12; break;
            case "iron-ploughs": d.ToolUntil=Day+16; break;
            case "mine-pumps": d.ToolUntil=Day+18; break;
            case "draft-power": d.DriveUntil=Day+10; break;
            case "wind-power": d.DriveUntil=Day+14; break;
            case "waterwheels": d.DriveUntil=Day+16; break;
            case "trail-signs": d.SignalUntil=Math.Max(d.SignalUntil,Day+6); break;
            case "tally-sticks":
                var workers=Candidates(b,key).Take(4).ToArray();
                foreach(var person in workers)person.Wealth++;
                n.Refund(Resource.Gold,4-workers.Length,float.PositiveInfinity);
                break;
            case "midwifery":
                foreach(var home in Audience(b,key))home.Design!.MidwifeUntil=Day+10;
                break;
            case "glassmaking":
                foreach(var home in Audience(b,key))home.Design!.WarmUntil=Math.Max(home.Design.WarmUntil,Day+16);
                break;
            case "drill": case "regimental-command":case "staff-college":
                foreach(var c in Candidates(b,key).Take(key=="staff-college"?3:8))AddExperience(c,key=="staff-college"?6:3);
                break;
            case "welfare-services":
                var recipients=Candidates(b,key).Take(4).ToArray();
                foreach(var c in recipients)c.Wealth+=2;
                n.Refund(Resource.Gold,8-2*recipients.Length,float.PositiveInfinity);
                break;
            case "theatres":
                foreach(var c in Candidates(b,key).Take(12))c.Happiness=Math.Min(75,c.Happiness+8);
                break;
            case "hearthcraft":case "aqueducts":
                foreach(var h in Audience(b,key))
                    if(key=="hearthcraft")h.Design!.WarmUntil=Day+6;
                    else h.Design!.WaterUntil=Day+24;
                break;
            case "irrigation":d.WaterUntil=Day+24;break;
            case "orchards":d.OrchardUntil=Day+18;break;
            case "closed-farms":d.IndoorUntil=Day+30;break;
            case "seed-exchanges":
                foreach(var f in District(b).Where(s=>s.Kind==BuildingKind.Farm))
                    if (!HasFood) f.CropStock=Math.Max(f.CropStock,Rules.Buildings[f.Kind].Crops*.5f);
                    else if (Food.Fields.TryGetValue(f.Id,out var plot) && plot.Stage==CropStage.Sow)
                        plot.SavedSeeds=Math.Max(plot.SavedSeeds,CropRule.For(plot.Crop).Seed);
                break;
            case "signal-fires":case "autonomous-probes":d.SignalUntil=Day+6;break;
            case "beacon-lines":case "radio":
                foreach(var tower in District(b,key=="radio"?90:46).Where(s=>s.Kind==BuildingKind.Watchtower))
                    tower.Design!.SignalUntil=Math.Max(tower.Design.SignalUntil,Day+(key=="radio"?12:10));
                break;
            case "orbital-warning":k.WarningUntil=Day+16;break;
            case "planetary-relay":k.RelayUntil=Day+36;break;
            case "disaster-planning":
                foreach(var home in Audience(b,key).Where(h=>h.Design!.ShelterUntil<=Day).Take(8))home.Design!.ShelterUntil=Day+12;
                break;
            case "civil-shields":d.Shield=12;break;
            case "ecological-restoration":d.RestorationUntil=Day+12;break;
        }
    }

    private void DistrictShift(Nation n,Building b,DesignHistory d)
    {
        if(b.Kind==BuildingKind.CivicOffice&&d.ToolUntil>Day&&Connected(b)&&OnDuty(b))
            foreach(var home in State.Buildings.Values.Where(s=>s.Nation==n.Id&&s.Kind==BuildingKind.House&&s.Complete&&s.Health>0))
                home.Design!.NewsUntil=Math.Max(home.Design.NewsUntil,Day+2);
        if(d.RestorationUntil>Day&&OnDuty(b))
            foreach(var s in District(b))
            {
                if(s.Factory!=null)s.Factory.Pollution=Math.Max(0,s.Factory.Pollution-1);
                if(s.Kind==BuildingKind.HuntingCamp)s.Design!.Wildlife=1;
            }
    }
    private string? ChooseLocalWork(Nation n,Building b)
    {
        if(n.Amount(Resource.Gold)<65||n.Amount(Resource.Wood)<24||Day%6!=b.Id%6||Population(n.Id)<10)return null;
        var d=b.Design!;
        string? programme=b.Kind switch
        {
            BuildingKind.Warehouse when !d.IndexedBins&&n.Amount(Resource.Wood)>40=>"standards-of-measure",
            BuildingKind.Barracks when Candidates(b,"organisation").Any(c=>c.Fatigue>50)=>"organisation",
            BuildingKind.CivicOffice when n.Amount(Resource.Stone)>14&&District(b).Any(s=>s.Health+40<MaxStructureHealth(s))=>"boroughs",
            BuildingKind.Toolworks when d.ToolUntil<=Day&&b.Factory?.Working==true=>"reckoning",
            BuildingKind.Foundry when d.ToolUntil<=Day&&n.Amount(Resource.Fuel)>14&&b.Factory?.Working==true=>"blast-furnaces",
            BuildingKind.TownHall when d.ToolUntil<=Day&&State.Buildings.Values.Any(s=>s.Nation==n.Id&&!s.Complete&&b.Position.DistanceTo(s.Position)<=26)=>"stone-tools",
            BuildingKind.HuntingCamp when d.ToolUntil<=Day&&State.World.Seasons=>"hideworking",
            BuildingKind.Quarry when d.ToolUntil<=Day&&n.Amount(Resource.Stone)<35=>"quarry-tools",
            BuildingKind.IronMine when d.ToolUntil<=Day&&n.Amount(Resource.Tools)>4&&State.World.Seasons=>"mine-pumps",
            BuildingKind.Windmill when d.DriveUntil<=Day&&Berth(b.Position)!=null=>"waterwheels",
            BuildingKind.Windmill when d.DriveUntil>Day+1&&d.ToolUntil<=Day&&n.Amount(Resource.Iron)>8=>"mill-gearing",
            BuildingKind.Toolworks when !Connected(b)&&d.DriveUntil<=Day&&n.Amount(Resource.Tools)>3&&Berth(b.Position)!=null=>"wind-power",
            BuildingKind.Farm when d.ToolUntil<=Day&&n.Amount(Resource.Iron)>8&&d.WaterUntil>Day=>"iron-ploughs",
            BuildingKind.Farm when d.DriveUntil<=Day&&d.WaterUntil>Day&&n.Amount(Resource.Food)>Population(n.Id)*6=>"draft-power",
            BuildingKind.Farmhouse when District(b).Any(h=>h.Kind==BuildingKind.House&&h.Design!.Pressure>1&&h.Design.MidwifeUntil<=Day)=>"midwifery",
            _=>null
        };
        if(programme!=null&&HasService(n,programme))return programme;
        string? key=b.Kind switch
        {
            BuildingKind.TownHall when b.Design!.Exhibit==""=>"cave-painting",
            BuildingKind.Farm when Connected(b)&&n.Amount(Resource.Steel)>12&&n.Amount(Resource.Tools)>8=>"closed-farms",
            BuildingKind.Farm=>"irrigation",
            BuildingKind.CivicOffice when District(b).Any(s=>s.Factory?.Pollution>4)=>"ecological-restoration",
            BuildingKind.CivicOffice when District(b).Any(s=>s.Design?.Pressure>1&&s.Design?.WaterUntil<=Day)=>"aqueducts",
            BuildingKind.GatheringCamp=>"herbal-lore",
            BuildingKind.Watchtower when FightingWar(n.Id)=>Connected(b)?"radio":"signal-fires",
            BuildingKind.Barracks when FightingWar(n.Id)=>"field-dressings",
            BuildingKind.MeetingHouse=>"theatres",
            BuildingKind.ResearchInstitute when n.Amount(Resource.Tools)>8=>"research-labs",
            BuildingKind.University=>"experimental-method",
            BuildingKind.Substation when FightingWar(n.Id)&&n.Amount(Resource.Tools)>8&&n.Amount(Resource.Steel)>15=>"civil-shields",
            _=>null
        };
        return key!=null&&HasService(n,key)?key:null;
    }
}
