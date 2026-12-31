namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? SecretPreview(int number)=>number switch
    {
        486=>"Allocate private pledges to rival factions, then reveal their programme.",
        487=>"Read a generated sequence of fictional fragments and trace their marks.",
        488=>"Choose a public mask, draw a private successor and seal the next succession.",
        489=>"Survey real historical sites visible to your nation and recover concealed works.",
        490=>"Recruit witnesses and ratify a construction pledge before the ceremony.",
        491=>"Explore increasingly distant compass points and chart the actual terrain.",
        492=>"Commit to public and private priorities. Conflicting promises erode mutual trust.",
        493=>"Ask a named writer to defend practical industry or theoretical study.",
        494=>"Train specialists privately and prepare them for an examination with a concealed threshold.",
        495=>"Research earlier Ages or the founding generation and restore a working custom.",
        496=>"Compare conflicting accounts with the dates of actual events.",
        497=>"Elect a custodian before opening significant national records to readers.",
        498=>"Rotate masked offices and reveal each officeholder after their term.",
        499=>"Locate living members through the historical register and wait for their replies.",
        500=>"Follow a generated fictional trail. Publish its ending or keep it for future study.",
        _=>null
    };
}
