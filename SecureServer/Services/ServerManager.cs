using CryptoCore;
using SecureServer.Models;
using System.Drawing;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.IO;

namespace SecureServer.Services
{
    public class ServerManager
    {
        private static readonly Dictionary<string, User> RegisteredUsers = new Dictionary<string, User>(StringComparer.OrdinalIgnoreCase);
        private readonly TcpListener _listener;
        private bool _isRunning = false;

        public ServerManager(IPAddress ip, int port)
        {
            _listener = new TcpListener(ip, port);
        }

        public void StartListening()
        {
            try
            {
                _listener.Start();
                _isRunning = true;
                Console.WriteLine($"[INFO] Sunucu Başlatıldı: {_listener.LocalEndpoint}");
                Task.Run(() => ListenForClients());
            }
            catch (Exception ex) { Console.WriteLine($"[FATAL] {ex.Message}"); }
        }
        // ServerManager sınıfının içine ekle
        public void ShowActiveUsers()
        {
            Console.WriteLine("\n--- Kayıtlı/Aktif Kullanıcılar ---");
            lock (RegisteredUsers)
            {
                if (RegisteredUsers.Count == 0)
                {
                    Console.WriteLine("Hiçbir kullanıcı yok.");
                }
                else
                {
                    foreach (var user in RegisteredUsers)
                    {
                        // Mailbox'taki bekleyen mesaj sayısını da gösterelim (Madde 6-7 için kanıt olur)
                        Console.WriteLine($"- Kullanıcı: {user.Key} | Bekleyen Mesaj: {user.Value.Mailbox.Count}");
                    }
                }
            }
            Console.WriteLine("----------------------------------\n");
        }
        public void StopListening()
        {
            _isRunning = false;
            _listener.Stop();
            Console.WriteLine("[INFO] Sunucu durduruldu.");
        }

        private async Task ListenForClients()
        {
            while (_isRunning)
            {
                try
                {
                    TcpClient client = await _listener.AcceptTcpClientAsync();
                    _ = Task.Run(() => HandleClient(client));
                }
                catch { break; }
            }
        }

        private async Task HandleClient(TcpClient client)
        {
            using (client)
            using (var stream = client.GetStream())
            {
                try
                {
                    MessagePacket packet = await ReadPacketAsync(stream);
                    if (packet != null)
                    {
                        MessagePacket response = CreateResponse(packet);
                        await SendPacketAsync(stream, response);
                    }
                }
                catch (Exception ex) { Console.WriteLine($"[ERROR] Bağlantı hatası: {ex.Message}"); }
            }
        }

