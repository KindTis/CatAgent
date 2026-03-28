using CatAgent.Contracts;
using CatAgent.Launcher.Messaging;
using System.IO.Pipes;
using System.Text.Json;

namespace CatAgent.Launcher.Tests;

public class OverlayPipeServerTests
{
    [Fact]
    public async Task OverlayPipeServer_ReplaysLatestMessage_WhenClientReconnects()
    {
        var pipeName = $"catagent-overlay-test-{Guid.NewGuid():N}";
        await using var server = new OverlayPipeServer(pipeName);
        await server.StartAsync();

        var message = OverlayEventMessage.CreateState(
            OverlayState.Active,
            tokenInTotal: 11,
            tokenOutTotal: 22,
            timestamp: DateTimeOffset.Parse("2026-03-29T12:34:56+09:00"));
        await server.PublishAsync(message);

        var firstLine = await ReadOneLineAsync(pipeName);
        var secondLine = await ReadOneLineAsync(pipeName);
        var expected = JsonSerializer.Serialize(message);

        Assert.Equal(expected, firstLine);
        Assert.Equal(expected, secondLine);
    }

    private static async Task<string?> ReadOneLineAsync(string pipeName)
    {
        await using var client = new NamedPipeClientStream(
            ".",
            pipeName,
            PipeDirection.In,
            PipeOptions.Asynchronous);
        await client.ConnectAsync(2_000);

        using var reader = new StreamReader(client);
        return await reader.ReadLineAsync();
    }
}
