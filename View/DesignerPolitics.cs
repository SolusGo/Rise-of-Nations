using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private int[] PoliticalPreferences(Node body, Control office, Node settings, GovernmentRule rule)
    {
        var values = Draft.Tendencies == null ? new int[PoliticalIdentity.Count] : (int[])Draft.Tendencies.Clone();
        var page = Ui.Column(body, 10);
        page.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        page.Visible = false;
        var open = DeskButton(settings, "Advanced political identity", () =>
        {
            office.Hide();
            page.Show();
        });
        var summary = NationText.Paragraph(settings, "", 13, Ui.Gold);
        var heading = Ui.Row(page);
        Ui.Text(heading, "Political identity", 22, Ui.Gold, true);
        Ui.Space(heading);
        DeskButton(heading, "Back to leadership", () =>
        {
            page.Hide();
            office.Show();
            open.GrabFocus();
        });
        NationText.Paragraph(page, "Leave any dimension open. A strong preference carries twice the weight of a mild one. " +
            "Preferences can influence cabinet appointments and loyalty, election priorities, council votes and treaty negotiations. " +
            "They preserve the government’s own rules and do not override urgent needs.", 14);
        var columns = Ui.Row(page, 12);
        var left = NationText.Section(columns, 486);
        var right = NationText.Section(columns, 486);
        var actions = Ui.Row(page);
        var status = Ui.Text(actions, "", 14, Ui.Gold);
        var controls = new OptionButton[PoliticalIdentity.Count];
        foreach (var axis in Enum.GetValues<PoliticalAxis>())
        {
            int index = (int)axis;
            var row = Ui.Row(index < PoliticalIdentity.Count / 2 ? left : right);
            var name = Ui.Text(row, PoliticalIdentity.Label(axis), 14, Ui.Paper);
            name.CustomMinimumSize = new Vector2(204, 0);
            var (low, high) = axis switch
            {
                PoliticalAxis.Centralisation => ("Local authority", "Central authority"),
                PoliticalAxis.Autonomy => ("Collective duties", "Personal choice"),
                PoliticalAxis.Ownership => ("Private ownership", "Public ownership"),
                PoliticalAxis.Religion => ("Secular life", "Religious life"),
                PoliticalAxis.Militarisation => ("Civilian capacity", "Military capacity"),
                PoliticalAxis.Environment => ("Development", "Conservation"),
                PoliticalAxis.Science => ("Established practice", "Research"),
                PoliticalAxis.Tradition => ("Reform", "Continuity"),
                PoliticalAxis.Expansion => ("Consolidation", "Expansion"),
                PoliticalAxis.Cooperation => ("Self-reliance", "Cooperation"),
                PoliticalAxis.Equality => ("Hierarchy", "Equality"),
                PoliticalAxis.Participation => ("Delegation", "Participation"),
                PoliticalAxis.Openness => ("Local customs", "Exchange"),
                _ => ("Simple procedures", "Formal oversight")
            };
            var picker = Picker(row, [$"−2  {low}", $"−1  {low}", "No preference", $"+1  {high}", $"+2  {high}"]);
            picker.Name = "Tendency" + axis;
            picker.TooltipText = $"{PoliticalIdentity.Label(axis)} · {low} / {high}";
            picker.ItemSelected += choice => { values[index] = (int)choice - 2; UpdateSummary(); };
            controls[index] = picker;
        }
        DeskButton(actions, "Suggest from government", () =>
        {
            Array.Clear(values);
            void Suggest(PoliticalAxis axis, int level = 1) => values[(int)axis] = level;
            switch (rule.Group)
            {
                case GovernmentGroup.Faith: Suggest(PoliticalAxis.Religion); break;
                case GovernmentGroup.Military: Suggest(PoliticalAxis.Militarisation); break;
                case GovernmentGroup.Frontier: Suggest(PoliticalAxis.Expansion); break;
                case GovernmentGroup.Traditional: Suggest(PoliticalAxis.Tradition); break;
                case GovernmentGroup.Civic: Suggest(PoliticalAxis.Participation); break;
                case GovernmentGroup.Science: Suggest(PoliticalAxis.Science); break;
                case GovernmentGroup.Business: Suggest(PoliticalAxis.Ownership, -1); break;
                case GovernmentGroup.Arts: Suggest(PoliticalAxis.Openness); break;
                case GovernmentGroup.Food: Suggest(PoliticalAxis.Environment); break;
                case GovernmentGroup.Outlaws: Suggest(PoliticalAxis.Autonomy); break;
                case GovernmentGroup.Industry: Suggest(PoliticalAxis.Administration); break;
                default: Suggest(PoliticalAxis.Cooperation); break;
            }
            SelectAll();
        });
        DeskButton(actions, "Clear preferences", () => { Array.Clear(values); SelectAll(); });
        actions.MoveChild(status, -1);
        void UpdateSummary()
        {
            int count = values.Count(v => v != 0);
            summary.Text = status.Text = count == 0 ? "No political preferences" : $"{count} of {PoliticalIdentity.Count} political preferences set";
        }
        void SelectAll()
        {
            for (int i = 0; i < values.Length; i++) controls[i].Select(values[i] + 2);
            UpdateSummary();
        }
        SelectAll();
        return values;
    }
}