        private MessagePacket CreateResponse(MessagePacket packet)
        {
            Console.WriteLine($"[LOG] İstek: {packet.Type} -> {packet.Sender}");

            try
            {
                switch (packet.Type)
                {
                    case MessagePacket.PacketType.Register:
                        return HandleRegistration(packet);

                    case MessagePacket.PacketType.SendMessage:
                        return HandleMessaging(packet);

                    case MessagePacket.PacketType.MailboxCheck:
                        return HandleMailbox(packet);

                    default:
                        return ErrorPacket("Bilinmeyen işlem.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[CRITICAL] {ex.Message}");
                return ErrorPacket($"Sunucu Hatası: {ex.Message}");
            }
        }

        private MessagePacket HandleRegistration(MessagePacket packet)
        {
            if (string.IsNullOrEmpty(packet.Sender)) return ErrorPacket("İsim boş olamaz.");
            if (packet.ImageBytes == null) return ErrorPacket("Resim yok.");

            lock (RegisteredUsers)
            {
                if (RegisteredUsers.ContainsKey(packet.Sender))
                {
                    Console.WriteLine($"[INFO] {packet.Sender} tekrar giriş yaptı.");
                    return SuccessPacket("Kullanıcı zaten kayıtlı (Oturum güncellendi).");
                }

                try
                {
                    using (var ms = new MemoryStream(packet.ImageBytes))
                    using (var bmp = new Bitmap(ms))
                    {
                        string key = LsbSteganography.ExtractKey(bmp);
                        if (string.IsNullOrEmpty(key)) return ErrorPacket("Resimden şifre okunamadı.");

                        var user = new User { Username = packet.Sender, SecretKey = key, Mailbox = new List<byte[]>() };
                        RegisteredUsers.Add(packet.Sender, user);

                        Console.WriteLine($"[KAYIT] {packet.Sender} başarıyla eklendi.");
                        return SuccessPacket("Kayıt Başarılı. Oturum açıldı.");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[BMP ERROR] {ex.Message}");
                    return ErrorPacket("Resim formatı geçersiz (Sunucu Hatası).");
                }
            }
        }

        private MessagePacket HandleMessaging(MessagePacket packet)
        {
            lock (RegisteredUsers)
            {
                if (!RegisteredUsers.ContainsKey(packet.Sender)) return ErrorPacket("Önce kayıt olun.");
                if (!RegisteredUsers.ContainsKey(packet.Receiver)) return ErrorPacket("Alıcı bulunamadı.");

                try
                {
                    var sender = RegisteredUsers[packet.Sender];
                    var receiver = RegisteredUsers[packet.Receiver];

                    string plain = DesEncryption.Decrypt(packet.Content, sender.SecretKey);
                    byte[] encrypted = DesEncryption.Encrypt(plain, receiver.SecretKey);

                    receiver.Mailbox.Add(encrypted);

                    
                    Console.WriteLine($"[MESAJ] {packet.Sender} -> {packet.Receiver} gönderdi.");
                    Console.WriteLine($"[DEBUG] {packet.Receiver} kullanıcısının kutusunda {receiver.Mailbox.Count} mesaj var.");

                    return SuccessPacket("Mesaj iletildi.");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[CRYPT ERROR] {ex.Message}");
                    return ErrorPacket("Şifreleme hatası.");
                }
            }
        }

        private MessagePacket HandleMailbox(MessagePacket packet)
        {
            lock (RegisteredUsers)
            {
                if (!RegisteredUsers.ContainsKey(packet.Sender)) return ErrorPacket("Kayıtlı değilsiniz.");

                var user = RegisteredUsers[packet.Sender];
                Console.WriteLine($"[CHECK] {packet.Sender} kutusuna bakıyor. Adet: {user.Mailbox.Count}");

                if (user.Mailbox.Count > 0)
                {
                    var msg = user.Mailbox[0];
                    user.Mailbox.RemoveAt(0);

                    return new MessagePacket
                    {
                        Type = MessagePacket.PacketType.MailboxCheck,
                        Content = msg,
                        MetaData = "Yeni mesaj var."
                    };
                }
                return SuccessPacket("Gelen kutusu boş.");
            }
        }

        private MessagePacket SuccessPacket(string msg)
        {
            return new MessagePacket { Type = MessagePacket.PacketType.Acknowledge, MetaData = msg };
        }

        private MessagePacket ErrorPacket(string msg)
        {
            return new MessagePacket { Type = MessagePacket.PacketType.Error, MetaData = msg };
        }

        private async Task SendPacketAsync(NetworkStream stream, MessagePacket packet)
        {
            var json = JsonSerializer.Serialize(packet);
            var buffer = Encoding.UTF8.GetBytes(json);
            await stream.WriteAsync(BitConverter.GetBytes(buffer.Length), 0, 4);
            await stream.WriteAsync(buffer, 0, buffer.Length);
        }

        private async Task<MessagePacket> ReadPacketAsync(NetworkStream stream)
        {
            byte[] lenBuf = new byte[4];
            int r = await stream.ReadAsync(lenBuf, 0, 4);
            if (r == 0) return null;
            int size = BitConverter.ToInt32(lenBuf, 0);
            byte[] buffer = new byte[size];
            int total = 0;
            while (total < size) { total += await stream.ReadAsync(buffer, total, size - total); }
            return JsonSerializer.Deserialize<MessagePacket>(Encoding.UTF8.GetString(buffer));
        }
    }
}