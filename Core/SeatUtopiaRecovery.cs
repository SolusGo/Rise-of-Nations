using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class UtopiaOffice
    {
        void Sanctuary()
        {
            var person=sim.CareResident(n,V("guest"));
            if(Review)
            {
                if(!Busy)return;
                var home=Site();
                if(person==null || home==null || person.Home!=home.Id)
                {Finish(false,"placements","The household moved or lost shelter.");return;}
                if(sim.Residents(home.Id)<=sim.Capacity(home) && person.Hunger<20 && n.MealCoverage>=.9f)
                {
                    Add("settled");Cheer(person,2);
                    if(person.LearningLanguage is {} language && !person.Speaks(language))person.Integration=Math.Min(.99f,person.Integration+.05f);
                }
                if(Last)
                {
                    bool ok=V("settled")>=4;
                    if(ok){Set("last",person.Id);Set("benefit",4+Grade);}
                    Finish(ok,"placements",$"{person.PersonalName} held adequate housing and food for {V("settled")}/5 days.");
                }
                return;
            }
            Show("Right of sanctuary",$"Resident {person?.PersonalName??"vacant"} · Shelter #{V("site")} · Days secure {V("settled")}/4 · Placements {V("placements")}\n"+
                "Accept civilian passage through diplomacy. Support displaced arrivals in existing homes. Four days of secure housing, hunger below 20 and national meal coverage of 90% improve integration. Housing construction accelerates during intake.",
                "Complete three secure placements",V("placements")>=3,"The shelter lost capacity or food. Reopen the case when accommodation is secure.");
            Charter("sanctuary","Fund a welcome programme","Register displaced residents after voluntary migration. Keep travel and return rights intact.",3);
            foreach(var guest in Residents().Where(c=>CareReceiver(n,c) && c.Id!=V("last") && (c.Refuge!=null || c.BirthNation is int origin && origin!=Id)).Take(6))
                Offer("welcome-"+guest.Id,"Welcome "+guest.PersonalName,$"Home #{guest.Home} · Hunger {guest.Hunger:0} · Five-day housing review.",1,
                    !Ready || sim.CollectiveSite(n,guest.Home)==null?"Need an available programme and safe accommodation.":null,71,()=>
                {Set("guest",guest.Id);Set("site",guest.Home);Set("settled",0);Set("days",5);return "Household support began.";});
            var meal=sim.CollectiveMeal(n,person,3);
            Offer("serve","Arrange a reception meal","Serve one meal without consuming the last three days of civilian reserves.",0,
                !Busy || person is not {Hunger:>=12}?"Need a hungry participant.":meal.Reason,86,()=>sim.CollectiveServe(n,person!,meal.Store,meal.Kind,"meals"));
            Reset("Reassess shelter capacity");
        }

        void Ecology()
        {
            bool Visible(WildGroup group)=>group.Capacity>0 && sim.VisibilityAt(Id,group.Position)==Sight.Visible;
            if(Review)
            {
                if(!Busy)return;
                bool viable;
                if(V("wild")>0)
                {
                    var group=sim.HasFood?sim.Food.Wildlife.FirstOrDefault(x=>x.Id==V("wild") && Visible(x)):null;
                    if(group==null){Finish(false,"seasons","The monitored population left observation range.");return;}
                    viable=group.Count>=V("base") && group.Count*3>=group.Capacity*2;
                    Set("observed",group.Count);
                }
                else
                {
                    float produced=n.Production[(int)R.Food],used=n.Consumption[(int)R.Food];
                    viable=produced>0 && produced>=used && n.MealCoverage>=.95f;
                }
                if(viable && !Sites().Any(x=>x.Factory is {Pollution:>3}))Add("balanced");
                if(Last)
                {
                    bool ok=V("balanced")>=4 && viable;
                    if(ok)Set("benefit",4+Grade);
                    Finish(ok,"seasons",$"Sustained resource balance on {V("balanced")}/5 days.");
                }
                return;
            }
            Show("Resource renewal ledger",$"Habitat #{V("wild")} · First count {V("base")} · Latest {V("observed")} · Balanced days {V("balanced")}/4 · Seasons {V("seasons")}\n"+
                "Choose food self-sufficiency or a visible population. Maintain the standard on four of five days including the last. Active factories above three pollution void that day. Reduced extraction during monitoring earns a harvest dividend.",
                "Balance four seasons",V("seasons")>=4,"Production and regeneration diverged. Reduce pollution or rest depleted habitats.");
            Charter("balance","Fund ecosystem reviews","Compare harvests to consumption or wild populations to carrying capacity.",3);
            Offer("crops","Audit renewable food","Produce at least as much food as consumed with meal coverage at 95% or better.",0,
                !Ready || V("benefit")>0?"Need an open ledger between harvest dividends.":null,n.Production[(int)R.Food]>0?74:0,()=>
            {Set("days",5);Set("balanced",0);Set("wild",0);Set("base",0);Set("observed",0);return "Food review opened.";});
            if(sim.HasFood)
            foreach(var g in sim.Food.Wildlife.Where(Visible).Take(6))
                Offer("habitat-"+g.Id,$"{g.Name} #{g.Id} · {g.Count}/{g.Capacity}","Keep this group at its initial size or greater, and at least two thirds of capacity.",0,
                    !Ready || V("benefit")>0?"Need an open ledger between harvest dividends.":null,g.Count*3>=g.Capacity*2?72:0,()=>
                {Set("wild",g.Id);Set("base",g.Count);Set("observed",g.Count);Set("days",5);Set("balanced",0);return "Population watch began.";});
            Reset("End the habitat review");
        }

        void Compassion()
        {
            var client=sim.CareResident(n,V("client"));
            var carer=Volunteer("carer");
            static int Need(Citizen c)=>(int)(100-c.Health+c.Fatigue*.5f+Math.Max(0,60-c.Happiness)+c.Hunger+(c.Home==0?25:0));
            if(Review)
            {
                if(!Busy)return;
                if(client==null || carer==null){Finish(false,"recoveries","A participant withdrew.");return;}
                if(client.Position.DistanceTo(carer.Position)<=18+Grade*5 && sim.SameShore(client.Position,carer.Position))
                {
                    CareBenefit(client,3+Grade,8);Cheer(client,2);carer.Fatigue=Math.Min(100,carer.Fatigue+3);Add("visits");
                }
                if(V("visits")>=2 && client.Hunger<20 && client.Home>0 && Need(client)<=V("need")-10)
                {
                    Set("last",client.Id);Finish(true,"recoveries",$"{client.PersonalName} recovered with support from {carer.PersonalName}.");
                }
                else if(Last)Finish(false,"recoveries","The household still needs housing, food or personal support.");
                return;
            }
            var priority=Residents().Where(c=>c.Id!=V("last") && CareReceiver(n,c) && Need(c)>=15).MaxBy(c=>Need(c)-Math.Min(15,c.Wealth));
            Show("First claim on care",$"Priority {priority?.PersonalName??"no unmet claim"} · Current case {client?.PersonalName??"vacant"} · Volunteer {carer?.PersonalName??"vacant"} · Need {(client==null?0:Need(client))}/{V("need")} · Recoveries {V("recoveries")}\n"+
                "Rank unmet needs by health, fatigue, happiness, housing, hunger and wealth. Complete two visits and reduce need by ten with housing and hunger below 20. Visits fatigue the volunteer.",
                "Secure four household recoveries",V("recoveries")>=4,"The household remains vulnerable. Reassess housing and food, then arrange new care.");
            Charter("care","Establish priority care","Reserve assistance for residents facing the greatest unmet need.",3);
            if(priority!=null)
            foreach(var helper in Pool().Where(x=>x!=priority && x.Position.DistanceTo(priority.Position)<=18+Grade*5 &&
                sim.SameShore(x.Position,priority.Position)).Take(5))
                Offer("care-"+helper.Id,$"{helper.PersonalName} supports {priority.PersonalName}",$"Current need {Need(priority)} · Visit within {18+Grade*5} m for five days.",1,
                    !Ready?"Resolve the current case.":null,76,()=>
                {Set("client",priority.Id);Set("carer",helper.Id);Set("need",Need(priority));Set("days",5);Set("visits",0);return "Priority visits began.";});
            var meal=sim.CollectiveMeal(n,client,2);
            Offer("meal","Arrange nutritional support","Use a full meal from a local pantry.",0,!Busy || client is not {Hunger:>=12}?"Need a hungry client.":meal.Reason,86,()=>
                sim.CollectiveServe(n,client!,meal.Store,meal.Kind,"meals"));
            Reset("Reassess unmet needs");
        }
    }
}
