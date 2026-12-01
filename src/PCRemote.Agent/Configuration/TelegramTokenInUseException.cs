namespace PCRemote.Agent.Configuration;

/// <summary>
/// Telegram rejected the bot token because another instance is already
/// polling with it (getUpdates returned 409 Conflict).
/// </summary>
public sealed class TelegramTokenInUseException : Exception
{
    public TelegramTokenInUseException(Exception innerException)
        : base(
            "The Telegram bot token is already in use by another instance.",
            innerException)
    {
    }
}
