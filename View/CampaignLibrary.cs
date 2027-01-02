using Godot;
using Sovereign.Core;
using System.Text.Json;

namespace Sovereign.View;

public sealed partial class Game
{
    private const string AutosaveSettingsPath = "user://autosave-settings.json";
    private CampaignSaves _campaignSaves = null!;
    private TestSaveWorkspace? _testSaves;
    private Guid _campaignId = Guid.NewGuid();
    private string? _campaignName;
    private byte[]? _pausedThumbnail;
    private AutosaveOptions _autosaves = new(true, 10, 5);
    private readonly Dictionary<Guid, CampaignSaves.CapturedSave> _pendingAutosaves = [];
    private Task<CampaignSaves.SaveResult>? _autosaveWrite;
    private SampleWindow? _captures, _thumbnailTimes, _snapshotTimes, _encodings, _verifications, _diskWrites;
    private double _lastSaveWriteMs;
    private double _lastSaveCaptureMs;
    private string _autosaveStatus = "Idle";
    private static void WarmCampaignCapture(Simulation sim)
    {
        if (sim.State.Citizens.Count < 512) return;
        // The snapshot compiler is shared, but the paths belong to this
        // particular world. Rehearse even on a new map with a large army
        // and on a second load in the same process. Only the copy advances.
        sim.WarmDailyJobs();
    }
    private sealed record AutosaveOptions(bool Enabled, int Days, int Slots);

    private void ReadCampaignLibrary(bool smoke)
    {
        CampaignSnapshot.Prepare();
        if (smoke) _testSaves = new TestSaveWorkspace(ProjectSettings.GlobalizePath("user://"));
        _campaignSaves = new CampaignSaves(_testSaves?.Folder ?? ProjectSettings.GlobalizePath("user://campaigns"),
            smoke ? null : ProjectSettings.GlobalizePath(SaveFile));
        string config = ProjectSettings.GlobalizePath(AutosaveSettingsPath);
        if (smoke || !File.Exists(config)) return;
        try
        {
            var settings = JsonSerializer.Deserialize<AutosaveOptions>(File.ReadAllText(config), Balance.Json);
            if (settings is not null)
                _autosaves = settings with { Days = Math.Clamp(settings.Days, 1, 100), Slots = Math.Clamp(settings.Slots, 1, 12) };
        }
        catch (Exception error) when (CampaignSaves.IsSaveError(error))
        {
            GD.PushWarning($"Autosave settings could not be read. {error.Message}");
        }
    }

    private string CampaignName => _campaignName ?? $"{Sim.State.Nations[0].Name} · {Sim.State.Seed}";

    private byte[]? SaveThumbnail()
    {
        if (DisplayServer.GetName() == "headless") return null;
        if (_overlay is not null) return _pausedThumbnail;
        using var image = GetViewport().GetTexture().GetImage();
        if (image.IsEmpty()) return null;
        // GetImage returns a private readback. Scale that down first to avoid
        // allocating and copying a second full-resolution image for the crop.
        Vector2I size = image.GetSize(), target = new(288, 180);
        double scale = Math.Max((double)target.X / size.X, (double)target.Y / size.Y);
        int width = (int)Math.Round(size.X * scale), height = (int)Math.Round(size.Y * scale);
        image.Resize(width, height, Image.Interpolation.Bilinear);
        if (image.GetSize() == target) return image.SaveJpgToBuffer(.73f);
        using var thumbnail = image.GetRegion(new Rect2I((image.GetSize() - target) / 2, target));
        return thumbnail.SaveJpgToBuffer(.73f);
    }

    private void QuickSave()
    {
        try
        {
            _campaignSaves.Write(Sim, _campaignId, CampaignName, SaveSlotKind.Quick, thumbnail: SaveThumbnail());
            if (_overlay is not null) ShowPause("Quicksave written.");
            else _hud?.Log("Quicksave written.");
        }
        catch (Exception error) when (CampaignSaves.IsSaveError(error))
        {
            if (_overlay is not null) ShowPause($"Save failed. {error.Message}");
            else _hud?.Log($"Save failed. {error.Message}");
        }
    }

