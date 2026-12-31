namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? AgrarianPreview(int number)=>number switch
    {
        291=>"Pair willing volunteers from a district. Reliable harvests earn loyalty.",
        292=>"Plant a long-lived orchard, train a successor and gather fruit each autumn.",
        293=>"Rotate granary keepers and grow actual stock above a pledged baseline.",
        294=>"Move stock between seasonal pastures while preserving a breeding pair.",
        295=>"Guarantee grain exports only when domestic stock covers the protected target.",
        296=>"Allocate shared water between households and paddies before the dry season.",
        297=>"Age a vintage using local produce, weather and regional farming expertise.",
        298=>"Choose acreage, maintain public access and secure worker consent before harvest.",
        299=>"Place apiaries near real farms, gather honey and protect colonies through winter.",
        300=>"Rotate farm equipment between growers and reserve time for maintenance.",
        _=>null
    };
}
