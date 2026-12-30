using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using TamirimCepte.Models;
using TamirimCepte.Services;
using TamirimCepteCihazServis.Forms;

namespace TamirimCepte.Forms
{
    public sealed class LoginForm : Form
    {
        private readonly Color navy = Color.FromArgb(12, 24, 48);
        private readonly Color blue = Color.FromArgb(48, 112, 238);
        private readonly Color cyan = Color.FromArgb(63, 211, 230);
        private readonly Color ink = Color.FromArgb(15, 23, 42);
        private readonly Color muted = Color.FromArgb(71, 85, 105);
        private readonly TextBox userBox = new TextBox();
        private readonly TextBox passwordBox = new TextBox();
        private readonly Button loginButton = new ModernButton();
        private readonly Label statusLabel = new Label();
        private readonly ServiceClient client = new ServiceClient();
        private bool showPassword;

        public LoginForm()
        {
            Text = "Tamirim Cepte | Giriş";
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1100, 690);
            MinimumSize = new Size(1000, 650);
            BackColor = Color.White;
            Font = new Font("Segoe UI", 10F);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            BuildUi();
        }

        private void BuildUi()
        {
            // ---------- Sol tanıtım paneli ----------
            var hero = new BufferedPanel { Dock = DockStyle.Left, Width = 470, BackColor = navy };
            hero.Paint += (s, e) =>
            {
                UiKit.PaintHero(e.Graphics, hero.ClientRectangle);
                using (var pen = new Pen(Color.FromArgb(34, 255, 255, 255), 1f))
                    e.Graphics.DrawLine(pen, 48, 606, hero.Width - 48, 606);
            };
            Controls.Add(hero);

            hero.Controls.Add(new IconTile { IconName = "t", FillColor = cyan, IconColor = navy, Stroke = 2.8f, Radius = 12, Location = new Point(48, 48), Size = new Size(46, 46) });
            hero.Controls.Add(UiKit.HeroLabel("Tamirim Cepte", new Font("Segoe UI", 17, FontStyle.Bold), Color.White, 108, 46, 300, 32));
            hero.Controls.Add(UiKit.HeroLabel("CİHAZ SERVİS YÖNETİMİ", new Font("Segoe UI", 8f, FontStyle.Bold), Color.FromArgb(165, 243, 252), 109, 77, 300, 18));
            hero.Controls.Add(new Panel { BackColor = cyan, Location = new Point(50, 172), Size = new Size(42, 3) });
            hero.Controls.Add(UiKit.HeroLabel("Cihazlarınız için\ngüvenli bir yönetim", new Font("Segoe UI", 26, FontStyle.Bold), Color.White, 46, 192, 400, 110));
            hero.Controls.Add(UiKit.HeroLabel("Servis süreçlerini tek bir yerden yönetin. Cihazlarınızı takip edin, işlemlerinizi kolayca kontrol altında tutun.", new Font("Segoe UI", 11), Color.FromArgb(203, 213, 225), 50, 316, 350, 90));
            AddFeature(hero, "✓", "Güvenilir servis takibi", 440);
            AddFeature(hero, "↗", "Düzenli ve hızlı işlem akışı", 492);
            AddFeature(hero, "⌁", "Tüm bilgileriniz tek yerde", 544);
            hero.Controls.Add(UiKit.HeroLabel("DAHA KOLAY SERVİS. DAHA İYİ DENEYİM.", new Font("Segoe UI", 8, FontStyle.Bold), Color.FromArgb(147, 197, 253), 48, 628, 380, 18));

            // ---------- Sağ giriş paneli ----------
            var formPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            Controls.Add(formPanel);
            formPanel.BringToFront();

            const int cx = 115;   // içerik sol kenarı
            const int cw = 400;   // içerik genişliği

            formPanel.Controls.Add(new Label { Text = "Tekrar hoş geldiniz", Font = new Font("Segoe UI", 23, FontStyle.Bold), ForeColor = ink, Location = new Point(cx - 2, 70), AutoSize = true });
            formPanel.Controls.Add(new Label { Text = "Devam etmek için hesabınıza giriş yapın.", Font = new Font("Segoe UI", 10.5f), ForeColor = muted, Location = new Point(cx, 120), AutoSize = true });

            AddFieldLabel(formPanel, "Kullanıcı adı", cx, 176);
            formPanel.Controls.Add(CreateInput(userBox, "user", "Kullanıcı adınızı girin", cx, 200, cw));

            AddFieldLabel(formPanel, "Parola", cx, 268);
            passwordBox.UseSystemPasswordChar = true;
            var passwordShell = CreateInput(passwordBox, "lock", "Parolanızı girin", cx, 292, cw);
            var eye = new IconButton { IconName = "eye" };
            eye.Click += (s, e) => { showPassword = !showPassword; passwordBox.UseSystemPasswordChar = !showPassword; eye.IconName = showPassword ? "eyeoff" : "eye"; };
            passwordShell.AttachTrailing(eye);
            formPanel.Controls.Add(passwordShell);

            var remember = new CheckBox { Text = "Beni hatırla", Location = new Point(cx, 362), AutoSize = true, ForeColor = Color.FromArgb(51, 65, 85), Font = new Font("Segoe UI", 9.5f), Cursor = Cursors.Hand };
            formPanel.Controls.Add(remember);
            var forgot = new LinkLabel { Text = "Parolamı unuttum", AutoSize = true, LinkColor = blue, ActiveLinkColor = Color.FromArgb(35, 93, 210), LinkBehavior = LinkBehavior.HoverUnderline, Font = new Font("Segoe UI Semibold", 9.5f) };
            forgot.Location = new Point(cx + cw - forgot.PreferredWidth, 363);
            forgot.LinkClicked += (s, e) => MessageBox.Show("Bayinize başvurun; size geçici bir parola oluşturabilir.", "Parola yenileme", MessageBoxButtons.OK, MessageBoxIcon.Information);
            formPanel.Controls.Add(forgot);

            loginButton.Text = "Giriş Yap     →"; loginButton.Location = new Point(cx, 408); loginButton.Size = new Size(cw, 50); StyleButton(loginButton, true);
            loginButton.Click += async (s, e) => await LoginAsync(); formPanel.Controls.Add(loginButton);
            statusLabel.Location = new Point(cx + 2, 466); statusLabel.Size = new Size(cw - 4, 40); statusLabel.ForeColor = Color.Firebrick; statusLabel.Font = new Font("Segoe UI", 9.5f); formPanel.Controls.Add(statusLabel);

            var separator = new Panel { Location = new Point(cx, 529), Size = new Size(cw, 1), BackColor = Color.FromArgb(226, 232, 240) }; formPanel.Controls.Add(separator);
            var noAccount = new Label { Text = "Henüz hesabınız yok mu?", AutoSize = true, ForeColor = muted, BackColor = Color.White, Font = new Font("Segoe UI", 9.5f), Padding = new Padding(10, 0, 10, 0) };
            noAccount.Location = new Point(cx + (cw - noAccount.PreferredWidth) / 2, 519);
            formPanel.Controls.Add(noAccount); noAccount.BringToFront();

            var register = new ModernButton { Text = "Ücretsiz hesap oluştur  ↗", Location = new Point(cx, 560), Size = new Size(cw, 48) };
            StyleButton(register, false); register.Click += (s, e) => { using (var f = new RegisterForm()) f.ShowDialog(this); }; formPanel.Controls.Add(register);

            var secure = new Label { Text = "Güvenli giriş • Tamirim Cepte", AutoSize = true, ForeColor = Color.FromArgb(100, 116, 139), Font = new Font("Segoe UI", 8.5f) };
            int secureX = cx + (cw - (secure.PreferredWidth + 20)) / 2;
            formPanel.Controls.Add(new IconTile { IconName = "lock", IconColor = Color.FromArgb(100, 116, 139), InsetRatio = 0.06f, Stroke = 2.2f, Location = new Point(secureX, 637), Size = new Size(14, 14) });
            secure.Location = new Point(secureX + 20, 635);
            formPanel.Controls.Add(secure);
            AcceptButton = loginButton;
        }

