using System.Collections.ObjectModel;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kinetix.App.Features.Auth;
using Kinetix.App.Features.Shell;
using Kinetix.App.Features.Startup;
using Kinetix.App.Features.Updates;
using Kinetix.Core.Interfaces;
using Kinetix.Core.Models;
using Kinetix.Infrastructure.Services;

namespace Kinetix.App.ViewModels;

public partial class ConfigFieldEditorViewModel : ObservableObject
{
    public ModConfigField Schema { get; }

    public string Key => Schema.Key;
    public string Label => Schema.Label;
    public string Description => Schema.Description;
    public ModConfigFieldType FieldType => Schema.FieldType;
    public double Min => Schema.Min;
    public double Max => Schema.Max;
    public IReadOnlyList<string> Choices => Schema.Choices;

    public bool IsToggle => FieldType == ModConfigFieldType.Toggle;
    public bool IsSlider => FieldType == ModConfigFieldType.Slider;
    public bool IsChoice => FieldType == ModConfigFieldType.Choice;

    [ObservableProperty]
    private bool _boolValue;

    [ObservableProperty]
    private double _doubleValue;

    [ObservableProperty]
    private string _stringValue = string.Empty;

    public ConfigFieldEditorViewModel(ModConfigField schema, string currentValue)
    {
        Schema = schema;
        if (IsToggle)
        {
            BoolValue = bool.TryParse(currentValue, out var b) ? b : currentValue == "1";
        }
        else if (IsSlider)
        {
            DoubleValue = double.TryParse(currentValue, out var d) ? Math.Clamp(d, Min, Max) : Min;
        }
        else
        {
            StringValue = string.IsNullOrWhiteSpace(currentValue) ? schema.DefaultValue : currentValue;
        }
    }

    public string GetSerializedValue() => FieldType switch
    {
        ModConfigFieldType.Toggle => BoolValue ? "true" : "false",
        ModConfigFieldType.Slider => ((int)Math.Round(DoubleValue)).ToString(),
        _ => StringValue
    };
}

public partial class MainWindowViewModel : ObservableObject
{
    private readonly IDownloadQueueService _downloadQueueService;
    private readonly IInstalledModService _installedModService;
    private readonly IModReportService _modReportService;
    private readonly INotificationService _notificationService;

    private Action? _pendingConfirmAction;
    private ModCardItemViewModel? _editingConfigMod;
    private ModCardItemViewModel? _reportingMod;

    public SplashViewModel SplashVm { get; }
    public AuthViewModel AuthVm { get; }
    public MainShellViewModel ShellVm { get; }
    public UpdateRestartViewModel UpdateRestartVm { get; }

    [ObservableProperty]
    private AppStage _currentStage = AppStage.Splash;

    [ObservableProperty]
    private bool _isConfirmDialogOpen;

    [ObservableProperty]
    private string _confirmTitle = string.Empty;

    [ObservableProperty]
    private string _confirmMessage = string.Empty;

    [ObservableProperty]
    private string _confirmButtonText = "Confirm";

    [ObservableProperty]
    private bool _isDownloadQueueOpen;

    [ObservableProperty]
    private bool _isAccountDialogOpen;

    [ObservableProperty]
    private bool _isModConfigOpen;

    [ObservableProperty]
    private string _editingModName = string.Empty;

    public ObservableCollection<ConfigFieldEditorViewModel> EditingConfigFields { get; } = [];

    [ObservableProperty]
    private bool _isReportModOpen;

    [ObservableProperty]
    private string _reportingModName = string.Empty;

    [ObservableProperty]
    private string _reportReason = "Broken behavior on Windows";

    [ObservableProperty]
    private string _reportDetails = string.Empty;

    public IReadOnlyList<string> ReportReasonOptions { get; } =
    [
        "Broken behavior on Windows",
        "Visual glitch or crash",
        "Misleading description",
        "Suspicious or unsafe behavior",
        "Other"
    ];

