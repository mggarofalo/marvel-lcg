using Godot;
using Marvel.Client;
using Marvel.Protocol;

namespace Marvel.Godot;

/// <summary>Public search, selection and import without changing the open draft during discovery.</summary>
internal sealed class PublishedDeckBrowser : IDisposable
{
    private readonly Window window = new() { Name = "PublishedDeckSearch", Title = "Find published MarvelCDB decks", Size = new(1000, 800), Transient = true, Exclusive = true };
    private readonly VBoxContainer stack = new();
    private readonly Dictionary<string, OptionButton> filters = new(StringComparer.Ordinal);
    private readonly LineEdit author = new() { PlaceholderText = "Author name" };
    private readonly LineEdit name = new() { PlaceholderText = "Deck name contains…" };
    private readonly ItemList packs = new() { Name = "AllowedPacks", SelectMode = ItemList.SelectModeEnum.Multi, CustomMinimumSize = new(300, 120) };
    private readonly ItemList cards = new() { SelectMode = ItemList.SelectModeEnum.Multi, CustomMinimumSize = new(300, 120) };
    private readonly ItemList results = new() { Name = "PublishedDeckResults", SizeFlagsVertical = Control.SizeFlags.ExpandFill, CustomMinimumSize = new(0, 200) };
    private readonly Label status = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly Button previous = new() { Text = "Previous page", Disabled = true };
    private readonly Button next = new() { Text = "Next page", Disabled = true };
    private readonly MarvelCdbDeckSearch service = new();
    private readonly PublishedDeckSearchRequest request;
    private readonly Action<string> import;
    private readonly DeckCard[] catalog;
    private DeckCard[] visibleCards = [];
    private readonly HashSet<string> included = new(StringComparer.Ordinal);
    private KeyValuePair<string, string>[] submitted = [];
    private string[] packKeys = [];

    internal PublishedDeckBrowser(Window parent, DeckCatalog catalog, Action<string> import)
    {
        ModalWindowFocus.Bind(window);
        this.import = import;
        request = new((filters, page, token) => service.SearchAsync(filters, page, token));
        this.catalog = catalog.Cards.OrderBy(card => card.Title, StringComparer.Ordinal).ToArray();
        window.Theme = parent.Theme;
        parent.AddChild(window);
        var margin = new MarginContainer();
        window.AddChild(margin);
        margin.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        margin.AddChild(stack);
        AddFilters();
        stack.AddChild(results);
        stack.AddChild(status);
        var actions = new HBoxContainer();
        stack.AddChild(actions);
        var fetch = new Button { Text = "Import selected deck" };
        var close = new Button { Text = "Back to my deck" };
        foreach (var button in new[] { previous, next, fetch, close }) actions.AddChild(button);
        previous.Pressed += () => Search(request.Page - 1);
        next.Pressed += () => Search(request.Page + 1);
        fetch.Pressed += Import;
        close.Pressed += () => window.QueueFree();
        window.CloseRequested += () => window.QueueFree();
        window.TreeExiting += Dispose;
        DeckEditorLayout.ShowCentered(window, parent, new(1000, 800));
        Search(1);
    }

