using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
using H=Sovereign.Core.HistoricalEventKind;
namespace Sovereign.Core;
public sealed partial class Simulation
{
    private sealed partial class HobbyOffice
    {

        void Camping()
        {
            int use=sim.CurrentSeason==Season.Winter?2:1;
            if(Review)
            {
                if(!Busy)return;
                var camp=Site();var host=Host;
                if(camp==null || host==null || sim.PredatorRisk(Id,camp.Position) || V("fuel")<use)
                {Finish(false,"camps","Camp safety, supplies or supervision failed.");return;}
                Add("fuel",-use);
                if(Nearby(host,camp)){Add("visits");host.Fatigue=Math.Max(0,host.Fatigue-3);}
                if(Last)
                {
                    bool ok=V("visits")>=3;
                    if(ok){Award(host);Set("seasons",V("seasons")|(1<<V("season")));}
                    Finish(ok,"camps",ok?"The group completed its seasonal camp.":"Too few supervised nights.");
                }
                return;
            }
            Show("The four-season camp",$"{sim.CurrentSeason} · Fuel {V("fuel")}/12 · Nights {V("visits")}/3 · Camps {V("camps")}\n"+
                "Choose a supervised base within 24 m of forest. Supply four days of fuel, doubled in winter. Keep the location safe for at least three attended nights.",
                "Camp in all four seasons",V("seasons")==15,"The camp closed. Check safety and fuel before welcoming visitors.");
            Charter("camp","Register seasonal camps","Organise voluntary wooded retreats at open facilities.",3);
            var supply=sim.CommerceStock(n,R.Wood,3);
            Offer("fuel","Pack three timber","Convert three actual timber into four camp fuel.",0,V("charter")==0 || V("fuel")>8?"The fuel store is full or closed.":supply.Problem,
                V("fuel")<use*4?84:0,()=>{if(!supply.Debit())return "No timber available.";Add("fuel",4);return "Fuel packed.";});
            foreach(var spot in Sites().Where(b=>b.Kind is B.MeetingHouse or B.School or B.TownHall or B.LumberCamp &&
                sim.Terrain.NearDeposit(b.Position,DepositKind.Forest,24) && !sim.PredatorRisk(Id,b.Position)).Take(5))
                Invite("camp-"+spot.Id,"Open woodland camp #"+spot.Id,$"Fuel needed today {use}.",4,0,V("fuel")>=use?spot:null,_=>Set("season",(int)sim.CurrentSeason));
            Reset("Close the campsite");
        }

        void Fishing()
        {
            if(!sim.HasFood)
            {
                if(Review)
                {
                    if(!Busy)return;
                    var club=Site();var caster=Host;var peer=Member("rival");
                    if(club==null || caster==null || peer==null){Finish(false,"practices","A practice entrant or venue was lost.");return;}
                    if(Nearby(caster,club) && Nearby(peer,club))
                    {
                        Add("visits");Add("score",1+sim.RandomInt(caster.Id*37+V("days")+V("practices"),6));
                        Add("rivalScore",1+sim.RandomInt(peer.Id*31+V("days")+V("practices"),6));
                    }
                    if(!Last)return;
                    bool ok=V("visits")>=2;
                    if(ok){var winner=V("score")>=V("rivalScore")?caster:peer;Set("winner",winner.Id);Award(winner);}
                    Finish(ok,"practices",ok?$"Casting practice ended {V("score")} to {V("rivalScore")}.":"Participants missed practice.");
                    return;
                }
                Show("Dry casting practice",$"Practice scores {V("score")} · {V("rivalScore")} · Meets {V("practices")}\n"+
                    "Wildlife is disabled. Two willing residents compete for accuracy on land. Attend two of three days. Practice awards no fish or fishery trophies.",
                    "Complete three dry casting meets",V("practices")>=3,"The club missed a practice. Reopen when the participants return.");
                Charter("fish","Charter a sustainable fishing club","Start a local casting club.",3);
                var venue=Hall;
                var entrants=Pool().Where(x=>venue!=null && Nearby(x,venue)).Take(2).ToArray();
                Offer("dry","Host a practice meet","Compare accuracy on marked ground at the meeting hall.",0,
                    !Free || venue==null || entrants.Length<2?"Need two local players and a hall.":null,75,()=>
                {Session(entrants[0],venue!,3);Set("rival",entrants[1].Id);Set("practice",1);Set("score",0);Set("rivalScore",0);return "Dry casting meet opened.";});
                Reset("Close the practice meet");
                return;
            }
            if(Review)
            {
                if(!Busy)return;
                var shoal=Wildlife();var a=Host;var b=Member("rival");
                if(shoal==null || shoal.Count<V("base") || a==null || b==null || sim.Refuge(Id,shoal) || !sim.OpenSeason(Id,shoal,null,true))
                {Finish(false,"derbies","The fishery lost visibility, protection status changed or stock declined.");return;}
                int reach=34+Grade*7;
                if(a.Position.DistanceTo(shoal.Position)<=reach)Add("score",1+sim.RandomInt(a.Id+V("days")*17,5));
                if(b.Position.DistanceTo(shoal.Position)<=reach)Add("rivalScore",1+sim.RandomInt(b.Id+V("days")*37,5));
                if(Last)
                {
                    bool ok=V("score")>0 && V("rivalScore")>0;
                    var champion=V("score")>=V("rivalScore")?a:b;
                    if(ok){Award(champion);Set("last",shoal.Id);Set("winner",champion.Id);}
                    Finish(ok,"derbies",ok?$"{champion.PersonalName} won the non-harvest casting contest.":"Both entrants need time at the fishery.");
                }
                return;
            }
            Show("The sustainable casting cup",$"Fishery #{V("wild")} · Baseline stock {V("base")} · Score {V("score")} to {V("rivalScore")} · Cups {V("derbies")}\n"+
                "Alternate visible, open fisheries. Score casting accuracy over three days without removing fish. A stock decline or new protection ends the contest immediately. Requires wildlife.",
                "Complete three sustainable cups",V("derbies")>=3,"The fishery closed or stocks declined. Let the shoal recover.");
            Charter("fish","Charter a sustainable fishing club","Run non-harvest contests with two local volunteers.",3);
            foreach(var shoal in Visible().Where(g=>g.Role==WildRole.Fish && g.Count*3>=g.Capacity*2 && g.Id!=V("last") &&
                !sim.Refuge(Id,g) && sim.OpenSeason(Id,g,null,true)).Take(6))
            {
                var pair=Pool().Where(c=>c.Position.DistanceTo(shoal.Position)<=34+Grade*7).Take(2).ToArray();
                Offer("cast-"+shoal.Id,$"{shoal.Name} #{shoal.Id}",$"{shoal.Count}/{shoal.Capacity} · {string.Join(" / ",pair.Select(c=>c.PersonalName))}",0,
                    !Free || pair.Length<2?"Need two local volunteers and an open season.":null,73,()=>
                {Set("wild",shoal.Id);Set("host",pair[0].Id);Set("rival",pair[1].Id);Set("base",shoal.Count);Set("score",0);Set("rivalScore",0);Begin(3);return "Casting began.";});
            }
            Extend("Allow another practice day");Reset("Rest the fishery");
        }

