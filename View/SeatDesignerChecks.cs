using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    // Exercise the same lazy controls used by the browser without retaining
    // hundreds of cards in the scene tree or changing the founding draft.
    internal void VerifyCatalogueCards()
    {
        foreach(var (id,g) in _catalog.Governments)
        {
            var card=new VBoxContainer();
            try
            {
                DescribeGovernment(card,id);
                var toggle=card.GetNode<Button>("StrategyToggle");
                var details=card.GetNode<Control>("StrategyGuide");
                toggle.ButtonPressed=true;
                var labels=card.FindChildren("*","Label",true,false).OfType<Label>()
                    .Select(l=>l.Text).ToHashSet(StringComparer.Ordinal);
                if(!details.Visible || !labels.Contains("What to check") ||
                    !labels.Contains("In play   ·   "+DecisionPreview(g.CatalogueNumber)) ||
                    g.SignatureTraits.Any(t=>!labels.Contains($"{_catalog.Traits[t].Name} · {_traitText[t]}")))
                    throw new InvalidOperationException($"Incomplete preview for {g.CatalogueNumber} {g.Name}.");
                toggle.ButtonPressed=false;
                if(details.Visible)throw new InvalidOperationException($"Could not close guide for {g.Name}.");
            }
            finally { card.Free(); }
        }
        GD.Print($"Opened {_catalog.Governments.Count} government cards with guides and signature traits.");
    }
}

