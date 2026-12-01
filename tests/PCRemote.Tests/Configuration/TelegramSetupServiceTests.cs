
using Microsoft.Extensions.Logging.Abstractions;
using PCRemote.Agent.Configuration;
using PCRemote.Agent.Telegram;
using PCRemote.Tests.TestDoubles;

namespace PCRemote.Tests.Configuration;

public class TelegramSetupServiceTests
{
    private readonly FakeSecretStore _secretStore = new();

    private TelegramSetupService CreateService(
        ITelegramBotClientFactory? botClientFactory = null)
    {
        return new TelegramSetupService(
            _secretStore,
            NullLogger<TelegramSetupService>.Instance,
            botClientFactory ?? new StubTelegramBotClientFactory(
                new FakeTelegramBotClient()));
    }

    [Fact]
    public async Task IsTokenConfiguredAsync_WhenTokenMissing_ShouldReturnFalse()
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = await service.IsTokenConfiguredAsync();

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task IsTokenConfiguredAsync_WhenTokenExists_ShouldReturnTrue()
    {
        // Arrange
        await _secretStore.SetSecretAsync(
            SecretKeys.TelegramBotToken,
            "test-token");

        var service = CreateService();

        // Act
        var result = await service.IsTokenConfiguredAsync();

        // Assert
        Assert.True(result);
    }

    [Fact]
    public async Task RemoveConfigurationAsync_ShouldDeleteTelegramSecrets()
    {
        // Arrange
        await _secretStore.SetSecretAsync(
            SecretKeys.TelegramBotToken,
            "test-token");

        await _secretStore.SetSecretAsync(
            SecretKeys.TelegramAllowedUserId,
            "123456");

        var service = CreateService();

        // Act
        await service.RemoveConfigurationAsync();

        // Assert
        Assert.False(await service.IsTokenConfiguredAsync());

        Assert.Null(await _secretStore.GetSecretAsync(
            SecretKeys.TelegramAllowedUserId));
    }

    [Fact]
    public async Task SetupAsync_WhenTokenIsEmpty_ShouldThrowArgumentException()
    {
        // Arrange
        var service = CreateService();

        // Act
        var action = () => service.SetupAsync(" ");

        // Assert
        await Assert.ThrowsAsync<ArgumentException>(action);
    }

    [Fact]
    public async Task SetupAsync_WhenTokenIsValid_ShouldSaveToken()
    {
        // Arrange
        var service = CreateService();

        // Act
        var username = await service.SetupAsync("123456:TEST_TOKEN");

        // Assert
        Assert.Equal("pcremote_test_bot", username);
        Assert.Equal(
            "123456:TEST_TOKEN",
            await _secretStore.GetSecretAsync(SecretKeys.TelegramBotToken));
    }

    [Fact]
    public async Task SetupAsync_WhenTelegramReportsConflict_ShouldThrowAndNotSaveToken()
    {
        // Arrange
        using var factory = new TestTelegramBotClientFactory(
            new TelegramApiErrorHandler(
                409,
                "Conflict: terminated by other getUpdates request"));

        var service = CreateService(factory);

        // Act
        var action = () => service.SetupAsync("123456:TEST_TOKEN");

        // Assert
        await Assert.ThrowsAsync<TelegramTokenInUseException>(action);
        Assert.Null(await _secretStore.GetSecretAsync(SecretKeys.TelegramBotToken));
    }
}
