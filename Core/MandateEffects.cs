using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public sealed partial class NationPolicy
{
    internal static void MandateEffects(SeatState s,Action<E,float> change)
    {
        int R(string key)=>s.Read(key);
        switch(s.Number)
        {
            case 67:
                change(E.CivicBuilding,.03f*R("cadres")-(R("forum")>0?.05f:0));break;
            case 68:
                if(R("army")>=10 || R("navy")>=10 || R("guard")>=10)change(E.Training,-.1f);
                else if(R("chair")>0)change(R("chair") switch{1=>E.Training,2=>E.Sailing,_=>E.Fortification},.1f);
                break;
            case 69:
                change(E.Scouting,.03f*R("watch")-(R("warrant")>0?.02f:0));
                if(R("protests")>=6)change(E.Trade,-.12f);
                break;
            case 70:
                change(E.Influence,-.03f*R("autonomy"));break;
            case 71:
                if(R("mandateWard")>0 && R("aid")>0)change(E.Repairs,.08f);
                break;
            case 72:
                change(E.Trade,-.01f*R("forms"));
                change(E.Construction,-Math.Min(.2f,R("delays")*.01f));break;
            case 73:
                change(E.Influence,-.01f*R("estranged"));break;
            case 74:
                if(R("shift")>0)
                {
                    change(R("shift") switch{1=>E.Food,2=>E.Timber,_=>E.Quarrying},.15f);
                    change(E.Trade,-.06f);
                }
                change(E.Happiness,-(R("scarcity")/2));break;
            case 75:
                change(E.Influence,-.01f*R("censure"));break;
            case 76:
                if(R("arrears")>=6)change(E.Trade,-.08f);
                break;
            case 77:
                change(E.CivicBuilding,-.01f*R("unrest"));break;
            case 78:
                change(E.Influence,-.01f*R("stigma"));break;
            case 79:
                if(R("tours")>0)change(E.Materials,-.06f);
                change(E.Happiness,-Math.Max(0,R("strain")-5));break;
            case 80:
                if((R("grants")&1)!=0)change(E.Trade,.07f);
                if((R("grants")&2)!=0)change(E.Happiness,3);
                if((R("grants")&4)!=0)change(E.Fortification,.08f);
                change(E.Construction,-.01f*R("vacuum"));break;
        }
    }
}
