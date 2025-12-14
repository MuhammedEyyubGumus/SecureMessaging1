using System;
using System.Net;
using SecureServer.Services;

namespace SecureServer
{
    class Program
    {
        
        static void Main(string[] args)
        {
            Console.Title = "Secure Messaging Server";
            Console.WriteLine("--- Secure Messaging Sunucusu Başlatılıyor ---");

            try
            {
                IPAddress ipAddress = IPAddress.Any;

                
                int port = 9999;

                ServerManager manager = new ServerManager(ipAddress, port);
                manager.StartListening();

                Console.WriteLine("\nSunucuyu kapatmak için ENTER tuşuna basın...");
                Console.ReadLine(); 

                
                manager.StopListening();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Kritik Sunucu Hatası: {ex.Message}");
                Console.ReadLine();
            }
        }
    }
}