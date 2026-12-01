using PCRemote.Agent.Telegram;
using Telegram.Bot;

namespace PCRemote.Tests.TestDoubles;

public sealed class StubTelegramBotClientFactory : ITelegramBotClientFactory
{
    private readonly ITelegramBotClient _client;

    public StubTelegramBotClientFactory(ITelegramBotClient client)
    {
        _client = client;
    }

    public ITelegramBotClient Create(string token) => _client;
}
