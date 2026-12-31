using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;
public sealed partial class Simulation
{
    private sealed partial class RealmOffice
    {
        void Spirits()
        {
            int person=V("person");
            var memory=sim.State.CitizenArchive.GetValueOrDefault(person);
            if(Review)
            {
                if(!Busy)return;
                var narrator=Member("narrator");
                if(Site()==null || memory==null || memory.Nation!=Id || memory.Emigrated || narrator==null)
                {Finish(false,"memories","The memorial lost its archivist, record or hall.");return;}
                if(Last)
                {
                    int index=V("memories")%12;Set("book"+index,person);
                    Set("benefit",5+Grade);Set("service",memory.ServiceDays>0?1:0);
                    narrator.Happiness=Math.Min(100,narrator.Happiness+5);
                    Finish(true,"memories",$"{narrator.PersonalName} recounted {memory.Name}’s life as {memory.Occupation}.");
                }
                return;
            }
            var venue=Sites().FirstOrDefault(x=>x.Kind is B.MeetingHouse or B.CivicOffice or B.TownHall);
            var speaker=Pool().FirstOrDefault(c=>!Busy||c.Id!=V("narrator"));
            var roll=Enumerable.Range(0,12).Select(i=>V("book"+i)).Where(i=>i!=0).ToHashSet();
            string names=string.Join(", ",roll.Select(id=>sim.State.CitizenArchive.GetValueOrDefault(id)?.Name).Where(x=>x!=null));
            Show("The twelve memory books",$"Memorial {memory?.Name??"none"} · Narrator {Member("narrator")?.PersonalName??"vacant"} · Memories {V("memories")}\n{names}\n"+
                "Preserve a real deceased citizen’s occupation and name through three days of narration. A service history inspires training. Civilian memories support happiness. Replace the oldest book when all twelve are full.",
                "Fill six memory books",roll.Count>=6,"The remembrance was interrupted. Restore the hall and appoint another narrator.");
            Charter("ancestors","Found the ancestral school","Invite volunteer narrators to preserve the lives of deceased citizens.",3);
            foreach(var c in sim.State.CitizenArchive.Values.Where(x=>x.Nation==Id && !x.Emigrated && !roll.Contains(x.Id)).Take(5))
                Offer("remember-"+c.Id,$"Remember {c.Name}",$"{c.Occupation} · Day {c.LastDay} · Narrator {speaker?.PersonalName??"vacant"}",1,
                    !Free || venue==null || speaker==null?"Need a memorial hall and willing narrator.":null,73,()=>
                {Set("site",venue!.Id);Set("copy",0);Set("narrator",speaker!.Id);Set("person",c.Id);Set("days",3);return "Remembrance began.";});
            Offer("reader","Choose another narrator","Replace the narrator without restarting the memorial.",0,
                !Busy || speaker==null || speaker.Id==V("narrator")?"Need a different narrator and an active memorial.":null,0,()=>
            {Set("narrator",speaker!.Id);return "A new narrator took over.";});
            Release("Close the memorial");
        }

        void Elements()
        {
            string[] names=["Earth","Rain","Gale","Ember"];
            bool Match(Building host,int i)=>i switch
            {
                0=>sim.Terrain.NearDeposit(host.Position,DepositKind.Stone,22),
                1=>host.Kind is B.Farm or B.Windmill or B.Dock || sim.Berth(host.Position)!=null,
                2=>sim.Terrain.Height(host.Position)>=6 || host.Kind==B.Windmill,
                _=>host.Kind is B.Foundry or B.Forge or B.CharcoalKiln || sim.Terrain.NearDeposit(host.Position,DepositKind.Iron,22)
            };
            int level=V("mask");
            if(Review)
            {
                if(!Busy)return;
                for(int i=0;i<4;i++)
                {
                    if((level&(1<<i))==0)continue;
                    if(Site("seat"+i) is not {} host || !Match(host,i))
                    {Finish(false,"assemblies",$"The {names[i]} school lost its landscape.");return;}
                }
                if(level==15){Set("benefit",4+Grade);Finish(true,"assemblies","All four schools agreed to a common charter.");}
                else if(Last)Finish(false,"assemblies","One or more schools lacked representation.");
                return;
            }
            Show("Council of four landscapes",string.Join(" · ",Enumerable.Range(0,4).Select(i=>names[i]+" "+(((level>>i)&1)==1?$"#{V("seat"+i)}":"vacant")))+
                $"\nAssemblies {V("assemblies")}. Gather four schools in {9+Grade} days at separate workplaces. Earth requires stone, Rain farming or water, Gale elevation six or a windmill, Ember iron or a furnace.",
                "Balance three assemblies",V("assemblies")>=3,"The council lost a school. Clear the charter and find suitable landscapes.");
            Charter("circle","Charter four schools","Allocate geographically distinct seats. Each school supports a different trade.",3);
            var hosts=Sites().Where(x=>x.Kind is not (B.Road or B.Wall)).ToArray();
            for(int i=0;i<4;i++)
            {
                int school=i;
                var site=hosts.FirstOrDefault(x=>Match(x,school) && (!Busy || Enumerable.Range(0,4).All(j=>V("seat"+j)!=x.Id)));
                Offer("school-"+school,"Seat "+names[school],site==null?"No eligible landscape at an open site.":$"{site.Kind} #{site.Id} · Elevation {sim.Terrain.Height(site.Position):0}",0,
                    site==null || V("charter")==0 || V("risk")>0 || Busy && (level&(1<<school))!=0?"Need an unrepresented school and a free site.":null,76,()=>
                {
                    if(!Busy){Set("adjourned",0);Set("days",9+Grade);Set("mask",0);for(int j=0;j<4;j++)Set("seat"+j,0);}
                    Set("seat"+school,site!.Id);Set("mask",V("mask")|(1<<school));return names[school]+" accepted a seat.";
                });
            }
            Release("Disband the current assembly",()=>Set("mask",0));
        }

