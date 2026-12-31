using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void RoyalHouse(VBoxContainer panel,Nation n)
    {
        if(n.Seat.Number!=1)return;
        var s=n.Seat;var m=n.Ministry;
        int ruler=n.Leader?.Citizen??0;
        int R(string key)=>s.Read(key);
        string Person(int id)
        {
            if(id==0)return "Vacant";
            if(Sim.State.Citizens.TryGetValue(id,out var c)&&c.Nation==n.Id)return $"{c.PersonalName} · {(int)c.Age}";
            if(Sim.KnownArchive(n.Id,id) is {} former)return former.Name+(former.Emigrated?" · abroad":" · deceased");
            return "Unrecorded";
        }

        var banner=Ui.Row(panel,12);
        if(ruler>0)OfficePortrait(banner,ruler,66,n.Leader!.Sequence==1?n.Profile?.FounderPortrait:null,n.Profile?.Accent);
        var title=Ui.Column(banner,3);title.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        string rank=m.RegentFor!=0?"Regent":m.Current?.Title??"Interregnum";
        SeatLine(title,$"{rank}   ·   {Person(ruler)}",Ui.Gold,18);
        SeatLine(title,m.RegentFor!=0?$"Holding the estates in trust for {Person(m.RegentFor)} until age 16.":
            $"Generation {s.Read("houseGeneration",1)}   ·   Steward {Person(m.Deputy)}   ·   {R("inheritances")} deeds honoured.",Ui.Muted,14);
        if(s.Honours.Contains("Three generations of the Crown"))SeatLine(title,"Three generations of the Crown",Ui.Green,14);
        var tabs=Ui.Row(panel,5);
        var box=Ui.Column(panel,5);
        void Line(string message,Color? colour=null)=>SeatLine(box,message,colour,14);
        string[] pages=["Succession","Family tree","Estates","Annals"];
        var buttons=new List<Button>();
        for(int i=0;i<pages.Length;i++)
        {
            int tab=i;
            buttons.Add(MenuButton(tabs,pages[i],()=>Open(tab)));
        }
        void Open(int page)
        {
            for(int i=0;i<buttons.Count;i++)buttons[i].Disabled=i==page;
            Ui.Clear(box);
            switch(page)
            {
                case 0:
                    var mode=Sim.Policy(n.Id).Government.Succession;
                    int heir=m.CrownHeir!=0?m.CrownHeir:Sim.PresumptiveHeir(n.Id)?.Id??0;
                    Line($"{mode}   ·   {(m.CrownHeir>0?"Designated":"Next in line")}   ·   {Person(heir)}",Ui.Gold);
                    if(mode==SuccessionMode.Hereditary)
                        Line("A named child may inherit through a regent. Without a nomination, adult descendants precede other relatives, then the oldest eligible resident. The family roll refreshes every six days. The ministry lists all candidates.");
                    if(R("claimRival")!=0)Line("Prior claim   ·   "+Person(R("claimRival")),Ui.Red);
                    if(R("deedForm")!=0)Line($"{Simulation.RoyalDeedName(R("deedForm"))}   ·   {R("deedCount")} estates for {Person(R("deedHeir"))}",Ui.Green);
                    if(Sim.RoyalDeedRisk(n) is {} risk)Line(risk,Ui.Red);
                    var links=Ui.Row(box,5);
                    MenuButton(links,"Heirs & deputy",()=>MinistryPage(2));
                    MenuButton(links,"Ceremony",()=>MinistryPage(0,ceremony:true));
                    var law=SeatLaw.Book[123];
                    int offset=Array.FindIndex(SeatLaw.Book.Values.Where(a=>a.Reform==law.Reform).ToArray(),a=>a==law);
                    MenuButton(links,"Succession law",()=>GovernmentPage(law.Reform?8:5,Math.Max(0,offset/10)*10));
                    break;
                case 1:
                    int root=s.Read("houseBearer",ruler);
                    var branches=Sim.State.Citizens.Values.Where(c=>c.Nation==n.Id&&c.Parent>0)
                        .Select(c=>(c.Parent,c.Id)).Concat(Sim.KnownArchives(n.Id).Where(a=>a.Parent>0).Select(a=>(a.Parent,a.Id)))
                        .ToLookup(x=>x.Parent,x=>x.Id);
                    var seen=new HashSet<int>();
                    void Branch(int id,int level,string relation)
                    {
                        if(id==0||!seen.Add(id)||seen.Count>24)return;
                        string branch=level==0?"":new string(' ',level*5)+"└  ";
                        string officeName=id==m.CrownHeir?"   ·   heir":id==m.RegentFor?"   ·   ward":"";
                        Line(branch+relation+"   ·   "+Person(id)+officeName,level==0?Ui.Gold:Ui.Paper);
                        if(level>=2)return;
                        foreach(int child in branches[id])
                        {
                            if(seen.Count>=24)break;
                            Branch(child,level+1,level==0?"Child":"Grandchild");
                        }
                    }
                    var former=m.History.Where(x=>x.Citizen==root).LastOrDefault();
                    int parent=Sim.State.Citizens.GetValueOrDefault(root)?.Parent??former?.Parent??0;
                    if(parent!=0)Line("Parent   ·   "+Person(parent),Ui.Muted);
                    Branch(root,0,m.RegentFor!=0?"Preceding sovereign":"Sovereign");
                    Branch(R("consort"),0,"Consort");
                    Branch(R("jointure"),0,"Protected branch");
                    if(parent!=0)
                        foreach(int sibling in branches[parent].Where(id=>id!=root).Take(4))Branch(sibling,0,"Sibling");
                    Line("Known family links use the recorded parent. Marriage preserves each partner’s separate family. Up to 24 relatives are shown.",Ui.Muted);
                    if(ruler!=0)MenuButton(box,"Sovereign’s biography",()=>ShowBiography(ruler));
                    break;
                case 2:
                    Line($"Working {R("estates")-R("sequestered")}   ·   Frozen {R("sequestered")}   ·   In the deed {R("deedCount")}",Ui.Gold);
                    if(R("jointure")!=0)Line($"Marriage settlement protects the descendants of {Person(R("jointure"))}.",Ui.Green);
                    Line("The form signed today survives an Age change. A failed deed suspends the listed estates. Confirm title with gold or surrender the land for public trust.");
                    int age=Sim.CurrentAge(n.Id);
                    string[] evolution=[
                        "1–4   ·   A living steward testifies to the oath. Train Command.",
                        "5–8   ·   Timber and a loyal district secure the charter. Train Administration.",
                        "9–10 or Timeless   ·   Register duplicate deeds. Train Economics.",
                        "11–13   ·   Public approval must hold through accession. Train Diplomacy.",
                        "14–16   ·   Rehearse crises. Train Foresight or Integrity."
                    ];
                    int era=age switch{0=>2,<=4=>0,<=8=>1,<=10=>2,<=13=>3,_=>4};
                    for(int i=0;i<evolution.Length;i++)Line(evolution[i],i==era?Ui.Gold:Ui.Muted);
                    break;
                case 3:
                    Line("The royal register   ·   latest twelve entries",Ui.Gold);
                    var records=Sim.KnownHistory(n.Id).Where(e=>e.Nation==n.Id&&e.Kind==HistoricalEventKind.Honour&&
                        e.Cause.StartsWith("Royal house · ",StringComparison.Ordinal)).TakeLast(12).Reverse().ToList();
                    if(records.Count==0)Line("Signed marriages, deeds, accessions and commemorations will appear here.",Ui.Muted);
                    foreach(var entry in records)Line($"{new CampaignDate(entry.Day)}   ·   {entry.Cause["Royal house · ".Length..]}");
                    MenuButton(box,"All previous reigns",()=>MinistryPage(3));
                    break;
            }
        }
        Open(0);
    }
}