    public MainWindowViewModel(
        SplashViewModel splashVm,
        AuthViewModel authVm,
        MainShellViewModel shellVm,
        UpdateRestartViewModel updateRestartVm,
        IDownloadQueueService downloadQueueService,
        IInstalledModService installedModService,
        IModReportService modReportService,
        INotificationService notificationService)
    {
        SplashVm = splashVm;
        AuthVm = authVm;
        ShellVm = shellVm;
        UpdateRestartVm = updateRestartVm;
        _downloadQueueService = downloadQueueService;
        _installedModService = installedModService;
        _modReportService = modReportService;
        _notificationService = notificationService;

        AuthVm.Authenticated += async (_, _) => await EnterMainShellAsync();
        ShellVm.SignedOut += (_, _) =>
        {
            CloseAllOverlays();
            CurrentStage = AppStage.Auth;
        };
        ShellVm.OpenDownloadQueueRequested += (_, _) => IsDownloadQueueOpen = true;
        ShellVm.OpenAccountDialogRequested += (_, _) => IsAccountDialogOpen = true;
        ShellVm.StartSimulatedUpdateRestartRequested += async (_, _) => await RunSimulatedUpdateRestartAsync();

        ShellVm.InstalledModsVm.ConfirmRemovalRequested += (_, req) =>
            OpenConfirm("Remove mod", $"Remove '{req.Mod.Name}' and restore original Windows settings?", "Remove", req.OnConfirm);
        ShellVm.ModDetailVm.ConfirmRemovalRequested += (_, req) =>
            OpenConfirm("Remove mod", $"Remove '{req.Mod.Name}' and restore original Windows settings?", "Remove", req.OnConfirm);
        ShellVm.GalleryVm.ConfirmUntrustedInstallRequested += (_, req) =>
            OpenConfirm(
                "Unverified Mod Warning",
                $"'{req.Mod.Name}' is not officially trusted by Kinetix. Kinetix is not responsible for any issues, instability, or unintended behavior caused by unverified mods. Do you want to continue installing?",
                "Install Anyway",
                req.OnConfirm);
        ShellVm.ModDetailVm.ConfirmUntrustedInstallRequested += (_, req) =>
            OpenConfirm(
                "Unverified Mod Warning",
                $"'{req.Mod.Name}' is not officially trusted by Kinetix. Kinetix is not responsible for any issues, instability, or unintended behavior caused by unverified mods. Do you want to continue installing?",
                "Install Anyway",
                req.OnConfirm);
        ShellVm.SettingsVm.ConfirmResetRequested += (_, onConfirm) =>
            OpenConfirm("Reset local preferences", "Restore all Kinetix preferences to their default values?", "Reset", onConfirm);
        ShellVm.SettingsVm.SignOutRequested += async (_, _) => await ShellVm.SignOutAsync();

        ShellVm.InstalledModsVm.OpenConfigRequested += (_, mod) => OpenModConfig(mod);
        ShellVm.ModDetailVm.OpenConfigRequested += (_, mod) => OpenModConfig(mod);
        ShellVm.OverviewVm.OpenConfigRequested += (_, mod) => OpenModConfig(mod);
        ShellVm.ModDetailVm.ReportModRequested += (_, mod) => OpenReportMod(mod);
    }

    public async Task StartAsync(bool isSafeMode = false)
    {
        CurrentStage = AppStage.Splash;
        await System.Windows.Application.Current.Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        var minimumSplash = Task.Delay(1300);
        var restoredSession = await SplashVm.RunInitializationAsync(isSafeMode);
        await minimumSplash;
        AuthVm.SyncClientIdFromSettings();
        if (restoredSession is not null)
        {
            await EnterMainShellAsync();
        }
        else
        {
            CurrentStage = AppStage.Auth;
        }
    }

    public bool TryCloseTopOverlay()
    {
        if (ShellVm.IsSearchFilterOpen) { ShellVm.IsSearchFilterOpen = false; return true; }
        if (IsConfirmDialogOpen) { IsConfirmDialogOpen = false; return true; }
        if (IsReportModOpen) { IsReportModOpen = false; return true; }
        if (IsModConfigOpen) { IsModConfigOpen = false; return true; }
        if (IsDownloadQueueOpen) { IsDownloadQueueOpen = false; return true; }
        if (IsAccountDialogOpen) { IsAccountDialogOpen = false; return true; }
        return false;
    }

    private async Task EnterMainShellAsync()
    {
        await ShellVm.ActivateShellAsync();
        CurrentStage = AppStage.MainShell;
    }

