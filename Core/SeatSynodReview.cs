using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void SynodDay(Nation n)
    {
        var s=n.Seat;
        int V(string key,int fallback=0)=>s.Read(key,fallback);
        void Set(string key,int value)=>s.Set(key,value);
        void Add(string key,int amount=1)=>s.Add(key,amount);
        int term=V("days");
        bool witnessed=false;
        if(term>0)Add("days",-1);
        int grade=CurrentAge(n.Id) switch{>=14=>4,>=11=>3,>=8=>2,>=5=>1,_=>0};
        switch(s.Number)
        {
            case 136 when term==1:
            {
                bool success=V("mandate") switch {1=>n.MealCoverage>=.99f,2=>s.Census.Unhoused==0,_=>EffectiveWageTax(n.Id)<=.14f};
                Set("authority",Math.Clamp(V("authority",55)+(success?12:-15),0,100));
                if(success)Add("kept");
                int group=(int)PoliticalInterest.Clergy;
                s.Relations[group]=Math.Clamp(s.Relations[group]+(success?7:-7),-30,30);
                Set("mandate",0);
                Minute(n,"Spiritual review",success?"The mandate was honoured.":"The mandate was broken.",success?3:-4);
                break;
            }
            case 137 when term==0 && V("copies")>0:
                SynodDivision(s,1);
                if(V("division")>=10)
                {
                    Add("copies",-1);Set("division",3);
                    if(V("copies")<2)Set("privilege",0);
                    Minute(n,"Conservation","An unprotected volume was lost.",-3);
                }
                break;
            case 138:
                for(int i=V("hosts")-1;i>=0;i--)
                {
                    if(SynodHost(n,V("host"+i))!=null)continue;
                    Add("hosts",-1);Set("host"+i,V("host"+V("hosts")));Set("host"+V("hosts"),0);
                    Minute(n,"Hospice closure","The network lost an operational site.",-1);
                }
                break;
            case 139 when V("abbot")>0:
                if(SynodVolunteer(n,V("abbot"))==null)
                {
                    Set("abbot",0);Set("discipline",0);Set("division",1);
                    Minute(n,"Cloister","The abbot stepped down voluntarily.");
                }
                else if(V("discipline")==1)
                {
                    if(n.Production[0]>n.Consumption[0]){Set("stores",Math.Min(8,V("stores")+1));Set("division",0);}
                }
                else if(V("stores")>0){Add("stores",-1);Add("service");}
                else
                {
                    Set("discipline",1);Set("division",1);
                    Minute(n,"Garden duties","The community returned to cultivation.",-2);
                }
                break;
            case 140 when term==1:
            {
                bool shortage=n.MealCoverage<.95f, unrest=n.Ministry.Approval<55;
                bool accurate=V("omen")==1?shortage:unrest;
                bool protectedRisk=V("hedge")==1 && shortage || V("hedge")==2 && unrest;
                if(accurate)Add("correct");else SynodDivision(s,1);
                if(protectedRisk){Add("averted");s.Legitimacy=Math.Min(100,s.Legitimacy+3);}
                Set("omen",0);Set("hedge",0);
                Minute(n,"Oracle review",protectedRisk?"The contingency matched an actual crisis.":accurate?
                    "The danger materialised without a matching contingency.":"The warning proved unfounded.",protectedRisk?4:accurate?-4:-1);
                break;
            }
            case 141:
                if(SynodHost(n,V("station"))==null){Set("station",0);Set("shrine",0);}
                else if(SynodHost(n,V("shrine"))==null)Set("shrine",0);
                break;
            case 142:break;
            case 143 when V("nominee")>0:
                if(n.Leader?.Sequence!=V("term"))
                {
                    bool succession=n.Leader?.Citizen==V("nominee") && V("confirmed")!=0;
                    if(succession){witnessed=V("nominee")==V("riteA");Add("successions");s.Legitimacy=Math.Min(100,s.Legitimacy+10);}
                    else Set("division",1);
                    Set("nominee",0);Set("confirmed",0);
                    Minute(n,"Dynastic recognition",succession?"The witnessed successor took office.":"The witnesses could not ratify this succession.",succession?5:-4);
                }
                else if(SynodVolunteer(n,V("nominee"))==null)
                {
                    int id=V("nominee");
                    if(n.Ministry.CrownHeir==id)n.Ministry.CrownHeir=0;
                    if(n.Ministry.Deputy==id)n.Ministry.Deputy=0;
                    Set("nominee",0);Set("confirmed",0);
                    Minute(n,"Recognition","The nominee withdrew from consideration.");
                }
                break;
            case 144 when (Day-s.Founded)%(5+grade)==0:
                for(int i=0;i<3;i++)if(V("shrine"+i)>0)Add("shrine"+i,-1);
                break;
            case 145 when V("rota")>0 && V("division")<6:
                if(SitesForTemple(n) is not {} works)break;
                int help=Trials(n).Count(c=>SynodWilling(c) && c.Position.DistanceTo(n.Capital)<=30 && !c.Moving && c.Workplace==0);
                if(help>0){Set("labour",Math.Min(30,V("labour")+help));if(V("riteDays")==0 || V("riteA")!=works.Id)SynodDivision(s,1);}
                break;
            case 146 when V("elected")>0:
                if(SynodVolunteer(n,V("elected"))==null || Policy(n.Id).Government.Succession!=SuccessionMode.Synod)
                {
                    Set("elected",0);Set("electors",0);
                    Minute(n,"Vacant nomination","The proposed succession is no longer valid.",-2);
                }
                break;
            case 147 when term>0:
            {
                var envoy=SynodVolunteer(n,V("envoy"));
                if(envoy==null || !State.Settlements.TryGetValue(V("host"),out var town) || town.Nation+1!=V("partner") ||
                    !SynodPartner(n,town) || !State.Citizens.TryGetValue(V("guest"),out var host) || !SynodGuest(n,town,host))
                {
                    Set("days",0);Set("division",1);
                    Minute(n,"Cultural exchange","Contact or consent was lost. The mission closed immediately.");
                }
                else if(term==1)
                {
                    int gain=V("gain");
                    envoy.Happiness=Math.Min(100,envoy.Happiness+gain);host.Happiness=Math.Min(100,host.Happiness+gain);
                    ChangeRelation(n.Id,town.Nation,gain,-1,"Voluntary cultural exchange");
                    ChangeRelation(town.Nation,n.Id,gain,-1,"Voluntary cultural exchange");
                    witnessed=true;Add("visits");Minute(n,"Cultural exchange",$"{envoy.Name} and {host.Name} completed the programme.",2);
                }
                break;
            }
            case 148 when term>0:
            {
                var person=SynodVolunteer(n,V("novice"));
                bool broken=V("vow")==1?EffectiveWageTax(n.Id)>.15f:State.Settlements.Values.Any(t=>t.Nation==n.Id && t.FoundedDay>V("since"));
                if(person!=null && !broken && term>1)break;
                if(person==null)Minute(n,"Observance","The participant withdrew without penalty.");
                else if(broken){Set("division",1);Minute(n,"Observance","The government broke its promise.",-5);}
                else
                {
                    Set("completed",V("completed")|V("vow"));Add("kept");
                    person.Happiness=Math.Min(100,person.Happiness+5);
                    Minute(n,"Observance",$"{person.Name} completed the retreat.",3);
                }
                Set("days",0);Set("novice",0);Set("vow",0);
                break;
            }
            case 149 when V("chair")>0:
            {
                int chair=V("chair")-1;
                if(SynodVolunteer(n,V("prior"+chair))==null)
                {
                    Set("chair",0);Set("days",0);Set("run",0);
                    Minute(n,"Vacant chair","The prior left. Elect another chair.");
                }
                else if(term>0)
                {
                    for(int i=0;i<V("orders");i++)if(SynodVolunteer(n,V("prior"+i))!=null)Add("duties"+i);
                }
                else
                {
                    Add("run");Add("duties"+chair);
                    if(V("orders")>1 && V("run")>3)SynodDivision(s,1);
                }
                break;
            }
            case 150 when V("offer")>0:
            {
                var offer=State.DiplomaticOffers.GetValueOrDefault(V("offer"));
                if(offer?.Status==OfferState.Pending)break;
                bool success=offer?.Status==OfferState.Accepted && offer.Kind==TreatyKind.WhitePeace &&
                    State.Wars.TryGetValue(V("war"),out var war) && war.Ended!=null;
                if(success){Add("accords");Set("armistice",V("war"));Set("standing",Math.Min(8,V("standing")+4));}
                else SynodDivision(s,1);
                Set("offer",0);Set("war",0);
                Minute(n,"Mediation",success?"Both parties accepted peace.":"Talks ended without a signed agreement.",success?6:-2);
                break;
            }
        }
        if(V("riteDays")>0)SynodServiceDay(n,grade,witnessed);
    }
}

