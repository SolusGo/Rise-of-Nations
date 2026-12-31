using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] FinanceSites()=>
    [
        new(226,"Deposit Guarantee Office",B.CivicOffice,"Collect principal and interest from a development loan","repaid",E.Materials),
        new(227,"Public Auction Rotunda",B.Marketplace,"Sell physical goods competitively","auctions",E.Trade),
        new(228,"Currency Assay Office",B.CivicOffice,"Maintain a day of stable currency","stable",E.Industry),
        new(229,"Capital Allocation Hall",B.Marketplace,"Obtain real sector output on invested capital","yields",E.Roadworks),
        new(230,"Regional Cooperative Chamber",B.MeetingHouse,"Deliver the elected credit objective","ratified",E.Harvest),
        new(231,"Household Indemnity Office",B.CivicOffice,"Pay a verified household loss","claims",E.Repairs),
        new(232,"Overseas Acceptance Desk",B.Marketplace,"Clear a funded international expedition","voyages",E.Sailing),
        new(233,"Municipal Loan Office",B.CivicOffice,"Recover credit for completed infrastructure","works",E.Construction),
        new(234,"Producer Trading Floor",B.Marketplace,"Resell one producer share","trades",E.Industry),
        new(235,"Sovereign Bond Registry",B.CivicOffice,"Redeem a public bond at maturity","redeemed",E.Influence),
        new(236,"Members’ Savings Hall",B.MeetingHouse,"Distribute a pooled household grant","grants",E.Housebuilding),
        new(237,"Inventors’ Partnership House",B.University,"Validate a financed invention","patents",E.Research),
        new(238,"National Endowment Office",B.CivicOffice,"Hold a productive asset through maturity","vested",E.Harvest),
        new(239,"Retirement Benefit Bureau",B.MeetingHouse,"Pay an eligible pensioner","pensions",E.Recovery),
        new(240,"Commodity Clearing Warehouse",B.Marketplace,"Meet a forward delivery obligation","delivered",E.Hauling)
    ];
}

internal static class SeatFinanceRules
{
    internal static void Validate(SeatState s)
    {
        int R(string key)=>s.Read(key);
        void Check(bool ok){if(!ok)throw new InvalidDataException($"Invalid finance ledger for government {s.Number}.");}
        void Max(string key,int max)=>Check((uint)R(key)<=(uint)max);
        foreach(var line in s.Accounts)Check(line.Value>=0);
        SeatFinanceContracts.Validate(s);
        Max("risk",12);
        int fund=R("pool");
        if(s.Number is not (226 or 231 or 235 or 236 or 239 or 240))Check(fund==0);
        switch(s.Number)
        {
            case 226:Check(R("deposit") is 0 or 2 && fund>=R("deposit") && (R("deposit")==0||R("saver")>0));break;
            case 227:Max("floor",6);Max("fair",7);break;
            case 228:Max("notes",60);Max("pressure",50);break;
            case 229:Max("units1",4);Max("units2",4);Max("units3",4);Check(R("units1")+R("units2")+R("units3")<=8);break;
            case 230:Max("policy",2);break;
            case 231:Check(R("claim") is 0 or 3 or 5);Max("checked",1);break;
            case 232:Max("partner",WorldSettings.MaximumNations);Max("insured",1);Max("cover",1);break;
            case 233:Max("project",2);Max("extended",1);break;
            case 234:Max("shares",6);Max("quote",10);Max("prior",10);break;
            case 235:Max("calendar",1);Check(fund<=R("debt") && (R("debt")==0 || R("debt") is >=7 and <=9 && R("bondholder")>0 && R("due")>0));break;
            case 236:
                Check(fund==R("members") && fund is 0 or 2 or 3);
                Max("large",1);
                var owners=new HashSet<int>();
                for(int i=0;i<3;i++)
                    Check(R("share"+i)==(i<fund?1:0) && (i>=fund || R("member"+i)>0 && owners.Add(R("member"+i))));
                break;
            case 237:Check(R("stake") is 0 or 1 or 3);break;
            case 238:Max("asset",2);Max("hedged",1);break;
            case 239:Max("pool",35);break;
            case 240:
                Max("terms",1);Max("item",3);Max("strike",7);
                Check(R("due")==0?fund==0:fund==3&&R("item")>0&&R("size")==10-2*R("item")&&R("from")<R("due"));break;
        }
    }
}