    private async Task RunSimulatedUpdateRestartAsync()
    {
        CloseAllOverlays();
        CurrentStage = AppStage.UpdateRestart;
        await UpdateRestartVm.RunSimulatedRestartAsync();
        ShellVm.UpdatesVm.RefreshFromService();
        CurrentStage = AppStage.MainShell;
    }

    private void OpenConfirm(string title, string message, string confirmText, Action onConfirm)
    {
        ConfirmTitle = title;
        ConfirmMessage = message;
        ConfirmButtonText = confirmText;
        _pendingConfirmAction = onConfirm;
        IsConfirmDialogOpen = true;
    }

    private void OpenModConfig(ModCardItemViewModel mod)
    {
        _editingConfigMod = mod;
        EditingModName = mod.Name;
        EditingConfigFields.Clear();

        var parsed = Tier1ModRuntimeService.ParseConfig(mod.Definition, mod.CustomConfigJson);
        foreach (var field in mod.Definition.ConfigSchema)
        {
            parsed.TryGetValue(field.Key, out var val);
            EditingConfigFields.Add(new ConfigFieldEditorViewModel(field, val ?? field.DefaultValue));
        }

        IsModConfigOpen = true;
    }

    private void OpenReportMod(ModCardItemViewModel mod)
    {
        _reportingMod = mod;
        ReportingModName = mod.Name;
        ReportReason = ReportReasonOptions[0];
        ReportDetails = string.Empty;
        IsReportModOpen = true;
    }

    [RelayCommand]
    private void ConfirmYes()
    {
        var action = _pendingConfirmAction;
        _pendingConfirmAction = null;
        IsConfirmDialogOpen = false;
        action?.Invoke();
    }

    [RelayCommand]
    private void ConfirmNo()
    {
        _pendingConfirmAction = null;
        IsConfirmDialogOpen = false;
    }

    [RelayCommand]
    private void CloseDownloadQueue() => IsDownloadQueueOpen = false;

    [RelayCommand]
    private async Task CancelQueueTaskAsync(Guid taskId)
    {
        await _downloadQueueService.CancelDownloadAsync(taskId);
    }

    [RelayCommand]
    private async Task ClearCompletedQueueAsync()
    {
        await _downloadQueueService.ClearCompletedAsync();
    }

    [RelayCommand]
    private void CloseAccountDialog() => IsAccountDialogOpen = false;

    [RelayCommand]
    private async Task SignOutFromAccountDialogAsync()
    {
        IsAccountDialogOpen = false;
        await ShellVm.SignOutAsync();
    }

    [RelayCommand]
    private void CloseModConfig() => IsModConfigOpen = false;

    [RelayCommand]
    private async Task SaveModConfigAsync()
    {
        if (_editingConfigMod is not null)
        {
            var dict = EditingConfigFields.ToDictionary(f => f.Key, f => f.GetSerializedValue());
            string json = JsonSerializer.Serialize(dict);
            await _installedModService.SaveConfigAsync(_editingConfigMod.Id, json);
            _notificationService.Show("Configuration applied", $"Updated settings for {_editingConfigMod.Name}.", ToastSeverity.Success);
        }
        IsModConfigOpen = false;
    }

    [RelayCommand]
    private void CloseReportMod() => IsReportModOpen = false;

    [RelayCommand]
    private async Task SubmitModReportAsync()
    {
        if (_reportingMod is null)
            return;

        var res = await _modReportService.SubmitReportAsync(_reportingMod.Id, ReportReason, ReportDetails);
        if (!res.Succeeded)
        {
            _notificationService.Show("Cannot submit report", res.ErrorMessage ?? "Report rejected.", ToastSeverity.Warning);
            return;
        }

        IsReportModOpen = false;
        _notificationService.Show("Report submitted", $"Thanks — your report for {_reportingMod.Name} was saved locally.", ToastSeverity.Success);
    }

    private void CloseAllOverlays()
    {
        IsConfirmDialogOpen = false;
        IsDownloadQueueOpen = false;
        IsAccountDialogOpen = false;
        IsModConfigOpen = false;
        IsReportModOpen = false;
    }
}
