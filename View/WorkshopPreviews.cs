namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? WorkshopPreview(int number)=>number switch
    {
        321=>"Survey vacancies, then issue sickles, picks or framing squares before needs change.",
        322=>"Keep a kiln hot, replace broken jars and decide when to seal the granary.",
        323=>"Allocate scarce cloth between industrial belts and seasonal civilian demand.",
        324=>"Your growing cabinet consumes reams every four days. Late filings accumulate.",
        325=>"Choose a productive site to receive new equipment and maintain its bearings.",
        326=>"Hone test pieces before the gauge loses calibration. Failed blanks are scrapped.",
        327=>"Open the depot before demolishing structures. Salvage timber or strip tools for scrap.",
        328=>"Service an automatic line so a factory can run without staff. Normal inputs still apply.",
        329=>"Train a named artisan and manage a tiny collection with long production intervals.",
        330=>"Build a national aqueduct in four stages as new Ages open. Fixed eras allow all stages.",
        _=>null
    };
}