        private RoundedInput CreateInput(TextBox box, string icon, string hint, int x, int y, int width)
        {
            StyleInput(box, x, y, width);
            box.PlaceholderTextCompat(hint);
            return new RoundedInput(box, icon) { Location = new Point(x, y), Size = new Size(width, 48) };
        }

        private void AddFeature(Control parent, string symbol, string text, int y)
        {
            string icon = symbol == "↗" ? "bolt" : symbol == "⌁" ? "database" : "shield";
            UiKit.FeatureRow(parent, icon, text, 48, y);
        }

        private void AddFieldLabel(Control parent, string text, int x, int y)
        {
            parent.Controls.Add(new Label { Text = text, Location = new Point(x, y), AutoSize = true, ForeColor = Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI Semibold", 9.5f) });
        }

        private void StyleInput(TextBox box, int x, int y, int width)
        {
            box.Location = new Point(x, y); box.Size = new Size(width, 40); box.Font = new Font("Segoe UI", 11); box.BorderStyle = BorderStyle.None; box.ForeColor = ink; box.BackColor = Color.White;
        }

        private void StyleButton(Button button, bool primary)
        {
            var modern = button as ModernButton;
            if (modern != null) modern.Primary = primary;
            button.FlatStyle = FlatStyle.Flat; button.FlatAppearance.BorderSize = primary ? 0 : 1; button.FlatAppearance.BorderColor = Color.FromArgb(218, 228, 244);
            button.BackColor = primary ? blue : Color.White; button.ForeColor = primary ? Color.White : blue; button.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold); button.Cursor = Cursors.Hand;
            if (primary) button.FlatAppearance.MouseOverBackColor = Color.FromArgb(35, 93, 210);
            else button.FlatAppearance.MouseOverBackColor = Color.FromArgb(245, 248, 253);
        }

        // Rol -> ekran eşlemesi. Yeni bir rol eklenirse buraya tek satır eklemek yeterli.
        private static readonly Dictionary<string, Func<LoginResult, Form>> Panels =
            new Dictionary<string, Func<LoginResult, Form>>(StringComparer.OrdinalIgnoreCase)
            {
                { "SystemAdmin", u => new AdminForm(u) },
                { "BranchAdmin", u => new BayiForm(u) },
                { "Customer",    u => new MusteriForm(u) }
            };

        private async Task LoginAsync()
        {
            if (string.IsNullOrWhiteSpace(userBox.Text) || string.IsNullOrEmpty(passwordBox.Text)) { statusLabel.ForeColor = Color.Firebrick; statusLabel.Text = "Kullanıcı adı ve parola alanlarını doldurun."; return; }
            loginButton.Enabled = false; loginButton.Text = "Giriş kontrol ediliyor..."; statusLabel.ForeColor = muted; statusLabel.Text = "Servisle güvenli bağlantı kuruluyor...";
            try
            {
                LoginResult result = await client.LoginAsync(userBox.Text.Trim(), passwordBox.Text);
                if (!result.Success) { statusLabel.ForeColor = Color.Firebrick; statusLabel.Text = result.Message; return; }
                Func<LoginResult, Form> createPanel;
                if (!Panels.TryGetValue(result.RoleName ?? "", out createPanel))
                { await client.LogoutAsync(); statusLabel.ForeColor = Color.Firebrick; statusLabel.Text = "Bu hesap rolü için tanımlı bir ekran yok."; return; }
                // Geçici parolayla giriş yapıldıysa önce yeni parola belirlenmeli.
                if (result.MustChangePassword && !PanelKit.ChangePassword(this, client, true))
                { await client.LogoutAsync(); statusLabel.Text = "Devam etmek için yeni parola belirlemelisiniz."; return; }

                passwordBox.Clear(); statusLabel.Text = "";
                Hide();
                DialogResult closing;
                using (Form panel = createPanel(result)) closing = panel.ShowDialog();
                if (closing == DialogResult.Retry) Show(); // çıkış yapıldı / oturum doldu
                else Close();
            }
            finally { if (!IsDisposed) { loginButton.Enabled = true; loginButton.Text = "Giriş Yap     →"; } }
        }
    }

