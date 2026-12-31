namespace Sovereign.Core;

// No fabricated identities on migration. An absent private register is a
// valid 0.16.6 court. Presence and consent are rechecked in the simulation.
internal static class SeatDynasticRules
{
    internal static void Validate(SeatState s,int day)
    {
        int V(string k)=>s.Read(k);
        void Require(bool ok)
        {
            if(!ok)throw new InvalidDataException($"Invalid royal commitment in court {s.Number:000}.");
        }
        if(s.Number==9)
        {
            int owner=V("volumeOwner"),due=V("volumeDue"),form=V("volumeForm"),sealedDay=V("sealedDay");
            Require(V("sourceKind") is >=0 and <=4&&V("sourceTerm")>=0&&V("volumeKind") is >=0 and <=4&&
                V("issuedTerm")>=0&&V("lostEditions")>=0&&V("circulation") is >=0 and <=10&&
                V("transmissions")>=0&&V("volumes")>=V("transmissions")&&V("volumes")-V("transmissions")== (sealedDay>0?1:0));
            if(owner==0)Require(form==0&&V("volumeKind")==0&&due==0&&sealedDay==0&&V("folio")==0&&
                V("volumeTerm")==0&&V("volumeTown")==0&&V("scribe")==0&&V("coScribe")==0);
            else
            {
                Require(owner>0&&form is >=1 and <=5&&V("volumeTerm")>0&&V("scribe")>0&&
                    (form==2?V("volumeTown")>0:V("volumeTown")==0)&&
                    (form==5?V("coScribe")>0&&V("coScribe")!=V("scribe"):V("coScribe")==0));
                Require(due==0?sealedDay>0&&sealedDay<=day&&V("folio")==0:
                    sealedDay==0&&due>0&&due<=day+6&&V("folio")>0&&V("folio")<=(form switch{1=>3,2 or 4=>2,_=>1}));
            }
            for(int i=0;i<3;i++)
                if(V("transmissions")>i)Require(V("opened"+i)>0&&V("opened"+i)<=day&&V("from"+i)>0&&V("to"+i)>0&&
                    V("from"+i)!=V("to"+i)&&V("reading"+i) is >=1 and <=3&&V("category"+i) is >=0 and <=4);
                else Require(V("opened"+i)==0&&V("from"+i)==0&&V("to"+i)==0&&V("reading"+i)==0&&V("category"+i)==0);
        }
        if(s.Number==10)
        {
            int stake=V("bondStake"),route=V("bondRoute"),lots=V("bondLots"),due=V("bondDue"),start=V("bondStart");
            Require(V("pledgedSale")>=0&&V("pledgedSale")<=V("receipts")&&V("bondStrike") is 0 or 1&&
                V("fairDays") is >=0 and <=8&&V("royalFees")>=0&&V("royalFees")<=V("receipts")&&
                V("settledBonds")>=0&&V("failedBonds")>=0&&V("publicLots")>=0&&V("saleOrders")>=0);
            if(stake==0)Require(route==0&&lots==0&&start==0&&due==0&&V("bondTown")==0&&V("bondTerm")==0&&
                V("bondPerson")==0&&V("bondSales")==0);
            else Require(route is >=1 and <=5&&stake==(route switch{1=>2,2=>3,3 or 4=>4,_=>5})&&
                V("bondPerson")>0&&V("bondTerm")>0&&V("pledgedSale")>0&&V("charters")>0&&V("bondStrike")==0&&
                start>0&&start<=day&&due>=start+4&&due<=start+5&&due<=V("until")&&
                lots is >=0 and <=2&&V("bondSales")>=0&&V("bondSales")<=lots&&(route>=3||V("bondSales")==0)&&
                (route==2?V("bondTown")>0:V("bondTown")==0));
        }
    }
}