    // Use a quiet frame just before dawn for the preview. In a large world
    // allow up to one ordinary tick of wall time (125 ms at 8 Hz), even at
    // 4×. Only the thumbnail moves. Capture the state on the exact day tick.
    private byte[]? _readyThumbnail;
    private long _readyThumbnailTick;
    private int NextTickDay => (int)((Sim.Tick + 1) / ((double)Sim.Rules.TickRate * Sim.Rules.SecondsPerDay)) + 1;

    private bool ThumbnailDue()
    {
        if (!_autosaves.Enabled || _readyThumbnail != null || Sim.TickInProgress || _fieldWork != null ||
            Speed is not (1 or 2 or 4) || _inputFrame || _overlay != null || !FreePointer || _dragCamera ||
            _accumulator >= Sim.Step * .8 || _refresh >= .16f) return false;
        int advance = Sim.State.Citizens.Count >= 1024 ? Speed : 1;
        return ThumbnailTarget(Sim.Tick, Sim.Rules.TickRate * (double)Sim.Rules.SecondsPerDay, advance,
            _autosaves.Days, _autosaves.Slots) != 0;
    }

    private static long ThumbnailTarget(long tick, double dayLength, int advance, int days, int slots)
    {
        int today = (int)(tick / dayLength) + 1;
        if ((int)((tick + advance) / dayLength) + 1 == today ||
            CampaignSaves.RotationIndex(today + 1, days, slots) < 0) return 0;
        for (int offset = 1; offset <= advance; offset++)
            if ((int)((tick + offset) / dayLength) + 1 > today) return tick + offset;
        return 0;
    }

    private void PrepareThumbnail()
    {
        if (!ThumbnailDue() || DisplayServer.GetName() == "headless") return;
        long start = System.Diagnostics.Stopwatch.GetTimestamp();
        try
        {
            _readyThumbnail = SaveThumbnail();
            _readyThumbnailTick = ThumbnailTarget(Sim.Tick, Sim.Rules.TickRate * (double)Sim.Rules.SecondsPerDay,
                Speed, _autosaves.Days, _autosaves.Slots);
            _thumbnailTimes?.Add(System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds);
        }
        catch (Exception error) when (CampaignSaves.IsSaveError(error))
        {
            // Fall back to the regular capture path at commitment.
            _readyThumbnail = null;
        }
    }

    private void Autosave()
    {
        byte[]? prepared = Sim.Tick == _readyThumbnailTick ? _readyThumbnail : null;
        _readyThumbnail = null;
        if (!_autosaves.Enabled) return;
        int index = CampaignSaves.RotationIndex(Sim.Day, _autosaves.Days, _autosaves.Slots);
        if (index < 0) return;
        try
        {
            long start = System.Diagnostics.Stopwatch.GetTimestamp();
            CampaignSaves.CapturedSave capture;
            if (prepared == null && Sim.State.Citizens.Count >= 1024 &&
                System.Environment.ProcessorCount >= 4 && DisplayServer.GetName() != "headless")
            {
                // At higher speeds there may be no quiet frame before dawn.
                // Copy the committed world while Godot reads back its image.
                // Only the owner touches the viewport. Even on a failed image
                // read, join the copy before another input or tick can run.
                var saves = _campaignSaves;
                var world = Sim;
                var campaign = _campaignId;
                var name = CampaignName;
                var copy = Task.Run(() =>
                {
                    var begin = System.Diagnostics.Stopwatch.GetTimestamp();
                    var data = saves.Capture(world, campaign, name, SaveSlotKind.Automatic, index, null);
                    return (data, ms: System.Diagnostics.Stopwatch.GetElapsedTime(begin).TotalMilliseconds);
                });
                byte[]? thumbnail;
                try
                {
                    thumbnail = SaveThumbnail();
                    _thumbnailTimes?.Add(System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds);
                }
                finally
                {
                    var result = copy.GetAwaiter().GetResult();
                    capture = result.data;
                    _snapshotTimes?.Add(result.ms);
                }
                capture = capture with { Slot = capture.Slot with { Thumbnail = thumbnail } };
            }
            else
            {
                var thumbnail = prepared ?? SaveThumbnail();
                long copied = System.Diagnostics.Stopwatch.GetTimestamp();
                capture = _campaignSaves.Capture(Sim, _campaignId, CampaignName, SaveSlotKind.Automatic, index, thumbnail);
                if (prepared == null) _thumbnailTimes?.Add(System.Diagnostics.Stopwatch.GetElapsedTime(start, copied).TotalMilliseconds);
                _snapshotTimes?.Add(System.Diagnostics.Stopwatch.GetElapsedTime(copied).TotalMilliseconds);
            }
            _lastSaveCaptureMs = System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            _captures?.Add(_lastSaveCaptureMs);
            QueueAutosave(capture);
            PumpAutosaves();
        }
        catch (Exception error) when (CampaignSaves.IsSaveError(error))
        {
            _hud?.Log($"Autosave failed. {error.Message}");
        }
    }