        void Beasts()
        {
            bool Eligible(WildGroup g)=>g.Role==WildRole.Hunt && g.Capacity>0 && g.Count>0 && sim.VisibilityAt(Id,g.Position)==Sight.Visible;
            if(Review)
            {
                if(!Busy)return;
                var keeper=Member("keeper");
                var group=sim.HasFood?sim.Food.Wildlife.FirstOrDefault(g=>g.Id==V("wild") && Eligible(g)):null;
                if(keeper==null || group==null || group.Count<V("base") || group.Claim!=0)
                {Finish(false,"guardians","The guardian lost contact or the animals came under pressure.");return;}
                if(keeper.Position.DistanceTo(group.Position)<=35+Grade*7)Add("observed");
                if(Last)
                {
                    bool ok=V("observed")>=3;
                    if(ok)
                    {
                        Set("last",group.Id);Set("benefit",6+Grade);
                        if(V("journal")==keeper.Id){MandateRelation(S,2,3);Add("journals");}
                    }
                    Finish(ok,"guardians",$"{keeper.PersonalName} observed {group.Name} on {V("observed")} days.");
                }
                return;
            }
            Show("Wild guardian bonds",$"Keeper {Member("keeper")?.PersonalName??"vacant"} · Herd #{V("wild")} · First count {V("base")} · Observations {V("observed")}/3 · Bonds {V("guardians")}\n"+
                "Observe a visible herd within reach on three of five days. Maintain its original population and avoid hunting claims for a temporary scouting bonus. Enable wildlife for live herds.",
                "Form three guardian bonds",V("guardians")>=3,"The herd moved, declined or was hunted. Let it rest and seek another bond.");
            Charter("pact","Train guardian keepers","Form fictional bonds with visible wildlife without removing animals or changing orders.",3);
            if(sim.HasFood)
            foreach(var group in sim.Food.Wildlife.Where(x=>Eligible(x) && x.Count*2>=x.Capacity && x.Claim==0 && x.Id!=V("last")).Take(6))
            {
                var keeper=Pool().MinBy(x=>x.Position.DistanceTo(group.Position));
                Offer("bond-"+group.Id,$"Observe {group.Name} #{group.Id}",$"Keeper {keeper?.PersonalName} · Population {group.Count}/{group.Capacity} · Reach {35+Grade*7} m.",0,
                    !Free || keeper==null || keeper.Position.DistanceTo(group.Position)>35+Grade*7?"Need a willing resident within reach.":null,74,()=>
                {Set("journal",0);Set("wild",group.Id);Set("keeper",keeper!.Id);Set("days",5);Set("observed",0);Set("base",group.Count);return "Guardian watch began.";});
            }
            Offer("change","Transfer the watch","Let another nearby volunteer continue the observations.",0,!Busy?"Need an ongoing watch.":null,0,()=>
            {
                var g=sim.HasFood?sim.Food.Wildlife.FirstOrDefault(x=>x.Id==V("wild") && Eligible(x)):null;
                if(g==null || Pool().FirstOrDefault(c=>c.Id!=V("keeper") && c.Position.DistanceTo(g.Position)<=35+Grade*7) is not {} next)return "No other keeper is within reach.";
                Set("keeper",next.Id);return "A new keeper took the watch.";
            });
            Release("Release the guardian bond");
        }

