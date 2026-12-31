using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
using H=Sovereign.Core.HistoricalEventKind;
namespace Sovereign.Core;
public sealed partial class Simulation
{
    private sealed partial class HobbyOffice
    {

        void Railway()
        {
            bool Ready(RailLine x)=>x.Nation==Id && x.Construction>=1 && !x.Closed && x.Health>0 && x.Path.Length>=2 &&
                SiteAt(x.From)!=null && SiteAt(x.To)!=null;
            Building? SiteAt(int id)=>sim.CollectiveSite(n,id);
            var line=sim.State.Railways.GetValueOrDefault(V("rail"));
            if(Review)
            {
                if(!Busy)return;
                if(V("proposal")>0)
                {
                    if(Site()==null || Site("target")==null || Host==null){Finish(false,"proposals","An endpoint or modeller was lost.");return;}
                    if(Last)
                    {
                        Set("draft"+(V("proposals")%4),V("target"));Award(Host!);
                        Finish(true,"proposals",$"Proposed route to #{V("target")} displayed as a {V("length")} cm study.");
                    }
                    return;
                }
                if(line==null || !Ready(line) || Host==null){Finish(false,"layouts","The railway closed or the modeller withdrew.");return;}
                Add("segments",Grade>=3?2:1);
                if(V("segments")>=V("pieces"))
                {
                    Set("copy"+(V("layouts")%5),line.Id);Award(Host!);
                    Finish(true,"layouts",$"A miniature of freight stations #{line.From} to #{line.To} was completed.");
                }
                else if(Last)Finish(false,"layouts","The model railway missed exhibition day.");
                return;
            }
            bool classic=!sim.HasLocalInventories;
            Show("Miniature railway atlas",$"Line #{V("rail")} · Scale 1:{V("scale",100)} · Model length {V("length")} cm · Sections {V("segments")}/{V("pieces")} · Layouts {V("layouts")} · Studies {V("proposals")}\n"+
                (classic?"Local inventories are disabled. Build scale studies of possible routes between your real workplaces. Proposals create no tracks or operational layout credits.":
                "Reproduce a domestic railway or draft a preliminary route study. Length, turns and scale determine the miniature. Build one section daily, two with modern tools."),
                classic?"Exhibit three route studies":"Build three different layouts",classic?V("proposals")>=3:V("layouts")>=3,"The reference site closed. Check both endpoints before starting another model.");
            Charter("model","Charter a model railway society","Use real line endpoints and a scaled track length to design miniature layouts.",4);
            Offer("scale","Change model scale","Alternate 1:100 and 1:50 between builds. A larger layout takes more sections.",0,
                !Free?"Change scale before building.":null,0,()=>{Set("scale",V("scale",100)==100?50:100);return "Scale changed.";});
            foreach(var rail in sim.State.Railways.Values.Where(Ready).Take(7))
            {
                var start=SiteAt(rail.From)!;
                int length=Math.Max(1,(int)(rail.Length*100/V("scale",100))),parts=Math.Clamp(length/15+rail.Path.Length/2,2,12);
                var artisan=Pool().FirstOrDefault();
                Offer("line-"+rail.Id,$"Model #{rail.From} to #{rail.To}",$"{length} cm · {parts} sections · Three timber at station #{start.Id}.",0,
                    !Free || artisan==null || !sim.WorksLocal(start,R.Wood,3) || Enumerable.Range(0,5).Any(i=>V("copy"+i)==rail.Id)?
                    "Need an unmodelled line, maker and station timber.":null,76,()=>
                {
                    sim.SpendNear(Id,R.Wood,3,sim.BuildingEntrance(start));Session(artisan!,start,12);Set("rail",rail.Id);Set("proposal",0);
                    Set("pieces",parts);Set("segments",0);Set("length",length);return "Model track laid out.";
                });
            }
            if(Hall is {} origin)
            foreach(var destination in Sites().Where(x=>x!=origin && x.Kind is not (B.Wall or B.Road or B.Gate) &&
                x.Position.DistanceTo(origin.Position)>=10 && sim.SameShore(x.Position,origin.Position) &&
                Enumerable.Range(0,4).All(i=>V("draft"+i)!=x.Id)).Take(4))
            {
                int span=(int)(origin.Position.DistanceTo(destination.Position)*100/V("scale",100));
                var maker=Pool().FirstOrDefault();
                Offer("study-"+destination.Id,$"Draft a model to {destination.Kind} #{destination.Id}",$"Straight-line model {span} cm · Two local timber · Three days.",0,
                    !Free || maker==null || !sim.WorksLocal(origin,R.Wood,2)?"Need a free model maker and two timber at the hall.":null,classic?71:38,()=>
                {
                    sim.SpendNear(Id,R.Wood,2,sim.BuildingEntrance(origin));Session(maker!,origin,3);
                    Set("rail",0);Set("proposal",1);Set("target",destination.Id);Set("length",span);Set("pieces",0);Set("segments",0);return "Concept model commissioned.";
                });
            }
            Reset("Return the layout to planning");
        }

