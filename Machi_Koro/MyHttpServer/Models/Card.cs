namespace MyHttpServer.Models
{
    public class Card
    {
        public int id { get; set; }
        public string title { get; set; } = string.Empty;
        public string type { get; set; } = string.Empty;
        public string typename { get; set; } = string.Empty;
        public string imagepath { get; set; } = string.Empty;
        public string backimage { get; set; } = string.Empty; 
        public int cost { get; set; }
        public string effect { get; set; } = string.Empty;
    }
}
