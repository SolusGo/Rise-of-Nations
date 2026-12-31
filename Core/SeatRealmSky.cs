using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class RealmOffice
    {
        void Dreams()
        {
            string[] themes=["none","Shelter","Harvest","Invention","Belonging"];
            var resident=sim.CareResident(n,V("dreamer"));
            int theme=V("theme");
            if(Review)
            {
                if(!Busy)return;
                if(resident==null){Finish(false,"wishes","The dreamer withdrew.");return;}
                bool met=theme switch
                {
                    1=>SiteOf(resident)!=null,2=>resident.Hunger<15 && n.Production[(int)R.Food]>=Math.Max(1,n.Consumption[(int)R.Food]),
                    3=>n.Research.Completed.Count>V("base"),_=>resident.Happiness>=V("target")
                };
                if(met)
                {
                    resident.Happiness=Math.Min(100,resident.Happiness+5);Set("last",resident.Id);Set("benefit",3+Grade);
                    Finish(true,"wishes",$"{resident.PersonalName} saw the dream of {themes[theme]} fulfilled.");
                }
                else if(Last)Finish(false,"wishes","The aspiration faded without a result.");
                return;
            }
            Building? SiteOf(Citizen c)=>sim.CollectiveSite(n,c.Home);
            Show("The sleeping assembly",$"Dreamer {resident?.PersonalName??"vacant"} · Project {themes[theme]} · Wishes granted {V("wishes")}\n"+
                "Choose a resident’s current aspiration. Gain temporary national support for the project and accept a trade slowdown until fulfilled.",
                "Fulfil four citizen aspirations",V("wishes")>=4,"A dream faded. Allow a fresh aspiration after reviewing the unmet wish.");
            Charter("dreams","Convene the dream council","Hear residents’ aspirations for homes, harvests, inventions or fellowship.",3);
            foreach(var c in sim.Trials(n).Where(c=>CareReceiver(n,c) && c.Id!=V("last")).Take(6))
            {
                int plan=SiteOf(c)==null?1:c.Hunger>=15?2:c.CareerStudy!=null || n.Research.Queue.Count>0 && c.Id%2==0?3:4;
                int target=Math.Min(100,(int)c.Happiness+3);
                string need=plan switch{1=>"Obtain a safe home.",2=>"Relieve hunger and produce enough food.",3=>"Complete a new technology.",_=>$"Reach {target} happiness."};
                Offer("wish-"+c.Id,$"{c.PersonalName} · {themes[plan]}",$"{need} Allow {6+Grade} days.",2,!Free?"Conclude the active dream.":null,74,()=>
                {Set("breakfast",0);Set("dreamer",c.Id);Set("theme",plan);Set("target",target);Set("base",n.Research.Completed.Count);Set("days",6+Grade);return need;});
            }
            Offer("gather","Gather the community","Give the dreamer four happiness at a festival of belonging.",1,!Busy || theme!=4 || resident==null?"Requires a dream of belonging.":null,82,()=>
            {resident!.Happiness=Math.Min(100,resident.Happiness+4);return "The dreamer joined the celebration.";});
            Release("Release a faded wish");
        }

        void Mirror()
        {
            int tax=(int)MathF.Round(n.Tax*100),reflection=V("reflection",55);
            if(Review)
            {
                if(!Busy)return;
                bool law=S.Legislated>V("law"),reform=S.Reformed>V("reform"),fiscal=tax!=V("tax");
                if(law || reform || fiscal)
                {
                    int delta=Math.Clamp((tax-V("tax"))/2+(law?5:0)+(reform?7:0),-20,20);
                    reflection=Math.Clamp(reflection+(V("mode")==1?-delta:delta),0,100);
                    Set("reflection",reflection);Set("tax",tax);Set("law",S.Legislated);Set("reform",S.Reformed);Add("changes");
                }
                if(Last)
                {
                    bool ok=V("changes")>0 && Math.Abs(reflection-S.Trust)<=15;
                    if(ok)Set("benefit",4+Grade);
                    Finish(ok,"reflections",$"Mirror confidence {reflection} versus trust {S.Trust} after {V("changes")} decisions.");
                }
                return;
            }
            Show("The parliament behind glass",$"National trust {S.Trust} · Parallel confidence {reflection} · Tax {tax}% · Reflected changes {V("changes")} · Harmonies {V("reflections")}\n"+
                "Model a second parliament for six days. Half each tax change, five per legislation day and seven per reform push the reflection. Make a decision and finish within fifteen of real trust.",
                "Harmonise three parliaments",V("reflections")>=3,"The reflection diverged or stayed empty. Choose a different interpretation of national decisions.");
            Charter("mirror","Open the reflection chamber","Simulate a parallel assembly without copying goods, people or laws.",4);
            foreach(int mode in new[]{1,2})
                Offer("lens-"+mode,mode==1?"Popular reflection":"Treasury reflection",mode==1?"Tax increases and new laws reduce mirror confidence.":"Tax increases and new laws raise mirror confidence.",0,
                    !Free?"Need a clear mirror.":null,reflection>S.Trust && mode==1 || reflection<=S.Trust && mode==2?71:0,()=>
                {Set("reverse",0);Set("mode",mode);Set("changes",0);Set("tax",tax);Set("law",S.Legislated);Set("reform",S.Reformed);Set("days",6);return "The mirror began observing decisions.";});
            Offer("align","Reconcile the two chambers","Move parallel confidence six points toward trust.",1,!Busy || reflection==S.Trust?"Need divergent chambers.":null,
                Math.Abs(reflection-S.Trust)>10?85:0,()=>{Set("reflection",reflection+Math.Clamp(S.Trust-reflection,-6,6));return "Delegates reconciled their accounts.";});
            Release("Close the chamber");
        }

        void Shadows()
        {
            int shade=V("shade"),loss=V("loss");
            if(Review)
            {
                Raise("shade",6-Yield+(Grade>=3?1:0),16);
                if(!Busy)return;
                if(V("shade")<loss){Finish(false,"veils","The veil could not survive the dawn.");return;}
                Add("shade",-loss);
                if(Last){Set("benefit",4+Grade);Finish(true,"veils","The night council carried its influence into daylight.");}
                return;
            }
            Show("The long shade",$"{(Night?"Night":"Daylight")} · {sim.CurrentSeason} · Shadow {shade}/16 · Dawn cost {loss} · Veils {V("veils")}\n"+
                $"Store {6-Yield+(Grade>=3?1:0)} shadow each night. Maintain a three-day veil of influence. Starting in daylight costs an extra shadow per dawn. Trade slows behind the veil.",
                "Sustain three veils",V("veils")>=3,"Dawn dissolved the veil. Await longer nights or commission shade.");
            Charter("shades","Found the shadow office","Use the simulation clock even when permanent daylight is shown.",3);
            Offer("veil","Raise a veil",$"Spend {(Night?3:4)} shadow each dawn for three days.",0,!Free || shade<4 || V("benefit")>0?"Need four shadow outside a recent veil.":null,
                shade>=9?73:0,()=>{Set("window",0);Set("loss",Night?3:4);Set("days",3);return "A veil of influence was raised.";});
            Offer("canopy","Commission shade screens","Gain three shadow up to sixteen.",1,V("charter")==0 || shade>13?"Need room for shade.":null,
                Busy && shade<=loss?80:0,()=>{Add("shade",3);return "The screens gathered shade.";});
            Release("Lift the broken veil");
        }

        void Winter()
        {
            int need=sim.CurrentSeason==Season.Winter?3:1;
            if(Review)
            {
                if(!Busy)return;
                bool lined=need==3&&V("insulation")>0;
                if(Site()==null || V("fuel")<need-(lined?1:0)){Finish(false,"winters","A winter hall closed or exhausted its fuel.");return;}
                Add("fuel",-need+(lined?1:0));if(need==3)Add("frost");if(lined){Add("insulation",-1);Add("saved");}
                if(Last)
                {
                    bool ok=V("frost")>=2;
                    if(ok)Set("benefit",5+Grade);
                    Finish(ok,"winters",$"The court heated its hall through {V("frost")} winter days.");
                }
                return;
            }
            var supply=sim.CommerceStock(n,R.Wood,4);
            Show("The unmelting hearth",$"{sim.CurrentSeason} · Next season in {sim.DaysToNextSeason} days · Fuel {V("fuel")}/30 · Winter days {V("frost")}/2 · Winters {V("winters")}\n"+
                "Stock hearth fuel from actual timber. Maintain a heated hall for six days including at least two winter days. Use three fuel per winter day and one otherwise.",
                "Carry the court through three winters",V("winters")>=3,"The hearth failed. Restock before the next winter service.");
            Charter("winter","Charter the winter stores","Maintain a permanent insulation office and seasonal heating reserves.",3);
            int units=6+Grade;
            Offer("fuel","Prepare hearth fuel",$"Convert four local timber into {units} fuel.",0,V("charter")==0 || V("fuel")+units>30?"Need an open store and room for fuel.":supply.Problem,V("fuel")<18?81:0,()=>
            {if(!supply.Debit())return "Timber was unavailable.";Add("fuel",units);return "Hearth fuel prepared.";});
            foreach(var host in Sites().Where(x=>x.Kind is B.TownHall or B.MeetingHouse or B.CivicOffice).Take(5))
                Offer("heat-"+host.Id,"Heat hall #"+host.Id,"Begin six days of protective heating and improved recovery.",0,
                    !Free || V("fuel")<6?"Need six fuel and an available court.":null,need==3 || sim.CurrentSeason==Season.Autumn && sim.DaysToNextSeason<=4?77:0,()=>
                {Set("site",host.Id);Set("days",6);Set("frost",0);Set("lined",0);Set("insulation",0);return "The hearth was lit.";});
            Release("Extinguish the hearth");
        }

        void Sun()
        {
            int stored=V("light");
            if(Review)
            {
                Raise("light",Yield+(Grade>=3?1:0),18);
                if(Busy && Last)
                {
                    if(V("use")==1){S.Legitimacy=Math.Min(100,S.Legitimacy+4);Add("rites");}
                    else Add("shifts");
                    Finish(true,"flares",V("use")==1?"The solar rite renewed legitimacy.":"The solar workshops concluded their shift.");
                }
                return;
            }
            Show("Solar reservoirs",$"Light {stored}/18 · {sim.CurrentSeason} · Rites {V("rites")} · Productive cycles {V("shifts")} · Total {V("flares")}\n"+
                $"Store {Yield+(Grade>=3?1:0)} light each day. Commit six to a public ceremony or nine to productive workshops. Ceremonies slow work. Workshops compete for popular support.",
                "Complete two rites and two productive cycles",V("rites")>=2 && V("shifts")>=2,"Restore the solar reservoirs.");
            Charter("sun","Found the solar company","Collect seasonal sunlight for ceremonies or workshops.",4);
            foreach(int use in new[]{1,2})
            {
                int cost=3+use*3;
                Offer("sun-"+use,use==1?"Hold the solar rite":"Power workshop mirrors",use==1?"Spend six light to gain four legitimacy over three days.":"Spend nine light for three days of industry.",0,
                    !Free || stored<cost?"Need enough stored sunlight and a free reservoir.":null,(V("rites")<=V("shifts"))==(use==1)?75:52,()=>
                {Add("light",-cost);Set("share",0);Set("use",use);Set("days",3);return "Sunlight committed.";});
            }
            Offer("reflect","Align daylight reflectors","Spend two gold during daylight to add four light.",2,Night || stored>14 || V("charter")==0?"Align during daylight with room in the reservoir.":null,
                stored<4?66:0,()=>{Add("light",4);return "Sunlight concentrated.";});
        }

        void Moon()
        {
            int phase=(sim.Day-1)%8;
            if(Review)
            {
                if(!Busy)return;
                var site=Site();var artisan=Member("artisan");
                if(site==null || artisan==null || artisan.Workplace!=site.Id){Finish(false,"festivals","The night workshop lost its artisan.");return;}
                if(n.Production[V("product")]>0 && artisan.Activity==Activity.Working)
                {Raise("lanterns",1,8);artisan.Fatigue=Math.Min(100,artisan.Fatigue+2);}
                if(Last)Finish(false,"festivals","No festival was held before the lunar charter expired.");
                return;
            }
            Show("Night workshops and moon fairs",$"Lunar day {phase+1}/8 · {(Night?"Night":"Daylight")} · Artisan {Member("artisan")?.PersonalName??"vacant"} · Lanterns {V("lanterns")}/8 · Fairs {V("festivals")}\n"+
                "At night commission a staffed food or timber workshop. Each productive dawn adds one festival lantern and two fatigue. Spend three lanterns on lunar nights four to six.",
                "Host three moon fairs",V("festivals")>=3,"The moon fair was missed. Reopen a workshop and prepare for the next moon.");
            Charter("moon","Adopt a lunar calendar","Schedule eight-day lunar cycles for voluntary night workshops.",3);
            foreach(var site in Sites().Where(x=>x.Kind is B.LumberCamp or B.Farm).Take(5))
            {
                var c=sim.ReviewRoster(Id).FirstOrDefault(p=>p.Workplace==site.Id && sim.CareVolunteer(n,p.Id)!=null);
                Offer("night-"+site.Id,$"{site.Kind} #{site.Id} · {c?.PersonalName??"vacancy"}",$"Run a {12+Grade}-day lunar festival watch. Existing assignments remain intact.",0,
                    !Free || !Night || c==null?"Need a willing artisan at night.":null,75,()=>
                {Set("extra",0);Set("artisan",c!.Id);Set("site",site.Id);Set("product",(int)(site.Kind==B.Farm?R.Food:R.Wood));Set("days",12+Grade);return "Lunar workshop opened.";});
            }
            Offer("festival","Hold the moon fair","Spend three lanterns on a full-moon night to improve happiness.",1,
                !Busy || !Night || phase is <3 or >5 || V("lanterns")<3?"Need three lanterns on lunar nights four to six.":null,86,()=>
            {Add("lanterns",-3);Set("days",0);Add("festivals");Set("benefit",5+Grade);return "Moon fair celebrated.";});
            Release("Close the lunar workshop");
        }
    }
}
