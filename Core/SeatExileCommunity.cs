using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;
public sealed partial class Simulation
{
    private sealed partial class ExileOffice
    {
        void Colony()
        {
            var guest=Member("guest");var host=Member("host");
            bool Displaced(Citizen c)=>c.Refuge!=null || c.BirthNation is int birth && birth!=Id || c.Home==0;
            if(Review)
            {
                if(!Busy)return;
                if(guest==null || host==null){Finish(false,"integrated","A voluntary placement ended.");return;}
                bool housed=sim.State.Buildings.TryGetValue(guest.Home,out var house) && house.Nation==Id && house.Complete &&
                    house.Health>0 && guest.Position.DistanceTo(house.Position)<=32 && sim.SameShore(guest.Position,house.Position);
                if(housed && host.Position.DistanceTo(guest.Position)<=25+4*Grade && sim.SameShore(host.Position,guest.Position) && guest.Hunger<25)
                {
                    Add("visits");
                    guest.Happiness=Math.Min(100,guest.Happiness+3);host.Happiness=Math.Min(100,host.Happiness+1);
                    if(guest.LearningLanguage is {} language && !guest.Speaks(language) && host.Speaks(language))
                        guest.Integration=Math.Min(1,guest.Integration+.06f);
                }
                if(V("visits")>=3)
                {
                    Set("last",guest.Id);if(guest.Culture!=host.Culture)Add("exchanges");
                    Finish(true,"integrated",$"{guest.PersonalName} completed three meetings with {host.PersonalName}.");
                }
                else if(Last)Finish(false,"integrated","Housing, food or proximity prevented regular meetings.");
                return;
            }
            var people=Pool().ToArray();
            Show("Neighbourhood welcome pairs",$"Host {host?.PersonalName??"vacant"} · Participant {guest?.PersonalName??"vacant"} · Meetings {V("visits")}/3 · Placements {V("integrated")}\n"+
                "Match a displaced adult to a willing resident. Three meetings need housing, food and proximity. A shared language lesson can advance existing studies. Refuge status, household and homecoming rights remain unchanged.",
                "Complete three cross-cultural placements",V("exchanges")>=3,"The placement was interrupted. Reopen the invitation and check housing.");
            Charter("welcome","Open a welcome office","Establish voluntary exchanges for refugees, newcomers and unhoused neighbours.",3);
            foreach(var person in people.Where(c=>!Displaced(c) && c.Home!=0 && c!=host).Take(3))
                Offer("host-"+person.Id,$"Invite {person.PersonalName}",$"A local host from the {person.Culture} community.",0,
                    V("charter")==0 || Busy || Blocked?"Fund the office and release any current placement.":null,host==null?77:0,()=>
                {Set("host",person.Id);return "A resident volunteered.";});
            foreach(var resident in people.Where(c=>Displaced(c) && c.Id!=V("last") && c!=host).Take(4))
                Offer("pair-"+resident.Id,$"Welcome {resident.PersonalName}",$"Seven days to record three meetings. Home #{resident.Home}.",0,
                    host==null || Busy || Blocked?"Choose a host and open the programme.":null,resident.Home>0?80:0,()=>
                {Set("guest",resident.Id);Set("days",7);Set("visits",0);return "An exchange began.";});
            Offer("support","Sponsor a welcome meal","Use two nearby food portions to help both participants settle into a meeting.",1,
                !Busy || guest==null || host==null || guest.Position.DistanceTo(host.Position)>18 || sim.HasFood ||
                !sim.CanPayNearby(Id,new(){{R.Food,2}},guest.Position)?"Need a nearby pair and two general food portions. Detailed food campaigns use normal meals.":null,
                guest?.Hunger>=20?85:0,()=>
            {
                sim.SpendNear(Id,R.Food,2,guest!.Position);guest.Hunger=Math.Max(0,guest.Hunger-10);host!.Hunger=Math.Max(0,host.Hunger-10);
                return "A meal was shared.";
            });
            Reopen("Review the placement","Release the pair while leaving home and migration plans intact.");
        }

