using PCRemote.Agent.Telegram;
using PCRemote.Core.Interfaces.Storage;
using Telegram.Bot;
using Telegram.Bot.Exceptions;

namespace PCRemote.Agent.Configuration;

public class TelegramSetupService
{
    private readonly ISecretStore _secretStore;
    private readonly ILogger<TelegramSetupService> _logger;
    private readonly ITelegramBotClientFactory _botClientFactory;

    public TelegramSetupService(
        ISecretStore secretStore,
        ILogger<TelegramSetupService> logger,
        ITelegramBotClientFactory botClientFactory)
    {
        _secretStore = secretStore;
        _logger = logger;
        _botClientFactory = botClientFactory;
    }

    public async Task<bool> IsTokenConfiguredAsync(
        CancellationToken cancellationToken = default)
    {
        var token = await _secretStore.GetSecretAsync(
            SecretKeys.TelegramBotToken,
            cancellationToken);

        return !string.IsNullOrWhiteSpace(token);
    }

    public async Task<string> SetupAsync(
        string token,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            throw new ArgumentException(
                "Telegram bot token cannot be empty.",
                nameof(token));
        }

        token = token.Trim();

        var botClient = _botClientFactory.Create(token);

        try
        {
            var bot = await botClient.GetMe(cancellationToken);

            await _secretStore.SetSecretAsync(
                SecretKeys.TelegramBotToken,
                token,
                cancellationToken);

            _logger.LogInformation(
                "Telegram bot @{Username} connected and token saved.",
                bot.Username);

            return bot.Username ?? string.Empty;
        }
        catch (ApiRequestException exception)
            when (exception.ErrorCode == 409)
        {
            throw new TelegramTokenInUseException(exception);
        }
        catch (ApiRequestException exception)
            when (exception.ErrorCode == 401)
        {
            throw new InvalidOperationException(
                "Invalid Telegram bot token.",
                exception);
        }
    }
    
    public async Task RemoveConfigurationAsync(
        CancellationToken cancellationToken = default)
    {
        await _secretStore.DeleteSecretAsync(
            SecretKeys.TelegramBotToken,
            cancellationToken);

        await _secretStore.DeleteSecretAsync(
            SecretKeys.TelegramAllowedUserId,
            cancellationToken);

        _logger.LogInformation(
            "Telegram bot configuration removed.");
    }
}