    private void QueueAutosave(CampaignSaves.CapturedSave capture)
    {
        _testSaves?.Track(capture.Slot);
        if (!_pendingAutosaves.TryGetValue(capture.Slot.Id, out var previous) || previous.Tick <= capture.Tick)
            _pendingAutosaves[capture.Slot.Id] = capture;
    }

    private void PumpAutosaves(bool drain = false)
    {
        do
        {
            if (_autosaveWrite is not null)
            {
                if (!drain && !_autosaveWrite.IsCompleted) return;
                try
                {
                    var completed = _autosaveWrite.GetAwaiter().GetResult();
                    _lastSaveWriteMs = completed.TotalMs;
                    _encodings?.Add(completed.EncodingMs);
                    _verifications?.Add(completed.VerificationMs);
                    _diskWrites?.Add(completed.DiskMs);
                    _autosaveStatus = $"Day {completed.Slot.Day} saved";
                }
                catch (Exception error) when (CampaignSaves.IsSaveError(error))
                {
                    _autosaveStatus = "Failed";
                    _hud?.Log($"Autosave failed. {error.Message}");
                }
                _autosaveWrite = null;
            }
            var next = _pendingAutosaves.Values.MinBy(capture => capture.Tick);
            if (next is null) return;
            _pendingAutosaves.Remove(next.Slot.Id);
            _autosaveStatus = $"Writing day {next.Slot.Day}";
            var saves = _campaignSaves;
            _autosaveWrite = Task.Run(() => saves.WriteMeasured(next));
        } while (drain);
    }

    private VBoxContainer CampaignPanel(string title, float halfWidth, float halfHeight)
    {
        if (_playing && _overlay is null) _pausedThumbnail = SaveThumbnail();
        CloseOverlay();
        _overlay = Ui.Layer(_canvas);
        AddScrim(_overlay, new Color("#030c11cf"));
        var panel = Ui.Card(_overlay, .5f, .5f, .5f, .5f, -halfWidth, -halfHeight, halfWidth, halfHeight);
        panel.Ornate = true;
        var body = Ui.Column(panel, 9);
        Control heading = body;
        if (halfWidth >= 360)
        {
            var row = Ui.Row(body, 11);
            Heraldry.Mark(row, title switch
            {
                "All items" or "Storage priority" => "stock", "Campaign saves" => "book", "Construction catalogue" or "Selected buildings" => "hammer",
                "Government" => "crown", "Housing" => "home", "National overview" => "hall",
                _ => "compass"
            }, 26);
            heading = row;
        }
        var caption = Ui.Text(heading, title, 27, Ui.Gold, true);
        caption.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        caption.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        return body;
    }

    private void CampaignBack()
    {
        if (_playing) ShowPause();
        else ShowFront();
    }