        void Astronomy()
        {
            var observer=Host;
            if(Review)
            {
                if(!Busy)return;
                if(observer==null || Site()==null){Finish(false,"observations","The observer lost access to the venue.");return;}
                if(V("stars")>=2)
                {
                    int score=V("score");
                    if(score>V("record")){Set("record",score);Set("champion",observer.Id);}
                    Award(observer);Finish(true,"observations",$"{observer.PersonalName} scored {score} in the night sky challenge.");
                }
                else if(Last)Finish(false,"observations","The public night ended before two observations were recorded.");
                return;
            }
            var place=Sites().Where(x=>x.Kind is B.Observatory or B.School or B.TownHall).OrderByDescending(x=>x.Kind==B.Observatory).FirstOrDefault();
            Show("Public sky challenge",$"{(Night?"Night":"Daylight")} · Observer {observer?.PersonalName??"vacant"} · Notes {V("stars")}/2 · Score {V("score")} · Best {V("record")} by #{V("champion")} · Events {V("observations")}\n"+
                "During four days log two different nights at a public venue. An observatory adds three points per sighting. A newer era provides better instruments.",
                "Score fifteen in a sky challenge",V("record")>=15,"The public watch expired. Choose a venue near an observer and return after sunset.");
            Charter("stars","Found a public sky club","Host local observation nights and record competing scores.",3);
            Invite("public","Schedule a sky challenge","Observe two nights within four days.",4,1,place,_=>{Set("score",0);Set("stars",0);});
            Offer("observe","Log the night sky","Record one to ten points before instrument bonuses.",0,
                !Busy || !Night || V("stars")>=2 || Site() is not {} site || observer==null || !Nearby(observer,site)?"Need a local observer during an active night.":null,89,()=>
            {
                int points=1+Grade+(Site()!.Kind==B.Observatory?3:0)+sim.RandomInt(observer!.Id+sim.Day*13+V("stars"),10);
                Add("stars");Add("score",points);return $"{points} observation points earned.";
            });
            Reset("Close the sky challenge");
        }

        void Hiking()
        {
            if(Review)
            {
                if(!Busy)return;
                var walker=Host;var end=Site();
                if(walker==null || end==null || sim.PredatorRisk(Id,end.Position)){Finish(false,"hikes","Trail safety or hospitality failed.");return;}
                if(walker.Position.DistanceTo(end.Position)<=10 && !walker.Moving)
                {
                    walker.Fatigue=Math.Min(100,walker.Fatigue+6);Set("last",end.Id);Add("distance",V("leg"));Award(walker);
                    Finish(true,"hikes",$"{walker.PersonalName} arrived safely after {V("leg")} m.");
                }
                else if(Last)Finish(false,"hikes","The walker did not arrive during the visitor window.");
                return;
            }
            var person=Pool().FirstOrDefault(c=>sim.HealthAvailable(n,c));
            Show("Scenic trail appointments",$"Walker {Host?.PersonalName??"vacant"} · Visitor facility #{V("site")} · Recorded {V("distance")} m · Hikes {V("hikes")}\n"+
                "A free volunteer follows a real overland route to a scenic facility. Keep the site open and avoid known predators. Travel orders and supply work take priority.",
                "Record 100 m of scenic hikes",V("distance")>=100,"A visitor missed the window. Review trail safety and the receiving facility.");
            Charter("trail","Charter scenic trails","Connect woodland or rocky visitor locations with real walking routes.",3);
            if(person!=null)
            foreach(var place in Sites().Where(x=>x.Id!=V("last") && x.Kind is B.MeetingHouse or B.School or B.Marketplace or B.TownHall &&
                (StoneFace(x.Position) || sim.Terrain.NearDeposit(x.Position,DepositKind.Forest,25)) && x.Position.DistanceTo(person.Position)>=20 &&
                sim.SameShore(x.Position,person.Position)).Take(5))
            {
                int length=(int)person.Position.DistanceTo(place.Position);
                Offer("walk-"+place.Id,$"{person.PersonalName} to {place.Kind} #{place.Id}",$"{length} m · Allow {7+Grade} days.",0,
                    !Free || sim.PredatorRisk(Id,place.Position)?"Need a safe known route and an open schedule.":null,71,()=>
                {
                    if(!sim.HealthJourney(n,sim.BuildingEntrance(place),person))return "No safe route was found.";
                    Session(person,place,7+Grade);Set("leg",length);return "The walk began.";
                });
            }
            Extend("Maintain the visitor station");Reset("Close the trail review");
        }

