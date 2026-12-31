using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Paired with WorksDay. Contracts follow their original site identifiers.
    private void WorksPledges(Nation n,SeatBoard? board)
    {
        var s=n.Seat;int grade=CollectiveEra(n);
        int V(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Add(string key,int delta=1)=>s.Add(key,delta);
        int period=4+grade;
        void Benefit(string key){Add(key);Set("bonusDays",period);}
        if(board==null)
        {
            if(V("bonusDays")>0)Add("bonusDays",-1);
            switch(s.Number)
            {
                case 312 when V("bondSite")>0:
                {
                    int id=V("bondSite");
                    var target=WorksTarget(n,id);
                    if(V("contracts")>V("baseline") && target?.Complete==true && V("site")==id)
                    {
                        Benefit("bonds");Set("bondSite",0);
                        Minute(n,"Handover bond","The contractor completed the bonded project. Civic works +8%.",3);
                    }
                    else if(target==null || V("site")!=id || V("days")==0 ||
                        V("checkTime")==1 && (int)(target.Progress*1000)<V("threshold"))
                    {
                        Set("bondSite",0);Set("risk",1);Minute(n,"Handover bond lost","The interim milestone or handover was missed. Suppliers kept the fee.",-3);
                    }
                    else if(V("checkTime")>0)Add("checkTime",-1);
                    break;
                }
                case 313 when V("backup")>0:
                {
                    var station=CollectiveSite(n,V("source"));var load=WorksTarget(n,V("backup"));
                    if(station?.Kind!=B.PowerStation || load==null || !GridLoad(load) || load.Design?.Paused!=false ||
                        station.Position.DistanceTo(load.Position)>GridReach(station) || Connected(load))
                    {Set("backup",0);Minute(n,"Standby cancelled","The call is no longer valid. Committed fuel remains in reserve.");}
                    else if(V("reserve")==0)
                    {Set("backup",0);Minute(n,"Standby lost","Reserve fuel was used elsewhere.",-1);}
                    else
                    {
                        Add("reserve",-1);Add("standbys");Add("restored");Set("risk",0);Set("backup",0);
                        load.Design!.PoweredUntil=Day;load.Design.FedBy=station.Id;
                        Minute(n,"Standby power",$"One emergency charge restored {load.Kind} #{load.Id}.",2);
                    }
                    break;
                }
                case 316 when V("fallow")>0:
                    if(V("days")>0 || CollectiveSite(n,V("refuge")) is not {Kind:B.LumberCamp})
                    {
                        Set("fallow",0);Set("risk",1);Minute(n,"Closure broken","The camp closed or a new cut started before inspection.",-2);
                    }
                    else
                    {
                        Add("fallow",-1);
                        if(V("fallow")==0)
                        {
                            Set("cover",10);Benefit("reserves");Minute(n,"Forest reserve","The uncut buffer restored full cover and +8% timber.",2);
                        }
                    }
                    break;
                case 317 when V("marshal")>0:
                {
                    var officer=CareVolunteer(n,V("marshal"));var field=CollectiveSite(n,V("field"));
                    if(officer==null || field==null || !Vigil(field,officer) || V("site")!=V("field") || V("days")==0 && V("cycles")==V("baseline"))
                    {
                        Set("marshal",0);Minute(n,"Field marshal withdrawn","The lookout or heat project became unavailable.",-2);
                    }
                    else
                    {
                        Set("risk",Math.Max(0,V("risk")-1));
                        if(V("days")==0)
                        {
                            Set("marshal",0);Benefit("drills");officer.Happiness=Math.Min(100,officer.Happiness+5);
                            Minute(n,"Safety drill","The field remained operational. Repair speed +8%.",2);
                        }
                    }
                    break;
                }
            }
            return;
        }

        bool Vigil(Building host,Citizen c)=>c.Position.DistanceTo(host.Position)<=26+4*grade && SameShore(c.Position,host.Position);
        string? ongoing=V("bonusDays")>0?"Wait for the previous contract benefit to end.":null;
        void Note(string text)=>board.Describe(board.Title,board.Briefing+"\n"+text);
        void Offer(string id,string label,string detail,int gold,int priority,string? reason,Action apply)=>
            board.Offer(id,label,detail,gold,reason,priority,()=>{apply();return detail;});
        if(ongoing!=null)Note($"Contract benefit · {V("bonusDays")} days");
        switch(s.Number)
        {
            case 311:
            {
                var mine=CollectiveSite(n,V("last"));
                var recipient=mine==null?null:ReviewRoster(n.Id).Where(c=>c.Workplace==mine.Id && CareResident(n,c.Id)!=null).MinBy(c=>c.Wealth);
                Note($"Crew payments {V("bonuses")} · last mine #{V("last")}");
                Offer("share","Share the concession · "+recipient?.PersonalName,$"Pay three gold to the lowest-paid eligible worker at the last successful mine. Remove one dispute and gain 8% extraction for both trades for {period} days.",3,89,
                    ongoing??(mine==null || !WorksDeposit(mine) || V("concessions")<=V("paid") || recipient==null?"Requires an unpaid successful claim and a remaining mine worker.":null),()=>{
                        Set("paid",V("concessions"));Set("risk",Math.Max(0,V("risk")-1));recipient!.Wealth+=3;
                        recipient.Happiness=Math.Min(100,recipient.Happiness+4);Benefit("bonuses");
                    });break;
            }
            case 312:
            {
                var site=WorksTarget(n,V("site"));
                int target=site==null?0:Math.Min(1000,(int)Math.Ceiling(site.Progress*1000)+150);
                Note($"Handover bonds met {V("bonds")} · bonded site #{V("bondSite")} · progress due {V("threshold")/10f:0.#}% in {V("checkTime")} reviews");
                Offer("bond","Back the completion date",$"Reach {target/10f:0.#}% completion in two reviews, then finish before the deadline to earn 8% civic construction for {period} days. Failure triggers a default.",2,site!=null && Builders(site)>0?89:0,
                    ongoing??(V("days")<2 || site==null || site.Complete || V("bondSite")!=0 || V("bonded")==site.Id?"Need a new active project and at least two days.":null),()=>{
                        Set("bondSite",site!.Id);Set("bonded",site.Id);Set("threshold",target);Set("checkTime",2);Set("baseline",V("contracts"));
                    });break;
            }
            case 313:
            {
                var host=CommerceHosts(n).FirstOrDefault(t=>t.Kind==B.PowerStation);
                var load=host==null?null:WorksLoads(n).Where(t=>t.Position.DistanceTo(host.Position)<=GridReach(host)).OrderByDescending(t=>t.Kind==B.Hospital).FirstOrDefault();
                Note($"Standby target #{V("backup")} · successful calls {V("standbys")}");
                Offer("standby","Schedule standby · "+load?.Kind,$"Use one reserve charge at the next review if #{load?.Id} still lacks power and the station is working. A cancelled call retains the fuel.",0,
                    load!=null && load.Kind!=B.Hospital && V("risk")<2?93:0,
                    V("backup")>0 || V("reserve")==0 || load==null?"Need an interrupted service near the generator, reserve fuel and a free standby slot.":null,
                    ()=>{Set("source",host!.Id);Set("backup",load!.Id);});break;
            }
            case 314:
            {
                var school=CommerceHosts(n).FirstOrDefault(x=>x.Kind is B.School or B.University);
                Note($"Teaching cases {V("cases")} · destination {school?.Kind} #{school?.Id}");
                Offer("cases","Glaze a teaching collection",$"Spend two cooled panes at a staffed school or university. Gain 8% influence for {period} days and three scholarship support.",1,
                    V("stock")==2?92:42,ongoing??(school==null || V("stock")<2?"Need two cooled panes and an operating education site.":null),()=>{
                        Add("stock",-2);Benefit("cases");CollectiveSide(s,PoliticalInterest.Scholarship,3);
                    });break;
            }
            case 315:
            {
                var damaged=ReviewSites(n.Id).Where(x=>x.Complete && x.Kind is B.Wall or B.Gate or B.Foundry or B.Toolworks &&
                    WorksTarget(n,x.Id)!=null && x.Improvement==null && x.Health<MaxStructureHealth(x) && WorksLocal(x,R.Steel,1)).MinBy(x=>x.Health/MaxStructureHealth(x));
                Note($"Structural repairs {V("braces")} · candidate {damaged?.Kind} #{damaged?.Id}");
                Offer("brace","Install a steel brace",$"During the five-day supply contract use one more local steel on the worst damaged eligible gate, wall, toolworks or foundry. Restore up to {20+grade*5} health once per delivery.",0,92,
                    damaged==null || V("supply")==0 || V("braced")==V("deliveries")?"Requires a recent delivery and a damaged site with spare steel.":null,()=>{
                        SpendNear(n.Id,R.Steel,1,BuildingEntrance(damaged!));Set("braced",V("deliveries"));Add("braces");
                        damaged!.Health=Math.Min(MaxStructureHealth(damaged),damaged.Health+20+5*grade);
                    });break;
            }
            case 316:
            {
                var camp=CollectiveSite(n,V("site"));
                Note($"Buffer zones restored {V("reserves")} · days closed to new cutting {V("fallow")}");
                Offer("buffer","Establish a forest buffer",$"Spend two timber at the camp and defer further concessions for three days. Restore full cover and gain 8% timber for {period} days. Starting a cut early risks a dispute.",1,95,
                    ongoing??(camp?.Kind!=B.LumberCamp || V("fallow")>0 || V("days")>0 || V("harvests")<=V("rested") || !WorksLocal(camp,R.Wood,2)?
                    "Needs an unreviewed productive concession, the camp and two local timber.":null),()=>{
                        SpendNear(n.Id,R.Wood,2,BuildingEntrance(camp!));Set("refuge",camp!.Id);Set("fallow",3);Set("rested",V("harvests"));
                    });break;
            }
            case 317:
            {
                var field=CollectiveSite(n,V("site"));
                var volunteer=field==null?null:Trials(n).FirstOrDefault(c=>CareVolunteer(n,c.Id)!=null && Vigil(field,c));
                Note($"Completed drills {V("drills")} · lookout #{V("marshal")}");
                Offer("marshal","Appoint a safety lookout",$"Pay {volunteer?.PersonalName??"a volunteer"} two gold. Reduce pressure by one after each safe review while present. A completed cycle grants 8% repairs for {period} days.",2,94,
                    ongoing??(volunteer==null || V("days")<1 || V("marshal")!=0?"Requires an active field and willing local lookout.":null),()=>{
                        volunteer!.Wealth+=2;Set("marshal",volunteer.Id);Set("field",field!.Id);Set("baseline",V("cycles"));
                    });break;
            }
            case 318:
            {
                var line=CollectiveSite(n,V("site"));
                Note($"Covered batches remaining {V("shield")} · wear prevented {V("savedWear")}");
                Offer("bearing","Install a reinforced bearing",$"Use one local iron. Each of the next {2+grade} batches on this line prevents one wear. Changing lines loses coverage.",1,
                    V("shift")==2?90:60,line==null || V("shield")>0 || !WorksLocal(line,R.Iron,1)?"Need a live line with local iron and no bearing installed.":null,()=>{
                        SpendNear(n.Id,R.Iron,1,BuildingEntrance(line!));Set("shield",2+grade);Set("protectedLine",line!.Id);
                    });break;
            }
            case 319:
            {
                var finishing=CollectiveSite(n,V("supplier"));
                Note($"District kits issued {V("kits")} · finishing plant #{V("supplier")}");
                Offer("kits","Supply the repair crews",$"Spend one tool at the last contracted toolworks during the five-day supply term. Gain 8% repairs for {period} days.",1,92,
                    ongoing??(V("supply")==0 || V("chains")<=V("issued") || finishing?.Kind!=B.Toolworks || !WorksLocal(finishing,R.Tools,1)?
                    "Requires a fulfilled district contract, its active factory and a local tool.":null),()=>{
                        SpendNear(n.Id,R.Tools,1,BuildingEntrance(finishing!));Set("issued",V("chains"));Benefit("kits");
                    });break;
            }
            case 320:
            {
                var port=CollectiveSite(n,V("landing"));
                Note($"Reuse projects {V("refits")} · timber returned to service {V("reused")}");
                Offer("refit","Reinvest recovered timber",$"Use three existing local wood at the last operating recovery port to gain 8% shipbuilding for {period} days. One refit per eligible retirement.",1,85,
                    ongoing??(port==null || !IsPort(port.Kind) || V("lot")<3 || V("refitted")>=V("retired") || !WorksLocal(port,R.Wood,3)?
                    "Requires an eligible retirement, a working home port and three available timber at the port.":null),()=>{
                        SpendNear(n.Id,R.Wood,3,BuildingEntrance(port!));Set("refitted",V("retired"));Add("reused",3);Benefit("refits");
                    });break;
            }
        }
    }
}

internal static class WorksPledgeRules
{
    internal static bool Valid(SeatState s)
    {
        int V(string key)=>s.Read(key);
        return V("bonusDays")<=8 && (s.Number switch
        {
            311=>V("paid")<=V("concessions") && V("bonuses")<=V("paid"),
            312=>V("checkTime")<=2 && V("threshold")<=1000 && (V("bondSite")==0 || V("bondSite")==V("site") && V("days")>0),
            313=>V("backup")==0 || V("source")>0 && V("backup")!=V("source"),
            315=>V("braces")<=V("braced") && V("braced")<=V("deliveries"),
            316=>V("rested")<=V("harvests") && V("fallow")<=3 && (V("fallow")==0 || V("refuge")>0),
            317=>V("marshal")==0 || V("field")>0 && V("cycles")==V("baseline"),
            318=>V("shield")<=6 && (V("shield")==0 || V("protectedLine")>0),
            319=>V("kits")<=V("issued") && V("issued")<=V("chains"),
            320=>V("reused")<=V("wood") && V("reused")==3*V("refits") && V("refitted")<=V("retired") && V("lot")<=V("wood"),
            _=>true
        });
    }
}
