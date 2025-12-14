using System.Collections.Generic;

namespace SecureServer.Models
{
    public class User
    {
        public string Username { get; set; } = string.Empty;
        public string SecretKey { get; set; } = string.Empty;

       
        public List<byte[]> Mailbox { get; set; } = new List<byte[]>();
    }
}