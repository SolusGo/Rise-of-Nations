using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;
public sealed partial class Simulation
{
    private sealed partial class CulturalOffice
    {
        void Heritage()
        {
            var site=Site("site");
            bool Historic(Building x)=>x.Design!=null && x.Design.Built<sim.CurrentAge(Id) && !IsMonument(x.Kind) &&
                x.Kind is not (B.Road or B.Gate or B.Wall);
            if(Review)
            {
                if(!Busy)return;
                if(site==null || !Historic(site)){Outcome(false,"conserved","The registered historic site was lost.");return;}
                if(site.Improvement==null && site.Health>=sim.MaxStructureHealth(site)-.01f)
                {
                    site.Design!.Protected=true;
                    Archive("Heritage register",$"Preserved {site.Kind} #{site.Id}, dating from Age {site.Design.Built}.",site.Position,site.Id);
                    Outcome(true,"conserved",$"{site.Kind} #{site.Id} is now protected from redevelopment.");
                }
                else if(Last)Outcome(false,"conserved","Repair work was still outstanding at the grant deadline.");
                return;
            }
            var candidates=Sites().Where(x=>Historic(x) && x.Design!.Protected==false && x.Improvement==null)
                .OrderBy(x=>x.Design!.Built).ThenBy(x=>x.Health).Take(5).ToArray();
            Show("The historic building register",$"Grants remaining {V("grants")} · Selected #{site?.Id??0} · Buildings conserved {V("conserved")}\n"+
                "List a building from an earlier Age. Restore damage through normal repair works with local materials and existing builders. A successful review protects its original design. Protection can be lifted in the Age panel.",
                "Conserve three historic properties",V("conserved")>=3,"A grant expired. Review the project and resume repairs.");
            Offer("fund","Fund the conservation trust","Provide two preservation grants. Repairs are billed separately.",4,
                V("grants")>0?"Unassigned grants remain.":null,83,()=>{Set("grants",2);return "Two grants approved.";});
            foreach(var candidate in candidates)
                Offer("list-"+candidate.Id,$"Nominate {candidate.Kind} #{candidate.Id}",$"Built in Age {candidate.Design!.Built}. Requires full integrity within {8+Grade} reviews.",0,
                    Busy || Blocked || V("grants")==0?"Fund a grant and finish current work.":null,78,()=>
                {Add("grants",-1);Set("site",candidate.Id);Set("days",8+Grade);return "Heritage listing opened.";});
            string? error=site==null || !Busy?"Nominate a historic building.":sim.ImprovementProblem(Id,site,ImprovementKind.Repair);
            string bill=error==null?string.Join(", ",sim.ProjectCost(site!,ImprovementKind.Repair).Select(p=>$"{p.Value:0.#} {p.Key}")):"";
            Offer("restore","Start conservation repairs",$"Use normal repair costs and crew assignments. {bill}",0,error,94,()=>
                sim.StartImprovement(Id,site!.Id,ImprovementKind.Repair)??"Repair project opened. Assign a crew in the building inspector.");
            ReviewFailure("Close the grant","End conservation oversight. Builders continue any current repair work.");
        }

