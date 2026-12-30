using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using TamirimCepte.Models;
using TamirimCepte.Services;

namespace TamirimCepte.Forms
{
    public sealed class RegisterForm : Form
    {
        private readonly Color navy = Color.FromArgb(12, 24, 48);
        private readonly Color blue = Color.FromArgb(48, 112, 238);
        private readonly Color cyan = Color.FromArgb(63, 211, 230);
        private readonly Color ink = Color.FromArgb(15, 23, 42);
        private readonly Color muted = Color.FromArgb(71, 85, 105);
        private readonly TextBox fullName = new TextBox();
        private readonly TextBox username = new TextBox();
        private readonly TextBox email = new TextBox();
        private readonly TextBox password = new TextBox();
        private readonly TextBox confirm = new TextBox();
        private readonly TextBox phone = new TextBox();
        private readonly TextBox businessName = new TextBox();
        private readonly TextBox address = new TextBox();
        private readonly ServiceClient client = new ServiceClient();
        private ModernButton submitButton;
        private SegmentedToggle accountType;
        private Panel dealerPanel;
        private Label modeNote;
        private Label haveAccount;
        private LinkLabel backLink;
        private Label noteLabel;
        private IconTile noteIcon;
        private bool dealerMode;

        private const int FieldX = 70;    // sağ panelde içerik sol kenarı
        private const int FieldW = 460;   // tam genişlikli alan
        private const int ColW = 220;     // yan yana iki alan için genişlik
        private const int ColGap = 20;

        public RegisterForm()
        {
            Text = "Tamirim Cepte | Hesap Oluştur";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(960, 700);
            MinimumSize = new Size(960, 700);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 10F);
            BuildUi();
        }

