using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using IProgressReport = LibHac.Common.IProgressReport;

namespace NxExtractor;

public partial class MainWindow : Window
{
    private readonly ObservableCollection<string> _dlc = new();
    private readonly ObservableCollection<string> _conv = new();
    private readonly ObservableCollection<string> _fw = new();

    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NxExtractor", "settings.json");

    public MainWindow()
    {
        LoadLanguageSetting();
        InitializeComponent();

        var v = typeof(MainWindow).Assembly.GetName().Version!;
        Title = $"NX Extractor v{v.Major}.{v.Minor}.{v.Build} — NSP / NSZ / XCI";
        try { Icon = new WindowIcon(AssetLoader.Open(new Uri("avares://NxExtractor/Assets/icon.png"))); }
        catch { }

        DlcList.ItemsSource = _dlc;
        ConvList.ItemsSource = _conv;
        FwList.ItemsSource = _fw;
        DlcList.SelectionMode = SelectionMode.Multiple;
        ConvList.SelectionMode = SelectionMode.Multiple;
        FwList.SelectionMode = SelectionMode.Multiple;

        EnableFileDrop(ProdBox, path => ProdBox.Text = path);
        EnableFileDrop(TitleBox, path => TitleBox.Text = path);
        EnableFileDrop(BaseBox, path => BaseBox.Text = path);
        EnableFileDrop(UpdateBox, path => UpdateBox.Text = path);
        EnableFileDrop(DlcList, _dlc);
        EnableFileDrop(ConvList, _conv);
        EnableFileDrop(FwList, _fw);

        LoadSettings();
        ApplyLanguage();
        Closing += (_, _) => SaveSettings();
    }

    private void ApplyLanguage()
    {
        LangButton.Content = "🌐 " + L.CurrentName;
        KeysHeader.Text = L.T("keys");
        ProdLabel.Text = "prod.keys";
        TitleLabel.Text = L.T("titleKeysOpt");
        ExtractTab.Header = L.T("tabExtract");
        ConvertTab.Header = L.T("tabConvert");
        FwTab.Header = L.T("tabFirmware");
        GameHeader.Text = L.T("game");
        BaseLabel.Text = L.T("baseGame");
        UpdateLabel.Text = L.T("update");
        DlcHeader.Text = L.T("dlc");
        DlcAdd.Content = L.T("add");
        DlcRemove.Content = L.T("remove");
        OutputHeader.Text = L.T("output");
        OutLabel.Text = L.T("folder");
        NacpCheck.Content = L.T("nacpIcons");
        DlcCheck.Content = "DLC RomFS";
        ExtractButton.Content = L.T("extractBtn");
        ConvFilesHeader.Text = L.T("filesGroup");
        ConvAdd.Content = L.T("add");
        ConvAddFolder.Content = L.T("addFolder");
        ConvRemove.Content = L.T("remove");
        ConvClear.Content = L.T("clearList");
        ConvHeader.Text = L.T("conversion");
        ToNsp.Content = L.T("toNsp");
        ToNsz.Content = L.T("toNsz");
        ToNup.Content = L.T("toNup");
        ToNx.Content = L.T("toNx");
        LevelLabel.Text = L.T("zstdLevel");
        ConvOutLabel.Text = L.T("outputFolder");
        ConvButton.Content = L.T("convertBtn");
        FwNote.Text = L.T("fwNote");
        FwFilesHeader.Text = L.T("filesGroup");
        FwAdd.Content = L.T("add");
        FwRemove.Content = L.T("remove");
        FwClear.Content = L.T("clearList");
        FwHeader.Text = L.T("conversion");
        FwTargetLabel.Text = L.T("fwTarget");
        FwRsv.Content = L.T("fwPatchRsv");
        FwOutLabel.Text = L.T("outputFolder");
        FwButton.Content = L.T("fwPatchBtn");
        FillTargets();
    }

