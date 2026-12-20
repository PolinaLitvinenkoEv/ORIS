namespace DotAndGame.Shared
{
    public class GameCard
    {
        public string Id { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public CardType Type { get; set; }
        public int Cost { get; set; }
        public string Description { get; set; } = string.Empty;
        public int DiceNumber { get; set; }
        public int EffectValue { get; set; } = 1;
        public int Remaining { get; set; }
        public string ImagePath { get; set; } = string.Empty;
        public string IconType { get; set; } = string.Empty;
    }
}