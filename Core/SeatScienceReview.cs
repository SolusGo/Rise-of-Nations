using E=Sovereign.Core.NationEffect;
using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void ScienceDay(Nation n)
    {
        var s=n.Seat;
        int V(string k)=>s.Read(k);
        void Set(string k,int value)=>s.Set(k,value);
        void Add(string k,int amount=1)=>s.Add(k,amount);
        int term=V("days"),risk=V("risk"),grade=ScienceGrade(n);
        if(term>0)Add("days",-1);
        void Prune(string count,string prefix)
        {
            for(int i=V(count)-1;i>=0;i--)
            {
                if(State.Buildings.TryGetValue(V(prefix+i),out var site) && site.Nation==n.Id && site.Health>0 && site.Complete)continue;
                Add(count,-1);Set(prefix+i,V(prefix+V(count)));Set(prefix+V(count),0);
                Minute(n,"Station lost","An observation site was removed from the register.",-1);
            }
        }
        switch(s.Number)
        {
            case 241:
            {
                for(int i=V("fellows")-1;i>=0;i--)
                {
                    var scholar=ScienceFellow(n,V("scholar"+i));
                    if(scholar==null)
                    {
                        if(i<V("split"))Add("split",-1);
                        Add("fellows",-1);
                        for(int j=i;j<V("fellows");j++)Set("scholar"+j,V("scholar"+(j+1)));
                        Set("scholar"+V("fellows"),0);
                        Minute(n,"Fellowship ended","A scholar withdrew from collaborative work.");
                        continue;
                    }
                    if(risk>=4)continue;
                    string task=i<V("split")?"soil":"structures";
                    int credit=scholar.CareerStudy is {Work:>=40} || StaffedTier(scholar)>0?2:1;
                    Set(task,Math.Min(12,V(task)+credit));
                }
                bool divided=V("fellows")<2 || V("split")>0 && V("split")<V("fellows");
                Set("risk",Math.Clamp(risk+(divided?-1:1),0,6));
                break;
            }
            case 242 when term>0:
            {
                var site=State.Buildings.GetValueOrDefault(V("site"));
                bool eligible=site!=null && site.Nation==n.Id && site.Health>0 && ScienceFellow(n,V("examiner"))!=null;
                if(eligible && site!.Complete && site.Health>=.9f*MaxStructureHealth(site))
                {
                    Set("passedSite",site.Id);Add("certificates");Minute(n,"Engineering certificate",$"{site.Kind} #{site.Id} passed a structural inspection.",3);
                }
                else if(!eligible || term==1){Set("risk",1);Minute(n,"Practical failed","The site or examiner was unavailable at inspection.",-2);}
                else break;
                Set("site",0);Set("days",0);
                break;
            }
            case 243:
            {
                Prune("stations","sky");
                if(term==0)break;
                int readings=0;
                if(ScienceFellow(n,V("observer"))!=null && risk<4)
                    for(int i=0;i<V("stations");i++)
                    {
                        if(CollectiveSite(n,V("sky"+i)) is not {} site ||
                            State.Weather.Values.Any(h=>h.Nation==n.Id && h.Kind==WeatherHazard.Storm &&
                                h.Starts<=Day && h.Ends>Day && h.Center.DistanceTo(site.Position)<=24))continue;
                        readings+=site.Kind is B.MeridianObservatory or B.Observatory?2:1;
                    }
                if(readings>0){Add("risk");Set("readings",Math.Min(12,V("readings")+readings));}
                if(V("readings")==12)
                {
                    Add("campaigns");Set("days",0);Set("observer",0);Set("risk",0);
                    if(HasAges)ExchangeScienceIdea(n,ResearchField.Navigation,"Celestial almanac");
                    Minute(n,"Almanac complete","Twelve observations confirmed a navigation reference.",3);
                }
                else if(term==1)
                {
                    Set("observer",0);Minute(n,"Campaign expired","The observer missed the celestial window.",-2);
                }
                break;
            }
            case 244 when V("garden")!=0:
            {
                var plot=CollectiveSite(n,V("garden"));
                if(plot==null || ScienceFellow(n,V("gardener"))==null)Set("risk",4);
                else if(term==0 && V("varieties")>0)Set("risk",Math.Min(6,risk+1));
                else if(term>0 && V("varieties")>=2 && HasFood && Food.Fields.TryGetValue(plot.Id,out var field) && field.Nation==n.Id)
                    field.Soil=Math.Min(1,field.Soil+.01f+.005f*grade);
                break;
            }
            case 246 when V("prototype")!=0 && V("trials")<2 && risk<2:
            {
                var kind=V("prototype")==1?B.Quarry:B.Farm;
                if(ScienceFellow(n,V("maker"))!=null && CommerceHosts(n).Any(t=>t.Kind==kind))Add("trials");
                else {Add("risk");Minute(n,"Field trial delayed",$"An inventor and staffed {kind} are required.",-1);}
                break;
            }
            case 247 when term>0:
            {
                var c=ScienceFellow(n,V("expert"));
                int merit=c==null?0:ScienceMerit(n,c);
                if(merit==0 || ScienceDiscipline(State.Buildings[c!.Workplace].Kind)!=V("sector"))
                {
                    Set("risk",1);Set("days",0);Set("merit",0);
                    Minute(n,"Credentials suspended","The appointment no longer matches the expert’s real work.",-3);
                }
                else if(term==1)
                {
                    Add("tenures");Set("expert",0);Set("merit",0);
                    Minute(n,"Portfolio completed",$"{c.PersonalName} completed a technical term.",3);
                }
                else Set("merit",merit);
                break;
            }
            case 248:Prune("slots","lab");break;
            case 249 when V("ruin")!=0:
            {
                var ruin=ScienceRuin(n,V("ruin"));
                if(ruin==null){Set("risk",1);break;}
                Set("risk",0);
                if(V("records")<3 && ScienceFellow(n,V("curator"))!=null)Add("records");
                if(ruin.RestoredBy>0 && V("records")>=3 && State.Buildings.TryGetValue(ruin.RestoredBy,out var site) &&
                    site.Nation==n.Id && site.Complete && site.Health>0 && site.Kind==ruin.Kind && site.Position==ruin.Position)
                {
                    Set("ruin",0);Set("records",0);Add("restored");
                    Minute(n,"Historic reconstruction",$"{ruin.Kind} #{site.Id} completed at the original site.",4);
                }
                break;
            }
            case 251 when V("station")>0:
                if(ScienceFellow(n,V("observer"))==null || CollectiveSite(n,V("station"))==null)Set("risk",1);
                else{Set("risk",0);Set("readings",Math.Min(8,V("readings")+1));}
                break;
            case 252 when term>0:
            {
                var ship=State.Vessels.GetValueOrDefault(V("ship"));
                bool live=ship!=null && ship.Nation==n.Id && HasCrew(ship) && ship.Health>0;
                if(live && ScienceVisible(n,ship!.Position) && Water.Open(ship.Position))
                {
                    int samples=V("samples");
                    bool distinct=true;
                    for(int i=0;i<samples;i++)
                    {
                        var previous=new Point((V("x"+i)-500000)/10f,(V("y"+i)-500000)/10f);
                        if(ship.Position.DistanceTo(previous)<12){distinct=false;break;}
                    }
                    if(distinct)
                    {
                        Set("x"+samples,500000+(int)MathF.Round(ship.Position.X*10));
                        Set("y"+samples,500000+(int)MathF.Round(ship.Position.Y*10));
                        int depth=(int)MathF.Round(-Terrain.Height(ship.Position)*10);
                        Set("depth",depth);Add("samples");
                        Minute(n,"Marine sounding",$"{ScienceLocation(ship.Position)} · depth {depth/10f:0.0} m.");
                    }
                }
                if(V("samples")==3)
                {
                    Add("voyages");Set("ship",0);Set("days",0);Set("chartDays",6+grade);
                    Minute(n,"Expedition returned","Three independent soundings entered the coastal chart.",3);
                }
                else if(!live || term==1)
                {
                    Set("risk",1);Set("ship",0);Set("days",0);
                    Minute(n,"Expedition interrupted","The vessel or survey window became unavailable.",-2);
                }
                break;
            }
        }
        if(s.Number==252 && V("chartDays")>0)Add("chartDays",-1);
        if(V("proofDays")>0)new FieldEvidence(this,n,grade).Review();
    }

    private void ExchangeScienceIdea(Nation n,ResearchField field,string source)
    {
        if(!HasAges)return;
        int age=CurrentAge(n.Id);
        string[] ideas=AgeBook.Current.Technologies.Where(t=>t.Common && t.Field==field && t.Age<=age+1).Select(t=>t.Id).ToArray();
        Inspire(n.Id,source,.14f,ideas);
    }
}

