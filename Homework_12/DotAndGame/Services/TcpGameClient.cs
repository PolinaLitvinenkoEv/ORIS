using System.Net.Sockets;
using System.Text.Json;
using DotAndGame.Shared;

namespace DotAndGame.Services;

public sealed class TcpGameClient : IDisposable
{
    private TcpClient? _client;
    private StreamReader? _reader;
    private StreamWriter? _writer;

    public event Action<GameMessage>? MessageReceived;

    public async Task ConnectAsync(string host, int port, string userName)
    {
        if (_client is not null)
            throw new InvalidOperationException("Клиент уже подключён.");

        var client = new TcpClient();
        try
        {
            await client.ConnectAsync(host, port);
            NetworkStream stream = client.GetStream();
            var reader = new StreamReader(stream);
            var writer = new StreamWriter(stream) { AutoFlush = true };

            _client = client;
            _reader = reader;
            _writer = writer;

            var joinMsg = new GameMessage { Type = "Join", Name = userName };
            await writer.WriteLineAsync(JsonSerializer.Serialize(joinMsg));

            _ = ReceiveMessagesAsync();
        }
        catch
        {
            client.Dispose();
            throw;
        }
    }

    public async Task SendPointAsync(float x, float y)
    {
        if (_writer is null) return;
        var msg = new GameMessage { Type = "PlacePoint", X = x, Y = y };
        await _writer.WriteLineAsync(JsonSerializer.Serialize(msg));
    }

    private async Task ReceiveMessagesAsync()
    {
        try
        {
            while (_reader is not null)
            {
                string? json = await _reader.ReadLineAsync();
                if (json is null) break;

                var msg = JsonSerializer.Deserialize<GameMessage>(json);
                if (msg is not null)
                {
                    MessageReceived?.Invoke(msg);
                }
            }
        }
        catch (IOException) { }
        catch (ObjectDisposedException) { }
    }

    public void Dispose()
    {
        _reader?.Dispose();
        _writer?.Dispose();
        _client?.Dispose();
        _reader = null;
        _writer = null;
        _client = null;
    }
}