        void Cooking()
        {
            string[] recipes=["Market stew","Orchard bake","Harvest cakes","Winter broth"];
            int dish=V("recipe");
            if(Review)
            {
                if(!Busy)return;
                var chef=Host;var guest=Member("guest");
                if(chef==null || guest==null || Site() is not {} venue){Finish(false,"feasts","The cooks or shared kitchen became unavailable.");return;}
                if(Nearby(chef,venue) && Nearby(guest,venue) && V("served")>0)
                {
                    Award(chef);Award(guest);Set("book",V("book")|(1<<dish));Set("last",chef.Id);
                    Finish(true,"feasts",$"{chef.PersonalName} shared a recipe for {recipes[dish]} with {guest.PersonalName}.");
                }
                else if(Last)Finish(false,"feasts","No shared serving reached the guest during the event.");
                return;
            }
            var hall=Hall;var pool=Pool().Where(c=>hall!=null && Nearby(c,hall)).ToArray();
            Show("Household recipe book",$"Recipe {recipes[dish]} · Shared meals {V("meals")} · Events {V("feasts")}\n"+
                string.Join(" · ",recipes.Where((_,i)=>(V("book")&(1<<i))!=0))+
                "\nAlternate cooks from different households. Host a neighbour, then serve a real local pantry meal while keeping two days of civilian reserves.",
                "Record three household recipes",Enumerable.Range(0,4).Count(i=>(V("book")&(1<<i))>0)>=3,"The gathering lacked a meal or participant. Check pantry and venue.");
            Charter("recipe","Charter a recipe exchange","Record household traditions alongside shared public meals.",3);
            foreach(var cook in pool.Where(c=>c.Id!=V("last")).Take(5))
            {
                var visitor=pool.FirstOrDefault(c=>c!=cook && (cook.Household==0 || c.Household!=cook.Household));
                int recipe=(cook.Id+V("feasts"))%4;
                Offer("cook-"+cook.Id,$"{cook.PersonalName} · {recipes[recipe]}",$"Guest {visitor?.PersonalName??"vacant"} · Share a serving within three days.",0,
                    !Free || visitor==null?"Need a different nearby household.":null,(V("book")&(1<<recipe))==0?75:64,()=>
                {Session(cook,hall!,3);Set("recipe",recipe);Set("guest",visitor!.Id);Set("served",0);return "The recipe exchange began.";});
            }
            var meal=sim.CollectiveMeal(n,Member("guest"),2);
            Offer("serve","Serve the guest","Use one accessible meal from real pantry stock.",0,!Busy || V("served")>0?"Need an unserved guest.":meal.Reason,85,()=>
            {Set("served",1);return sim.CollectiveServe(n,Member("guest")!,meal.Store,meal.Kind,"meals");});
            Reset("Close the kitchen event");
        }