public sealed partial class NationPolicy
{
    internal static void ScienceEffects(SeatState s,Action<E,float> change)
    {
        int V(string key)=>s.Read(key);
        bool active=V("days")>0;
        switch(s.Number)
        {
            case 241:
                if(active){change(E.Harvest,.12f);change(E.Construction,.10f);}
                if(V("risk")>=4)change(E.Research,-.07f);break;
            case 242:change(E.Construction,.04f*Math.Min(V("certificates"),3));if(active)change(E.Industry,-.05f);break;
            case 243:change(E.Sailing,.04f*Math.Min(3,V("campaigns")));if(active)change(E.Research,-.04f);break;
            case 244:if(V("risk")<4)change(E.Foraging,.02f*V("varieties"));if(V("garden")>0)change(E.Timber,-.04f);break;
            case 245 when active:change(E.Scouting,.12f);change(E.Roadworks,.10f);break;
            case 246 when active:
                change(E.Quarrying,V("line")==3?.08f:V("line")==1?.16f:-.05f);
                change(E.Harvest,V("line")==3?.08f:V("line")==2?.16f:-.05f);break;
            case 247 when active:
                change(V("sector") switch{1=>E.Harvest,2=>E.Industry,_=>E.Research},.02f*V("merit"));change(E.Influence,-.03f);break;
            case 248 when active:change(E.Research,.14f);break;
            case 249:
                change(E.Influence,.04f*Math.Min(4,V("restored")));
                if(V("records")==3)change(E.Construction,.07f);break;
            case 250 when active:
                change(E.Quarrying,V("guide")==1?.14f:-.04f);
                change(E.IronMining,V("guide")==2?.14f:-.04f);break;
            case 251 when active:change(V("short")==1?E.Storage:E.Harvest,.1f);break;
            case 252:if(V("chartDays")>0)change(E.Sailing,.14f);if(active)change(E.Trade,-.06f);break;
            case 253 when active:
                change(V("grant") switch{1=>E.Housebuilding,2=>E.Fortification,_=>E.FarmBuilding},.16f);break;
        }
    }
}
