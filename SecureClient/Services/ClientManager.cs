using System;
using System.Drawing;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using CryptoCore;
using SecureServer.Models;

namespace SecureClient.Services
{
    public class ClientManager
    {
        private const string ServerIp = "127.0.0.1";
      
        private const int ServerPort = 9999;

        public string? Username { get; private set; }
        private string? _secretKey;

        public ClientManager() { }

        
        private async Task<TcpClient> GetConnectedClient()
        {
            var client = new TcpClient();
            await client.ConnectAsync(ServerIp, ServerPort);
            return client;
        }

        private async Task SendPacketAsync(NetworkStream stream, MessagePacket packet)
        {
            var jsonString = JsonSerializer.Serialize(packet);
            var buffer = Encoding.UTF8.GetBytes(jsonString);
            await stream.WriteAsync(BitConverter.GetBytes(buffer.Length), 0, 4);
            await stream.WriteAsync(buffer, 0, buffer.Length);
        }

        private async Task<MessagePacket?> ReadPacketAsync(NetworkStream stream)
        {
            try
            {
                byte[] lengthBuffer = new byte[4];
                int bytesRead = await stream.ReadAsync(lengthBuffer, 0, 4);
                if (bytesRead == 0) return null;

                int packetLength = BitConverter.ToInt32(lengthBuffer, 0);
                byte[] packetBuffer = new byte[packetLength];

                int totalBytesRead = 0;
                while (totalBytesRead < packetLength)
                {
                    bytesRead = await stream.ReadAsync(packetBuffer, totalBytesRead, packetLength - totalBytesRead);
                    if (bytesRead == 0) return null;
                    totalBytesRead += bytesRead;
                }

                var jsonString = Encoding.UTF8.GetString(packetBuffer);
                return JsonSerializer.Deserialize<MessagePacket>(jsonString);
            }
            catch { return null; }
        }

        private async Task<(bool success, string metaData, byte[]? content)> SendAndReceivePacket(MessagePacket request)
        {
            try
            {
                using (var client = await GetConnectedClient())
                using (var stream = client.GetStream())
                {
                    await SendPacketAsync(stream, request);
                    var response = await ReadPacketAsync(stream);

                    if (response != null)
                    {
                        string msg = response.MetaData ?? "";

                        
                        bool isSuccess = (response.Type == MessagePacket.PacketType.Acknowledge) ||
                                         (response.Type == MessagePacket.PacketType.MailboxCheck) ||
                                         msg.Contains("Başarılı", StringComparison.OrdinalIgnoreCase) ||
                                         msg.Contains("Oturum", StringComparison.OrdinalIgnoreCase) ||
                                         msg.Contains("iletildi", StringComparison.OrdinalIgnoreCase) ||
                                         msg.Contains("yeni mesaj", StringComparison.OrdinalIgnoreCase);

                        return (isSuccess, msg, response.Content);
                    }
                    return (false, "Sunucudan yanıt gelmedi.", null);
                }
            }
            catch (Exception ex)
            {
                return (false, $"Bağlantı Hatası: {ex.Message}", null);
            }
        }

        
        public async Task<(bool success, string message)> Register(string username, string password, Image carrierImage)
        {
            return await Task.Run(async () =>
            {
                try
                {
                    if (carrierImage == null) return (false, "Resim seçilmedi.");
                    Bitmap carrierBitmap = new Bitmap(carrierImage);
                    Bitmap embeddedBitmap = LsbSteganography.EmbedKey(carrierBitmap, password);

                    byte[] imageBytesWithKey;
                    using (MemoryStream ms = new MemoryStream())
                    {
                        embeddedBitmap.Save(ms, System.Drawing.Imaging.ImageFormat.Bmp);
                        imageBytesWithKey = ms.ToArray();
                    }

                    var result = await SendAndReceivePacket(new MessagePacket
                    {
                        Type = MessagePacket.PacketType.Register,
                        Sender = username,
                        ImageBytes = imageBytesWithKey
                    });

                    if (result.success)
                    {
                        this.Username = username;
                        this._secretKey = password;
                        return (true, result.metaData);
                    }
                    return (false, result.metaData);
                }
                catch (Exception ex) { return (false, "Kayıt Hatası: " + ex.Message); }
            });
        }

        public async Task<(bool success, string message)> SendMessage(string receiver, string message)
        {
            if (string.IsNullOrEmpty(this.Username) || string.IsNullOrEmpty(this._secretKey))
                return (false, "Önce sisteme kayıt olmalısınız.");

            try
            {
                byte[] encryptedContent = DesEncryption.Encrypt(message, this._secretKey);

                var result = await SendAndReceivePacket(new MessagePacket
                {
                    Type = MessagePacket.PacketType.SendMessage,
                    Sender = this.Username,
                    Receiver = receiver,
                    Content = encryptedContent
                });

                return (result.success, result.metaData);
            }
            catch (Exception ex) { return (false, "Şifreleme hatası: " + ex.Message); }
        }

        public async Task<(bool success, string message, string? plainMessage)> CheckMailbox()
        {
            if (string.IsNullOrEmpty(this.Username) || string.IsNullOrEmpty(this._secretKey))
                return (false, "Önce sisteme kayıt olmalısınız.", null);

            var result = await SendAndReceivePacket(new MessagePacket
            {
                Type = MessagePacket.PacketType.MailboxCheck,
                Sender = this.Username
            });

            if (result.success && result.content != null && result.content.Length > 0)
            {
                try
                {
                    string plainMessage = DesEncryption.Decrypt(result.content, this._secretKey);
                    return (true, result.metaData, plainMessage);
                }
                catch
                {
                    
                    return (true, "Mesaj geldi ama şifresi çözülemedi (Yanlış resim/anahtar).", null);
                }
            }

            return (result.success, result.metaData, null);
        }
    }
}