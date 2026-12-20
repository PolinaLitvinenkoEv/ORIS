namespace DotAndGame.Shared
{
    public class GameMessage
    {
        public string Type { get; set; } = string.Empty;
        public string? Name { get; set; }
        public string? Email { get; set; }
        public List<Player>? Players { get; set; }
        public int CurrentPlayerIndex { get; set; }
        public int DiceResult { get; set; }
        public int DiceRoll { get; set; }
        public bool IsGameOver { get; set; }
        public string? WinnerName { get; set; }
        public ActionType? Action { get; set; }
        public List<GameCard>? MarketCards { get; set; }
        public bool HasRolledThisTurn { get; set; }
        public bool HasBoughtThisTurn { get; set; }
        public bool CanReroll { get; set; }
        public PendingChoice? PendingChoice { get; set; }
        public string? Notification { get; set; }
        public bool HasContributedToVentureFundThisTurn { get; set; }
    }
}