        void Reenactment()
        {
            var actor=Host;var partner=Member("partner");var events=sim.State.History;
            if(Review)
            {
                if(!Busy)return;
                if(actor==null || partner==null || Site() is not {} hall || V("event")>events.Count || events[V("event")-1].Nation!=Id)
                {Finish(false,"shows","An actor, venue or historical source was lost.");return;}
                if(Nearby(actor,hall) && Nearby(partner,hall))Add("visits");
                if(Last)
                {
                    bool ok=V("visits")>=3;
                    if(ok){Award(actor);Award(partner);Set("last",V("event"));}
                    Finish(ok,"shows",ok?$"The performers presented {events[V("event")-1].Name}.":"Too few joint rehearsals.");
                }
                return;
            }
            Show("Living campaign theatre",$"{actor?.PersonalName??"vacant"} and {partner?.PersonalName??"vacant"} · Rehearsals {V("visits")}/3 · Shows {V("shows")}\n"+
                "Select an event from this fictional nation’s campaign history. Two local volunteers rehearse a public interpretation. The historical record remains intact.",
                "Stage three performances",V("shows")>=3,"Rehearsals failed. Find a venue near both actors.");
            Charter("play","Found a living history troupe","Offer public performances based on witnessed national events.",3);
            var venue=Hall;var pair=Pool().Where(x=>venue!=null && Nearby(x,venue)).Take(2).ToArray();
            int shown=0;
            for(int i=events.Count;i>Math.Max(0,events.Count-256) && shown<5;i--)
            {
                var e=events[i-1];
                if(e.Nation!=Id || i==V("last") || e.Kind is not (H.SettlementFounded or H.Technology or H.StructureCompleted or H.Office or H.Voyage or H.Battle or H.Monument))continue;
                shown++;int source=i;
                Offer("play-"+i,$"Day {e.Day} · {e.Kind}",e.Name+" · Three rehearsals in four days.",1,
                    !Free || venue==null || pair.Length<2?"Need an available venue and two volunteers.":null,74,()=>
                {Session(pair[0],venue!,4);Set("partner",pair[1].Id);Set("event",source);return "The performance was cast.";});
            }
            Extend("Allow further rehearsals");Reset("End the production");
        }

        void Collecting()
        {
            int stock=V("pieces");
            if(Review)
            {
                if(!Busy)return;
                var hall=Site();var host=Host;var visitor=Member("visitor");
                if(hall==null || host==null || visitor==null){Finish(false,"exhibits","The exchange lost a curator or visitor.");return;}
                if(Nearby(host,hall) && Nearby(visitor,hall))Add("visits");
                if(Last)
                {
                    bool ok=V("visits")>=2;
                    if(ok){Award(host);Award(visitor);Set("last",visitor.Id);Add("loans",stock);}
                    Finish(ok,"exhibits",ok?"The collection was shared and all objects returned.":"The loan exhibition failed to open twice.");
                }
                return;
            }
            var venue=Hall;var pair=Pool().Where(c=>c.Id!=V("last") && venue!=null && Nearby(c,venue)).Take(2).ToArray();
            Show("Loan exhibition cabinet",$"Collection {((R)V("kind"))} · Objects {stock}/6 · Exhibitions {V("exhibits")} · Loans {V("loans")}\n"+
                "Choose a material and make at least two display objects. Exchange temporary loans with a volunteer curator. Display objects remain outside trade inventory.",
                "Record ten object loans",V("loans")>=10,"A loan exhibition failed. Check local volunteers and reopen the case.");
            Charter("collection","Fund a specialist collection","Collect original examples of craft in one material.",4);
            foreach(var item in new[]{R.Wood,R.Stone,R.Iron})
            {
                var supply=sim.CommerceStock(n,item,2);
                Offer("piece-"+item,"Add a "+item+" object","Convert two local units permanently into a display piece.",0,
                    !Free || stock>=6 || stock>0 && (int)item!=V("kind")?"Need room in a matching collection.":supply.Problem,stock<3?83:0,()=>
                {if(!supply.Debit())return "Materials unavailable.";Set("kind",(int)item);Add("pieces");return "Object accessioned.";});
            }
            Offer("loan","Exchange exhibition loans","Welcome a different pair for two of three days.",0,
                !Free || stock<2 || venue==null || pair.Length!=2?"Need two objects, two curators and a venue.":null,76,()=>
            {Session(pair[0],venue!,3);Set("visitor",pair[1].Id);return "Objects placed on public loan.";});
            Offer("retire","Retire this collection","Archive all objects and start a different collection. No materials are returned.",0,
                !Free || stock==0?"Need an idle collection.":null,0,()=>{Set("pieces",0);return "Collection archived.";});
            Reset("Recall exhibition loans");
        }
    }
}
