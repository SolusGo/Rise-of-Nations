using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class FieldEvidence
    {
        internal void Science(Citizen[] willing)
        {
            int term=V("days");
            switch(s.Number)
            {
                case 241:
                    int split=V("split");
                    Offer("colloquium","Pair the research circles","Keep a named soil fellow and a structures fellow in their respective teams for two days. Each team gains two research points and eases a dispute.",2,
                        V("soil")<6 && V("structures")<6?86:0,split==0 || split>=V("fellows") || V("risk")>=4?
                        "Needs an active fellow in each circle.":null,2,V("scholar0"),V("scholar"+split));
                    break;
                case 242:
                    int building=V("passedSite");
                    var second=willing.FirstOrDefault(c=>c.Id!=V("examiner"));
                    Offer("reinspect","Request a second inspection",$"Use one stone for a structural check by {second?.PersonalName} at site #{building}. Keeping 90% integrity over two days earns five Industry support and three trust.",1,87,
                        second==null || Site(building)==null || !Fresh(building) || !Stock(Resource.Stone,1)?
                        "Pass a new building, appoint a distinct inspector and retain one stone.":null,2,building,second?.Id??0,building,begin:()=>Use(Resource.Stone,1));
                    break;
                case 243:
                    var relief=willing.FirstOrDefault(c=>c.Id!=V("observer"));
                    Offer("relief-watch","Relieve the night observer",$"{relief?.PersonalName} checks the instruments for two nights. Each productive night removes one point of drift. Storms yield no credit.",1,
                        V("risk")>0?89:0,term<2 || relief==null || Person(V("observer"))==null || V("risk")>=4?
                        "Requires an active aligned watch, second observer and two nights.":null,2,V("observer"),relief?.Id??0,mark:V("readings"));
                    break;
                case 244:
                    Offer("herbarium","Prepare a reference collection",$"Use one wood for specimen cases. Preserve two varieties under the same gardener for two days. Extend protection by {2+grade} days without taking another specimen.",2,91,
                        V("varieties")<2 || !Fresh(V("varieties")) || term<2 || V("garden")==0 || Person(V("gardener"))==null || !Stock(Resource.Wood,1)?
                        "Tend two or more varieties, add a new specimen since the last collection and reserve one wood.":null,
                        2,V("garden"),V("gardener"),V("varieties"),begin:()=>Use(Resource.Wood,1));
                    break;
                case 245:
                    var envoy=willing.FirstOrDefault();
                    int partner=V("atlasPartner");
                    Offer("conference","Convene a mapping conference",$"Keep {envoy?.PersonalName}, mutual contact and the original research pact for two days after exchanging sheets. Add two mutual trust and three days of atlas use.",2,94,
                        !Fresh(V("exchanges")) || envoy==null || term<2 || !MapPartner(partner-1)?
                        "Requires a new exchange and continuing access to its partner.":null,2,partner,envoy?.Id??0,V("exchanges"));
                    break;
                case 246:
                    Offer("field-licence","Audit production under licence","Retain the maker and show actual licensed output for two consecutive days. Frames need stone, drills need food and open licences need both. Gain three further licence days.",2,86,
                        term<=2 || V("line")==0 || Person(V("maker"))==null || !Fresh(V("licences"))?
                        "Requires a new licence with three days remaining and its original maker.":null,2,V("line"),V("maker"),V("licences"));
                    break;
                case 247:
                    var trainee=willing.FirstOrDefault(c=>c.Id!=V("expert"));
                    Offer("attachment","Open a technical placement",$"{trainee?.PersonalName} spends two days learning from the appointee. Retain the expert’s matching trade for an extra term day and {3+grade} pupil happiness.",2,87,
                        trainee==null || term<3 || Person(V("expert"))==null || !Fresh(V("tenures")+1)?
                        "Requires an expert, pupil and three term days. One placement per tenure.":null,2,V("expert"),trainee?.Id??0,V("tenures")+1);
                    break;
                case 248:
                    var reviewer=willing.FirstOrDefault(c=>c.Id!=V("operator"));
                    Offer("blind","Repeat under blind review",$"{reviewer?.PersonalName} independently checks the last subject for two days. A working instrument and the same operator add one confirmed reading and clear two interference.",2,
                        V("risk")>=2?89:0,V("study")==0 || V("risk")>=4 || V("slots")==0 || reviewer==null || Person(V("operator"))==null?
                        "Take a reading on a working instrument, avoid saturation and recruit a second observer.":null,2,V("operator"),reviewer?.Id??0,mark:V("study"));
                    break;
                case 249:
                    int file=V("ruin");
                    Offer("rubbing","Preserve an architectural rubbing","Use one wood. Keep the excavation visible and the curator available for two days. A dated historic entry and four Scholarship support survive rebuilding.",2,94,
                        file==0 || !Fresh(file) || game.ScienceRuin(n,file)==null || Person(V("curator"))==null || !Stock(Resource.Wood,1)?
                        "Open an excavation on a visible national ruin and retain one wood.":null,2,file,V("curator"),file,begin:()=>Use(Resource.Wood,1));
                    break;
                case 250:
                    int raw=V("deposits")>0?V("ore"+(V("deposits")-1)):0;
                    int ore=(uint)(raw-1)<game.Terrain.Deposits.Count?
                        game.Terrain.Deposits[raw-1].Kind==DepositKind.Stone?1:2:0;
                    Offer("assay","Compare a production sample","Compare the latest visible and verified deposit with two days of actual matching stone or iron output. Improve Industry support and extend matching published guidance.",1,88,
                        ore==0 || !Fresh(raw) || V("risk")!=0 || (V("known")&ore)==0 || !game.ScienceVisible(n,game.Terrain.Deposits[raw-1].Position)?
                        "Verify a visible new mineral deposit first.":null,2,raw,ore,raw);
                    break;
                case 251:
                    int until=V("outlook")-Day;
                    Offer("corroborate","Verify the seasonal outlook","Keep the same station and observer until the forecast season starts. Matching the local growth category extends the outlook by three days. Weather precautions remain separate.",1,88,
                        until is <1 or >6 || V("risk")!=0 || V("station")==0 || Person(V("observer"))==null || !Fresh(V("outlook"))?
                        "Publish an outlook for the approaching season.":null,until,V("station"),V("observer"),V("outlook"),V("short"));
                    break;
                case 252:
                    Offer("transect","Commission a second transect","Obtain one additional distinct sounding within two days aboard the same crewed vessel. Gain two replacement charts. Sailing orders remain unchanged.",2,91,
                        V("ship")==0 || term<2 || V("samples") is <1 or >2 || !Fresh(V("voyages")+1)?
                        "Begin a voyage and obtain a first sounding. One transect per successful voyage.":null,2,V("ship"),V("samples"),V("voyages")+1,V("voyages"));
                    break;
                case 253:
                    var kind=V("grant") switch{1=>B.House,2=>B.Watchtower,_=>B.Farm};
                    var site=term>0?game.ReviewSites(n.Id).FirstOrDefault(x=>x.Nation==n.Id && x.Kind==kind && x.Health>0 && !x.Complete):null;
                    Offer("practicum","Prove a layout on site",$"Complete the selected {kind} #{site?.Id} within three days of the current planning grant. A practical success returns one planning credit.",1,91,
                        site==null || V("grant")==0 || term<4 || !Fresh(V("proofs"))?
                        "Open a matching housing, watchtower or farm project. Requires four grant days and a fresh proof.":null,3,site?.Id??0,V("grant"),V("proofs"));
                    break;
            }
        }

        private void ReviewScience(int a,int b,int mark,bool last)
        {
            switch(s.Number)
            {
                case 241:
                    bool Paired(int id,bool soil)=>Person(id)!=null && Enumerable.Range(0,V("fellows")).Any(i=>V("scholar"+i)==id && (i<V("split"))==soil);
                    if(!Paired(a,true) || !Paired(b,false) || V("risk")>=4)Result(false,"The designated circles changed. No extra research assigned.");
                    else if(last)
                    {
                        Set("soil",Math.Min(12,V("soil")+2));Set("structures",Math.Min(12,V("structures")+2));
                        Set("risk",Math.Max(0,V("risk")-1));Result(true,"The cross-disciplinary pair contributed to both studies.");
                    }
                    break;
                case 242:
                    if(Site(a) is not {} building || building.Health<game.MaxStructureHealth(building)*.9f || Person(b)==null)
                        Result(false,"The structural check failed. Existing certificates are unchanged.",-2);
                    else if(last){Support(PoliticalInterest.Industry,5);Result(true,$"Independent inspection confirmed site #{a}.",3);}
                    break;
                case 243:
                    if(Person(a)==null || Person(b)==null || V("observer")!=a && V("readings")<12)
                        Result(false,"The observing partnership ended.");
                    else
                    {
                        if(V("readings")>mark){Set("risk",Math.Max(0,V("risk")-1));Set("proofMark",V("readings"));}
                        if(last || V("readings")==12)Result(V("readings")>mark,V("readings")>mark?"The final watch was confirmed.":"No usable final reading.");
                    }
                    break;
                case 244:
                    if(V("garden")!=a || game.CollectiveSite(n,a)==null || V("gardener")!=b || Person(b)==null)
                        Result(false,"The conservation plot or keeper changed.");
                    else if(last)
                    {Set("days",Math.Min(21,V("days")+2+grade));Set("risk",0);Result(true,"Reference material preserved. Garden protection extended.",2);}
                    break;
                case 245:
                    if(!MapPartner(a-1) || Person(b)==null || a!=V("atlasPartner"))Result(false,"Mutual access or volunteer consent ended.");
                    else if(last)
                    {
                        game.ChangeRelation(n.Id,a-1,2,0,"Joint mapping conference");game.ChangeRelation(a-1,n.Id,2,0,"Joint mapping conference");
                        Set("days",Math.Min(21,V("days")+3));Result(true,"Survey standards agreed. No new terrain disclosed.");
                    }
                    break;
                case 246:
                    bool stone=n.Production[(int)Resource.Stone]>=1,food=n.Production[(int)Resource.Food]>=1;
                    if(V("line")!=a || Person(b)==null || V("days")==0 || a!=2 && !stone || a!=1 && !food)
                        Result(false,"The audit found no continuous production for this licence.",-1);
                    else if(last){Set("days",Math.Min(21,V("days")+3));Result(true,"Production confirmed. Licence extended.",2);}
                    break;
                case 247:
                    if(V("expert")!=a || V("merit")==0 || V("days")==0 || Person(b) is not {} trainee)
                        Result(false,"The appointee lost credentials or the pupil withdrew.");
                    else if(last){Encourage(trainee,3+grade);Set("days",Math.Min(21,V("days")+1));Result(true,$"{trainee.PersonalName} completed a placement without changing trade.");}
                    break;
                case 248:
                    if(Person(a)==null || Person(b)==null || V("operator")!=a || V("study")!=mark || V("risk")>=4 ||
                        !Enumerable.Range(0,V("slots")).Any(i=>game.CollectiveSite(n,V("lab"+i))!=null))
                        Result(false,"The instrument, team or controlled observation changed.");
                    else if(last)
                    {
                        string key=mark==1?"motion":"light";
                        Set(key,Math.Min(9,V(key)+1));Set("risk",Math.Max(0,V("risk")-2));Result(true,"Independent reading confirmed. Interference reduced.");
                    }
                    break;
                case 249:
                    if(V("ruin")!=a || game.ScienceRuin(n,a) is not {} ruin || Person(b) is not {} curator)
                        Result(false,"The curator lost access to the excavation.");
                    else if(last)
                    {
                        if(V("proofWins")<32)game.Record(HistoricalEventKind.Honour,n.Id,b,curator.PersonalName,ruin.Position,
                            $"Preserved the design of {ruin.Kind} #{a}, lost on day {ruin.Day}",a);
                        Support(PoliticalInterest.Scholarship,4);Result(true,"Architectural evidence preserved without salvage.",2);
                    }
                    break;
                case 250:
                    Resource kind=b==1?Resource.Stone:Resource.Iron;
                    if((uint)(a-1)>=game.Terrain.Deposits.Count || !game.ScienceVisible(n,game.Terrain.Deposits[a-1].Position) || n.Production[(int)kind]<1)
                        Result(false,"Visibility or matching national output was lost.");
                    else if(last)
                    {
                        Support(PoliticalInterest.Industry,4);
                        if(V("guide")==b && V("days")>0)Set("days",Math.Min(21,V("days")+2));
                        Result(true,"Domestic production corroborated the mapped mineral.");
                    }
                    break;
                case 251:
                    if(V("station")!=a || V("observer")!=b || V("risk")!=0 || game.CollectiveSite(n,a) is not {} station)
                        Result(false,"Continuous weather coverage failed.");
                    else if(last)
                    {
                        bool match=(game.SeasonalGrowth(station.Position,game.CurrentSeason)<1)==(mark==1);
                        if(match)Set("days",Math.Min(21,V("days")+3));
                        Result(match,match?"Local growth matched the outlook. Guidance extended.":"The seasonal category diverged.",match?2:-1);
                    }
                    break;
                case 252:
                    if(V("samples")>b && (V("ship")==a || V("voyages")>mark))
                    {Set("charts",Math.Min(6,V("charts")+2));Result(true,"A new sounding confirmed the transect. Two replacement charts issued.");}
                    else if(last || V("ship")!=a)Result(false,"The vessel did not reach another distinct sample.");
                    break;
                case 253:
                    if(!game.State.Buildings.TryGetValue(a,out var plot) || plot.Nation!=n.Id || plot.Health<=0 || V("days")==0 || V("grant")!=b)
                        Result(false,"The project or grant became unavailable.");
                    else if(plot.Complete){Set("credits",Math.Min(9,V("credits")+1));Result(true,"A finished project earned a practical planning credit.",2);}
                    else if(last)Result(false,"Construction continues beyond the review period.");
                    break;
            }
        }
    }
}
