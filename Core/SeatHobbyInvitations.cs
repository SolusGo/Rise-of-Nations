using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class HobbyOffice
    {
        private void ClubInvitation()
        {
            int finished=SeatHobbyRules.PublicEvents(S);
            if(!Free || V("hosted")>=finished)return;
            void InviteBack(string key,string name,string terms,int fee,int ai,Action action,string? block=null)
            {
                Offer(key,name,terms,fee,block,ai,()=>{
                    action();Set("hosted",finished);return terms;
                });
            }
            void PayGuest(Citizen person,int fee)=>person.Wealth+=fee;
            void Teach(Citizen person,int points)=>sim.AddExperience(person,points);
            void Trust(int points)=>S.Trust=Math.Clamp(S.Trust+points,0,100);
            switch(S.Number)
            {
                case 716:
                    InviteBack("panels","Show the observation panels","Share field notes without another live display. Spend two authority to gain four support from scholars. Exhibit calm remains unchanged.",1,57,()=>{
                        S.Legitimacy-=2;MandateRelation(S,(int)PoliticalInterest.Scholarship,4);Set("panels",V("displays"));
                    },S.Legitimacy<2 || Host==null?"Need the observer and two authority.":null);
                    break;
                case 717:
                    InviteBack("crag","Fund a crag inspection","Pay the climber two gold to inspect the last face. Renew one access permit and take ten fatigue. Do not record an ascent.",2,78,()=>{
                        PayGuest(Host!,sim.Policy(Id).ActionGold("crag",2));Host!.Fatigue+=10;Set("access",1);
                    },V("access")!=0 || Site("last") is not {} crag || !StoneFace(crag.Position) || Host is not {Fatigue:<=65}?
                        "Requires the original crag, a rested climber and an expired permit.":null);
                    break;
                case 718:
                    InviteBack("drain","Lighten the public tank","Spend two gold to lower the display load to eight, restore twelve water quality and suspend the remaining public bonus for maintenance.",2,V("water")<60?84:0,()=>{
                        Set("load",8);Set("water",Math.Min(100,V("water")+12));Set("benefit",0);
                    },Site()==null?"Keep the tank in a working venue.":null);
                    break;
                case 719:
                    var flock=Wildlife();
                    InviteBack("hide","Mark a distant viewing point","Fund a quiet observation lesson with the original observer. Gain three experience without another sighting or changing the flock.",2,66,()=>{
                        Teach(Host!,3);Set("protectedFlock",flock!.Id);Trust(2);
                    },flock==null || Host==null?"Requires the same visible flock and observer.":null);
                    break;
                case 720:
                    var champion=Member("winner");
                    var runner=V("winner")==V("host")?Member("rival"):Host;
                    InviteBack("cuttings","Exchange prize cuttings","Pay the winning gardener one gold and teach the other entrant four experience. The original prize remains with the winner.",1,68,()=>{
                        PayGuest(champion!,1);Teach(runner!,4);Set("taught",runner!.Id);
                    },champion==null || runner==null || Site()==null?"Requires both gardeners and the original venue.":null);
                    break;
                case 721:
                    InviteBack("museum","Exhibit the working miniature",$"Display the {V("length")} cm model for four trust and one authority. The original railway must still operate. No track is laid.",3,54,()=>{
                        Trust(4);S.Legitimacy=Math.Min(100,S.Legitimacy+1);Set("exhibited",V("rail"));
                    },!sim.State.Railways.TryGetValue(V("rail"),out var railway) || railway.Nation!=Id || railway.Closed || railway.Health<=0 || railway.Construction<1 || sim.CollectiveSite(n,railway.From)==null || sim.CollectiveSite(n,railway.To)==null || V("proposal")!=0?"Requires the completed layout and its railway.":null);
                    break;
                case 722:
                    InviteBack("ephemeris","Compile the night’s readings","Use the observer’s best score to gain up to five experience. The observer takes ten fatigue and receives one gold.",1,71,()=>{
                        var observer=Host!;observer.Fatigue+=10;PayGuest(observer,1);Teach(observer,Math.Min(5,V("record")));Set("published",V("record"));
                    },Host is not {Fatigue:<=70}?"Need the rested observer.":null);
                    break;
                case 723:
                    InviteBack("marker","Dedicate the trail endpoint","Give the walker two gold and remove up to ten fatigue at the destination. Distance stays unchanged.",2,62,()=>{
                        var walker=Host!;PayGuest(walker,sim.Policy(Id).ActionGold("marker",2));walker.Fatigue=Math.Max(0,walker.Fatigue-10);Set("marker",V("last"));
                    },Host==null || Site("last") is not {} endpoint || !Nearby(Host,endpoint)?"The walker must remain at the reachable trail end.":null);
                    break;
                case 724:
                    var partner=Member("partner");
                    InviteBack("encore","Invite the original cast","Pay each performer one gold and three experience. Keep the historic event and performance count intact.",2,54,()=>{
                        foreach(var c in new[]{Host!,partner!}){PayGuest(c,1);Teach(c,3);}Set("encore",V("last"));
                    },Host==null || partner==null || Site()==null?"Both performers must be available for the venue.":null);
                    break;
                case 725:
                    var visitor=Member("last");
                    InviteBack("catalogue","Donate the visitor’s catalogue","Pay the visiting curator one gold and grant up to six experience based on loans. No inventory is restored, even after retirement.",1,62,()=>{
                        PayGuest(visitor!,1);Teach(visitor!,Math.Min(6,V("loans")));Set("catalogued",V("loans"));
                    },visitor==null?"The visitor has left.":null);
                    break;
                case 726:
                    InviteBack("shelter","Improve the last campsite","Put two timber from the camp into a public shelter. Restore four trust without refunding consumed fuel.",1,66,()=>{
                        sim.SpendNear(Id,R.Wood,2,sim.BuildingEntrance(Site()!));Set("shelter",V("site"));Trust(4);
                    },Site() is not {} camp || !sim.CanPayNearby(Id,new Dictionary<R,float>{{R.Wood,2}},sim.BuildingEntrance(camp))?
                        "Needs a working camp and two timber in reach.":null);
                    break;
                case 727:
                    var winner=Member("winner");
                    InviteBack("release-day","Hold a catch-and-release lesson","Pay the winner two gold for a supervised lesson. Gain three experience while preserving the real shoal.",2,70,()=>{
                        PayGuest(winner!,sim.Policy(Id).ActionGold("release-day",2));Teach(winner!,3);Set("lessonAt",V("wild"));
                    },winner==null || Wildlife()==null || V("practice")!=0?"Requires the winner and a live, visible fishery.":null);
                    break;
                case 728:
                    var diner=Member("guest");
                    InviteBack("return-meal","Serve the guest a return meal","Spend one further meal at the kitchen to ease the guest’s hunger. No recipe or competition credit.",0,
                        diner?.Hunger>5?87:0,()=>{
                            sim.SpendNear(Id,R.Food,sim.Rules.Meal,sim.BuildingEntrance(Site()!));
                            diner!.Hunger=Math.Max(0,diner.Hunger-10);diner.Happiness=Math.Min(100,diner.Happiness+5);Add("returns");
                        },diner==null || Site() is not {} kitchen || n.Amount(R.Food)-sim.Rules.Meal<sim.LockedReserve(Id) ||
                            !sim.CanPayNearby(Id,new Dictionary<R,float>{{R.Food,sim.Rules.Meal}},sim.BuildingEntrance(kitchen))?
                        "Need the invited diner and an unreserved meal near the venue.":null);
                    break;
                case 729:
                    InviteBack("gallery","Exhibit a landscape print","Open the original site for a public exhibition. One gold goes to the artist. The photographed district gains three loyalty.",1,72,()=>{
                        PayGuest(Host!,1);MandateLoyalty(sim.SettlementOf(Site()!)!,3);Set("hung",V("site"));
                    },Host==null || Site() is not {} scene || sim.SettlementOf(scene)==null?"Needs the photographed venue and the artist.":null);
                    break;
                case 730:
                    var rival=Member("rival");
                    InviteBack("analyse","Analyse the last position","Both players gain two experience. Use one day of league benefits and leave the result untouched.",0,61,()=>{
                        Teach(Host!,2);Teach(rival!,2);Add("benefit",-1);Set("analysis",V("games"));
                    },Host==null || rival==null || V("benefit")==0?"Requires both players during the post-match benefit.":null);
                    break;
                case 731:
                    InviteBack("preface","Publish contrasting responses","Commission a preface with both sides of the debate. Add three support from scholars and pay the host one gold.",1,70,()=>{
                        PayGuest(Host!,1);Set("preface",V("library"));MandateRelation(S,(int)PoliticalInterest.Scholarship,3);
                    },V("voices")<2 || Host==null?"Requires a debate with both responses.":null);
                    break;
                case 732:
                    var adopter=Member("last");
                    InviteBack("visit-home","Support the new home",$"Provide two gold of supplies to {adopter?.PersonalName??"the adopter"} for {PetNames[V("cat")]}. Improve household happiness by six. Keep the shelter slot free.",2,59,()=>{
                        PayGuest(adopter!,sim.Policy(Id).ActionGold("visit-home",2));adopter!.Happiness=Math.Min(100,adopter.Happiness+6);Set("visited",adopter.Id);
                    },adopter==null || V("waiting")>0?"A settled adoption and a willing household are required.":null);
                    break;
                case 733:
                    var client=Member("last");
                    InviteBack("outreach","Make a follow-up companion visit","The handler takes eight fatigue to relieve another eight for the same client. Requires both residents nearby.",1,
                        client?.Fatigue>16?82:0,()=>{
                            Host!.Fatigue+=8;client!.Fatigue=Math.Max(0,client.Fatigue-8);Set("visited",client.Id);
                        },client==null || Host is not {Fatigue:<=65} || Host==client || Host.Position.DistanceTo(client.Position)>22+4*Grade?
                        "Need the original client and a rested handler near each other.":null);
                    break;
                case 734:
                    InviteBack("cooldown","Lead a recovery class","The recovered instructor shares the programme. Trade one day of the benefit for four public trust and two instructor experience.",1,67,()=>{
                        Add("benefit",-1);Trust(4);Teach(Host!,2);Set("taught",V("mask"));
                    },Host==null || V("benefit")==0 || Host.Fatigue>V("start")?"The instructor needs to have recovered.":null);
                    break;
                case 735:
                    InviteBack("pattern","License a pattern to the workshop","Pay the maker two gold. The host gains a recorded design and the maker gains four experience. No stock is created.",2,65,()=>{
                        PayGuest(Host!,sim.Policy(Id).ActionGold("pattern",2));Teach(Host!,4);Set("licensed",V("site"));Set("pattern",V("range"));
                    },Host==null || Site()==null?"Requires the working bench and maker.":null);
                    break;
            }
        }
    }
}
