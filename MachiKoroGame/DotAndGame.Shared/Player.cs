namespace DotAndGame.Shared
{
    public class Player
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public int Coins { get; set; } = 3;
        public int LandmarksBuilt { get; set; } = 0;
        public string Color { get; set; } = "#4d96ff";
        public List<string> OwnedCardIds { get; set; } = new();
        public List<string> ClosedCards { get; set; } = new();
        public int VentureFundCoins { get; set; } = 0;
    }
}