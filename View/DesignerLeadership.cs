using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    internal void ConfigureOffice()
    {
        var dialog = Desk("LeadershipSetup", "National identity and founding office", "Apply leadership", out var body);
        var rule = _catalog.Governments[Draft.Government];
        var columns = Ui.Row(body, 14);
        columns.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        var left = NationText.Section(columns, 415);
        var right = NationText.Section(columns, 490);
        Ui.Text(left, "The founding charter", 23, Ui.Gold, true);
        NationText.Paragraph(left, rule.Name + " · " + rule.Category, 15, Ui.Paper);
        LineEdit Field(string label, string name, string? value, string hint, int limit)
        {
            Ui.Text(left, label, 13, Ui.Gold);
            var field = Entry(left, limit, hint);
            field.Name = name;
            field.Text = value ?? "";
            field.ClearButtonEnabled = true;
            return field;
        }
        var adjective = Field("National adjective", "NationalAdjective", Draft.Adjective, "Optional", 32);
        var founder = Field("Initial leader", "FounderName", Draft.FounderName, "Keep the founding citizen’s name", 40);
        var title = Field("Leadership title", "OfficeTitle", Draft.LeaderTitle, rule.LeaderTitle, 40);
        var modes = Enum.GetValues<SuccessionMode>();
        Ui.Text(left, "Succession", 13, Ui.Gold);
        var succession = Filter(left, $"Default · {rule.Succession}", modes.Select(Spaced), 150);
        succession.Name = "SuccessionMode";
        succession.Select(Draft.Succession is { } existing ? Array.IndexOf(modes, existing) + 1 : 0);
        var description = NationText.Paragraph(left, "", 14);
        void DescribeMode() => description.Text = Simulation.SuccessionSummary(rule.For(Draft with
            { Succession = succession.Selected == 0 ? null : modes[succession.Selected - 1] }));
        succession.ItemSelected += _ => DescribeMode();
        DescribeMode();
        Ui.Text(left, "National AI priorities", 13, Ui.Gold);
        var priorities = Enum.GetValues<AiFocus>();
        var focus = Filter(left, $"Government default · {rule.Focus}", priorities.Select(p => p.ToString()), 140);
        focus.Select(Draft.Focus is { } strategy ? Array.IndexOf(priorities, strategy) + 1 : 0);
        Ui.Text(left, "Presentation", 13, Ui.Gold);
        var era = Picker(left, ["Historical · lead with the starting Age", "Anachronistic · lead with government identity"]);
        era.Select(Draft.Anachronistic == true ? 1 : 0);
        Ui.Text(right, "Leader personality", 23, Ui.Gold, true);
        NationText.Paragraph(right, "Choose a political priority to filter personalities. The first officeholder keeps their place in the population and follows the selected succession rules.", 14);
        var portfolios = Enum.GetValues<Portfolio>();
        var priority = Filter(right, "All political priorities", portfolios.Select(SeatPersonalities.Label), 190);
        priority.Name = "PoliticalPriority";
        var search = Entry(right, 90, "Find a personality, skill or appointment preference");
        search.ClearButtonEnabled = true;
        var picker = Picker(right, []);
        picker.Name = "PersonalityPicker";
        picker.GetPopup().MaxSize = new Vector2I(430, 375);
        var chosen = Draft.FounderPersonality;
        var summary = NationText.Paragraph(right, "", 16, Ui.Green);
        int? portrait = Draft.FounderPortrait;
        string? story = Draft.NationalStory;
        DeskButton(right,"Portrait and story").Pressed += () =>
        {
            var page=new ConfirmationDialog{Name="FoundingStory",Title="Founding portrait and national story",
                Exclusive=true,Theme=Ui.Theme(),OkButtonText="Keep choices",MinSize=new Vector2I(630,390)};
            dialog.AddChild(page);
            var panel=Ui.Column(page,10);
            panel.CustomMinimumSize=new Vector2(580,292);
            var row=Ui.Row(panel,16);
            var frame=Ui.Column(row);
            int? selected=portrait;
            Control? pic=null;
            var buttons=Ui.Column(row);
            var caption=Ui.Text(buttons,"",17,Ui.Gold);
            void Draw(int? index)
            {
                selected=index;
                pic?.QueueFree();
                pic=Game.OfficePortrait(frame,1,124,selected,Draft.Accent);
                caption.Text=index.HasValue?$"Portrait {index} of 256":"Automatic · sample citizen";
            }
            Draw(selected);
            var arrows=Ui.Row(buttons);
            DeskButton(arrows,"Previous").Pressed+=()=>Draw(((selected??1)+254)%256+1);
            DeskButton(arrows,"Next portrait").Pressed+=()=>Draw((selected??0)%256+1);
            DeskButton(buttons,"Use citizen portrait").Pressed+=()=>Draw(null);
            NationText.Paragraph(panel,"A chosen portrait wears the national accent colour. The first leader keeps it in the record of past terms.",14);
            Ui.Text(panel,"National story",15,Ui.Gold);
            var line=Entry(panel,180,"How was your nation founded?");
            line.Name="NationalStory";
            line.Text=story??"";
            page.Canceled+=page.QueueFree;
            page.Confirmed+=()=>{portrait=selected;story=Optional(line.Text);page.QueueFree();};
            page.PopupCentered();
        };
        var actions = Ui.Row(right);
        var clear = DeskButton(actions, "Use citizen personality");
        var random = DeskButton(actions, "Random match");
        clear.Pressed += () => { chosen = null; Rebuild(); };
        random.Pressed += () => Pick(Random.Shared.Next(1, picker.ItemCount));
        void Pick(int index)
        {
            picker.Select(index);
            chosen = index == 0 ? null : picker.GetItemText(index);
            UpdateSummary();
        }
        void UpdateSummary()
        {
            summary.Text = chosen is null ? "The elected or appointed citizen brings their own personality." :
                $"{chosen}\n{SeatPersonalities.ByName[chosen].Description}";
            clear.Disabled = chosen == null;
        }
        void Rebuild()
        {
            picker.Clear();
            picker.AddItem("Use citizen personality");
            int selected = 0;
            string query = search.Text.Trim();
            int filter = priority.Selected;
            foreach (var person in SeatPersonalities.All.OrderBy(p => p.Name))
            {
                if (filter > 0 && portfolios[filter - 1] != person.Priority ||
                    !(person.Name + " " + person.Description).Contains(query, StringComparison.OrdinalIgnoreCase)) continue;
                if (chosen == person.Name) selected = picker.ItemCount;
                picker.AddItem(person.Name);
            }
            picker.Select(chosen != null && selected == 0 ? -1 : selected);
            if (picker.Selected < 0) picker.Text = "Current choice outside filter";
            random.Disabled = picker.ItemCount < 2;
            UpdateSummary();
        }
        picker.ItemSelected += index => Pick((int)index);
        search.TextChanged += _ => Rebuild();
        priority.ItemSelected += _ => Rebuild();
        Rebuild();
        NationText.Paragraph(right, "These choices are saved with the nation preset. Set the starting Age under Progression. All governments remain available in either presentation.", 14);
        var political = PoliticalPreferences(body, columns, right, rule);
        dialog.Confirmed += () =>
        {
            Edit(Draft with
            {
                Adjective = Optional(adjective.Text), FounderName = Optional(founder.Text), LeaderTitle = Optional(title.Text),
                Succession = succession.Selected == 0 ? null : modes[succession.Selected - 1],
                Focus = focus.Selected == 0 ? null : priorities[focus.Selected - 1],
                FounderPortrait = portrait, NationalStory = story, FounderPersonality = chosen, Anachronistic = era.Selected == 1,
                Tendencies = PoliticalIdentity.Clean(political)
            });
            dialog.QueueFree();
        };
        dialog.PopupCentered();
        adjective.GrabFocus();

        static string? Optional(string value) => value.Trim() is { Length: > 0 } text ? text : null;
        static string Spaced(SuccessionMode mode) => string.Concat(mode.ToString().Select((ch, i) =>
            i > 0 && char.IsUpper(ch) ? " " + ch : ch.ToString()));
    }
}