    private void FillTargets()
    {
        int sel = FwTarget.SelectedIndex;
        if (sel < 0) sel = Array.FindIndex(FirmwarePatcher.Targets, t => t.KeyGen == 11);
        FwTarget.Items.Clear();
        foreach (var t in FirmwarePatcher.Targets)
            FwTarget.Items.Add(L.F("fwTargetItem", t.Firmware, t.KeyGen));
        if (sel >= 0 && sel < FwTarget.ItemCount) FwTarget.SelectedIndex = sel;
    }

    private async void OnLanguageClick(object sender, RoutedEventArgs e)
    {
        var dlg = new Window
        {
            Title = L.T("language"),
            Width = 320,
            Height = 320,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ShowInTaskbar = false,
            Icon = Icon
        };
        var list = new ListBox { Margin = new Avalonia.Thickness(0, 8) };
        foreach (var lang in L.Languages) list.Items.Add(lang.Name);
        list.SelectedIndex = Array.FindIndex(L.Languages, l => l.Code == L.Current);
        var ok = new Button { Content = L.T("ok"), MinWidth = 90, IsDefault = true };
        var cancel = new Button { Content = L.T("cancel"), MinWidth = 90, IsCancel = true, Margin = new Avalonia.Thickness(8, 0, 0, 0) };
        bool accepted = false;
        ok.Click += (_, _) => { accepted = true; dlg.Close(); };
        cancel.Click += (_, _) => dlg.Close();
        list.DoubleTapped += (_, _) => { accepted = true; dlg.Close(); };
        var buttons = new StackPanel
        {
            Orientation = Avalonia.Layout.Orientation.Horizontal,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right,
            Spacing = 0,
            Margin = new Avalonia.Thickness(0, 12, 0, 0),
            Children = { cancel, ok }
        };
        var prompt = new TextBlock { Text = L.T("chooseLanguage") };
        DockPanel.SetDock(prompt, Dock.Top);
        DockPanel.SetDock(buttons, Dock.Bottom);
        dlg.Content = new DockPanel
        {
            Margin = new Avalonia.Thickness(16),
            Children = { prompt, buttons, list }
        };
        await dlg.ShowDialog(this);
        if (accepted && list.SelectedIndex >= 0)
        {
            L.Current = L.Languages[list.SelectedIndex].Code;
            ApplyLanguage();
            SaveSettings();
        }
    }

    private void OnNszChecked(object sender, RoutedEventArgs e)
    {
        bool on = ToNsz.IsChecked == true;
        LevelLabel.IsEnabled = LevelBox.IsEnabled = on;
    }

    private async void OnBrowseProd(object sender, RoutedEventArgs e) => await PickFile(ProdBox, true);
    private async void OnBrowseTitle(object sender, RoutedEventArgs e) => await PickFile(TitleBox, true);
    private async void OnBrowseBase(object sender, RoutedEventArgs e) => await PickFile(BaseBox, false);
    private async void OnBrowseUpdate(object sender, RoutedEventArgs e) => await PickFile(UpdateBox, false);
    private void OnClearBase(object sender, RoutedEventArgs e) => BaseBox.Text = "";
    private void OnClearUpdate(object sender, RoutedEventArgs e) => UpdateBox.Text = "";
    private async void OnBrowseOut(object sender, RoutedEventArgs e) => await PickFolder(OutBox);
    private async void OnBrowseConvOut(object sender, RoutedEventArgs e) => await PickFolder(ConvOutBox);
    private async void OnBrowseFwOut(object sender, RoutedEventArgs e) => await PickFolder(FwOutBox);

    private async void OnAddDlc(object sender, RoutedEventArgs e) => await PickFiles(_dlc);
    private void OnRemoveDlc(object sender, RoutedEventArgs e) => RemoveSelected(DlcList, _dlc);
    private async void OnConvAdd(object sender, RoutedEventArgs e) => await PickFiles(_conv);
    private async void OnConvAddFolder(object sender, RoutedEventArgs e) => await PickFolderInto(_conv);
    private void OnConvRemove(object sender, RoutedEventArgs e) => RemoveSelected(ConvList, _conv);
    private void OnConvClear(object sender, RoutedEventArgs e) => _conv.Clear();
    private async void OnFwAdd(object sender, RoutedEventArgs e) => await PickFiles(_fw);
    private void OnFwRemove(object sender, RoutedEventArgs e) => RemoveSelected(FwList, _fw);
    private void OnFwClear(object sender, RoutedEventArgs e) => _fw.Clear();