        void Mercenaries()
        {
            var guard=sim.DefenceOfficer(n,V("guard"));int recognition=V("recognition",45);
            int client=V("client")-1;
            if(Review)
            {
                if(V("standing")>0)Add("standing",-1);
                if(!Busy)return;
                if(guard==null || Town is not {} town || client>=0 && !Alliance(client))
                {Finish(false,"services","The guard, protected district or alliance became unavailable.");return;}
                if(sim.DefenceWatch(guard,n,town.Center,24+Grade*4))Add("duty");
                if(V("duty")>=3)
                {
                    Set("recognition",Math.Clamp(recognition+(client<0?-12:14),0,100));Set("standing",client<0?5:2);
                    if(client>=0)sim.ChangeRelation(client,Id,2,-1,"Joint guard service");
                    Finish(true,"services",$"{guard.PersonalName} completed a contract at {town.Name}.");
                    if(V("recognition")<20)Set("risk",1);
                }
                else if(Last)Finish(false,"services","Three supplied guard reviews were not completed.");
                return;
            }
            Show("The independent service register",$"Guard {guard?.PersonalName??"vacant"} · Assignment {Town?.Name??"none"} · Service {V("duty")}/3 · Recognition {recognition}/100 · Honourably completed {V("services")}\n"+
                "Private contracts improve domestic training but cost recognition. Joint protection under an existing alliance restores standing. Only supplied, stationary personnel count. No unit receives an order.",
                "Complete four contracts at 60 recognition",V("services")>=4 && recognition>=60,
                "The company lost recognition or defaulted. Conduct an open service review.");
            Charter("contract","Fund a contract registry","Register supplied home guards for independent or alliance service.",4);
            var ally=sim.State.Nations.FirstOrDefault(x=>x.Id!=Id && Alliance(x.Id));
            foreach(var town in sim.HealthTowns(n).Take(4))
            {
                var sentry=sim._people.Around(town.Center,24+4*Grade).FirstOrDefault(c=>sim.DefenceWatch(c,n,town.Center,24+4*Grade));
                foreach(bool joint in new[]{false,true})
                    Offer((joint?"joint-":"guard-")+town.Id,$"{(joint?"Joint":"Private")} duty at {town.Name}",
                        $"Witness {sentry?.PersonalName??"a stationary guard"} on three reviews. {(joint?"Gain 14 recognition.":"Lose 12 recognition.")}",0,
                        V("charter")==0 || Busy || Blocked || sentry==null || joint && ally==null?"Need a registered, supplied guard and any required alliance.":null,
                        joint?85:recognition>=32?70:0,()=>
                    {
                        Set("client",joint?ally!.Id+1:0);Set("town",town.Id);Set("guard",sentry!.Id);Set("duty",0);Set("days",5+Grade);
                        return $"Contract signed for {town.Name}.";
                    });
            }
            Offer("oversight","Conduct a service review","Release the current contract and recover 20 recognition through independent oversight.",1,
                V("charter")==0 || !Blocked && recognition>=60?"No review necessary.":null,Blocked || recognition<32?97:0,()=>
            {Set("days",0);Set("risk",0);Set("recognition",Math.Min(100,recognition+20));return "Independent standing reviewed.";});
        }

        void Claims()
        {
            var claimant=Member("claimant");
            if(Review)
            {
                if(!Busy)return;
                if(claimant==null || Last)
                {Set("lots",0);Finish(false,"settled","The claimant withdrew or the restitution period expired.");}
                return;
            }
            var applicant=Pool().Where(x=>x.Id!=V("last")).OrderBy(x=>x.Wealth).FirstOrDefault();
            Show("The disputed property court",$"Claimant {claimant?.PersonalName??"vacant"} · Disputed lots {V("lots")} · Evidence {V("proof")}/2 · Restitutions {V("settled")} · Appeals {V("appeals")}\n"+
                "Disputed lots are fictional claims, never physical stock. Gather two statements before paying restitution to a real resident, or seek early settlement with the risk of appeal.",
                "Return property in four resolved cases",V("settled")>=4,"An appeal suspended the register. Offer a public hearing.");
            Charter("claims","Open a disputed goods register","Set up a transparent process for restitution claims.",3);
            Offer("case","Open a claim",$"Hear {applicant?.PersonalName??"a willing claimant"}. A confirmed settlement pays two gold from the treasury.",0,
                V("charter")==0 || applicant==null || Busy || Blocked?"Need a clear register and claimant.":null,75,()=>
            {Set("lots",2);Set("proof",0);Set("witness",0);Set("claimant",applicant!.Id);Set("days",5+Grade);return "A disputed claim was opened.";});
            foreach(var witness in Pool().Where(x=>x!=claimant && x.Id!=V("witness")).Take(3))
                Offer("hear-"+witness.Id,$"Hear {witness.PersonalName}","Record a statement. Two different witnesses establish a clear claim.",0,
                    !Busy || V("proof")>=2?"Open an unverified claim.":null,91,()=>
                {if(V("proof")==0)Set("first",witness.Id);Set("witness",witness.Id);Add("proof");return "Statement recorded.";});
            bool objection=claimant!=null && V("proof")<2 && sim.RandomInt(claimant.Id*71+Day,3)>=V("proof");
            Offer("settle","Pay restitution",objection?"An early settlement faces an objection. Record the appeal without payment or hear more witnesses first.":"Transfer exactly two treasury gold to the claimant.",objection?0:2,
                !Busy || claimant==null || n.Treasury<2?"Need a living claimant and two gold.":null,
                V("proof")==2 && n.Treasury-2>=S.Reserve?88:0,()=>
            {
                if(objection)
                {Set("lots",0);Set("days",0);Set("risk",1);Add("appeals");return "An appeal stopped payment.";}
                claimant!.Wealth+=2;Set("lots",0);Set("days",0);Set("last",claimant.Id);Add("settled");
                if(V("proof")==2 && V("first")>0 && V("first")!=V("witness"))
                {Set("firstWitness",V("first"));Set("secondWitness",V("witness"));Set("verified",V("settled"));}
                return $"Restitution paid to {claimant.PersonalName}.";
            });
            Offer("hearing","Hold a public hearing","Settle procedural objections and reopen the register.",0,!Blocked?"No appeal or default.":null,98,()=>
            {Set("risk",0);Set("proof",0);return "The register reopened.";});
        }