    private void ShowCampaignLibrary(string? message = null)
    {
        PumpAutosaves(drain: true);
        var body = CampaignPanel("Campaign saves", 505, 284);
        if (message is not null) Ui.Text(body, message, 14, Ui.Muted).AutowrapMode = TextServer.AutowrapMode.WordSmart;
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        body.AddChild(scroll);
        var slots = Ui.Column(scroll, 7);
        slots.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var entries = _campaignSaves.List(_rules);
        if (entries.Count == 0) Ui.Text(slots, "No campaigns have been saved.", 15, Ui.Muted);
        foreach (var entry in entries)
        {
            var row = Ui.Row(slots, 9);
            if (entry.Slot is SaveSlot slot)
            {
                if (slot.Thumbnail is { Length: > 0 })
                {
                    using var image = new Image();
                    if (image.LoadJpgFromBuffer(slot.Thumbnail) == Error.Ok)
                        NationFlags.Add(row, new Vector2(72, 45), ImageTexture.CreateFromImage(image));
                }
                var details = Ui.Column(row, 2);
                details.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                Ui.Text(details, slot.Name, 17, Ui.Paper, true).TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
                Ui.Text(details, $"{slot.Kind} · {slot.Nation} · {new CampaignDate(slot.Day)} · Seed {slot.Seed} · {slot.MapSize} · {slot.Population} residents",
                    13, Ui.Muted).TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
                Ui.Text(details, $"Schema {slot.Schema} · {slot.SavedAt.ToLocalTime():g}" + (entry.Recovered ? " · Recovered backup" : ""), 12, Ui.Muted);
                MenuButton(row, "Load", () => OpenSlot(slot.Id), true);
                if (slot.Kind != SaveSlotKind.Legacy)
                    MenuButton(row, "Rename", () => ShowSaveName(slot));
            }
            else
            {
                var problem = Ui.Text(row, entry.Problem ?? "Save is damaged.", 14, Ui.Red);
                problem.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                problem.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            }
            if (entry.Id != Guid.Empty)
                MenuButton(row, "Delete", () => ConfirmSlotDeletion(entry));
        }
        var buttons = Ui.Row(body, 8);
        MenuButton(buttons, "Back", CampaignBack);
        MenuButton(buttons, "Open checkpoint", ChooseCheckpoint).TooltipText =
            "Open a simulation checkpoint (.json or .json.gz) as a separate paused campaign. The original file stays unchanged.";
        if (_playing) MenuButton(buttons, "Save as", () => ShowSaveName(), true);
    }

    private void ShowSaveName(SaveSlot? existing = null)
    {
        var body = CampaignPanel(existing is null ? "Save campaign as" : "Rename save", 250, 110);
        var input = new LineEdit { Text = existing?.Name ?? CampaignName, MaxLength = 80, PlaceholderText = "Campaign name" };
        body.AddChild(input);
        var status = Ui.Text(body, "", 13, Ui.Red);
        void Accept()
        {
            try
            {
                if (existing is not null)
                {
                    _campaignSaves.Rename(existing.Id, input.Text);
                    ShowCampaignLibrary("Save renamed.");
                    return;
                }
                var slot = _campaignSaves.Write(Sim, _campaignId, input.Text, SaveSlotKind.Manual, thumbnail: SaveThumbnail());
                _campaignName = slot.Name;
                ShowCampaignLibrary("Campaign saved.");
            }
            catch (Exception error) when (CampaignSaves.IsSaveError(error))
            {
                status.Text = error.Message;
            }
        }
        input.TextSubmitted += _ => Accept();
        var actions = Ui.Row(body);
        MenuButton(actions, "Save", Accept, true);
        MenuButton(actions, "Back", () => ShowCampaignLibrary());
        input.GrabFocus();
        input.SelectAll();
    }

    private void ConfirmSlotDeletion(SaveSlotEntry entry)
    {
        var body = CampaignPanel("Delete saved campaign?", 266, 108);
        Ui.Text(body, $"Remove {entry.Slot?.Name ?? "this damaged save"} and its recovery copy?", 15, Ui.Paper)
            .AutowrapMode = TextServer.AutowrapMode.WordSmart;
        var actions = Ui.Row(body);
        MenuButton(actions, "Cancel", () => ShowCampaignLibrary(), true);
        MenuButton(actions, "Delete save", () =>
        {
            try
            {
                _campaignSaves.Delete(entry.Id);
                ShowCampaignLibrary("Save deleted.");
            }
            catch (Exception error) when (CampaignSaves.IsSaveError(error))
            {
                ShowCampaignLibrary($"Delete failed. {error.Message}");
            }
        });
    }

