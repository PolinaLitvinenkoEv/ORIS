namespace MyHttpServer.Models
{
    public class Coin
    {
        public int id { get; set; }
        public int value { get; set; }
        public string title { get; set; } = string.Empty;
        public string frontimage { get; set; } = string.Empty;
        public string backimage { get; set; } = string.Empty;
    }
}