        private void BuildUi()
        {
            // ---------- Sol tanıtım paneli ----------
            var hero = new BufferedPanel { Dock = DockStyle.Left, Width = 360, BackColor = navy };
            hero.Paint += (s, e) =>
            {
                UiKit.PaintHero(e.Graphics, hero.ClientRectangle);
                using (var pen = new Pen(Color.FromArgb(34, 255, 255, 255), 1f))
                    e.Graphics.DrawLine(pen, 40, 616, hero.Width - 40, 616);
            };
            Controls.Add(hero);
            hero.Controls.Add(new IconTile { IconName = "t", FillColor = cyan, IconColor = navy, Stroke = 2.8f, Radius = 12, Location = new Point(40, 44), Size = new Size(46, 46) });
            hero.Controls.Add(UiKit.HeroLabel("Tamirim Cepte", new Font("Segoe UI", 17, FontStyle.Bold), Color.White, 100, 42, 250, 32));
            hero.Controls.Add(UiKit.HeroLabel("CİHAZ SERVİS YÖNETİMİ", new Font("Segoe UI", 8f, FontStyle.Bold), Color.FromArgb(165, 243, 252), 101, 73, 250, 18));
            hero.Controls.Add(new Panel { BackColor = cyan, Location = new Point(42, 160), Size = new Size(42, 3) });
            hero.Controls.Add(UiKit.HeroLabel("Servis deneyiminizi\nkolaylaştırın.", new Font("Segoe UI", 21, FontStyle.Bold), Color.White, 38, 178, 310, 90));
            hero.Controls.Add(UiKit.HeroLabel("Hesabınızı oluşturun; cihaz, servis ve işlem bilgilerinizi tek noktadan takip edin.", new Font("Segoe UI", 10.5f), Color.FromArgb(203, 213, 225), 42, 286, 290, 80));
            UiKit.FeatureRow(hero, "shield", "Güvenilir servis takibi", 40, 420);
            UiKit.FeatureRow(hero, "bolt", "Düzenli ve hızlı işlem akışı", 40, 472);
            UiKit.FeatureRow(hero, "database", "Tüm bilgileriniz tek yerde", 40, 524);
            hero.Controls.Add(UiKit.HeroLabel("GÜVENLİ  •  KOLAY  •  DÜZENLİ", new Font("Segoe UI", 8, FontStyle.Bold), Color.FromArgb(147, 197, 253), 40, 640, 300, 18));

            // ---------- Sağ form paneli ----------
            var form = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            Controls.Add(form); form.BringToFront();
            form.Controls.Add(new Label { Text = "Hesap oluştur", Font = new Font("Segoe UI", 21, FontStyle.Bold), ForeColor = ink, Location = new Point(FieldX - 2, 30), AutoSize = true });
            form.Controls.Add(new Label { Text = "Hesap türünüzü seçin ve bilgilerinizi girin.", Font = new Font("Segoe UI", 10.5f), ForeColor = muted, Location = new Point(FieldX, 78), AutoSize = true });

            accountType = new SegmentedToggle(new[] { "Müşteri hesabı", "Bayi hesabı" }) { Location = new Point(FieldX, 118), Size = new Size(FieldW, 44) };
            accountType.Changed += (s, e) => SetMode(accountType.SelectedIndex == 1);
            form.Controls.Add(accountType);
            modeNote = new Label { AutoSize = false, Location = new Point(FieldX + 2, 168), Size = new Size(FieldW, 22), ForeColor = Color.FromArgb(180, 83, 9), Font = new Font("Segoe UI", 9f), Text = "" };
            form.Controls.Add(modeNote);

            AddField(form, "Ad soyad", fullName, "Adınız ve soyadınız", FieldX, 200, ColW);
            AddField(form, "Kullanıcı adı", username, "En az 3 karakter", FieldX + ColW + ColGap, 200, ColW);
            AddField(form, "E-posta adresi", email, "ornek@eposta.com", FieldX, 280, ColW);
            AddField(form, "Telefon numarası", phone, "05xx xxx xx xx", FieldX + ColW + ColGap, 280, ColW);
            AddField(form, "Parola", password, "En az 8 karakter", FieldX, 360, ColW); password.UseSystemPasswordChar = true;
            AddField(form, "Parola tekrarı", confirm, "Tekrar girin", FieldX + ColW + ColGap, 360, ColW); confirm.UseSystemPasswordChar = true;

            dealerPanel = new Panel { BackColor = Color.White, Location = new Point(0, 440), Size = new Size(600, 80), Visible = false };
            AddField(dealerPanel, "İşletme adı", businessName, "Bayi / işletme adı", FieldX, 0, ColW);
            AddField(dealerPanel, "Adres", address, "İşletme adresi", FieldX + ColW + ColGap, 0, ColW);
            form.Controls.Add(dealerPanel);

            var submit = new ModernButton { Text = "Hesabımı Oluştur   →", Size = new Size(FieldW, 50), Location = new Point(FieldX, 452) };
            submit.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
            submit.Click += (s, e) => ValidateForm(); form.Controls.Add(submit);
            submitButton = submit;
            AcceptButton = submit;

            haveAccount = new Label { Text = "Hesabınız zaten var mı?", AutoSize = true, ForeColor = muted, Font = new Font("Segoe UI", 9.5f) };
            backLink = new LinkLabel { Text = "Giriş ekranına dön", AutoSize = true, LinkColor = blue, ActiveLinkColor = Color.FromArgb(35, 93, 210), LinkBehavior = LinkBehavior.HoverUnderline, Font = new Font("Segoe UI Semibold", 9.5f) };
            backLink.LinkClicked += (s, e) => Close();
            form.Controls.Add(haveAccount); form.Controls.Add(backLink);

            noteLabel = new Label { Text = "Parolanız sunucuda güvenli şekilde özetlenerek saklanır.", AutoSize = true, ForeColor = Color.FromArgb(100, 116, 139), Font = new Font("Segoe UI", 8.5f) };
            noteIcon = new IconTile { IconName = "lock", IconColor = Color.FromArgb(100, 116, 139), InsetRatio = 0.06f, Stroke = 2.2f, Size = new Size(14, 14) };
            form.Controls.Add(noteIcon); form.Controls.Add(noteLabel);
            LayoutBottom();
        }

        private void SetMode(bool dealer)
        {
            dealerMode = dealer;
            dealerPanel.Visible = dealer;
            modeNote.Text = dealer ? "Bayi hesapları, sistem yöneticisi onayından sonra aktif olur." : "";
            LayoutBottom();
        }

        private void LayoutBottom()
        {
            int top = dealerMode ? 540 : 460;
            submitButton.Top = top;
            int rowY = top + 74;
            int rowX = FieldX + (FieldW - (haveAccount.PreferredWidth + 6 + backLink.PreferredWidth)) / 2;
            haveAccount.Location = new Point(rowX, rowY);
            backLink.Location = new Point(rowX + haveAccount.PreferredWidth + 6, rowY);
            int noteX = FieldX + (FieldW - (noteLabel.PreferredWidth + 20)) / 2;
            noteIcon.Location = new Point(noteX, rowY + 44);
            noteLabel.Location = new Point(noteX + 20, rowY + 42);
        }