    private void ChooseCheckpoint()
    {
        var dialog = new FileDialog
        {
            Title = "Open a campaign checkpoint",
            FileMode = FileDialog.FileModeEnum.OpenFile, Access = FileDialog.AccessEnum.Filesystem,
            UseNativeDialog = true, Filters = ["*.json,*.json.gz ; Campaign checkpoints"]
        };
        _overlay!.AddChild(dialog);
        dialog.FileSelected += path => _ = ImportCheckpoint(path);
        dialog.Canceled += dialog.QueueFree;
        dialog.PopupCenteredRatio(.75f);
    }

    private async Task ImportCheckpoint(string path)
    {
        var body = CampaignPanel("Opening checkpoint", 280, 116);
        var progress = _overlay;
        Ui.Text(body, "Reading the world and its history. Large campaigns may take a moment.", 16, Ui.Muted)
            .AutowrapMode = TextServer.AutowrapMode.WordSmart;
        MenuButton(body, "Back to saves", () => ShowCampaignLibrary());
        Simulation world;
        try
        {
            // The simulation is pure C#. Only the main thread may mount it.
            var rules = _rules;
            world = await Task.Run(() => Simulation.LoadCheckpoint(rules, path));
        }
        catch (Exception error)
        {
            if (IsInstanceValid(this) && _overlay == progress)
                ShowCampaignLibrary($"Could not open this checkpoint. {error.Message}");
            return;
        }
        if (!IsInstanceValid(this) || _overlay != progress || !IsInsideTree()) return;
        _campaignId = Guid.NewGuid();
        _campaignName = $"Seed {world.State.Seed} · day {world.Day}";
        _pausedThumbnail = null;
        Mount(world, true);
        SetSpeed(0);
        _hud?.Log("Checkpoint opened as a separate campaign. Use Save as to keep a copy.");
    }

    private async Task VerifyCheckpointImport()
    {
        SetSpeed(0);
        var original = Sim;
        string checkpoint = ProjectSettings.GlobalizePath($"user://import-{Guid.NewGuid():N}.json.gz");
        try
        {
            string expected = original.Save();
            Guid previous = _campaignId;
            ShowCampaignLibrary();
            if (!_overlay!.FindChildren("*", "Button", true, false).OfType<Button>().Any(b => b.Text == "Open checkpoint"))
                throw new InvalidOperationException("Missing checkpoint importer.");
            File.WriteAllText(checkpoint, "damaged");
            await ImportCheckpoint(checkpoint);
            if (Sim != original || _campaignId != previous || _overlay is null)
                throw new InvalidOperationException("A damaged import replaced the current campaign.");
            using (var file = File.Create(checkpoint))
            using (var zip = new System.IO.Compression.GZipStream(file, System.IO.Compression.CompressionLevel.Fastest))
                JsonSerializer.Serialize(zip, original.State, Balance.Json);
            await ImportCheckpoint(checkpoint);
            if (Sim == original || Sim.Save() != expected || _campaignId == previous || Speed != 0 ||
                _overlay is not null || Simulation.LoadCheckpoint(_rules, checkpoint).Save() != expected)
                throw new InvalidOperationException("The checkpoint must open paused with a separate save identity.");
            GD.Print("Checkpoint import verified damaged file, original bytes, separate campaign and paused clock.");
        }
        finally { File.Delete(checkpoint); }
    }

    private void OpenSlot(Guid id)
    {
        try
        {
            var (slot, world, recovered) = _campaignSaves.Load(_rules, id);
            _campaignId = slot.Campaign;
            _campaignName = slot.Name;
            Mount(world, true);
            _hud?.Log(recovered ? "Campaign restored from its recovery copy." : "Campaign restored.");
        }
        catch (Exception error) when (CampaignSaves.IsSaveError(error))
        {
            ShowCampaignLibrary($"Load failed. {error.Message}");
        }
    }

