using System.Net.Sockets;
using System.Text.Json;
using DotAndGame.Shared;

namespace DotAndGame.Server
{
    public class ClientHandler
    {
        private readonly TcpClient _tcpClient;
        private readonly GameState _gameState;
        private readonly Action<string, GameMessage> _broadcast;
        private readonly Action<ClientHandler> _onDisconnected;
        private readonly StreamReader _reader;
        private readonly StreamWriter _writer;
        public string Id { get; } = Guid.NewGuid().ToString();
        public Player? Player { get; private set; }
        public bool IsJoined { get; private set; } = false;

        public ClientHandler(TcpClient client, GameState state, Action<string, GameMessage> broadcast, Action<ClientHandler> onDisconnected)
        {
            _tcpClient = client;
            _gameState = state;
            _broadcast = broadcast;
            _onDisconnected = onDisconnected;
            var stream = client.GetStream();
            _reader = new StreamReader(stream);
            _writer = new StreamWriter(stream) { AutoFlush = true };
        }

        public async Task HandleAsync()
        {
            try
            {
                string? encryptedJoin = await _reader.ReadLineAsync();
                if (encryptedJoin == null) return;

                string json = CryptoHelper.Decrypt(encryptedJoin);
                var joinMsg = JsonSerializer.Deserialize<GameMessage>(json);

                if (joinMsg?.Type == "Join" && joinMsg.Name != null && joinMsg.Email != null)
                {
                    if (!joinMsg.Email.Contains("@") || !joinMsg.Email.Contains("."))
                    {
                        await SendErrorAsync("Некорректный формат Email. Введите адрес вида user@mail.ru");
                        return;
                    }

                    Player = new Player { Id = Id, Name = joinMsg.Name, Email = joinMsg.Email };
                    if (_gameState.TryAddPlayer(Player))
                    {
                        IsJoined = true;
                        await SendAsync(_gameState.GetFullState());
                        _broadcast(Id, _gameState.GetFullState());
                    }
                    else
                    {
                        if (_gameState.PlayersCount >= 4)
                            await SendErrorAsync("Сервер полон. Подключиться могут только 4 игрока.");
                        else
                            await SendErrorAsync("Это имя уже занято другим игроком. Пожалуйста, выберите другое имя.");
                        return;
                    }
                }

                while (true)
                {
                    string? encryptedMsg = await _reader.ReadLineAsync();
                    if (encryptedMsg == null) break;

                    string decryptedMsg = CryptoHelper.Decrypt(encryptedMsg);
                    var msg = JsonSerializer.Deserialize<GameMessage>(decryptedMsg);

                    if (msg?.Type == "Action" && msg.Action.HasValue)
                    {
                        var state = _gameState.ProcessAction(Id, msg.Action.Value, msg.Name);
                        _broadcast("", state);
                    }
                }
            }
            catch { }
            finally
            {
                if (IsJoined)
                {
                    _gameState.RemovePlayer(Id);
                    _broadcast("", _gameState.GetFullState());
                }
                _tcpClient.Close();
                _onDisconnected(this);
            }
        }

        private async Task SendErrorAsync(string message)
        {
            var errorMsg = new GameMessage { Type = "Error", Name = message };
            await SendAsync(errorMsg);
        }

        public async Task SendAsync(GameMessage message)
        {
            try
            {
                string json = JsonSerializer.Serialize(message);
                string encrypted = CryptoHelper.Encrypt(json);
                await _writer.WriteLineAsync(encrypted);
            }
            catch { }
        }

        public void SendMessage(GameMessage message)
        {
            _ = SendAsync(message);
        }
    }
}