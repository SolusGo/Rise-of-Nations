namespace Sovereign.Core;

// These are interpretations, not unlocks. Nothing here needs an active world
// or a writeable research tree. Browser and campaign read the same catalogue.
public static class InstitutionalHistory
{
    private sealed record Forms(string Local,string Charter,string National,string Modern,string Future)
    {
        internal string At(int age)=>age switch
        {
            <5=>Local,<8=>Charter,<11=>National,<14=>Modern,_=>Future
        };
    }

    // Indexed by the upper bound of each catalogue category. Family names
    // can be localised without breaking the chronology.
    private static readonly (int Last,Forms Forms)[] Families=
    [
        (25,new("Household retinue","Royal chancery","State court","Broadcast court","Court of many worlds")),
        (55,new("Open assembly","Petition chamber","Representative congress","National electorate","Distributed assembly")),
        (80,new("Chief’s guard","Household secretariat","Central directorate","Executive bureau","Remote directorate")),
        (100,new("Shared stores","Commons council","Workers’ congress","Planning commission","Network of cooperatives")),
        (120,new("Kin gathering","Clan moot","Lineage federation","Diaspora council","Kinship network")),
        (135,new("Pledged households","Manorial court","Estates general","Council of estates","Confederated domains")),
        (165,new("Keeper of rites","Temple chapter","Pilgrimage council","Interfaith congress","Synod of distant communities")),
        (190,new("Camp muster","Garrison council","Staff college","Joint command","Expeditionary command")),
        (225,new("Trading household","Chartered guild","Joint-stock company","Corporate board","Distributed enterprise")),
        (240,new("Keepers of stores","Exchange house","Merchant bank","Clearing house","Intersettlement exchange")),
        (265,new("Seasonal observers","School of natural philosophy","Learned society","Research institute","Interplanetary academy")),
        (280,new("Teaching circle","Scribal school","Public academy","University system","Open learning network")),
        (290,new("Household carers","Infirmary chapter","Civic hospital","Public health service","Distributed care service")),
        (310,new("Gathering families","Seasonal farming compact","Agricultural society","Growers’ federation","Habitat growers")),
        (330,new("Toolmakers’ camp","Artisans’ guild","Manufacturing concern","Industrial association","Orbital workshops")),
        (350,new("Trail guides","Caravan station","Transport company","Transit authority","Orbital route council")),
        (380,new("Village contests","Regional games","Athletic clubs","National league","Interplanetary league")),
        (400,new("Tabletop contests","Games guild","Tournament clubs","Competitive circuit","Immersive games league")),
        (425,new("Story circle","Festival troupe","Touring company","National arts council","Shared virtual stage")),
        (440,new("Oral messengers","Town criers","Gazette office","Broadcast newsroom","Independent relay network")),
        (465,new("Communal hearth","Pilgrims’ inn","Public dining rooms","Hospitality association","Habitat kitchens")),
        (485,new("Outcast camp","Unlicensed guild","Clandestine society","Underground association","Offworld enclave")),
        (500,new("Initiation circle","Sealed chapter","Private lodge","Discreet fellowship","Hidden conclave")),
        (515,new("Travelling households","Caravan council","Migratory federation","Mobile communities","Itinerant habitats")),
        (535,new("Shore camp","Harbour fellowship","Ocean fleet","Maritime authority","Ocean habitat council")),
        (550,new("Custodians of the grove","Forest commons","Conservation society","Watershed authority","Biosphere council")),
        (565,new("Dissenting households","Reform league","Revolutionary congress","Popular front","Autonomous communes")),
        (580,new("Mutual aid circle","Model village","Experimental community","Social planning forum","Habitat commons")),
        (595,new("Ration council","Restricted bailiwick","Central inspectorate","Control bureau","Enclosed district authority")),
        (625,new("Keepers of legends","Court of wonders","Society of antiquaries","Living folklore society","Imagined realm")),
        (655,new("Stargazers’ circle","School of cosmology","Futures society","Space research council","Stellar assembly")),
        (695,new("Trusted companions","Personal household","Patron’s circle","Public following","Dispersed fellowship")),
        (715,new("Campfire rumour circle","Correspondence club","Penny press readership","Online community","Virtual commons")),
        (735,new("Pastime circle","Craft fellowship","Enthusiasts’ club","Hobby association","Immersive club")),
        (765,new("Village custom","Festive order","Experimental society","Cultural experiment","Speculative community"))
    ];