    private void AddFilters()
    {
        stack.AddChild(new Label { Text = "Published decks · online MarvelCDB search" });
        var row = new GridContainer { Columns = 2 };
        stack.AddChild(row);
        foreach (string key in new[] { "hero", "aspect", "tag", "sort" })
        {
            var select = new OptionButton { Name = "Search_" + key, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            select.AddItem("Loading " + key + "…");
            filters[key] = select;
            row.AddChild(select);
        }
        stack.AddChild(author);
        stack.AddChild(name);
        var choices = new HBoxContainer();
        stack.AddChild(choices);
        var packColumn = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        var cardColumn = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        choices.AddChild(packColumn);
        choices.AddChild(cardColumn);
        packColumn.AddChild(new Label { Text = "Allowed packs (Ctrl-click to select several)" });
        packColumn.AddChild(packs);
        var all = new Button { Text = "Allow all packs" };
        all.Pressed += () => { for (int index = 0; index < packs.ItemCount; index++) packs.Select(index, false); };
        packColumn.AddChild(all);
        cardColumn.AddChild(new Label { Text = "Must include cards (Ctrl-click to select several)" });
        var cardQuery = new LineEdit { PlaceholderText = "Find an included card by name…" };
        cardColumn.AddChild(cardQuery);
        cardColumn.AddChild(cards);
        cardQuery.TextChanged += FilterCards;
        cards.MultiSelected += (index, selected) =>
        {
            string face = visibleCards[(int)index].Face;
            if (selected) included.Add(face); else included.Remove(face);
        };
        FilterCards("");
        var clear = new Button { Text = "Clear included cards" };
        clear.Pressed += () => { included.Clear(); cards.DeselectAll(); };
        cardColumn.AddChild(clear);
        var search = new Button { Text = "Search published decks" };
        search.Pressed += () =>
        {
            switch (request.Press)
            {
                case PublishedDeckSearchPress.Wait: status.Text = "Wait for search options to load."; return;
                case PublishedDeckSearchPress.LoadOptions: Search(1); return;
            }
            if (packs.GetSelectedItems().Length == 0) { status.Text = "Select at least one allowed pack."; return; }
            submitted = Query().ToArray();
            Search(1);
        };
        stack.AddChild(search);
    }

    private void FilterCards(string query)
    {
        visibleCards = catalog.Where(card => card.Title.Contains(query, StringComparison.OrdinalIgnoreCase)).ToArray();
        cards.Clear();
        for (int index = 0; index < visibleCards.Length; index++)
        {
            var card = visibleCards[index];
            cards.AddItem($"{card.Title} · {card.Subtitle} · {card.SearchFields.GetValueOrDefault("en", "")}");
            if (included.Contains(card.Face)) cards.Select(index, false);
        }
    }
    private IEnumerable<KeyValuePair<string, string>> Query()
    {
        foreach (var (key, select) in filters)
            if (select.Selected >= 0 && request.OptionsLoaded) yield return new(key, select.GetItemMetadata(select.Selected).AsString());
        yield return new("author", author.Text);
        yield return new("name", name.Text);
        foreach (int index in packs.GetSelectedItems()) yield return new("packs[]", packKeys[index]);
        foreach (string face in included.Order(StringComparer.Ordinal)) yield return new("cards[]", face);
    }

    private async void Search(int requestedPage)
    {
        var running = request.RunAsync(submitted, requestedPage);
        RenderPaging();
        status.Text = "Searching MarvelCDB…";
        var outcome = await running;
        if (outcome == PublishedDeckSearchOutcome.Superseded) return;
        RenderPaging();
        if (outcome == PublishedDeckSearchOutcome.Failed) { status.Text = request.Failure!; return; }
        if (outcome == PublishedDeckSearchOutcome.OptionsLoaded) InitializeFilters(request.Current!);
        ShowResults(request.Current!);
    }

    private void RenderPaging()
    {
        previous.Disabled = !request.CanPrevious;
        next.Disabled = !request.CanNext;
    }

    private void ShowResults(PublishedDeckPage found)
    {
        results.Clear();
        foreach (var deck in found.Decks) results.AddItem($"{deck.Name} · {deck.Hero} · by {deck.Author}");
        if (results.ItemCount > 0) results.Select(0);
        status.Text = $"Page {request.Page} · {found.Decks.Count} published decks. Import creates a local draft; the game checks Core compatibility.";
    }

    private void InitializeFilters(PublishedDeckPage found)
    {
        foreach (var (key, select) in filters)
        {
            select.Clear();
            foreach (var (value, label) in found.Filters[key])
            {
                select.AddItem(label);
                select.SetItemMetadata(select.ItemCount - 1, value);
            }
        }
        packKeys = found.Packs.Keys.ToArray();
        foreach (string label in found.Packs.Values) packs.AddItem(label);
        for (int index = 0; index < packs.ItemCount; index++) packs.Select(index, false);
    }

    private void Import()
    {
        if (request.Current is not { } shown || results.GetSelectedItems() is not { Length: > 0 } selected) return;
        string url = shown.Decks[selected[0]].Url;
        window.QueueFree();
        import(url);
    }

    public void Dispose()
    {
        request.Dispose();
        service.Dispose();
    }
}
