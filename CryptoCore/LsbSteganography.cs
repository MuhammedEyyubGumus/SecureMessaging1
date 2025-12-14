using System;
using System.Drawing;
using System.Text;

namespace CryptoCore
{
    public class LsbSteganography
    {
        private const int LengthInfoBits = 32;

        public static Bitmap EmbedKey(Bitmap carrierImage, string password)
        {
            
            if (string.IsNullOrEmpty(password)) password = "default_key";

            byte[] keyBytes = Encoding.UTF8.GetBytes(password);
            byte[] lengthBytes = BitConverter.GetBytes(keyBytes.Length);

            byte[] dataToEmbed = new byte[lengthBytes.Length + keyBytes.Length];
            Buffer.BlockCopy(lengthBytes, 0, dataToEmbed, 0, lengthBytes.Length);
            Buffer.BlockCopy(keyBytes, 0, dataToEmbed, lengthBytes.Length, keyBytes.Length);

            
            long totalPixels = carrierImage.Width * carrierImage.Height;
            if (totalPixels * 3 < dataToEmbed.Length * 8)
                throw new Exception("Resim bu şifreyi gizlemek için çok küçük.");

            int dataByteIndex = 0;
            int dataBitIndex = 0;

            for (int y = 0; y < carrierImage.Height; y++)
            {
                for (int x = 0; x < carrierImage.Width; x++)
                {
                    if (dataByteIndex >= dataToEmbed.Length) return carrierImage;

                    Color pixel = carrierImage.GetPixel(x, y);
                    int r = pixel.R, g = pixel.G, b = pixel.B;

                    
                    if (dataByteIndex < dataToEmbed.Length)
                    {
                        int bit = (dataToEmbed[dataByteIndex] >> dataBitIndex) & 1;
                        r = (r & 0xFE) | bit;
                        IncrementIndex(ref dataByteIndex, ref dataBitIndex);
                    }
                    
                    if (dataByteIndex < dataToEmbed.Length)
                    {
                        int bit = (dataToEmbed[dataByteIndex] >> dataBitIndex) & 1;
                        g = (g & 0xFE) | bit;
                        IncrementIndex(ref dataByteIndex, ref dataBitIndex);
                    }
                    
                    if (dataByteIndex < dataToEmbed.Length)
                    {
                        int bit = (dataToEmbed[dataByteIndex] >> dataBitIndex) & 1;
                        b = (b & 0xFE) | bit;
                        IncrementIndex(ref dataByteIndex, ref dataBitIndex);
                    }

                    carrierImage.SetPixel(x, y, Color.FromArgb(pixel.A, r, g, b));
                }
            }
            return carrierImage;
        }

        public static string ExtractKey(Bitmap embeddedImage)
        {
            try
            {
                int dataLength = 0;
                int lengthBitsRead = 0;
                byte[] extractedBytes = null;
                int dataByteIndex = 0;
                int dataBitIndex = 0;
                bool readingLength = true;

                for (int y = 0; y < embeddedImage.Height; y++)
                {
                    for (int x = 0; x < embeddedImage.Width; x++)
                    {
                        Color pixel = embeddedImage.GetPixel(x, y);
                        int[] channels = { pixel.R, pixel.G, pixel.B };

                        foreach (int colorVal in channels)
                        {
                            int lsb = colorVal & 1;

                            if (readingLength)
                            {
                                dataLength |= (lsb << lengthBitsRead);
                                lengthBitsRead++;

                                if (lengthBitsRead == LengthInfoBits)
                                {
                                    readingLength = false;
                                    
                                    if (dataLength <= 0 || dataLength > 1000) return "";
                                    extractedBytes = new byte[dataLength];
                                }
                            }
                            else
                            {
                                if (extractedBytes != null && dataByteIndex < dataLength)
                                {
                                    extractedBytes[dataByteIndex] |= (byte)(lsb << dataBitIndex);
                                    IncrementIndex(ref dataByteIndex, ref dataBitIndex);
                                }
                                else
                                {
                                    goto Finished;
                                }
                            }
                        }
                    }
                }

            Finished:
                
                if (extractedBytes == null) return "";
                return Encoding.UTF8.GetString(extractedBytes);
            }
            catch
            {
                return ""; 
            }
        }

        private static void IncrementIndex(ref int byteIndex, ref int bitIndex)
        {
            bitIndex++;
            if (bitIndex == 8) { bitIndex = 0; byteIndex++; }
        }
    }
}