    private static readonly string[] Practices=
    [
        "Open session",
        "Witnesses recite decisions around a shared hearth.",
        "Delegates gather after the harvest.",
        "Keepers record promises on clay or wax.",
        "Messengers carry decisions between settlements.",
        "Public readings announce the terms.",
        "Scribes circulate sealed copies.",
        "Patrons finance copies for a wider audience.",
        "Returning travellers compare distant customs.",
        "Printed notices reach workers at the beginning of a shift.",
        "Scheduled bulletins carry news beyond the main hall.",
        "Local branches exchange national reports.",
        "International forums compare the results.",
        "Members review a shared digital register.",
        "Advisers compare simulated outcomes before a meeting.",
        "Distant delegates allow for long transmission delays.",
        "Communities share an immersive meeting space."
    ];
    private static readonly string[] Circuit=
    [
        "Open circuit","Tribal competitive games","Seasonal games","Organised local competitions",
        "Professional competitors","Competition arenas","Regional leagues","Sponsored competitions",
        "International competitive tours","Professional organisations","Broadcast competitions",
        "National competitive leagues","Global entertainment competitions","Professional digital esports",
        "AI-assisted competition","Interplanetary competition","Civilisation-wide virtual competition"
    ];
    private static readonly string[] Matches=
    [
        "Choose a roster and practise between matches.",
        "Teams mark the playing field with stones and rehearse signals.",
        "Seasonal gatherings provide a fixture list between harvests.",
        "Local judges record each side’s victories.",
        "Supporters sustain competitors who train between contests.",
        "An arena crowd follows the team’s tactics in public.",
        "Rival towns send teams to a regional championship.",
        "Patrons back promising squads for a season.",
        "Travelling teams compare strategies at distant ports.",
        "Clubs coordinate coaches, reserves and salaried players.",
        "Commentators relay results to listeners beyond the arena.",
        "A national calendar gives teams time to study their rivals.",
        "International finals draw audiences across time zones.",
        "Digital teams practise on a shared ruleset.",
        "Coaches use simulated opponents to test a match plan.",
        "Venues schedule fixtures around travel between worlds.",
        "Remote competitors meet in a shared virtual arena."
    ];

    public static string Form(GovernmentRule rule,int age,bool historic)
    {
        if(age is <0 or >16)throw new ArgumentOutOfRangeException(nameof(age));
        if(!historic)return rule.Name;
        if(rule.CatalogueNumber==381)return Circuit[age];
        if(age==0)return rule.Name;
        foreach(var entry in Families)if(rule.CatalogueNumber<=entry.Last)return entry.Forms.At(age);
        throw new ArgumentOutOfRangeException(nameof(rule));
    }

    public static string Interpretation(GovernmentRule rule,int age,bool historic)
    {
        if(!historic)return rule.Mechanic;
        return rule.CatalogueNumber==381?Matches[age]:Practices[age];
    }

    public static Discovery? ResearchFor(SeatFacility site)=>
        AgeBook.Current.Unlocks.TryGetValue(site.Host,out var key)?AgeBook.Current.ById[key]:null;

    public static IEnumerable<Discovery> StudiesFor(Government id,GovernmentRule rule)
    {
        string family="group/"+rule.Group,identity="government/"+id;
        return AgeBook.Current.Technologies.Where(x=>x.Eligibility==family || x.Eligibility==identity)
            .OrderBy(x=>x.Age).ThenBy(x=>x.Name,StringComparer.Ordinal);
    }

    public static string Range(int age,AgesSettings? bounds)
    {
        if(bounds==null)return "Illustration";
        if(age<bounds.Start)return "Before start";
        return age>bounds.Ceiling?"Beyond ceiling":"";
    }

    public static string DesignPreview(int age)=>age switch
    {
        5=>"A host upgraded to design 5 gives one extra project strength.",
        10=>"A host upgraded to design 10 gives a second point of project strength.",
        _=>""
    };
}
