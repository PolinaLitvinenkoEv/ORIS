using System;
using System.Collections.Generic;
using System;

namespace MyHttpServer.Models
{
    public class Feedback
    {
        public int id { get; set; }
        public string username { get; set; } = string.Empty;
        public string email { get; set; } = string.Empty;
        public string subject { get; set; } = string.Empty;
        public string message { get; set; } = string.Empty;
        public DateTime createdat { get; set; }
    }
}