        void Bazaar()
        {
            var venue=Site;int pressure=V("pressure");
            if(Review)
            {
                if(!Busy){if(!Blocked && pressure>0)Add("pressure",-1);return;}
                if(venue==null || Member("host")==null){Finish(false,"markets","The host or venue withdrew.");return;}
                int attendance=0,waived=0;
                var residents=sim.CareNeighbours(n,venue.Position,22+Grade*3).Where(c=>c.Id!=V("host") && c.Happiness>=55);
                if(V("passes")>0)residents=residents.OrderBy(c=>c.Wealth);
                foreach(var visitor in residents)
                {
                    if(V("passes")>0){Add("passes",-1);Add("free");waived++;}
                    else if(visitor.Wealth>=1){visitor.Wealth-=1;n.Store(R.Gold,1,float.PositiveInfinity);attendance++;}
                    else continue;
                    visitor.Happiness=Math.Min(100,visitor.Happiness+3);
                    if(attendance+waived==4)break;
                }
                Add("admissions",attendance);
                int gain=V("public")==1?1:3;
                Set("pressure",Math.Clamp(pressure+gain+(S.Trust<40?2:0)-waived,0,10));
                if(attendance+waived>0)Add("markets");
                if(V("pressure")>=8){Set("days",0);Set("risk",1);sim.Minute(n,"Market suspension","Public confidence fell below the level required to operate.",-2);}
                else if(Last)sim.Minute(n,"Bazaar closed",$"{V("admissions")} market admissions this season.",attendance>0?1:-1);
                return;
            }
            var host=Pool().FirstOrDefault();
            Show("The changing bazaar",$"Host {Member("host")?.PersonalName??"vacant"} · Venue #{V("site")} · {(V("public")==1?"Public":"Private")} · Pressure {pressure}/10 · Active market days {V("markets")}\n"+
                "Each day up to four willing residents pay one gold admission at a working market. Private sessions raise trade and political pressure. Public sessions reduce pressure growth. Low trust hastens suspension.",
                "Host eight attended market days",V("markets")>=8,"The fictional bazaar is suspended. Publish the accounts before reopening.");
            Charter("bazaar","Charter a neighbourhood bazaar","Fund a three-day calendar for working market venues.",4);
            foreach(var market in Sites().Where(x=>x.Kind is B.Marketplace or B.MeetingHouse).Take(4))
                Offer("open-"+market.Id,$"Open at {market.Kind} #{market.Id}","Host a three-day session. Only actual admissions transfer funds.",0,
                    V("charter")==0 || Busy || Blocked || host==null?"Need a willing host and an open licence.":null,78,()=>
                {Set("host",host!.Id);Set("site",market.Id);Set("admissions",0);Set("passes",0);Add("season");Set("days",3);return "The bazaar opened.";});
            Offer("access","Change the market charter","Switch between public attendance and private sessions.",0,
                V("charter")==0 || Busy || Blocked?"Change the charter between sessions.":null,V("public")==0 && pressure>=3?84:0,()=>
            {Set("public",1-V("public"));return "Attendance terms updated.";});
            Offer("audit","Publish open accounts","End the session, clear political pressure and restore the licence.",0,
                !Blocked && pressure==0?"No unsettled pressure.":null,Blocked || pressure>=6?98:0,()=>
            {Set("days",0);Set("risk",0);Set("pressure",0);Set("passes",0);Set("public",1);return "The market reopened to public scrutiny.";});
        }
    }
}