        void Skyholds()
        {
            var tower=Site();var yard=Site("yard");
            if(Review)
            {
                if(!Busy)return;
                if(tower==null || yard==null || V("lift")<2 || !sim.OnDuty(tower))
                {Finish(false,"flights","The elevated fortress lost its garrison, anchor or lift.");return;}
                Add("lift",-2);Add("patrols");
                if(Last){Set("benefit",4+Grade);Finish(true,"flights",$"Tower #{tower.Id} completed its elevated watch.");}
                return;
            }
            Show("Suspended fortress watch",$"Tower #{V("site")} · Anchor #{V("yard")} · Lift {V("lift")}/16 · Elevated patrols {V("patrols")} · Watches {V("flights")}\n"+
                "Link a staffed tower on elevation six or higher to a nearby quarry, forge or workshop. Lift sustains fictional elevated defences for six days at two units per day. Map positions and visibility remain unchanged.",
                "Complete three elevated watches",V("flights")>=3,"Lift or staffing failed. Restore the anchor and tower, then recommission the watch.");
            Charter("lift","Found the levitation office","Prepare anchor mechanisms for elevated watchtowers.",4);
            foreach(var shop in Sites().Where(x=>x.Kind is B.Quarry or B.Forge or B.Toolworks).Take(4))
                Offer("anchor-"+shop.Id,$"Build anchors at {shop.Kind} #{shop.Id}",$"Use three local stone for {6+Grade} lift, up to sixteen.",0,
                    V("charter")==0 || V("lift")>=12 || Busy && yard!=shop || !sim.WorksLocal(shop,R.Stone,3)?"Need the selected workshop and three stone.":null,V("lift")<12?81:0,()=>
                {
                    if(yard!=shop)Set("lift",0);
                    sim.SpendNear(Id,R.Stone,3,sim.BuildingEntrance(shop));Set("brace",0);Set("yard",shop.Id);Raise("lift",6+Grade,16);return "Anchors installed.";
                });
            foreach(var turret in Sites().Where(x=>x.Kind==B.Watchtower).Take(5))
                Offer("tower-"+turret.Id,$"Raise tower #{turret.Id}",$"Elevation {sim.Terrain.Height(turret.Position):0} · Anchor radius {52+Grade*9} m.",0,
                    !Free || V("lift")<4 || yard==null || yard.Position.DistanceTo(turret.Position)>52+Grade*9 ||
                    sim.Terrain.Height(turret.Position)<6 || !sim.OnDuty(turret)?"Need a high staffed tower, close anchor and four lift.":null,76,()=>
                {Set("site",turret.Id);Set("days",6);return "The elevated watch began.";});
            Offer("release","Dismantle idle anchors","Discard remaining lift to relocate the workshop.",0,Busy || V("lift")==0?"No idle lift.":null,0,()=>
            {Set("lift",0);Set("yard",0);return "Anchors dismantled.";});
            Release("Conclude the elevated watch");
        }

        void Timecraft()
        {
            if(Review)
            {
                if(V("cool")>0){Add("cool",-1);return;}
                if(V("moments")<6)Add("moments");
                else if(V("risk")==0){Set("risk",1);sim.Minute(n,"Time overflow","Six stored moments became unstable. Vent or spend the reserve.",-2);}
                return;
            }
            Show("The borrowed minute",$"Moments {V("moments")}/6 · Recovery {V("cool")} days · Last site #{V("site")} · Advances {V("advances")}\n"+
                "Bank one moment daily. Spend three on a staffed, paid building improvement. Normal builders must finish the work. A seventh unspent moment destabilises the reserve.",
                "Advance four individual projects",V("advances")>=4,"Time storage overflowed. Vent two moments or accelerate a project.");
            Charter("clock","Found the time school","Store opportunities for real works. Time itself always advances normally.",4);
            foreach(var host in sim.ReviewSites(Id).Where(x=>x.Nation==Id && x.Health>0 && x.Complete && x.Design?.Paused!=true &&
                x.Improvement is {Progress:<.9f,Seconds:>0} && (sim.SettlementOf(x) is not {} town || sim.Occupant(town)==null)).Take(6))
            {
                var job=host.Improvement!;
                var builder=sim.ReviewRoster(Id).FirstOrDefault(c=>c.Nation==Id && c.Workplace==host.Id && c.Health>0 && c.Activity==Activity.Building &&
                    c.Embarked==0 && c.Position.DistanceTo(host.Position)<12);
                float fraction=Math.Min(.9f-job.Progress,.13f+Grade*.02f);
                Offer("advance-"+host.Id,$"{job.Kind} at {host.Kind} #{host.Id}",$"Spend three moments for {fraction:P0} work. Builder {builder?.PersonalName??"absent"}.",0,
                    V("moments")<3 || V("cool")>0 || builder==null?"Need three moments, no recovery and an active builder.":null,85,()=>
                {
                    Add("moments",-3);Set("cool",2);Set("risk",0);Set("site",host.Id);
                    sim.WorkOnImprovement(builder!,host,job,fraction*job.Seconds);
                    Add("advances");return "The builder borrowed time for this project alone.";
                });
            }
            Offer("vent","Vent two moments","Empty two unstable moments to restore the time school.",0,V("moments")<2?"Need two stored moments.":null,V("risk")>0?80:0,()=>
            {Add("moments",-2);Set("risk",0);return "The reservoir stabilised.";});
            Offer("pause","Pause accumulation","Allow three days without collecting new moments.",0,!Free || V("cool")>0?"Need a stable operating clock.":null,V("moments")==6?62:0,()=>
            {Set("cool",3);return "The clock paused collection.";});
        }
    }
}
