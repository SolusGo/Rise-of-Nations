namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? DefencePreview(int number)=>number switch
    {
        179=>"Enter company commanders in exercises. A repeat winner can lead the federation through officer succession.",
        180=>"Fund staffed horse pastures. Replace lost mounts from spare adult stock and maintain mounted tradition.",
        181=>"Prepare range tables, drill real gun crews and coordinate two deployed batteries.",
        182=>"Agree a regional plan with a defensive ally. Keep your home district staffed with supplied troops.",
        183=>"Contract new wood or steel production and deliver local stock to train recruits near the capital.",
        184=>"Pay a career soldier, advance their rank and fund a pension while protecting treasury reserves.",
        185=>"Charter civilian relief networks. Support loyalty during occupation and give volunteers respite.",
        186=>"Choose a crewed flagship and assign political responsibility to its captain. Active command earns a succession claim.",
        187=>"Assign siege or shortage triggers to three theatres and replenish their common supply reserve.",
        188=>"Confer the capital sash on an experienced soldier. Keep the watch supplied and near the seat of power.",
        189=>"Maintain a peacekeeping watch with an allied host. The mandate depends on continued consent and military access.",
        190=>"Prepare fallback layers with local timber. Under siege, dispatch willing households using safe domestic routes.",
        _=>null
    };
}
