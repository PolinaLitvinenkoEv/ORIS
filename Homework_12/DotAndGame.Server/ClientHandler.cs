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
        private StreamReader _reader;
        private StreamWriter _writer;
        public string Id { get; } = Guid.NewGuid().ToString();
        public Player? Player { get; private set; }

        public ClientHandler(TcpClient client, GameState state, Action<string, GameMessage> broadcast)
        {
            _tcpClient = client;
            _gameState = state;
            _broadcast = broadcast;
            var stream = client.GetStream();
            _reader = new StreamReader(stream);
            _writer = new StreamWriter(stream) { AutoFlush = true };
        }

        public async Task HandleAsync()
        {
            try
            {
                string? json = await _reader.ReadLineAsync();
                if (json == null) return;

                var joinMsg = JsonSerializer.Deserialize<GameMessage>(json);
                if (joinMsg?.Type == "Join" && joinMsg.Name != null)
                {
                    Player = new Player { Id = Id, Name = joinMsg.Name };
                    _gameState.AddPlayer(Player);

                    await _writer.WriteLineAsync(JsonSerializer.Serialize(_gameState.GetSnapshot()));

                    _broadcast(Id, _gameState.GetPlayersUpdate());
                }
                while (true)
                {
                    json = await _reader.ReadLineAsync();
                    if (json == null) break;

                    var msg = JsonSerializer.Deserialize<GameMessage>(json);
                    if (msg?.Type == "PlacePoint")
                    {
                        var point = new GamePoint
                        {
                            X = msg.X,
                            Y = msg.Y,
                            PlayerId = Id,
                            Color = Player!.Color
                        };
                        _gameState.AddPoint(point);

                        var pointMsg = new GameMessage
                        {
                            Type = "PointAdded",
                            X = point.X,
                            Y = point.Y,
                            PlayerId = point.PlayerId,
                            Color = point.Color
                        };
                        _broadcast("", pointMsg); 
                    }
                }
            }
            catch (Exception) { }
            finally
            {
                _gameState.RemovePlayer(Id);
                _broadcast(Id, _gameState.GetPlayersUpdate());
                _tcpClient.Close();
            }
        }
        public void SendMessage(string json)
        {
            try
            {
                _writer.WriteLine(json);
            }
            catch (Exception)
            {
            }
        }
    }
}