namespace MyHttpServer.Models
{
    public class User
    {
        public int id { get; set; }
        public string username { get; set; } = string.Empty;
        public string passwordhash { get; set; } = string.Empty;
        public string role { get; set; } = "User";
        public string email { get; set; } = string.Empty;
        public string? reset_token { get; set; } 
    }
}
