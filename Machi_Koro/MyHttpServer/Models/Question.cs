using System;

namespace MyHttpServer.Models
{
    public class Question
    {
        public int id { get; set; }
        public string username { get; set; } = string.Empty;
        public string email { get; set; } = string.Empty;
        public string message { get; set; } = string.Empty;
        public string answer { get; set; } = string.Empty; 
        public DateTime createdat { get; set; }
    }
}