        void StreetArt()
        {
            var district=District;
            int signatures=V("signers");
            if(Review)
            {
                if(!Busy)return;
                if(district==null){Outcome(false,"murals","The mural district is no longer available.");return;}
                var locals=Crowd(district.Center,22+4*Grade).Where(c=>sim.AtHomeIn(c,district) && sim.CareVolunteer(n,c.Id)!=null)
                    .Where(c=>!Enumerable.Range(0,signatures).Any(i=>V("signature"+i)==c.Id)).Take(8-signatures);
                foreach(var participant in locals)
                {
                    int vote=sim.RandomInt(participant.Id+district.Id*73,2);
                    Set("signature"+signatures,participant.Id);signatures++;Add("votes",vote);
                }
                Set("signers",signatures);
                if(signatures>=3)
                {
                    bool garden=V("votes")*2>=signatures;
                    string title=garden?"A Garden on Every Wall":"Neighbours at First Light";
                    Archive(title,$"A mural chosen by {signatures} participants in {district.Name}.",district.Center,district.Id);
                    if(garden)district.Loyalty=Math.Min(100,district.Loyalty+5);
                    else for(int i=0;i<signatures;i++){var p=Member("signature"+i);if(p!=null)Cheer(p,5);}
                    Set("themes",V("themes")|(garden?1:2));Set("last",district.Id);Set("district",0);
                    Outcome(true,"murals",$"{district.Name} chose “{title}”.");
                }
                else if(Last)Outcome(false,"murals","Fewer than three distinct residents volunteered.");
                return;
            }
            Show("Public mural districts",$"District {district?.Name??"unassigned"} · Permits {V("permits")} · Participants {signatures} · Garden votes {V("votes")} · Murals {V("murals")}\n"+
                "Three local residents must independently volunteer. A garden design strengthens district loyalty. A portrait of neighbours improves participant happiness. Consecutive projects need different districts.",
                "Produce both community designs",V("themes")==3,"Too few residents volunteered. Reopen the district meeting.");
            Offer("mural","Fund mural permits","Provide paint and meeting space for two district projects.",3,
                V("permits")>0?"Outstanding permits remain.":null,86,()=>{Set("office",1);Set("permits",2);return "Two mural permits issued.";});
            OpenDistrict("Select a settlement for a public art meeting.");
            Offer("vote","Invite local designs","Spend one permit to collect voluntary signatures over three reviews.",0,
                district==null || V("last")==district.Id || V("permits")==0 || Busy || Blocked?"Choose a district with a new permit.":null,80,()=>
            {Add("permits",-1);Set("signers",0);Set("votes",0);Set("days",3);return "Mural meeting announced.";});
            ReviewFailure("Reopen district meetings","Release the failed permit and resume public submissions.");
        }

        void Campaigns()
        {
            var product=(R)V("product");
            bool Supports(Building x,R r)=>r switch
            {
                R.Wood=>x.Kind==B.LumberCamp,R.Stone=>x.Kind==B.Quarry,R.Iron=>x.Kind==B.IronMine,
                _=>sim.Rules.Buildings[x.Kind].Recipe?.Product==r
            };
            if(Review)
            {
                if(V("lift")>0)Add("lift",-1);
                if(!Busy)return;
                if(Member("artist")==null || Site("plant") is not {} site || !Supports(site,product))
                {Outcome(false,"campaigns","The spokesperson or production site became unavailable.");return;}
                if(sim.SiteOperational(site) && n.Production[(int)product]>=V("target"))Add("verified");
                if(Last)
                {
                    bool met=V("verified")>=2;
                    if(met){Set("lift",V("target")==4?8:4);Archive("Industry campaign",$"Verified {product} produced by {site.Kind}.",site.Position,site.Id);}
                    Outcome(met,"campaigns",met?"The industry met its production claims.":"The industry could not substantiate the advertised supply.");
                }
                return;
            }
            var candidate=Talent().FirstOrDefault();
            Show("Industry advertising accounts",$"Spokesperson {Member("artist")?.PersonalName??"vacant"} · Product {(V("plant")==0?"unselected":product.ToString())} · Verified reviews {V("verified")}/2 · Trade benefit {V("lift")} days · Campaigns {V("campaigns")}\n"+
                "Promote real national output from an operating industry. Verify the promised quantity twice in three days. A larger promise doubles the trade window but increases the risk of public correction.",
                "Deliver three substantiated campaigns",V("campaigns")>=3,"Supply claims failed. Publish a correction.");
            Offer("campaign","Commission a campaign",$"Invite {candidate?.PersonalName??"a willing speaker"} to represent local industry.",4,
                candidate==null || Busy || Member("artist")!=null?"Need a vacancy and a spokesperson.":null,90,()=>
            {Set("artist",candidate!.Id);return "The agency opened.";});
            foreach(var goods in new[]{R.Wood,R.Stone,R.Iron,R.Steel,R.Tools,R.Textiles})
            {
                var plant=sim.CommerceHosts(n).FirstOrDefault(x=>Supports(x,goods));if(plant==null)continue;
                Offer("pitch-"+goods,"Promote "+goods,$"Campaign for {plant.Kind} #{plant.Id}. Record {V("target",1)} national output on two reviews.",1,
                    Busy || Blocked || V("lift")>0 || Member("artist")==null?"Need a spokesperson and a free campaign period.":null,
                    n.Production[(int)goods]>=V("target",1)?78:0,()=>
                {Set("plant",plant.Id);Set("product",(int)goods);Set("target",V("target",1));Set("days",3);Set("verified",0);return "Claims opened for verification.";});
            }
            Offer("scale","Change the advertised quantity","Alternate between one unit and four units per productive review.",0,
                Busy || Member("artist")==null?"Establish the agency and finish current work.":null,0,()=>{Set("target",5-V("target",1));return "The advertised quantity changed.";});
            ReviewFailure("Publish a correction","Close unverified claims and allow fresh submissions.");
        }