    private async void OnExtract(object sender, RoutedEventArgs e)
    {
        var o = new ExtractOptions
        {
            ProdKeys = ProdBox.Text?.Trim() ?? "",
            TitleKeys = TitleBox.Text?.Trim() ?? "",
            OutputDir = OutBox.Text?.Trim() ?? "",
            BaseFile = BaseBox.Text?.Trim() ?? "",
            UpdateFile = UpdateBox.Text?.Trim() ?? "",
            DlcFiles = _dlc.ToList(),
            ExeFs = ExeCheck.IsChecked == true,
            RomFs = RomCheck.IsChecked == true,
            Nacp = NacpCheck.IsChecked == true,
            DlcRomFs = DlcCheck.IsChecked == true
        };
        string err =
            !File.Exists(o.ProdKeys) && !new[] { o.BaseFile, o.UpdateFile }.Concat(o.DlcFiles).Where(f => f != "").All(f => Extractor.IsNup(f) || NxFormat.IsNx(f)) ? L.T("errProd") :
            o.TitleKeys != "" && !File.Exists(o.TitleKeys) ? L.T("errTitle") :
            o.BaseFile == "" && o.UpdateFile == "" && o.DlcFiles.Count == 0 ? L.T("errNoInput") :
            new[] { o.BaseFile, o.UpdateFile }.Concat(o.DlcFiles).Any(f => f != "" && !File.Exists(f)) ? L.T("errMissing") :
            o.OutputDir == "" ? L.T("errOut") : null;
        if (err != null) { await Alert(err); return; }

        SaveSettings();
        ExtractButton.IsEnabled = false;
        ExtractLog.Text = "";
        ExtractBar.Value = 0;
        var progress = new UiProgress(ExtractBar);
        try
        {
            Directory.CreateDirectory(o.OutputDir);
            await Task.Run(() =>
            {
                using var ex = new Extractor(o, m => AppendLog(ExtractLog, m), progress);
                ex.Run();
            });
            ExtractBar.Value = ExtractBar.Maximum;
            if (await Ask(L.T("extractDone"))) Reveal(o.OutputDir);
        }
        catch (Exception ex)
        {
            AppendLog(ExtractLog, "ERROR: " + ex.Message);
            await Alert(ex.Message, L.T("error"));
        }
        finally { ExtractButton.IsEnabled = true; }
    }

    private async void OnConvert(object sender, RoutedEventArgs e)
    {
        var inputs = _conv.ToList();
        string outDir = ConvOutBox.Text?.Trim() ?? "";
        bool nup = ToNup.IsChecked == true, nx = ToNx.IsChecked == true;
        string err =
            !nup && !nx && !File.Exists(ProdBox.Text?.Trim() ?? "") ? L.T("errProd") :
            inputs.Count == 0 ? L.T("errNoFiles") :
            nup && inputs.Any(f => !Directory.Exists(f) && !(File.Exists(f) && NxFormat.IsNx(f))) ? L.T("errNotFolder") :
            nx && inputs.Any(f => !Directory.Exists(f) && !(File.Exists(f) && Extractor.IsNup(f))) ? L.T("errNxInputs") :
            !nup && !nx && inputs.Any(f => !File.Exists(f)) ? L.T("errMissing") :
            outDir == "" ? L.T("errOut") : null;
        if (err != null) { await Alert(err); return; }

        var target = nx ? ConvertTarget.Nx : nup ? ConvertTarget.Nup : ToNsz.IsChecked == true ? ConvertTarget.Nsz : ConvertTarget.Nsp;
        int level = (int)(LevelBox.Value ?? 18);
        SaveSettings();
        ConvButton.IsEnabled = false;
        ConvLog.Text = "";
        int ok = 0;
        try
        {
            Directory.CreateDirectory(outDir);
            var conv = new Converter(ProdBox.Text.Trim(), TitleBox.Text?.Trim() ?? "", m => AppendLog(ConvLog, m), new UiProgress(ConvBar)) { Level = level };
            await Task.Run(() =>
            {
                foreach (var f in inputs)
                {
                    try { conv.Convert(f, outDir, target); ok++; }
                    catch (Exception ex) { AppendLog(ConvLog, $"  ERROR: {ex.Message}"); }
                }
            });
            ConvBar.Value = ConvBar.Maximum;
            AppendLog(ConvLog, L.F("convDoneLog", ok, inputs.Count));
            if (await Ask(L.F("convDoneMsg", ok, inputs.Count))) Reveal(outDir);
        }
        catch (Exception ex)
        {
            AppendLog(ConvLog, "ERROR: " + ex.Message);
            await Alert(ex.Message, L.T("error"));
        }
        finally { ConvButton.IsEnabled = true; }
    }

