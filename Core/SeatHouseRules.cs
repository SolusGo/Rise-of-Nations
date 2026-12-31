namespace Sovereign.Core;

internal static class SeatHouseRules
{
    internal static void Validate(SeatState s,int day)
    {
        int V(string k)=>s.Read(k);
        bool bad=V("houseHolder")<0;
        if(s.Number==14)
        {
            int line=V("line"),witness=V("inheritWitness"),due=V("inheritDue"),form=V("inheritForm"),seal=V("inheritSeal");
            int a=V("matched"),b=V("spouse"),wood=V("inheritWood");
            bad|=line<0||V("matron")<0||V("alliances")>6||V("houseSuccessions")<0||V("inheritances")<0||
                a<0||b<0||a>0&&a==b||form is <0 or >2||seal is <0 or >2||V("inheritRight") is <0 or >2||
                V("inheritSpouse")<0||(V("inheritRight")==0)!=(V("inheritSpouse")==0)||
                form==0&&(due!=0||witness!=0)||form>0&&(witness<=0||witness==line||due<=0||due>day+7||seal!=0)||
                (form!=0||seal!=0)&&line==0||form==1&&(wood<2||wood>6)||form!=1&&wood!=0;
            // A legacy court may only know its last match. Keep earlier
            // aggregate alliances until the active pair enters the register.
            var partners=new Dictionary<int,int>();
            for(int i=0;i<12;i++)
            {
                int first=V("spouseA"+i),second=V("spouseB"+i);
                if(first==0&&second==0)continue;
                if(first<=0||second<=0||!partners.TryAdd(first,second)||!partners.TryAdd(second,first))bad=true;
            }
            if(partners.Count>2*V("alliances")||partners.TryGetValue(a,out int current)&&current!=b||
                partners.TryGetValue(b,out int prior)&&prior!=a)bad=true;
            if(form>0||seal>0)
            {
                int spouse=partners.GetValueOrDefault(line,line==a?b:line==b?a:0);
                if(spouse<=0||witness==spouse)bad=true;
            }
        }
        if(s.Number==15)
        {
            int partner=V("partner"),target=V("nextHouse"),due=V("rotationDay"),promise=V("circuitPromise");
            int town=V("circuitDistrict"),clerk=V("circuitClerk");
            bad|=partner<0||target<0||due<0||V("priorDeputy")<0||V("reneged") is <0 or >1||V("extensions")>2||
                V("lastClan")<0||V("formerClan")<0||V("circuits")<0||V("lostTerms")<0||V("deliveredTerms")<0||
                V("houseOffice") is <0 or >2||promise is <0 or >2||
                promise==0&&(town!=0||clerk!=0)||promise==1&&(town<=0||clerk!=0)||
                promise==2&&(town!=0||clerk<=0||clerk==partner||clerk==V("houseHolder"))||
                promise>0&&(target<=0||partner<=0||due<=0||due>day+10);
        }
        if(bad)throw new InvalidDataException("Invalid royal household register.");
    }
}