public sealed partial class NationPolicy
{
    internal static void SynodEffects(SeatState s,Action<E,float> change)
    {
        int V(string name)=>s.Read(name);
        switch(s.Number)
        {
            case 136:change(E.Influence,(s.Read("authority",55)-55)*.002f);break;
            case 137:if(V("privilege")!=0)change(V("privilege")==1?E.Research:E.Influence,.11f);break;
            case 138:if(V("kits")>0)change(E.Recovery,.04f*V("hosts"));break;
            case 139 when V("discipline")!=0:
                change(V("discipline") switch{1=>E.Harvest,2=>E.Research,_=>E.Recovery},s.Read("strength",8)*.01f);break;
            case 140:
                if(V("hedge")==1)change(E.Harvest,.15f);
                if(V("hedge")==2)change(E.Happiness,3);
                break;
            case 141:if(V("shrine")>0)change(E.Trade,.09f);break;
            case 142 when V("rule")!=0:
                change(V("rule")==1?E.Research:E.Recovery,V("strength")*.01f);
                change(V("rule")==1?E.Recovery:E.Research,-.04f);break;
            case 143:if(V("confirmed")>0)change(E.Influence,.08f);break;
            case 144:change(E.Housebuilding,.02f*V("shrine0"));change(E.Trade,.02f*V("shrine1"));change(E.Research,.02f*V("shrine2"));break;
            case 145:change(E.Influence,.03f*V("stage"));break;
            case 146:if(V("elected")>0)change(E.CivicBuilding,.08f);break;
            case 147:change(E.Research,.025f*Math.Min(5,V("visits")));break;
            case 148:
                change(E.Recovery,.025f*Math.Min(5,V("kept")));
                if(V("vow")==2){change(E.Growth,-.06f);change(E.Harvest,.06f);}break;
            case 149:
                for(int i=0;i<V("orders");i++)
                    change(i switch{0=>E.Harvest,1=>E.Research,_=>E.Recovery},V("days")>0?.05f:V("chair")==i+1?V("strength")*.01f:0);
                break;
            case 150:change(E.Influence,.015f*V("standing"));break;
        }
    }
}
