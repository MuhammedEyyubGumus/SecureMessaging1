using System;
using System.Drawing;
using System.Windows.Forms;
using SecureClient.Services;

namespace SecureClient
{
    public partial class Form1 : Form
    {
        private ClientManager _clientManager = null;
        private Image _selectedImage = null;

        public Form1()
        {
            InitializeComponent();
            LogMessage("Ýstemci Uygulamasý Baþlatýldý. Lütfen kayýt olun.");
        }

        private void LogMessage(string message)
        {
            if (richTextBoxLog != null)
            {
                richTextBoxLog.AppendText($"{DateTime.Now.ToShortTimeString()} - {message}\n");
                richTextBoxLog.ScrollToCaret();
            }
            System.Diagnostics.Debug.WriteLine($"[LOG] [CLIENT] {message}");
        }

       

        private void btnSelectImage_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = "Görüntü Dosyalarý|*.bmp;*.png;*.jpg;*.jpeg";
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        _selectedImage = Image.FromFile(ofd.FileName);
                        if (pictureBoxCarrier != null)
                        {
                            pictureBoxCarrier.Image = (Image)_selectedImage.Clone();
                        }
                        LogMessage($"Resim Seçildi: {ofd.FileName}");
                    }
                    catch (Exception ex)
                    {
                        LogMessage($"Resim yükleme hatasý: {ex.Message}");
                        _selectedImage = null;
                    }
                }
            }
        }

        private async void btnRegister_Click(object sender, EventArgs e)
        {
            if (_clientManager == null) _clientManager = new ClientManager();

            string username = txtUsername.Text.Trim();
            string password = txtPassword.Text.Trim();

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password) || _selectedImage == null)
            {
                LogMessage("Hata: Kayýt için tüm alanlar doldurulmalý ve resim seçilmelidir.");
                return;
            }

            LogMessage($"Kayýt iþlemi baþlatýlýyor: {username}");

            
            var registerResult = await _clientManager.Register(username, password, _selectedImage);

            
            if (registerResult.success)
            {
                LogMessage($"BAÞARILI: {registerResult.message} - Oturum: {username} olarak ayarlandý.");
                txtUsername.Enabled = false;
                txtPassword.Enabled = false;
                btnRegister.Enabled = false;
                btnRegister.Text = "Oturum Açýldý";
            }
            else
            {
                LogMessage($"HATA: {registerResult.message}");
                _clientManager = null;
            }
        }
       

        private async void btnSendMessage_Click(object sender, EventArgs e)
        {
            if (_clientManager == null || string.IsNullOrEmpty(_clientManager.Username))
            {
                LogMessage("Hata: Mesaj göndermek için önce sisteme kayýt olmalýsýnýz.");
                return;
            }

            string receiver = txtReceiver.Text.Trim();
            string message = txtMessageContent.Text;

            if (string.IsNullOrEmpty(receiver) || string.IsNullOrEmpty(message))
            {
                LogMessage("Alýcý adý ve mesaj içeriði boþ olamaz.");
                return;
            }

            LogMessage($"Mesaj gönderiliyor: {_clientManager.Username} -> {receiver}");

            
            var sendResult = await _clientManager.SendMessage(receiver, message);

            if (sendResult.success)
            {
                LogMessage($"BAÞARILI: {sendResult.message}");
                txtMessageContent.Clear();
            }
            else
            {
                LogMessage($"HATA: {sendResult.message}");
            }
        }

        private async void btnCheckMailbox_Click(object sender, EventArgs e)
        {
            if (_clientManager == null || string.IsNullOrEmpty(_clientManager.Username))
            {
                LogMessage("HATA: Gelen kutusunu kontrol etmek için önce sisteme kayýt olmalýsýnýz.");
                return;
            }

            LogMessage("Gelen kutusu kontrol ediliyor...");

            var result = await _clientManager.CheckMailbox();

            if (result.success)
            {
                if (!string.IsNullOrEmpty(result.plainMessage))
                {
                    LogMessage("--- YENÝ MESAJ ALINDI ---");
                    LogMessage($"Deþifrelenmiþ Mesaj: {result.plainMessage}");
                }
                else
                {
                    LogMessage("Gelen kutunuzda bekleyen yeni mesaj yok.");
                }
            }
            else
            {
                LogMessage($"HATA: Gelen kutusu kontrolü baþarýsýz. {result.message}");
            }
        }

        private void txtUsername_TextChanged(object sender, EventArgs e)
        {

        }
    }
}