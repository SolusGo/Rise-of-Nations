using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void ShowHouseholds(int nation, Action back, string query = "", int category = 0, int page = 0)
    {
        int viewer = Sim.ObservationNation;
        if ((uint)nation >= Sim.State.Nations.Count || viewer >= 0 && nation != viewer) return;
        var books = Sim.InspectHouseholds(viewer, nation).OrderByDescending(b => b.ShortMeals)
            .ThenByDescending(b => b.Unpaid).ThenBy(b => b.Savings).ThenBy(b => b.Members[0].Id).ToArray();
        var body = CampaignPanel("Household accounts", 430, 263);
        var identity = Ui.Row(body, 9);
        NationFlags.Add(identity, new Vector2(46, 29), _view.Nations.Flag(nation));
        if (viewer < 0)
        {
            var selector = new OptionButton { FitToLongestItem = false, CustomMinimumSize = new Vector2(185, 0) };
            foreach (var state in Sim.State.Nations) selector.AddItem(state.Name, state.Id);
            selector.Select(selector.GetItemIndex(nation));
            selector.ItemSelected += _ => ShowHouseholds(selector.GetSelectedId(), back);
            identity.AddChild(selector);
        }
        else Ui.Text(identity, Sim.State.Nations[nation].Name, 17, Ui.Gold, true);
        Ui.Space(identity);
        Ui.Text(identity, $"{books.Length:N0} households   ·   {Sim.Date}   ·   Gold", 14, Ui.Muted);
        bool current = Sim.State.Nations[nation].Money.BudgetDay == Sim.Day;
        var savings = books.Select(b => b.Savings).Order().ToArray();
        int middle = savings.Length / 2;
        float median = savings.Length == 0 ? 0 : (savings[middle] + savings[(savings.Length - 1) / 2]) / 2;
        int unemployed = books.Sum(h => h.Members.Count(p => Sim.Occupation(p) == "Unemployed"));
        NationText.Paragraph(body, $"Savings   {savings.Sum():N2} total   ·   {median:N2} median   ·   " +
            $"{savings.Count(v => v <= .001f)} households without savings   ·   {unemployed} unemployed", 15, Ui.Paper);
        NationText.Paragraph(body, current
            ? $"Last daily review   ·   {books.Sum(h => h.TakeHome):N2} take-home pay   ·   {books.Sum(h => h.Purchases):N2} spent   ·   " +
              $"{books.Sum(h => h.Unpaid):N2} unpaid   ·   {books.Sum(h => h.ShortMeals)} short meals"
            : "Wages, purchases and missed meals will appear at the next daily review.", 14, Ui.Gold);

        var controls = Ui.Row(body, 8);
        var search = new LineEdit { PlaceholderText = "Find a resident by name or #ID", Text = query,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        controls.AddChild(search);
        var filter = new OptionButton();
        foreach (string text in new[] { "All households", "Short meals", "Unpaid wages", "No savings", "Spending exceeds pay" })
            filter.AddItem(text);
        if (Sim.HasLocalInventories) filter.AddItem("Clothing due");
        filter.Select(category);
        controls.AddChild(filter);
        var rows = AdministrationRows(body);
        var footer = Ui.Row(body, 8);
        var previous = new Button { Text = "Previous" };
        var next = new Button { Text = "Next" };
        footer.AddChild(previous);
        footer.AddChild(next);
        var count = Ui.Text(footer, "", 14, Ui.Muted);
        Ui.Space(footer);
        MenuButton(footer, "Supply", () =>
        {
            string typed = search.Text;
            int selected = filter.Selected;
            ShowSupplyTrace(nation, Sovereign.Core.Resource.Food,
                () => ShowHouseholds(nation, back, typed, selected, page));
        });
        MenuButton(footer, "Back", back, true);
        previous.Pressed += () => { page--; Refresh(); };
        next.Pressed += () => { page++; Refresh(); };
        search.TextChanged += _ => { page = 0; Refresh(); };
        filter.ItemSelected += _ => { page = 0; Refresh(); };
        Refresh();

        void Refresh()
        {
            const int size = 8;
            Ui.Clear(rows);
            ((ScrollContainer)rows.GetParent()).ScrollVertical = 0;
            string term = search.Text.Trim();
            bool idSearch = int.TryParse(term.TrimStart('#'), out int member);
            var matches = books.Where(book => filter.Selected switch
            {
                1 => book.ShortMeals > 0,
                2 => book.Unpaid > .0001f,
                3 => book.Savings <= .001f,
                4 => book.Purchases + book.Contribution > book.TakeHome + .0001f,
                5 => book.ClothingDue > 0,
                _ => true
            }).Where(book => term.Length == 0 || book.Members.Any(c => idSearch ? c.Id == member :
                c.PersonalName.Contains(term, StringComparison.OrdinalIgnoreCase))).ToArray();
            page = Math.Clamp(page, 0, Math.Max(0, (matches.Length - 1) / size));
            previous.Disabled = page == 0;
            next.Disabled = (page + 1) * size >= matches.Length;
            count.Text = matches.Length == 0 ? "No matches" : $"{page * size + 1}–{Math.Min(matches.Length, (page + 1) * size)} of {matches.Length}";
            if (matches.Length == 0) Ui.Text(rows, "No households match this search.", 15, Ui.Muted);
            foreach (var book in matches.Skip(page * size).Take(size))
            {
                var line = Ui.Row(rows, 10);
                var info = Ui.Column(line, 2);
                info.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                var names = string.Join(", ", book.Members.Take(2).Select(p => p.PersonalName));
                if (book.Members.Length > 2) names += $" +{book.Members.Length - 2}";
                NationText.Paragraph(info, $"{names}   ·   {book.Savings:N2} saved", 16, Ui.Paper);
                var text = new List<string>();
                if (current)
                {
                    text.Add($"{book.TakeHome:N2} take-home");
                    text.Add($"{book.Purchases:N2} spent");
                    if(book.Contribution>0)text.Add($"{book.Contribution:N2} donated");
                    if (book.ShortMeals > 0) text.Add($"Short meals {book.ShortMeals}");
                    if (book.Unpaid > .0001f) text.Add($"{book.Unpaid:N2} unpaid");
                }
                if (book.ClothingDue > 0) text.Add($"Clothing due for {book.ClothingDue}");
                if (text.Count > 0) NationText.Paragraph(info, string.Join("    ·    ", text), 14,
                    book.ShortMeals > 0 || book.Unpaid > .0001f ? Ui.Red : Ui.Muted);
                MenuButton(line, "Details", () =>
                {
                    string typed = search.Text;
                    int selected = filter.Selected;
                    ShowHousehold(book, current, () => ShowHouseholds(nation, back, typed, selected, page));
                });
            }
        }
    }

    private void ShowHousehold(HouseholdReport book, bool current, Action back)
    {
        var body = CampaignPanel("Household budget", 365, 228);
        var details = AdministrationRows(body);
        Ui.Text(details, $"{book.Savings:N2} gold saved   ·   {Sim.Date}", 18, Ui.Gold, true);
        var first = book.Members[0];
        int homes = book.Members.Select(c => c.Home).Where(id => id > 0).Distinct().Count();
        string account = first.Household == 0 ? "Individual account" : $"Household #{first.Household}";
        NationText.Paragraph(details, $"{account}   ·   {book.Members.Length} residents   ·   {homes} occupied homes", 14, Ui.Muted);
        NationText.Paragraph(details, $"Large families and parents with dependants can form separate households after {Simulation.HouseholdDays} days in another house and a visit home. Children stay on their parent's account.", 14);
        if (current)
        {
            string bonus = book.Commission > 0 ? $"   +   Commission {book.Commission:N2}" : "";
            NationText.Paragraph(details, $"Gross wages {book.Gross:N2}   −   Tax {book.Tax:N2}{bonus}   =   Take-home pay {book.TakeHome:N2}", 16, Ui.Paper);
            if (book.Unpaid > .0001f) NationText.Paragraph(details, $"Unpaid wages {book.Unpaid:N2}. Check the national treasury.", 15, Ui.Red);
            NationText.Paragraph(details, $"Grain {book.Grain:N2}   ·   Clothing {book.Clothes:N2}   ·   Furnishings {book.Furnishings:N2}", 15);
            if(book.Contribution>0)NationText.Paragraph(details,$"Voluntary payday gifts   {book.Contribution:N2} gold",15);
            float balance = book.TakeHome - book.Purchases - book.Contribution;
            Ui.Text(details, $"Pay after purchases and gifts   {balance:N2} gold", 16, balance < 0 ? Ui.Red : Ui.Green);
            NationText.Paragraph(details, "Totals cover current members at the last daily review. Free meals, transfers and inheritances are excluded from pay and purchases.", 13);
            if (book.ShortMeals > 0) NationText.Paragraph(details, $"{book.ShortMeals} short meals. Check local food stocks and supply routes.", 14, Ui.Red);
        }
        else NationText.Paragraph(details, "Receipts will appear at the next daily review.");
        if (book.ClothingDue > 0) NationText.Paragraph(details, $"Clothing due for {book.ClothingDue}. Check savings, market staffing and textile deliveries.", 14);
        Ui.Text(details, "Residents", 16, Ui.Gold, true);
        foreach (var person in book.Members)
        {
            var row = Ui.Row(details, 8);
            string gift=current && person.LastBudget.Nation==person.Nation && person.LastBudget.Contribution>0
                ? $"   ·   Gave {person.LastBudget.Contribution:N2}" : "";
            NationText.Paragraph(row, $"{person.PersonalName}  #{person.Id}   ·   {Sim.Occupation(person)}   ·   {person.Wealth:N2} saved{gift}", 15, Ui.Paper)
                .SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            MenuButton(row, "Biography", () => ShowBiography(person.Id));
        }
        MenuButton(body, "All households", back, true);
    }
}
