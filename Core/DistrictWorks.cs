namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static readonly string[] Exhibits=["cave-painting","monuments","scriptoria","photography","cultural-archives","generative-design","living-memory"];
    private static readonly string[] FieldGrants=["experimental-method","research-labs","specialist-models","atomic-science","frontier-theory"];
    private static readonly string[] LocalClasses=["technical-colleges","guilds","oral-tradition","remote-teaching"];
    private static readonly string[] News=["gazettes","broadcasting","television","digital-media"];

    private bool DistrictLoad(Building b)=>b.Kind switch
    {
        BuildingKind.Dock=>HasService(State.Nations[b.Nation],"ocean-arcologies"),
        BuildingKind.Farm=>HasService(State.Nations[b.Nation],"closed-farms"),
        BuildingKind.CivicOffice=>HasService(State.Nations[b.Nation],"disaster-planning")||HasService(State.Nations[b.Nation],"television"),
        BuildingKind.PrintingHouse=>HasService(State.Nations[b.Nation],"broadcasting"),
        BuildingKind.Watchtower=>HasService(State.Nations[b.Nation],"radio"),
        BuildingKind.Observatory=>HasService(State.Nations[b.Nation],"frontier-theory"),
        _=>false
    };

    private float FieldConditions(Building field)
    {
        float weather=CropWeather(field.Position);
        if(field.Design is not {} d||d.Paused)return weather;
        if(d.IndoorUntil>Day&&Connected(field))return 1.45f;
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
            "staff-college"=>people.Where(c=>c.Unit!=null).OrderByDescending(c=>c.Experience),
            "regimental-command"=>people.Where(c=>c.Unit!=null).OrderBy(c=>c.Experience),
            "scriptoria" or "photography"=>people.Where(c=>c.CareerStudy?.Work>0).OrderByDescending(c=>c.CareerStudy!.Work),
            _ when LocalClasses.Contains(key)=>people.Where(c=>c.Adult&&c.Unit==null&&c.CareerStudy==null),
            _=>people.Where(c=>c.Adult&&c.Unit==null).OrderByDescending(c=>c.Age)
        };
    }
    private string? LocalProblem(Nation n,Building b,string key)
    {
        var d=b.Design!;
        if(Exhibits.Contains(key)&&d.Exhibit==key)return "Already exhibited here";
        if(FieldGrants.Contains(key))
        {
            if(n.Knowledge!.GrantUntil>Day)return "Finish the current research grant";
            if(n.Research.Queue.Count==0&&key is not ("atomic-science" or "frontier-theory"))return "Queue a subject to specialise in first";
        }
        if((Exhibits.Contains(key)||LocalClasses.Contains(key)||key is "herbal-lore" or "field-dressings" or "staff-college" or
            "regimental-command" or "theatres" or "welfare-services")&&!Candidates(b,key).Any())
            return key switch
            {
                "herbal-lore" or "field-dressings"=>"No wounded patients within 26 m",
                "remote-teaching"=>"Requires a new civilian pupil more than 26 m away",
                "scriptoria" or "photography"=>"Bring a credited scholar within 26 m",
                "welfare-services"=>"No displaced households within 26 m",
                _=>"No eligible participants within 26 m"
            };
        if((News.Contains(key)||key is "hearthcraft" or "aqueducts" or "disaster-planning")&&!Audience(b,key).Any())
            return key=="digital-media"?"Connect a residential tower to the grid":"No housing within reach";
        return key switch
        {
            "beacon-lines" when !District(b,46).Any(t=>t.Kind==BuildingKind.Watchtower&&t!=b)=>"Requires another tower within 46 m",
            "seed-exchanges" when !District(b).Any(f=>f.Kind==BuildingKind.Farm&&f.CropStock<Rules.Buildings[f.Kind].Crops*.5f)=>"No depleted farms nearby",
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
            var field=key switch{"technical-colleges"=>ResearchField.Power,"guilds"=>ResearchField.Industry,_=>ResearchField.Scholarship};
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
            case "regimental-command":case "staff-college":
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
                    f.CropStock=Math.Max(f.CropStock,Rules.Buildings[f.Kind].Crops*.5f);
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