        void Photography()
        {
            string[] themes=["Woodland","Highlands","Waterfront","Village life"];
            int theme=V("theme");
            bool Match(Building b)=>theme switch{0=>sim.Terrain.NearDeposit(b.Position,DepositKind.Forest,22),
                1=>sim.Terrain.Height(b.Position)>=6,2=>b.Kind is B.Dock or B.Shipyard || sim.Berth(b.Position)!=null,
                _=>b.Kind is B.MeetingHouse or B.House or B.Farmhouse or B.TownHall};
            if(Review)
            {
                if(!Busy)return;
                var site=Site();var artist=Host;
                if(site==null || artist==null || !Match(site)){Finish(false,"pictures","The subject or contributor became unavailable.");return;}
                if(Nearby(artist,site) && sim.VisibilityAt(Id,site.Position)==Sight.Visible)
                {
                    Set("print"+theme,site.Id);Set("album",V("album")|(1<<theme));Award(artist);
                    Finish(true,"pictures",$"{artist.PersonalName} documented {themes[theme]} near #{site.Id}.");
                }
                else if(Last)Finish(false,"pictures","The photographer could not observe the subject.");
                return;
            }
            Show("Regional landscape album",$"Theme {themes[theme]} · Entries {V("pictures")}\n"+
                string.Join(" · ",Enumerable.Range(0,4).Where(i=>V("print"+i)>0).Select(i=>$"{themes[i]} #{V("print"+i)}"))+
                "\nRecord a visible regional subject with a local contributor. Use a different location for each theme.",
                "Fill all four categories",V("album")==15,"The subject was lost. Choose a visible location and another willing photographer.");
            Charter("photo","Found the landscape album","Register themed landscape studies in a national album.",3);
            for(int i=0;i<4;i++)
            {
                int subject=i;
                Offer("theme-"+i, themes[i],"Select the subject of the next landscape study.",0,!Free || subject==theme?"Choose another theme between entries.":null,
                    subject==3 && V("print3")==0?70:0,()=>{Set("theme",subject);return "Theme selected.";});
            }
            foreach(var b in Sites().Where(x=>Match(x) && sim.VisibilityAt(Id,x.Position)==Sight.Visible &&
                Enumerable.Range(0,4).All(i=>V("print"+i)!=x.Id)).Take(5))
                Invite("record-"+b.Id,"Study "+b.Kind+" #"+b.Id,"Capture a landscape entry with a nearby contributor.",3,0,b);
            Reset("Withdraw the entry");
        }

        void BoardGames()
        {
            int stones=V("stones");
            if(Review)
            {
                if(!Busy)return;
                var host=Host;var rival=Member("rival");
                if(host==null || rival==null || Site()==null){Finish(false,"games","The game lost a player or venue.");return;}
                if(Last)Finish(false,"games","The league fixture ran out of time.");
                return;
            }
            Show("Pebble Crown league",$"{Host?.PersonalName??"vacant"} against {Member("rival")?.PersonalName??"vacant"} · Stones {stones} · Played {V("games")} · Won {V("wins")} · Lost {V("losses")}\n"+
                "Take one to three stones and take the last to win. Your rival replies immediately. Start a new match with two nearby players and compete for league wins.",
                "Win four league fixtures",V("wins")>=4,"A player or fixture was lost. Reopen the league table.");
            Charter("board","Found a board game league","Host an original take-away game with recorded wins and losses.",3);
            var hall=Hall;var pair=Pool().Where(c=>hall!=null && Nearby(c,hall)).Take(2).ToArray();
            Offer("round","Open a league fixture","Begin with eleven stones and play the first turn.",0,!Free || hall==null || pair.Length<2?"Need a host, rival and venue.":null,72,()=>
            {Session(pair[0],hall!,9);Set("rival",pair[1].Id);Set("stones",11);Set("turn",0);return "Eleven stones placed.";});
            for(int i=1;i<=3;i++)
            {
                int take=i;
                Offer("take-"+i,"Take "+i,"The second player will reply automatically.",0,!Busy || take>stones || Host==null || Member("rival")==null?"Need a live fixture with enough stones.":null,
                    stones%4==take?86:60,()=>
                {
                    Add("turn");int left=stones-take;
                    int reply=left==0?0:left<=3?left:left%4==0?1+sim.RandomInt(V("rival")+V("turn"),3):left%4;
                    Set("stones",left-reply);
                    if(V("stones")>0)return $"Your rival took {reply}. {V("stones")} remain.";
                    bool win=reply==0;Add(win?"wins":"losses");Set("days",0);Add("games");Award(win?Host!:Member("rival")!);
                    return win?"League win. You took the final stone.":"League loss. Your rival took the final stone.";
                });
            }
            Reset("Abandon this fixture");
        }
    }
}