        void Puppets()
        {
            var player=Member("artist");var stop=District;
            if(Review)
            {
                if(!Busy)return;
                if(player==null || stop==null){Outcome(false,"visits","The puppeteer or host district became unavailable.");return;}
                if(player.Position.DistanceTo(stop.Center)<=12 && sim.SameShore(player.Position,stop.Center))
                {
                    var learners=Crowd(stop.Center,23+4*Grade).Where(c=>c!=player && sim.AtHomeIn(c,stop)).Take(12).ToArray();
                    if(learners.Length>0)
                    {
                        foreach(var person in learners)Cheer(person,5);
                        stop.Loyalty=Math.Min(100,stop.Loyalty+3);
                        Set("learner",learners[0].Id);Add("learners",learners.Length);Set("last",stop.Id);Set("district",0);
                        Archive("The Lighthouse Learns to Count",$"Travelling school performance in {stop.Name}.",stop.Center,player.Id);
                        Outcome(true,"visits",$"{player.PersonalName} taught {learners.Length} residents at {stop.Name}.");return;
                    }
                }
                if(Last)Outcome(false,"visits","The visit did not reach an audience before the tour ended.");
                return;
            }
            var candidate=Talent().FirstOrDefault(c=>sim.HealthAvailable(n,c));
            var traveller=player!=null && sim.HealthAvailable(n,player)?player:candidate;
            Show("Travelling puppet schools",$"Puppeteer {player?.PersonalName??"vacant"} · Destination {stop?.Name??"none"} · Visits {V("visits")} · Learners {V("learners")}\n"+
                "Bring a counting show to settlements at least 25 m from the capital. An idle volunteer carries the puppets on foot. Residents must be present at arrival.",
                "Reach twelve outlying learners",V("learners")>=12,"The tour was interrupted. Review the route and check the audience.");
            Charter("troupe","Form a travelling troupe","Commission a reusable cast of educational puppets.",3);
            Offer("artist","Invite a puppeteer",$"Appoint {candidate?.PersonalName??"an idle volunteer"} for the next tour.",0,
                V("office")==0 || Busy || candidate==null || candidate==player?"Need an available performer.":null,player==null?81:0,()=>
            {Set("artist",candidate!.Id);return "Puppeteer signed.";});
            foreach(var town in sim.HealthTowns(n).Where(x=>!x.Capital && x.Center.DistanceTo(n.Capital)>=25 && x.Id!=V("last"))
                .OrderByDescending(x=>x.Center.DistanceTo(n.Capital)).Take(4))
                Offer("visit-"+town.Id,"Visit "+town.Name,$"Send {traveller?.PersonalName??"an idle performer"} to the district. Manual and queued orders take priority.",0,
                    V("office")==0 || Busy || Blocked || traveller==null || !sim.SameShore(traveller.Position,town.Center)?
                    "Need an open circuit, idle performer and a land connection.":null,77,()=>
                {
                    if(!sim.HealthJourney(n,town.Center,traveller!))return "There is no safe route.";
                    Set("artist",traveller!.Id);Set("district",town.Id);Set("days",5+Grade);return $"The troupe departed for {town.Name}.";
                });
            ReviewFailure("Review the tour","Close the visit without recalling the performer.");
        }
    }
}