    internal static class TextBoxPlaceholderCompat
    {
        public static void PlaceholderTextCompat(this TextBox box, string text)
        {
            // .NET Framework 4.x'te PlaceholderText yok; Windows'un yerel "cue banner" özelliği kullanılır.
            box.AccessibleDescription = text;
            UiKit.SetCueBanner(box, text);
        }
    }

    // =====================================================================
    //  Ortak arayüz yardımcıları (LoginForm + RegisterForm tarafından kullanılır)
    //  Yalnızca görünümle ilgilidir; iş mantığı / servis çağrısı içermez.
    // =====================================================================
    internal static class UiKit
    {
        public static readonly Color Blue = Color.FromArgb(48, 112, 238);
        public static readonly Color BlueDark = Color.FromArgb(35, 93, 210);
        public static readonly Color Line = Color.FromArgb(203, 213, 225);
        public static readonly Color Slate = Color.FromArgb(100, 116, 139);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        public static void SetCueBanner(TextBox box, string text)
        {
            EventHandler apply = (s, e) => SendMessage(box.Handle, 0x1501, (IntPtr)1, text);
            if (box.IsHandleCreated) apply(box, EventArgs.Empty);
            box.HandleCreated += apply;
        }

        public static GraphicsPath RoundRect(RectangleF r, float radius)
        {
            float d = radius * 2f;
            var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void PaintHero(Graphics g, Rectangle r)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var brush = new LinearGradientBrush(r, Color.FromArgb(22, 70, 148), Color.FromArgb(8, 22, 48), 62f))
                g.FillRectangle(brush, r);
            using (var pen = new Pen(Color.FromArgb(28, 255, 255, 255), 1.2f))
            using (var fill = new SolidBrush(Color.FromArgb(16, 63, 211, 230)))
            {
                g.DrawEllipse(pen, r.Right - 280, r.Bottom - 300, 420, 420);
                g.FillEllipse(fill, r.Right - 210, r.Bottom - 230, 280, 280);
                g.DrawEllipse(pen, r.Right - 210, r.Bottom - 230, 280, 280);
            }
        }

