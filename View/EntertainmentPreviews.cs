namespace Sovereign.View;
internal sealed partial class NationDesigner
{
    private static string? EntertainmentPreview(int number)=>number switch
    {
        413=>"Choose a settlement and redesign its façades with local stone and timber. Protected buildings retain their style.",
        414=>"Commission a public sculpture of a real leader or historical event and record its unveiling.",
        415=>"Appoint an ensemble, choose an original programme and balance rehearsals before concert day.",
        416=>"Turn national headlines into topical comedy. Balance pointed satire with audience confidence.",
        417=>"Rotate local festivals between willing host districts and meet attendance commitments.",
        418=>"Scout individual performers, compare aptitudes and coach them for a production.",
        419=>"Fund repairs to historic buildings and protect the surviving design after review.",
        420=>"Collect volunteer signatures and let local residents choose a mural design.",
        421=>"Verify a national industry’s advertised production before receiving a trade benefit.",
        422=>"Send a willing puppeteer to teach an outlying community. Count only residents reached at arrival.",
        423=>"Weave real national events into three fictional chapters written by different citizens.",
        424=>"Build attractions with local materials, maintain them and admit waiting visitors at a chosen fare.",
        425=>"Negotiate a research pact and translate an original work for a willing international partner.",
        _=>null
    };
}