public sealed partial class Game
{
    private async Task VerifySeatDesigner()
    {
        var root = _overlay!;
        var tree = GetTree();
        static T Field<T>(Node node, string name) where T : Node =>
            node.FindChild(name, true, false) as T ?? throw new InvalidOperationException($"Designer control missing · {name}");
        static void Search(Node node, string name, string query)
        {
            var edit = Field<LineEdit>(node, name);
            edit.Text = query;
            edit.EmitSignal(LineEdit.SignalName.TextChanged, query);
        }
        static bool Labelled(Node node, string value) =>
            node.FindChildren("*", "Label", true, false).OfType<Label>().Any(text => text.Text.StartsWith(value, StringComparison.Ordinal));
        static void Check(bool ok, string issue)
        {
            if (!ok) throw new InvalidOperationException(issue);
        }
        async Task<ConfirmationDialog> Open(string button, string name)
        {
            Press(root, button);
            await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            var dialog = Field<ConfirmationDialog>(root, name);
            Check(dialog.Visible, $"Designer failed to open {name}.");
            return dialog;
        }
        async Task Apply(ConfirmationDialog dialog)
        {
            Check(!dialog.GetOkButton().Disabled, $"Designer unexpectedly blocked {dialog.Name}.");
            dialog.Hide();
            dialog.EmitSignal(ConfirmationDialog.SignalName.Confirmed);
            await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }
        static Control Contents(ConfirmationDialog dialog) =>
            dialog.GetChildren().OfType<VBoxContainer>().Single();

        var governments = await Open("Browse & compare", "GovernmentBrowser");
        var body = Contents(governments);
        Press(body, "Reset filters");
        Press(body, "›");
        Press(body, "‹");
        Search(governments, "CatalogueSearch", "xxno-government-matchesxx");
        Check(governments.GetOkButton().Disabled, "Empty catalogue allowed confirmation.");
        Search(governments, "CatalogueSearch", "");
        Search(governments,"CatalogueSearch","PASSING OVER A HIGHER BID");
        Press(body,"004   Patrician Oligarchy");
        Check(Field<Button>(governments,"StrategyToggle").ButtonPressed&&Labelled(body,"What it costs"),
            "Searching by a tender consequence did not open the play guide.");
        Search(governments,"CatalogueSearch","");
        var categories=Field<OptionButton>(governments,"CatalogueCategory");
        Check(categories.ItemCount==36,"Incomplete government category list.");
        for(int i=1;i<categories.ItemCount;i++)
        {
            ChooseOption(categories,i);
            Check(!governments.GetOkButton().Disabled,"No government in "+categories.GetItemText(i));
        }
        ChooseOption(categories,0);
        int previews=0;
        foreach(var rule in _rules.Nations.Governments.Values)
        {
            bool available=!string.IsNullOrWhiteSpace(NationDesigner.DecisionPreview(rule.CatalogueNumber));
            Check(available==Simulation.HasSeatMechanics(rule.CatalogueNumber),$"Opening preview mismatch on {rule.CatalogueNumber}.");
            if(available)previews++;
        }
        Check(previews==765,"Each government requires an opening preview.");
        _designer!.VerifyCatalogueCards();
        var filter = Field<OptionButton>(governments, "CatalogueScope");
        ChooseOption(filter, 0);
        foreach(var id in new[]{66,175,226,265,266,330,440,500,552,620,656,695,715,735,765})
        {
            var rule=_rules.Nations.Governments.Values.Single(r=>r.CatalogueNumber==id);
            Search(governments, "CatalogueSearch", rule.Name);
            Press(body, $"{id:000}   {rule.Name}");
            Check(Labelled(body, "In play   ·   " + NationDesigner.DecisionPreview(id)), $"Missing decision example for {rule.Name}.");
        }
        ChooseOption(filter, 4);
        Check(!governments.GetOkButton().Disabled, "Last new opening missing.");
        Search(governments, "CatalogueSearch", "Bouldering Gym");
        Check(governments.GetOkButton().Disabled,"Old opening appeared in the new group.");
        ChooseOption(filter, 6);
        Check(!governments.GetOkButton().Disabled, "Missing bouldering charter victory.");
        Search(governments,"CatalogueSearch","Feudal Empire");
        Press(body,"121   Feudal Empire");
        Check(Labelled(body,"Charter victory   ·   "+CharterRecord.Title(121)), "Missing feudal victory preview.");
        Search(governments,"CatalogueSearch","The Immortal");
        Check(governments.GetOkButton().Disabled,"Personal goal included as a charter victory.");
        Search(governments,"CatalogueSearch","Bouldering Gym");
        ChooseOption(filter, 5);
        Check(governments.GetOkButton().Disabled, "Non-character returned by personal goals.");
        Search(governments,"CatalogueSearch","The Immortal");
        Check(!governments.GetOkButton().Disabled, "Personal goals excluded the founder.");
        Press(body,"659   The Immortal");
        ChooseOption(filter, 0);
        GD.Print($"Verified {previews} decision previews, including Examination State, The Immortal and The Completely Normal Country.");
        Search(governments, "CatalogueSearch", "Pirate Republic");
        Press(body, "518   Pirate Republic");
        Press(body, "Compare");
        Search(governments, "CatalogueSearch", "Bouldering Gym");
        Press(body, "363   Bouldering Gym");
        Check(Labelled(body, "Pirate Republic") && Labelled(body, "Bouldering Gym"), "Government comparison omitted a charter.");
        Press(body, "Stop comparing");
        var scope = Field<OptionButton>(governments, "CatalogueScope");
        bool marked = body.FindChildren("*", "Button", true, false).OfType<Button>().Any(b => b.Text == "Unfavourite");
        if (!marked) Press(body, "Favourite");
        ChooseOption(scope, 1);
        Check(!governments.GetOkButton().Disabled, "Favourite disappeared from filtered results.");
        if (!marked)
        {
            Press(body, "Unfavourite");
            Check(governments.GetOkButton().Disabled, "Removed favourite remained in a filtered result.");
        }
        ChooseOption(scope, 0);
        await Apply(governments);
        Check(Field<OptionButton>(root, "GovernmentPicker").GetSelectedId() == (int)Government.BoulderingGym,
            "Browser selection did not reach the nation draft.");

        var traits = await Open("All traits", "TraitBrowser");
        body = Contents(traits);
        Press(body, "Recommended set");
        Check(Labelled(body, "4 / 4 selected"), "Recommended traits left a slot empty.");
        var unrestricted = Field<CheckButton>(traits, "UnrestrictedTraits");
        unrestricted.ButtonPressed = true;
        var roster=Field<VBoxContainer>(traits,"TraitResults");
        var nextTraits=Field<Button>(traits,"NextTraitPage");
        var seenTraits=new HashSet<NationTrait>();
        int pages=0;
        while(true)
        {
            Check(roster.GetChildCount()>0 && ++pages<=_rules.Nations.Traits.Count,"Empty or looping trait page.");
            foreach(var item in roster.GetChildren().OfType<Button>())
            {
                var label=item.Name.ToString();
                if(!label.StartsWith("Trait_",StringComparison.Ordinal) || !int.TryParse(label.AsSpan(6),out int value))
                    throw new InvalidOperationException("Missing trait identity.");
                var id=(NationTrait)value;
                Check(seenTraits.Add(id) && _rules.Nations.Traits[id].Name==item.Text &&
                    item.TooltipText.StartsWith($"#{value} ") && item.FocusMode!=Control.FocusModeEnum.None,
                    $"Duplicate, mislabelled or inaccessible trait #{value}.");
            }
            if(nextTraits.Disabled)break;
            nextTraits.EmitSignal(BaseButton.SignalName.Pressed);
            if(pages%10==0)await ToSignal(tree,SceneTree.SignalName.ProcessFrame);
        }
        Check(seenTraits.SetEquals(_rules.Nations.Traits.Keys),"Incomplete unrestricted trait results.");
        foreach(var id in seenTraits.OrderBy(t=>(int)t).Where((_,index)=>index%101==0).Append(seenTraits.MaxBy(t=>(int)t)))
        {
            Search(traits,"TraitSearch","#"+(int)id);
            Check(roster.GetChildCount()==1 && roster.GetChild<Button>(0).Text==_rules.Nations.Traits[id].Name,"Exact trait search returned the wrong result.");
        }
        GD.Print($"Verified {seenTraits.Count} trait buttons on {pages} pages and sampled exact ID searches.");
        Search(traits, "TraitSearch", "Dragon Hoard");
        Press(body, "Dragon Hoard");
        Check(Field<Button>(traits, "ToggleTrait").Disabled, "Designer allowed a fifth trait.");
        Press(body, "Clear four slots");
        Press(body, "Add trait");
        unrestricted.ButtonPressed = false;
        Check(unrestricted.ButtonPressed, "Restricting signatures stranded a foreign trait.");
        Press(body, "Remove trait");
        unrestricted.ButtonPressed = false;
        Press(body, "Recommended set");
        await Apply(traits);
        Check(Labelled(root, "National traits  ·  4/4"), "Trait selection did not reach the nation draft.");

        var office = await Open("Leadership", "LeadershipSetup");
        Field<LineEdit>(office, "OfficeTitle").Text = "First Warden";
        Field<LineEdit>(office, "FounderName").Text = "Rowan";
        Press(Contents(office), "Portrait and story");
        await ToSignal(tree,SceneTree.SignalName.ProcessFrame);
        var story=Field<ConfirmationDialog>(office,"FoundingStory");
        Press(Contents(story),"Next portrait");
        Field<LineEdit>(story,"NationalStory").Text="Built beside the river.";
        await Apply(story);
        Press(Contents(office), "Portrait and story");
        await ToSignal(tree,SceneTree.SignalName.ProcessFrame);
        story=Field<ConfirmationDialog>(office,"FoundingStory");
        Check(Field<LineEdit>(story,"NationalStory").Text=="Built beside the river." && Labelled(story,"Portrait "), "Lost founding story or portrait.");
        await Apply(story);
        Field<LineEdit>(office, "NationalAdjective").Text = "Highland";
        var personalities = Field<OptionButton>(office, "PersonalityPicker");
        Check(personalities.ItemCount == SeatPersonalities.All.Length + 1, "Missing founding personality.");
        ChooseOption(Field<OptionButton>(office, "PoliticalPriority"), 1);
        Check(personalities.ItemCount > 1 && personalities.ItemCount <= SeatPersonalities.All.Length &&
            SeatPersonalities.ByName[personalities.GetItemText(1)].Priority == Portfolio.Defence,
            "Personality filter showed the wrong priorities.");
        ChooseOption(personalities, 1);
        ChooseOption(Field<OptionButton>(office, "SuccessionMode"), 1);
        body = Contents(office);
        Press(body, "Advanced political identity");
        Press(body, "Clear preferences");
        foreach (var axis in Enum.GetValues<PoliticalAxis>())
            Check(Field<OptionButton>(office, "Tendency" + axis).Selected == 2, "A political preference was imposed.");
        ChooseOption(Field<OptionButton>(office, "TendencyCooperation"), 4);
        Press(body, "Back to leadership");
        await Apply(office);
        Check(Labelled(root, "First Warden"), "Custom leadership title was lost.");
        Check(Labelled(root, "International cooperation +2"), "Political identity did not reach the nation draft.");
        GD.Print("Verified government browsing, comparison, favourites, four trait slots and founding leadership.");
    }
}
