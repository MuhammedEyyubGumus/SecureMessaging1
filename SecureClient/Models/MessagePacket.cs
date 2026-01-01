using System;

namespace SecureServer.Models 
{ 
    public class MessagePacket
    {
        
        public enum PacketType
        {
            Register = 0,       
            SendMessage = 1,    
            MailboxCheck = 2,   
            Acknowledge = 3,    
            Error = 4           
        }

        public PacketType Type { get; set; }
        public string Sender { get; set; } = string.Empty;
        public string Receiver { get; set; } = string.Empty;
        public byte[] Content { get; set; }
        public byte[] ImageBytes { get; set; }
        public string MetaData { get; set; } = string.Empty;

        
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }
}