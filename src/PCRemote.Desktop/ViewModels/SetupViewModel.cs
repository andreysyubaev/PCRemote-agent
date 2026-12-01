
using System;
using System.ComponentModel;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PCRemote.Agent.Configuration;
using PCRemote.Agent.Runtime;
using PCRemote.Core.Models;
using PCRemote.Desktop.Localization;

namespace PCRemote.Desktop.ViewModels;

public partial class SetupViewModel : ViewModelBase, IDisposable
{
    private readonly TelegramSetupService _telegramSetupService;
    private readonly AgentRuntime _agentRuntime;
    private readonly AgentStatus _agentStatus;

    public SetupViewModel(
        TelegramSetupService telegramSetupService,
        AgentRuntime agentRuntime,
        AgentStatus agentStatus)
    {
        _telegramSetupService = telegramSetupService;
        _agentRuntime = agentRuntime;
        _agentStatus = agentStatus;

        _agentStatus.PropertyChanged += AgentStatus_PropertyChanged;

        StatusMessage = LocalizationManager.GetString("Setup_InitialStatus");
    }

    [ObservableProperty]
    public partial string BotToken { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string BotUsername { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string StatusMessage { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    public event Action? SetupCompleted;

    [RelayCommand]
    private async Task ConnectTelegramAsync()
    {
        if (string.IsNullOrWhiteSpace(BotToken))
        {
            StatusMessage = LocalizationManager.GetString("Setup_EmptyToken");
            return;
        }

        try
        {
            IsBusy = true;
            _agentStatus.IsTelegramTokenInUse = false;
            StatusMessage = LocalizationManager.GetString("Setup_Connecting");

            BotUsername = await _telegramSetupService.SetupAsync(BotToken);

            await _agentRuntime.StartAsync();

            BotToken = string.Empty;

            StatusMessage = string.Format(
                LocalizationManager.GetString("Setup_Connected"),
                BotUsername);

            SetupCompleted?.Invoke();
        }
        catch (TelegramTokenInUseException)
        {
            BotToken = string.Empty;
            StatusMessage = LocalizationManager.GetString("Setup_TokenInUse");
        }
        catch (Exception exception)
        {
            StatusMessage = string.Format(
                LocalizationManager.GetString("Setup_Error"),
                exception.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void AgentStatus_PropertyChanged(
        object? sender,
        PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(AgentStatus.IsTelegramTokenInUse) ||
            !_agentStatus.IsTelegramTokenInUse)
        {
            return;
        }

        Dispatcher.UIThread.Post(() =>
        {
            BotToken = string.Empty;
            StatusMessage = LocalizationManager.GetString("Setup_TokenInUse");
            IsBusy = false;
        });
    }

    public void Dispose()
    {
        _agentStatus.PropertyChanged -= AgentStatus_PropertyChanged;
    }
}
