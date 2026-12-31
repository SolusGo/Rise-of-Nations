namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static void CheckUtopiaPledge(Balance rules,Simulation sim)
    {
        var g=new RuralTrial(sim);
        static Citizen Participant(RuralTrial t,string key)=>t.Sim.State.Citizens[t.R(key)];
        switch(g.S.Number)
        {
            case 566:
                int dividend=g.R("benefit");
                CivicReplay(rules,g,"sustain",x=>x.Need(x.R("benefit")==dividend && x.R("periods")==1,"Influence extension."),
                    fail:x=>{x.N.MealCoverage=.1f;x.Next();x.Need(x.R("benefit")==0,"Missed social target retained influence.");});
                break;
            case 567:
                float travel=Participant(g,"recipient").Wealth;
                CivicReplay(rules,g,"travel",x=>x.Need(Participant(x,"recipient").Wealth==travel+2 && x.R("meals")==1,"Outreach grant."),
                    fail:x=>{Participant(x,"recipient").Home=0;x.Next();});
                break;
            case 568:
                CivicReplay(rules,g,"watch",x=>x.Need(x.R("accords")==1 && x.R("observed")==4,"Treaty credited twice."),
                    fail:x=>{Participant(x,"mediator").Health=10;x.Next();});
                break;
            case 569:
                int credits=g.R("credits");
                CivicReplay(rules,g,"repeat",x=>x.Need(x.R("credits")==credits+3 && x.R("discoveries")==1,"Scholarship credit."));
                break;
            case 570:
                float stone=g.N.Amount(Resource.Stone);
                CivicReplay(rules,g,"footpath",x=>x.Need(x.N.Amount(Resource.Stone)==stone-1 && x.R("districts")==1,"Green belt bill."),
                    before:x=>x.Output(5),fail:x=>{x.Output(0);x.Next();});
                break;
            case 571:
                CivicReplay(rules,g,"minority",x=>x.Need(x.R("mandates")==1 && x.R("target")==60,"Duplicate regional poll."));
                break;
            case 572:
                int support=g.S.Relations[0];
                CivicReplay(rules,g,"timeuse",x=>x.Need(x.R("reductions")==1 && x.S.Relations[0]>support,"Protected leave."),
                    before:x=>x.Output(14),fail:x=>{x.Output(0);x.Next();});
                break;
            case 573:
                CivicReplay(rules,g,"refresher",x=>x.Need(x.R("terms")==1 && x.R("fresh1")==5,"Refresher coverage."));
                foreach(int age in new[]{1,5,8,11,14})
                {
                    var pupil=new CulturalTrial(rules).Start(573,age);
                    CulturalTrial.Play(pupil,"school","teach-1");pupil.Next(16);
                    CivicReplay(rules,pupil,"refresher",x=>x.Need(x.R("terms")==1 && x.R("fresh1")==5,"Term age coverage."));
                }
                break;
            case 574:
                float pay=Participant(g,"helper").Wealth;
                CivicReplay(rules,g,"thanks",x=>x.Need(Participant(x,"helper").Wealth==pay+2 && x.R("meals")==1,"Pantry transfer."));
                break;
            case 575:
                CivicReplay(rules,g,"seminar",x=>x.Need(x.R("papers")==1 && x.S.Relations[(int)PoliticalInterest.Scholarship]>0,"Seminar benefit."));
                break;
            case 576:
                float timber=g.N.Amount(Resource.Wood);
                CivicReplay(rules,g,"catalogue",x=>x.Need(x.R("works")==1 && x.N.Amount(Resource.Wood)==timber-1,"Gallery bill."));
                break;
            case 577:
                CivicReplay(rules,g,"welcomeclass",x=>x.Need(x.R("placements")==1 && Participant(x,"guest").BirthNation==1,"Lost origin."),
                    fail:x=>{Participant(x,"guest").Home=0;x.Next();});
                break;
            case 578:
                int margin=g.R("benefit");
                CivicReplay(rules,g,"buffer",x=>x.Need(x.R("benefit")==margin-1,"Renewal dividend."),before:x=>{x.Output(6);x.N.Consumption[(int)Resource.Food]=5;},
                    fail:x=>{x.Output(0);x.Next();});
                break;
            case 579:
                float fees=Participant(g,"carer").Wealth;
                CivicReplay(rules,g,"respite",x=>x.Need(Participant(x,"carer").Wealth==fees+2 && x.R("recoveries")==1,"Carer fee."));
                break;
            case 580:
                int days=g.R("term0");
                CivicReplay(rules,g,"penfriend",x=>x.Need(x.R("links")==1 && x.R("term0")==Math.Min(14,days+1),"Friendship term."),
                    fail:x=>{Participant(x,"guest").Health=0;x.Next();});
                break;
        }
    }
}