        public static Label HeroLabel(string text, Font font, Color color, int x, int y, int w, int h)
        {
            return new Label { Text = text, Font = font, ForeColor = color, BackColor = Color.Transparent, AutoSize = false, Location = new Point(x, y), Size = new Size(w, h) };
        }

        public static void FeatureRow(Control parent, string icon, string text, int x, int y)
        {
            parent.Controls.Add(new IconTile
            {
                IconName = icon,
                FillColor = Color.FromArgb(24, 255, 255, 255),
                BorderColor = Color.FromArgb(46, 255, 255, 255),
                IconColor = Color.FromArgb(103, 232, 249),
                Radius = 10,
                Location = new Point(x, y),
                Size = new Size(40, 40)
            });
            var label = HeroLabel(text, new Font("Segoe UI", 10.5f), Color.FromArgb(226, 232, 240), x + 56, y, 300, 40);
            label.TextAlign = ContentAlignment.MiddleLeft;
            parent.Controls.Add(label);
        }

        // 24x24'lük koordinat uzayında çizgi ikonlar
        public static void DrawIcon(Graphics g, string name, Rectangle bounds, Color color, float stroke)
        {
            if (string.IsNullOrEmpty(name) || bounds.Width < 2 || bounds.Height < 2) return;
            GraphicsState state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float scale = Math.Min(bounds.Width, bounds.Height) / 24f;
            g.TranslateTransform(bounds.X + (bounds.Width - 24f * scale) / 2f, bounds.Y + (bounds.Height - 24f * scale) / 2f);
            g.ScaleTransform(scale, scale);
            using (var pen = new Pen(color, stroke))
            {
                pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
                switch (name)
                {
                    case "user":
                        g.DrawEllipse(pen, 8f, 4f, 8f, 8f);
                        g.DrawArc(pen, 4f, 14f, 16f, 14f, 180f, 180f);
                        break;
                    case "lock":
                        using (var p = RoundRect(new RectangleF(5f, 11f, 14f, 10f), 2f)) g.DrawPath(pen, p);
                        g.DrawArc(pen, 8f, 3f, 8f, 10f, 180f, 180f);
                        g.DrawLine(pen, 8f, 8f, 8f, 11f);
                        g.DrawLine(pen, 16f, 8f, 16f, 11f);
                        break;
                    case "mail":
                        using (var p = RoundRect(new RectangleF(3f, 5f, 18f, 14f), 2f)) g.DrawPath(pen, p);
                        g.DrawLines(pen, new[] { new PointF(3.5f, 7.5f), new PointF(12f, 13f), new PointF(20.5f, 7.5f) });
                        break;
                    case "phone":
                        using (var p = RoundRect(new RectangleF(7f, 2f, 10f, 20f), 2.5f)) g.DrawPath(pen, p);
                        g.DrawLine(pen, 11f, 18f, 13f, 18f);
                        break;
                    case "eye":
                    case "eyeoff":
                        using (var p = new GraphicsPath())
                        {
                            p.AddBezier(2f, 12f, 6f, 5f, 18f, 5f, 22f, 12f);
                            p.AddBezier(22f, 12f, 18f, 19f, 6f, 19f, 2f, 12f);
                            g.DrawPath(pen, p);
                        }
                        g.DrawEllipse(pen, 9f, 9f, 6f, 6f);
                        if (name == "eyeoff") g.DrawLine(pen, 4f, 4f, 20f, 20f);
                        break;
                    case "shield":
                        using (var p = new GraphicsPath())
                        {
                            p.AddLine(12f, 3f, 20f, 6f);
                            p.AddLine(20f, 6f, 20f, 12f);
                            p.AddBezier(20f, 12f, 20f, 16.5f, 16.5f, 20f, 12f, 21f);
                            p.AddBezier(12f, 21f, 7.5f, 20f, 4f, 16.5f, 4f, 12f);
                            p.AddLine(4f, 12f, 4f, 6f);
                            p.CloseFigure();
                            g.DrawPath(pen, p);
                        }
                        g.DrawLines(pen, new[] { new PointF(8.5f, 12f), new PointF(11f, 14.5f), new PointF(15.5f, 10f) });
                        break;
                    case "bolt":
                        g.DrawPolygon(pen, new[] { new PointF(13f, 2f), new PointF(4f, 14f), new PointF(11f, 14f), new PointF(10f, 22f), new PointF(19f, 10f), new PointF(12f, 10f) });
                        break;
                    case "database":
                        g.DrawEllipse(pen, 4f, 3f, 16f, 6f);
                        g.DrawLine(pen, 4f, 6f, 4f, 18f);
                        g.DrawLine(pen, 20f, 6f, 20f, 18f);
                        g.DrawArc(pen, 4f, 9f, 16f, 6f, 0f, 180f);
                        g.DrawArc(pen, 4f, 15f, 16f, 6f, 0f, 180f);
                        break;
                    case "arrow":
                        g.DrawLine(pen, 5f, 12f, 19f, 12f);
                        g.DrawLines(pen, new[] { new PointF(13f, 6f), new PointF(19f, 12f), new PointF(13f, 18f) });
                        break;
                    case "ext":
                        g.DrawLine(pen, 7f, 17f, 17f, 7f);
                        g.DrawLines(pen, new[] { new PointF(9f, 7f), new PointF(17f, 7f), new PointF(17f, 15f) });
                        break;
                    case "t":
                        g.DrawLine(pen, 5f, 6f, 19f, 6f);
                        g.DrawLine(pen, 12f, 6f, 12f, 19f);
                        break;
                }
            }
            g.Restore(state);
        }
    }

    internal class BufferedPanel : Panel
    {
        public BufferedPanel() { DoubleBuffered = true; ResizeRedraw = true; }
    }

    // Yuvarlatılmış kutucuk + ikon (logo, özellik ikonları, küçük süslemeler)
    internal sealed class IconTile : Control
    {
        public string IconName = "";
        public Color FillColor = Color.Empty;
        public Color BorderColor = Color.Empty;
        public Color IconColor = Color.White;
        public int Radius = 10;
        public float Stroke = 2f;
        public float InsetRatio = 0.28f;

        public IconTile()
        {
            SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
            TabStop = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (!FillColor.IsEmpty || !BorderColor.IsEmpty)
            {
                using (var path = UiKit.RoundRect(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), Radius))
                {
                    if (!FillColor.IsEmpty) using (var b = new SolidBrush(FillColor)) g.FillPath(b, path);
                    if (!BorderColor.IsEmpty) using (var p = new Pen(BorderColor, 1f)) g.DrawPath(p, path);
                }
            }
            int pad = (int)(Math.Min(Width, Height) * InsetRatio);
            UiKit.DrawIcon(g, IconName, new Rectangle(pad, pad, Width - 2 * pad, Height - 2 * pad), IconColor, Stroke);
        }
    }

    // Parola göster/gizle gibi küçük ikon butonları
    internal sealed class IconButton : Control
    {
        private string iconName = "";
        private bool hover;

        public string IconName { get { return iconName; } set { iconName = value; Invalidate(); } }

        public IconButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Color.White;
            Cursor = Cursors.Hand;
            TabStop = false;
            Size = new Size(36, 36);
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            int pad = (int)(Math.Min(Width, Height) * 0.2f);
            UiKit.DrawIcon(e.Graphics, iconName, new Rectangle(pad, pad, Width - 2 * pad, Height - 2 * pad), hover ? UiKit.Blue : UiKit.Slate, 2f);
        }
    }

    // Yuvarlatılmış kenarlıklı, ikonlu giriş alanı. İçindeki TextBox aynı nesnedir (userBox, passwordBox vb.).
    internal sealed class RoundedInput : Panel
    {
        private readonly TextBox box;
        private readonly string icon;
        private Control trailing;

        public int LeftPad { get; internal set; }

        public RoundedInput(TextBox textBox, string iconName)
        {
            box = textBox;
            icon = iconName;
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Color.White;
            box.BorderStyle = BorderStyle.None;
            box.BackColor = Color.White;
            Controls.Add(box);
            box.GotFocus += (s, e) => Invalidate();
            box.LostFocus += (s, e) => Invalidate();
            Click += (s, e) => box.Focus();
        }

        public void AttachTrailing(Control c)
        {
            trailing = c;
            Controls.Add(c);
            c.BringToFront();
            LayoutInner();
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            LayoutInner();
        }

        private void LayoutInner()
        {
            int left = 46, right = 14;
            if (trailing != null)
            {
                trailing.Size = new Size(36, 36);
                trailing.Location = new Point(Width - 36 - 8, (Height - 36) / 2);
                right = 36 + 8 + 6;
            }
            box.Width = Math.Max(20, Width - left - right);
            box.Location = new Point(left, (Height - box.Height) / 2);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            bool focus = box.Focused;
            using (var path = UiKit.RoundRect(new RectangleF(1f, 1f, Width - 3f, Height - 3f), 10f))
            using (var pen = new Pen(focus ? UiKit.Blue : UiKit.Line, focus ? 2f : 1.5f))
            {
                using (var b = new SolidBrush(Color.White)) g.FillPath(b, path);
                g.DrawPath(pen, path);
            }
            UiKit.DrawIcon(g, icon, new Rectangle(15, (Height - 18) / 2, 18, 18), focus ? UiKit.Blue : UiKit.Slate, 2f);
        }
    }

    // Yuvarlatılmış, hover/pressed durumlu buton. Metin "→" veya "↗" ile bitiyorsa glif yerine çizgi ikon çizilir.
    internal sealed class ModernButton : Button
    {
        public bool Primary = true;
        private bool hover;
        private bool pressed;

        public ModernButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer, true);
            FlatStyle = FlatStyle.Flat;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs mevent) { pressed = true; Invalidate(); base.OnMouseDown(mevent); }
        protected override void OnMouseUp(MouseEventArgs mevent) { pressed = false; Invalidate(); base.OnMouseUp(mevent); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Color.White);

            Color fill, border, fore;
            if (Primary)
            {
                fill = !Enabled ? Color.FromArgb(140, 170, 240) : pressed ? Color.FromArgb(28, 78, 185) : hover ? UiKit.BlueDark : UiKit.Blue;
                border = fill; fore = Color.White;
            }
            else
            {
                fill = pressed ? Color.FromArgb(219, 234, 254) : hover ? Color.FromArgb(226, 238, 255) : Color.FromArgb(239, 246, 255);
                border = Color.FromArgb(191, 219, 254); fore = Color.FromArgb(29, 78, 216);
            }
            using (var path = UiKit.RoundRect(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 10f))
            {
                using (var b = new SolidBrush(fill)) g.FillPath(b, path);
                using (var p = new Pen(border, 1f)) g.DrawPath(p, path);
            }

            string text = Text ?? "";
            string glyph = null;
            if (text.EndsWith("→")) glyph = "arrow";
            else if (text.EndsWith("↗")) glyph = "ext";
            if (glyph != null) text = text.Substring(0, text.Length - 1).Trim();

            Size ts = TextRenderer.MeasureText(g, text, Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding);
            int iconW = glyph != null ? 18 : 0;
            int gap = glyph != null ? 10 : 0;
            int x = (Width - (ts.Width + gap + iconW)) / 2;
            int y = (Height - ts.Height) / 2;
            TextRenderer.DrawText(g, text, Font, new Point(x, y), fore, TextFormatFlags.NoPadding);
            if (glyph != null)
                UiKit.DrawIcon(g, glyph, new Rectangle(x + ts.Width + gap, (Height - 18) / 2, 18, 18), fore, 2.2f);

            if (Focused && ShowFocusCues)
            {
                using (var path = UiKit.RoundRect(new RectangleF(3.5f, 3.5f, Width - 7.5f, Height - 7.5f), 8f))
                using (var p = new Pen(Color.FromArgb(150, fore), 1f)) g.DrawPath(p, path);
            }
        }
    }
}
