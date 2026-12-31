using Godot;
using Sovereign.Core;
using B = Sovereign.Core.BuildingKind;

namespace Sovereign.View;

internal enum InstitutionUse { Specialist, Gallery, Closed, Historic }
internal enum InstitutionRoof
{
    Palace, Forum, Registry, Kiln, Lodge, Keep, Sanctuary, Armoury, Exchange, Mint,
    Observatory, College, Hospice, Silo, Foundry, Dispatch, Arena, Pitch, Climbing,
    Tournament, Theatre, Broadcast, Kitchen, Grotto, Watch, Caravan, Beacon, Tribunal,
    Conservatory, Standard, Sun, Prison, Crystal, Planetarium, Portrait, Network, Guild, Dice, City
}

// A conversion shares the existing footprint, door and flag. Installations
// advance with the physical host's renovation, never with unbuilt research.
internal readonly record struct InstitutionDesign(SeatFacility Facility, B Host, int Era,
    ArchitectureTheme Style, Color Banner, InstitutionUse Use)
{
    internal bool Dedicated => Host == Facility.Host;
    internal static InstitutionDesign? Resolve(Nation owner, Building? site, Color banner)
    {
        var s=owner.Seat;
        if (s.Project is not { Ready:true } p || site is not { Complete:true, Health:>0 } ||
            site.Id!=p.Host || site.Nation!=owner.Id || !SeatFacilities.All.TryGetValue(p.Number,out var plan) ||
            (p.Dedicated ? site.Kind!=plan.Host : site.Kind!=B.TownHall))return null;
        var use=p.Number!=s.Number ? InstitutionUse.Historic :
            !p.Active || site.Improvement!=null || site.Design?.Paused==true ? InstitutionUse.Closed :
            p.PublicAccess ? InstitutionUse.Gallery : InstitutionUse.Specialist;
        return new(plan,site.Kind,site.Design?.Installed??0,site.Architecture??owner.Profile!.Architecture,banner,use);
    }

    // Each host has a surveyed bay. Leave the entrance, flagstaff, slipway,
    // mill blades, livestock path and factory smokestack in their original places.
    internal readonly record struct Bay(float X,float Z,float Width,float Cornice,float Yaw=0);
    internal Bay Anchor => Host switch
    {
        B.TownHall when Era is >=1 and <=3 => new(-2.44f,1.21f,2.03f,3.0f),
        B.TownHall when Era is 4 or 6 => new(-1.7f,2.78f,1.68f,5.4f),
        B.TownHall when Era>=9 => new(-2.68f,2.04f,2.18f,(Era-6)*1.1f+.92f),
        B.TownHall => new(-2.66f,2.28f,2.29f,4.95f),
        B.Marketplace => new(1.50f,.98f,1.80f,3.20f),
        B.Dock => new(-1.32f,1.13f,1.62f,3.20f),
        B.Shipyard => new(-1.86f,1.29f,2.02f,3.92f),
        B.Barracks => new(-1.63f,1.21f,1.76f,3.68f),
        B.MeetingHouse => new(-1.48f,1.33f,1.68f,3.76f),
        B.CivicOffice => new(-1.58f,1.24f,1.74f,3.87f),
        B.School => new(-1.62f,1.22f,1.80f,3.76f),
        B.University => new(-2.27f,1.63f,2.14f,4.43f),
        B.ResearchInstitute => new(-2.74f,2.00f,2.39f,5.27f),
        B.Watchtower => new(-.94f,.70f,1.12f,3.35f),
        B.Pasture or B.Farm => new(-2.13f,1.42f,1.75f,2.22f),
        B.Windmill => new(-1.62f,-.39f,1.64f,3.31f,-Mathf.Pi/2),
        B.Quarry => new(-1.57f,.98f,1.65f,2.32f),
        B.IronMine => new(-1.66f,1.01f,1.51f,2.50f),
        B.LumberCamp => new(1.14f,.70f,1.58f,2.49f),
        B.PowerStation or B.Foundry => new(-1.87f,1.31f,1.93f,4.06f),
        B.FreightStation => new(-2.19f,1.42f,2.12f,3.78f),
        B.Toolworks or B.TextileMill => new(-1.56f,1.19f,1.73f,3.45f),
        _ => throw new InvalidOperationException("No architectural bay for "+Host)
    };

    // Shared rooms retain the vocation of their intended dedicated host.
    // Examples such as a royal dock, field hospital and observatory take
    // precedence over the more general architectural language of a family.
    internal InstitutionRoof Roof => Facility.Number switch
    {
        1 or 9 or 16 or 24 or 36 => InstitutionRoof.Palace,
        12 or 194 => InstitutionRoof.Beacon,
        13 or 21 => InstitutionRoof.Sanctuary,
        17 or 23 or 27 or 45 or 123 => InstitutionRoof.College,
        20 or 121 or 124 => InstitutionRoof.Keep,
        28 or 35 or 44 or 60 or 65 => InstitutionRoof.Forum,
        57 or 58 or 68 or 79 => InstitutionRoof.Armoury,
        66 or 74 => InstitutionRoof.Exchange,
        31 or 76 or 683 => InstitutionRoof.Mint,
        357 => InstitutionRoof.Pitch,
        363 or 681 => InstitutionRoof.Climbing,
        381 => InstitutionRoof.Tournament,
        441 => InstitutionRoof.Kitchen,
        518 => InstitutionRoof.Tribunal,
        736 => InstitutionRoof.City,
        _ when Facility.Host==B.Watchtower => InstitutionRoof.Watch,
        _ when Facility.Host==B.Barracks => InstitutionRoof.Armoury,
        _ when Facility.Host is B.Shipyard or B.Dock => InstitutionRoof.Beacon,
        _ when Facility.Host is B.Pasture or B.Farm or B.Windmill => InstitutionRoof.Silo,
        _ when Facility.Host is B.Foundry or B.Toolworks or B.TextileMill or B.PowerStation => InstitutionRoof.Foundry,
        _ when Facility.Host==B.FreightStation => InstitutionRoof.Dispatch,
        <=25 => InstitutionRoof.Palace,
        <=55 => InstitutionRoof.Forum,
        <=80 => InstitutionRoof.Registry,
        <=100 => InstitutionRoof.Kiln,
        <=120 => InstitutionRoof.Lodge,
        <=135 => InstitutionRoof.Keep,
        <=165 => InstitutionRoof.Sanctuary,
        <=190 => InstitutionRoof.Armoury,
        <=225 => InstitutionRoof.Exchange,
        <=240 => InstitutionRoof.Mint,
        <=265 => InstitutionRoof.Observatory,
        <=280 => InstitutionRoof.College,
        <=290 => InstitutionRoof.Hospice,
        <=310 => InstitutionRoof.Silo,
        <=330 => InstitutionRoof.Foundry,
        <=350 => InstitutionRoof.Dispatch,
        <=380 => InstitutionRoof.Arena,
        <=400 => InstitutionRoof.Tournament,
        <=425 => InstitutionRoof.Theatre,
        <=440 => InstitutionRoof.Broadcast,
        <=465 => InstitutionRoof.Kitchen,
        <=485 => InstitutionRoof.Grotto,
        <=500 => InstitutionRoof.Watch,
        <=515 => InstitutionRoof.Caravan,
        <=535 => InstitutionRoof.Beacon,
        <=550 => InstitutionRoof.Conservatory,
        <=565 => InstitutionRoof.Standard,
        <=580 => InstitutionRoof.Sun,
        <=595 => InstitutionRoof.Prison,
        <=625 => InstitutionRoof.Crystal,
        <=655 => InstitutionRoof.Planetarium,
        <=695 => InstitutionRoof.Portrait,
        <=715 => InstitutionRoof.Network,
        <=735 => InstitutionRoof.Guild,
        _ => InstitutionRoof.Dice
    };

    internal string Period => Era switch
    {
        0=>"Traditional", <=3=>"Timber and clay", <=8=>"Dressed stone",
        <=10=>"Brick and iron", <=13=>"Steel and glass", _=>"Faceted glass"
    };
}