    private async void OnPatch(object sender, RoutedEventArgs e)
    {
        var inputs = _fw.ToList();
        string outDir = FwOutBox.Text?.Trim() ?? "";
        string err =
            !File.Exists(ProdBox.Text?.Trim() ?? "") ? L.T("errProd") :
            inputs.Count == 0 ? L.T("errNoFiles") :
            inputs.Any(f => !File.Exists(f)) ? L.T("errMissing") :
            outDir == "" ? L.T("errOut") : null;
        if (err != null) { await Alert(err); return; }

        int keyGen = FirmwarePatcher.Targets[FwTarget.SelectedIndex].KeyGen;
        bool patchRsv = FwRsv.IsChecked == true;
        SaveSettings();
        FwButton.IsEnabled = false;
        FwLog.Text = "";
        int ok = 0;
        try
        {
            Directory.CreateDirectory(outDir);
            var patcher = new FirmwarePatcher(ProdBox.Text.Trim(), TitleBox.Text?.Trim() ?? "", m => AppendLog(FwLog, m), new UiProgress(FwBar))
            { TargetKeyGen = keyGen, PatchRequiredSystemVersion = patchRsv };
            await Task.Run(() =>
            {
                foreach (var f in inputs)
                {
                    try { patcher.Patch(f, outDir); ok++; }
                    catch (Exception ex) { AppendLog(FwLog, $"  ERROR: {ex.Message}"); }
                }
            });
            FwBar.Value = FwBar.Maximum;
            AppendLog(FwLog, L.F("fwDoneLog", ok, inputs.Count));
            if (await Ask(L.F("fwDoneMsg", ok, inputs.Count))) Reveal(outDir);
        }
        catch (Exception ex)
        {
            AppendLog(FwLog, "ERROR: " + ex.Message);
            await Alert(ex.Message, L.T("error"));
        }
        finally { FwButton.IsEnabled = true; }
    }

