using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using DotAndGame.Shared;

namespace DotAndGame.Services
{
    public class TcpGameClient
    {
        private TcpClient? _tcpClient;
        private StreamReader? _reader;
        private StreamWriter? _writer;

        public event Action<GameMessage>? MessageReceived;

        public async Task ConnectAsync(string ip, int port, string name, string email)
        {
            _tcpClient = new TcpClient();
            await _tcpClient.ConnectAsync(ip, port);
            var stream = _tcpClient.GetStream();
            _reader = new StreamReader(stream, Encoding.UTF8);
            _writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };

            var joinMsg = new GameMessage { Type = "Join", Name = name, Email = email };
            await SendAsync(joinMsg);

            _ = Task.Run(ListenAsync);
        }

        private async Task ListenAsync()
        {
            try
            {
                while (_tcpClient?.Connected == true)
                {
                    string? encryptedLine = await _reader!.ReadLineAsync();
                    if (encryptedLine == null) break;

                    string json = CryptoHelper.Decrypt(encryptedLine);
                    if (string.IsNullOrEmpty(json)) continue;

                    var msg = JsonSerializer.Deserialize<GameMessage>(json);
                    if (msg != null) MessageReceived?.Invoke(msg);
                }
            }
            catch { }
        }

        private async Task SendAsync(GameMessage msg)
        {
            if (_writer == null) return;
            string json = JsonSerializer.Serialize(msg);
            string encrypted = CryptoHelper.Encrypt(json);
            await _writer.WriteLineAsync(encrypted);
        }

       

        public async Task SendEndTurnAsync() => await SendActionAsync("EndTurn");
        public async Task SendBuyCardAsync(string cardId) => await SendActionAsync("BuyCard", cardId);
        public async Task SendBuildLandmarkAsync(string cardId) => await SendActionAsync("BuildLandmark", cardId);
        public async Task SendActionAsync(string actionType, string? targetId = null)
             => await SendAsync(new GameMessage { Type = "Action", Action = Enum.Parse<ActionType>(actionType), Name = targetId });
        public void Disconnect()
        {
            try
            {
                _reader?.Close();
                _writer?.Close();
                _tcpClient?.Close();
                _tcpClient?.Dispose();
                _tcpClient = null;
            }
            catch { }
        }
    }
}