        private void AddField(Control parent, string label, TextBox box, string hint, int y, int width)
        {
            AddField(parent, label, box, hint, FieldX, y, width);
        }

        private void AddField(Control parent, string label, TextBox box, string hint, int x, int y, int width)
        {
            parent.Controls.Add(new Label { Text = label, Location = new Point(x, y), AutoSize = true, ForeColor = Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI Semibold", 9.5f) });
            box.Font = new Font("Segoe UI", 11); box.ForeColor = ink; box.AccessibleDescription = hint;
            box.PlaceholderTextCompat(hint);

            string icon = box == email ? "mail" : box == phone ? "phone" : (box == username || box == fullName) ? "user" : (box == businessName || box == address) ? "shield" : "lock";
            var shell = new RoundedInput(box, icon) { Location = new Point(x, y + 24), Size = new Size(width, 48) };
            if (box == password || box == confirm)
            {
                var eye = new IconButton { IconName = "eye" };
                eye.Click += (s, e) => { box.UseSystemPasswordChar = !box.UseSystemPasswordChar; eye.IconName = box.UseSystemPasswordChar ? "eye" : "eyeoff"; };
                shell.AttachTrailing(eye);
            }
            parent.Controls.Add(shell);
        }

        private void ValidateForm()
        {
            if (string.IsNullOrWhiteSpace(fullName.Text) || string.IsNullOrWhiteSpace(username.Text) || string.IsNullOrWhiteSpace(email.Text) || string.IsNullOrEmpty(password.Text) || string.IsNullOrWhiteSpace(phone.Text))
            { MessageBox.Show("Lütfen tüm alanları doldurun.", "Eksik bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (username.Text.Trim().Length < 3)
            { MessageBox.Show("Kullanıcı adı en az 3 karakter olmalı.", "Kontrol", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (!Regex.IsMatch(username.Text.Trim(), "^[A-Za-z0-9._-]{3,50}$"))
            { MessageBox.Show("Kullanıcı adı yalnızca harf, rakam, nokta, tire ve alt çizgi içerebilir (boşluk ve Türkçe karakter kullanılamaz).", "Kontrol", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (password.Text.Length < 8)
            { MessageBox.Show("Parola en az 8 karakter olmalı.", "Kontrol", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (password.Text != confirm.Text)
            { MessageBox.Show("Parolalar eşleşmiyor.", "Kontrol", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (!email.Text.Contains("@") || !email.Text.Contains("."))
            { MessageBox.Show("Geçerli bir e-posta adresi girin.", "Kontrol", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (dealerMode && (string.IsNullOrWhiteSpace(businessName.Text) || string.IsNullOrWhiteSpace(address.Text)))
            { MessageBox.Show("Bayi başvurusu için işletme adı ve adres zorunludur.", "Eksik bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            SubmitRegistration();
        }

        private async void SubmitRegistration()
        {
            string originalText = submitButton.Text;
            submitButton.Enabled = false;
            submitButton.Text = dealerMode ? "Başvuru gönderiliyor..." : "Hesap oluşturuluyor...";
            try
            {
                bool success; string message;
                if (dealerMode)
                {
                    ApiResult result = await client.RegisterDealerAsync(username.Text.Trim(), fullName.Text.Trim(), email.Text.Trim(), phone.Text.Trim(), password.Text, businessName.Text.Trim(), address.Text.Trim());
                    success = result.Success; message = result.Message;
                }
                else
                {
                    RegisterResult result = await client.RegisterAsync(username.Text.Trim(), fullName.Text.Trim(), email.Text.Trim(), phone.Text.Trim(), password.Text);
                    success = result.Success; message = result.Message;
                }

                if (success)
                {
                    MessageBox.Show(dealerMode ? (message ?? "Başvurunuz alındı. Hesabınız yönetici onayından sonra aktif olacaktır.") : "Hesabınız oluşturuldu. Şimdi giriş yapabilirsiniz.",
                        dealerMode ? "Başvuru alındı" : "Kayıt tamamlandı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    DialogResult = DialogResult.OK;
                    Close();
                }
                else
                {
                    MessageBox.Show(message ?? "İşlem tamamlanamadı.", "Kayıt oluşturulamadı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Kayıt sırasında beklenmeyen bir hata oluştu: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (!IsDisposed) { submitButton.Enabled = true; submitButton.Text = originalText; }
            }
        }
    }
}
