namespace DotAndGame.Shared
{
    public class PendingChoice
    {
        public string Id { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string CardId { get; set; } = string.Empty;
        public string CardTitle { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int Amount { get; set; }
        public List<string> ValidTargetIds { get; set; } = new();
        public string OwnerPlayerId { get; set; } = string.Empty;

        public List<GameCard> MyTradableCards { get; set; } = new();
        public List<GameCard> TargetTradableCards { get; set; } = new();
        public string? SelectedTargetId { get; set; }

        public List<string> SelectableCardIds { get; set; } = new();
        public List<string> SelectableCardTitles { get; set; } = new();
    }
}