    private void VerifySaveRecovery()
    {
        // Isolate destructive recovery fixtures from both normal saves and the smoke library.
        var previous = _campaignSaves;
        string directory = ProjectSettings.GlobalizePath($"user://recovery-check-{Guid.NewGuid():N}");
        Guid campaign = Guid.NewGuid();
        _campaignSaves = new CampaignSaves(directory);
        var slot = _campaignSaves.Write(Sim, campaign, "Original", SaveSlotKind.Manual);
        string path = Path.Combine(directory, $"{slot.Id:N}.save");
        try
        {
            string expected = Sim.Save();
            _campaignSaves.Rename(slot.Id, "Replacement");
            File.WriteAllText(path + ".tmp", "interrupted");
            if (_campaignSaves.List(_rules).Single().Slot?.Name != "Replacement")
                throw new InvalidOperationException("An incomplete temporary write hid the last committed version.");
            File.WriteAllText(path, "truncated");
            ShowCampaignLibrary();
            if (!_overlay!.FindChildren("*", "Label", true, false).OfType<Label>().Any(l => l.Text.Contains("Recovered backup")))
                throw new InvalidOperationException("Campaign library did not mark a recovered backup.");
            Press(_overlay!, "Load");
            if (Sim.Save() != expected || _campaignName != "Original" || _overlay is not null)
                throw new InvalidOperationException("Recovery did not load the verified backup.");
            File.WriteAllText(path + ".bak", "unreadable");
            ShowCampaignLibrary();
            if (_overlay!.FindChildren("*", "Button", true, false).OfType<Button>().Any(b => b.Text == "Load"))
                throw new InvalidOperationException("Offered to load a slot with no valid copy.");
            Press(_overlay!, "Delete");
            Press(_overlay!, "Delete save");
            CloseOverlay();
            if (File.Exists(path) || File.Exists(path + ".bak") || File.Exists(path + ".tmp"))
                throw new InvalidOperationException("A damaged slot was only partially deleted.");
            GD.Print("Campaign UI verified interrupted temporary file, recovery badge, backup loading and damaged slot deletion.");
        }
        finally
        {
            _campaignSaves.Delete(slot.Id);
            _campaignSaves = previous;
            Directory.Delete(directory);
        }
    }

    private void ShowAutosaveOptions()
    {
        var body = CampaignPanel("Automatic saves", 244, 150);
        var enabled = new CheckButton { Text = "Automatic saves", ButtonPressed = _autosaves.Enabled };
        body.AddChild(enabled);
        var days = OptionNumber(body, "Days between saves", 100, _autosaves.Days);
        var copies = OptionNumber(body, "Rotating slots per campaign", 12, _autosaves.Slots);
        var status = Ui.Text(body, "", 13, Ui.Red);
        var actions = Ui.Row(body);
        MenuButton(actions, "Apply", () =>
        {
            var next = new AutosaveOptions(enabled.ButtonPressed, (int)days.Value, (int)copies.Value);
            try
            {
                LocalJson.Write(ProjectSettings.GlobalizePath(AutosaveSettingsPath), JsonSerializer.Serialize(next, Balance.Json));
                _autosaves = next;
                ShowPause();
            }
            catch (Exception error) when (CampaignSaves.IsSaveError(error))
            {
                status.Text = error.Message;
            }
        }, true);
        MenuButton(actions, "Back", () => ShowPause());
    }

    private static SpinBox OptionNumber(Node parent, string caption, int max, int value)
    {
        var row = Ui.Row(parent);
        Ui.Text(row, caption, 14);
        Ui.Space(row);
        var input = new SpinBox { MinValue = 1, MaxValue = max, Value = value, Step = 1 };
        row.AddChild(input);
        return input;
    }

    private static Button MenuButton(Node parent, string caption, Action action, bool primary = false)
    {
        var button = Ui.Button(parent, caption, action, primary: primary);
        button.FocusMode = Control.FocusModeEnum.All;
        return button;
    }
}