    private async Task PickFile(TextBox target, bool keys)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            AllowMultiple = false,
            FileTypeFilter = new[] { keys ? KeysType() : RomType(), FilePickerFileTypes.All }
        });
        var path = files.Count > 0 ? files[0].TryGetLocalPath() : null;
        if (path != null) target.Text = path;
    }

    private async Task PickFiles(ObservableCollection<string> items)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            AllowMultiple = true,
            FileTypeFilter = new[] { RomType(), FilePickerFileTypes.All }
        });
        foreach (var f in files)
        {
            var path = f.TryGetLocalPath();
            if (path != null) items.Add(path);
        }
    }

    private async Task PickFolder(TextBox target)
    {
        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            AllowMultiple = false,
            SuggestedStartLocation = await StartFor(target.Text)
        });
        var path = folders.Count > 0 ? folders[0].TryGetLocalPath() : null;
        if (path != null) target.Text = path;
    }

    private async Task PickFolderInto(ObservableCollection<string> items)
    {
        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { AllowMultiple = false });
        var path = folders.Count > 0 ? folders[0].TryGetLocalPath() : null;
        if (path != null) items.Add(path);
    }

    private async Task<IStorageFolder> StartFor(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;
        try { return await StorageProvider.TryGetFolderFromPathAsync(path); }
        catch { return null; }
    }

    private static void RemoveSelected(ListBox list, ObservableCollection<string> items)
    {
        foreach (var i in list.SelectedItems.Cast<string>().ToList()) items.Remove(i);
    }

    private static FilePickerFileType KeysType() => new("Keys") { Patterns = new[] { "*.keys" } };

    private static FilePickerFileType RomType() => new("Switch")
    {
        Patterns = new[] { "*.nsp", "*.nsz", "*.xci", "*.xcz", "*.nup", "*.nx" }
    };

    private static void EnableFileDrop(TextBox box, Action<string> set)
    {
        DragDrop.SetAllowDrop(box, true);
        box.AddHandler(DragDrop.DragOverEvent, (_, e) =>
        {
            e.DragEffects = e.DataTransfer.Contains(DataFormat.File) ? DragDropEffects.Copy : DragDropEffects.None;
            e.Handled = true;
        });
        box.AddHandler(DragDrop.DropEvent, (_, e) =>
        {
            var path = e.DataTransfer.TryGetFiles()?.FirstOrDefault()?.TryGetLocalPath();
            if (path != null) set(path);
        });
    }

    private static void EnableFileDrop(ListBox box, ObservableCollection<string> items)
    {
        DragDrop.SetAllowDrop(box, true);
        box.AddHandler(DragDrop.DragOverEvent, (_, e) =>
        {
            e.DragEffects = e.DataTransfer.Contains(DataFormat.File) ? DragDropEffects.Copy : DragDropEffects.None;
            e.Handled = true;
        });
        box.AddHandler(DragDrop.DropEvent, (_, e) =>
        {
            foreach (var f in e.DataTransfer.TryGetFiles() ?? Array.Empty<IStorageItem>())
            {
                var path = f.TryGetLocalPath();
                if (path != null) items.Add(path);
            }
        });
    }

    private static void AppendLog(TextBox log, string msg)
    {
        if (!Dispatcher.UIThread.CheckAccess())
        {
            Dispatcher.UIThread.Post(() => AppendLog(log, msg));
            return;
        }
        log.Text += msg + Environment.NewLine;
        log.CaretIndex = log.Text?.Length ?? 0;
    }

    private async Task Alert(string message, string title = null)
    {
        var dlg = new Window
        {
            Title = title ?? Title,
            Width = 440,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false,
            ShowInTaskbar = false,
            Icon = Icon
        };
        var ok = new Button { Content = L.T("ok"), MinWidth = 90, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right, IsDefault = true };
        ok.Click += (_, _) => dlg.Close();
        dlg.Content = new StackPanel
        {
            Margin = new Avalonia.Thickness(16),
            Spacing = 14,
            Children =
            {
                new TextBlock { Text = message, TextWrapping = Avalonia.Media.TextWrapping.Wrap },
                ok
            }
        };
        await dlg.ShowDialog(this);
    }

    private async Task<bool> Ask(string message)
    {
        var dlg = new Window
        {
            Title = Title,
            Width = 460,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false,
            ShowInTaskbar = false,
            Icon = Icon
        };
        bool yes = false;
        var ok = new Button { Content = L.T("ok"), MinWidth = 90, IsDefault = true };
        var cancel = new Button { Content = L.T("cancel"), MinWidth = 90, IsCancel = true };
        ok.Click += (_, _) => { yes = true; dlg.Close(); };
        cancel.Click += (_, _) => dlg.Close();
        dlg.Content = new StackPanel
        {
            Margin = new Avalonia.Thickness(16),
            Spacing = 14,
            Children =
            {
                new TextBlock { Text = message, TextWrapping = Avalonia.Media.TextWrapping.Wrap },
                new StackPanel
                {
                    Orientation = Avalonia.Layout.Orientation.Horizontal,
                    HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right,
                    Spacing = 8,
                    Children = { cancel, ok }
                }
            }
        };
        await dlg.ShowDialog(this);
        return yes;
    }

    private static void Reveal(string dir)
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = OperatingSystem.IsLinux() ? "xdg-open" : "open",
            ArgumentList = { dir },
            UseShellExecute = false
        });
    }

    private sealed class Settings
    {
        public string Prod { get; set; } = "";
        public string Title { get; set; } = "";
        public string Out { get; set; } = "";
        public string ConvOut { get; set; } = "";
        public string FwOut { get; set; } = "";
        public string Lang { get; set; } = "en";
    }

    private static Settings ReadSettings()
    {
        try
        {
            if (File.Exists(SettingsPath))
                return JsonSerializer.Deserialize<Settings>(File.ReadAllText(SettingsPath)) ?? new Settings();
        }
        catch { }
        return new Settings();
    }

    private static void LoadLanguageSetting() => L.Current = ReadSettings().Lang;

    private void LoadSettings()
    {
        var s = ReadSettings();
        ProdBox.Text = s.Prod;
        TitleBox.Text = s.Title;
        OutBox.Text = s.Out;
        ConvOutBox.Text = s.ConvOut;
        FwOutBox.Text = s.FwOut;

        if (string.IsNullOrEmpty(ProdBox.Text))
        {
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string exeDir = AppContext.BaseDirectory;
            string appImage = Environment.GetEnvironmentVariable("APPIMAGE"); // exeDir is a read-only mount
            string beside = !string.IsNullOrEmpty(appImage) ? Path.GetDirectoryName(appImage)
                : exeDir.Contains(".app/Contents/MacOS", StringComparison.Ordinal)
                ? Path.GetFullPath(Path.Combine(exeDir, "..", "..", ".."))
                : exeDir;
            foreach (var dir in new[] { beside, exeDir, Path.Combine(home, ".switch") })
            {
                if (File.Exists(Path.Combine(dir, "prod.keys")))
                {
                    ProdBox.Text = Path.Combine(dir, "prod.keys");
                    if (File.Exists(Path.Combine(dir, "title.keys"))) TitleBox.Text = Path.Combine(dir, "title.keys");
                    break;
                }
            }
        }
        if (string.IsNullOrEmpty(OutBox.Text)) OutBox.Text = DefaultDir("extracted");
        if (string.IsNullOrEmpty(ConvOutBox.Text)) ConvOutBox.Text = DefaultDir("converted");
        if (string.IsNullOrEmpty(FwOutBox.Text)) FwOutBox.Text = DefaultDir("patched");
    }

    private static string DefaultDir(string name)
    {
        string baseDir = AppContext.BaseDirectory;
        if (baseDir.Contains(".app/Contents/MacOS", StringComparison.Ordinal)
            || !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("APPIMAGE")))
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "NxExtractor", name);
        return Path.Combine(baseDir, name);
    }

    private void SaveSettings()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
            File.WriteAllText(SettingsPath, JsonSerializer.Serialize(new Settings
            {
                Prod = ProdBox.Text ?? "",
                Title = TitleBox.Text ?? "",
                Out = OutBox.Text ?? "",
                ConvOut = ConvOutBox.Text ?? "",
                FwOut = FwOutBox.Text ?? "",
                Lang = L.Current
            }));
        }
        catch { }
    }

    private sealed class UiProgress : IProgressReport
    {
        private readonly ProgressBar _bar;
        private long _total, _value;
        private int _shown = -1;

        public UiProgress(ProgressBar bar) { _bar = bar; }

        public void Report(long value) { _value = value; Update(); }
        public void ReportAdd(long value) { _value += value; Update(); }
        public void SetTotal(long value) { _total = value; _value = 0; Update(); }
        public void LogMessage(string message) { }

        private void Update()
        {
            if (_total <= 0) return;
            int v = (int)Math.Clamp(_value * 1000 / _total, 0, 1000);
            if (v == _shown) return;
            _shown = v;
            Dispatcher.UIThread.Post(() => _bar.Value = v);
        }
    }
}
