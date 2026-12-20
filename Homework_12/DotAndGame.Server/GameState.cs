using DotAndGame.Shared;

namespace DotAndGame.Server
{
    public class GameState
    {
        private readonly object _lock = new object();
        private readonly List<Player> _players = new();
        private readonly List<GamePoint> _points = new();
        private readonly string[] _palette = { "#E74C3C", "#3498DB", "#2ECC71", "#9B59B6", "#F39C12", "#1ABC9C" };
        private int _colorIndex = 0;

        public void AddPlayer(Player player)
        {
            lock (_lock)
            {
                player.Color = _palette[_colorIndex % _palette.Length];
                _colorIndex++;
                _players.Add(player);
            }
        }

        public void RemovePlayer(string playerId)
        {
            lock (_lock)
            {
                var player = _players.FirstOrDefault(p => p.Id == playerId);
                if (player != null) _players.Remove(player);
                if (_players.Count == 0)
                {
                    _points.Clear();
                    _colorIndex = 0;
                }
            }
        }

        public void AddPoint(GamePoint point)
        {
            lock (_lock)
            {
                _points.Add(point);
            }
        }

        public GameMessage GetSnapshot()
        {
            lock (_lock)
            {
                return new GameMessage
                {
                    Type = "GameState",
                    Players = _players.ToList(),
                    Points = _points.ToList()
                };
            }
        }

        public GameMessage GetPlayersUpdate()
        {
            lock (_lock)
            {
                return new GameMessage
                {
                    Type = "Players",
                    Players = _players.ToList()
                };
            }
        }

        public string GetPlayerIdByConnectionId(string connectionId)
        {
            lock (_lock)
            {
                return connectionId;
            }
        }
    }
}