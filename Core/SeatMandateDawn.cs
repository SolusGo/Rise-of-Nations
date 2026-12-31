namespace Sovereign.Core;

public sealed partial class Simulation
{
    private Citizen? ActiveMandateCivilian(Nation n,int id)=>
        ServingDirector(n,id) is {} person&&MandateCivilian(person)&&person.Hunger<30?person:null;

    private void SettleCommandPact(Nation n,int branch)
    {
        var s=n.Seat;
        int pledged=s.Read("mandateNext");
        if(pledged==0)return;
        var witness=ActiveMandateCivilian(n,s.Read("mandateWitness"));
        if(pledged==branch&&s.Read("tenure") is >=2 and <=4&&witness!=null)
        {
            s.Add("pacts",1);MandateCredit(n,witness,"Witnessed the agreed transfer to the "+MandateBranches[branch]+".");
            Minute(n,"Command compact","The branches accepted the agreed rotation.",s.Read("mandateValue"));
        }
        else
        {
            string key=MandateGrievances[pledged];s.Set(key,Math.Min(12,s.Read(key)+4));
            MandateMood(witness,-3);Minute(n,"Transfer challenged","The promised handover was not witnessed on time.",-5);
        }
        s.Set("mandateNext",0);s.Set("mandateWitness",0);s.Set("mandateValue",0);
    }

    private void CompleteMandateReturn(Nation n,bool funded)
    {
        var s=n.Seat;if(s.Read("mandateTrustee")==0)return;
        var trustee=ActiveMandateCivilian(n,s.Read("mandateTrustee"));
        if(funded&&trustee!=null&&Day<=s.Read("exitDue")&&MandateTown(n,s.Read("mandateWard")) is {} ward)
        {
            MandateCredit(n,trustee,"Presided over the return of "+ward.Name+" to self-government.");
            MandateLoyalty(ward,6);MandateRelation(s,(int)PoliticalInterest.Regional,8);
            s.Add("handoffs",1);Minute(n,"Civil handover",trustee.PersonalName+" assumed local responsibility in "+ward.Name+".");
        }
        else Minute(n,"Broken undertaking","The civilian transfer lapsed before the district returned to self-government.",-5);
        s.Set("mandateTrustee",0);s.Set("exitDue",0);
    }

    private static void CloseMandateSurety(SeatState s)
    {
        s.Set("mandateSurety",0);s.Set("bondLeft",0);s.Set("bondDue",0);
    }

    private int PayMandateSurety(Nation n,int shortfall)
    {
        var s=n.Seat;
        if(s.Read("mandateSurety")==0)return 0;
        var signer=ActiveMandateCivilian(n,s.Read("mandateSurety"));
        if(signer==null||signer.Id==s.Read("mandateViceroy")||Day>s.Read("bondDue"))
        {
            CloseMandateSurety(s);return 0;
        }
        int payment=Math.Min(Math.Min(shortfall,s.Read("bondLeft")),(int)Math.Max(0,signer.Wealth-1));
        if(payment>0)
        {
            signer.Wealth-=payment;n.SetTreasury(n.Treasury+payment);
            s.Add("bondLeft",-payment);s.Add("covered",payment);s.Add("receipts",payment);
            MandateMood(signer,-2);Minute(n,"Provincial guarantee",$"{signer.PersonalName} remitted {payment} gold in place of the viceroy.");
        }
        if(s.Read("bondLeft")==0||Day==s.Read("bondDue"))CloseMandateSurety(s);
        return payment;
    }

    // These reviews need the opening state of the day. Obligations which
    // depend on actual voting, output or transfer resolve inside MandateDay.
    private void MandateOpeningReview(Nation n,int era)
    {
        var s=n.Seat;
        int R(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Move(string key,int delta,int max)=>Set(key,Math.Clamp(R(key)+delta,0,max));
        switch(s.Number)
        {
            case 67 when R("mandateFounder")>0:
            {
                var founder=ActiveMandateCivilian(n,R("mandateFounder"));
                if(founder==null||R("cadres")==0)
                {
                    Set("fervour",Math.Max(0,s.Read("fervour",65)-5));Set("mandateTerm",0);
                    Minute(n,"Council mandate withdrawn","The bureau lost its civilian delegate.",-2);
                }
                else
                {
                    Set("fervour",s.Read("fervour",65)+1);
                    Move("mandateTerm",-1,8);
                    if(R("mandateTerm")==0)
                    {
                        s.Add("civicTerms",1);MandateCredit(n,founder,"Served a full term at the citizens’ bureau.");
                        Minute(n,"Council mandate completed",founder.PersonalName+" returned the bureau to the councils.",3);
                    }
                }
                if(R("mandateTerm")==0)Set("mandateFounder",0);
                break;
            }
            case 69 when R("mandateOmbud")>0&&Day>=R("reviewDue"):
            {
                var chair=ActiveMandateCivilian(n,R("mandateOmbud"));
                if(chair!=null&&R("warrant")>0)
                {
                    Move("protests",-3-era,10);s.Add("reports",1);
                    MandateCredit(n,chair,"Published independent watch findings.");
                    Minute(n,"Independent oversight","Public findings addressed the outstanding complaints.",4);
                }
                else Minute(n,"Oversight interrupted","The chair or warrant was unavailable.",-3);
                Set("mandateOmbud",0);Set("reviewDue",0);break;
            }
            case 71 when R("mandateTrustee")>0:
                if(Day>R("exitDue")||MandateTown(n,R("mandateWard"))==null||ActiveMandateCivilian(n,R("mandateTrustee"))==null)
                    CompleteMandateReturn(n,false);
                break;
            case 72 when R("mandateClerk")>0&&Day>=R("docketDue"):
            {
                int files=R("sealedFiles");var clerk=ActiveMandateCivilian(n,R("mandateClerk"));
                if(clerk!=null&&R("waiver")==0)
                {
                    s.Add("verified",files);Move("graft",-files,20);
                    MandateCredit(n,clerk,$"Verified {files} contested administrative files.");
                    Minute(n,"Independent docket",clerk.PersonalName+" returned the verified files.",2);
                }
                else
                {
                    Move("graft",3,20);Move("delays",files,40);
                    Minute(n,"Docket reopened","The reviewing clerk was unavailable.",-3);
                }
                Set("sealedFiles",0);Set("mandateClerk",0);Set("docketDue",0);break;
            }
            case 75 when R("mandateReader")>0&&Day>=R("reportDay"):
            {
                var reader=ActiveMandateCivilian(n,R("mandateReader"));
                if(reader!=null)
                {
                    s.Add("scrutinised",1);Move("censure",-3-era,12);
                    MandateCredit(n,reader,"Reported on the extra legislative sitting.");
                    Minute(n,"Executive scrutiny","The chamber accepted the review of the additional vote.",3);
                }
                else Minute(n,"Missing report","The legislative reader could not present the record.",-2);
                Set("mandateReader",0);Set("reportDay",0);break;
            }
            case 76 when R("mandateSurety")>0&&R("grace")>0:
                if(Day>=R("bondDue"))CloseMandateSurety(s);
                break;
            case 80 when R("confirmed")>0:
                if(R("grants")!=7||R("vacuum")>0||ActiveMandateCivilian(n,R("mandateCustodian"))==null)
                {
                    Set("confirmed",0);Set("mandateCustodian",0);Set("signedDay",0);
                    Minute(n,"Assent withdrawn","The complete transfer no longer has a serving civilian custodian.",-3);
                }
                break;
        }
    }
}
