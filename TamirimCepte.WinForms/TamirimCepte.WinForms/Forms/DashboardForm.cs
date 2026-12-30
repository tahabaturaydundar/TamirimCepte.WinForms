using TamirimCepte.Models;
using System;
using System.Drawing;
using System.Windows.Forms;

namespace TamirimCepteCihazServis.Forms
{
    public sealed class DashboardForm : Form
    {
        private readonly LoginResult user;
        private readonly Panel sidebar = new Panel();
        private readonly Panel content = new Panel();
        private readonly Color navy = Color.FromArgb(17, 29, 51);
        private readonly Color blue = Color.FromArgb(48, 105, 220);
        public DashboardForm(LoginResult login) { user = login; Text = "Tamirim Cepte | Kontrol Merkezi"; WindowState = FormWindowState.Maximized; MinimumSize = new Size(1100, 700); BackColor = Color.FromArgb(245, 247, 251); Font = new Font("Segoe UI", 10); BuildUi(); }
        private void BuildUi()
        {
            sidebar.Dock = DockStyle.Left; sidebar.Width = 235; sidebar.BackColor = navy; Controls.Add(sidebar);
            sidebar.Controls.Add(new Label { Text = "Tamirim Cepte", ForeColor = Color.White, Font = new Font("Segoe UI", 26, FontStyle.Bold), Location = new Point(27, 28), AutoSize = true });
            sidebar.Controls.Add(new Label { Text = "DEVICE CARE", ForeColor = Color.FromArgb(158, 177, 207), Font = new Font("Segoe UI", 8, FontStyle.Bold), Location = new Point(31, 75), AutoSize = true });
            AddNav("⌂   Genel Bakış", 135, true); AddNav("▣   Servis Kayıtları", 190, false); AddNav("▤   Cihazlar", 245, false); AddNav("♙   Kullanıcılar", 300, false); AddNav("⚙   Ayarlar", 355, false);
            var bottom = new Label { Text = "SÜRÜM 1.0.0\nSERVİS YÖNETİMİ", ForeColor = Color.FromArgb(128, 146, 174), Location = new Point(28, 650), Size = new Size(180, 42), Font = new Font("Segoe UI", 8, FontStyle.Bold) }; sidebar.Controls.Add(bottom);
            content.Dock = DockStyle.Fill; content.Padding = new Padding(34, 28, 34, 25); Controls.Add(content);
            var top = new Panel { Dock = DockStyle.Top, Height = 68, BackColor = Color.White }; content.Controls.Add(top);
            top.Controls.Add(new Label { Text = "Kontrol Merkezi", Font = new Font("Segoe UI", 20, FontStyle.Bold), ForeColor = navy, Location = new Point(22, 16), AutoSize = true });
            top.Controls.Add(new Label { Text = (user.FullName ?? user.UserName ?? "Kullanıcı") + "  ·  " + (user.RoleName ?? "Rol belirtilmedi"), ForeColor = Color.FromArgb(91, 105, 127), Location = new Point(560, 25), AutoSize = true });
            var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(0, 24, 0, 0) }; content.Controls.Add(scroll); scroll.BringToFront();
            var welcome = new Label { Text = "Günaydın, " + (user.FullName ?? user.UserName ?? "kullanıcı") + ".", Font = new Font("Segoe UI", 21, FontStyle.Bold), ForeColor = navy, Location = new Point(8, 24), AutoSize = true }; scroll.Controls.Add(welcome);
            scroll.Controls.Add(new Label { Text = "Servis operasyonlarınızın genel görünümü.", ForeColor = Color.FromArgb(112, 124, 145), Location = new Point(10, 67), AutoSize = true });
            AddStat(scroll, "AÇIK SERVİS KAYDI", "—", "Canlı servis verisi bağlantısı bekleniyor", 10, 120, blue);
            AddStat(scroll, "TESLİME HAZIR", "—", "Hazır durumundaki cihazlar", 300, 120, Color.FromArgb(20, 145, 112));
            AddStat(scroll, "TEKNİSYEN ATAMASI", "—", "Atama durumu", 590, 120, Color.FromArgb(218, 145, 43));
            var box = new Panel { Location = new Point(10, 300), Size = new Size(860, 205), BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle }; scroll.Controls.Add(box);
            box.Controls.Add(new Label { Text = "Son işlemler", Font = new Font("Segoe UI", 14, FontStyle.Bold), ForeColor = navy, Location = new Point(22, 20), AutoSize = true });
            box.Controls.Add(new Label { Text = "Giriş doğrulaması başarılı. Servis kayıtlarını ve istatistikleri canlı göstermek için mevcut ASMX metodlarının istemciye bağlanması gerekir.", ForeColor = Color.FromArgb(105, 118, 140), Location = new Point(24, 65), Size = new Size(790, 70) });
            var roleNote = new Label { Text = "Oturum rolü: " + (user.RoleName ?? "Belirtilmedi") + "   |   Kullanıcı ID: " + user.UserId, ForeColor = Color.FromArgb(100, 112, 132), Location = new Point(24, 145), AutoSize = true }; box.Controls.Add(roleNote);
        }
        private void AddNav(string text, int y, bool active) { var b = new Button { Text = text, Location = new Point(15, y), Size = new Size(205, 43), FlatStyle = FlatStyle.Flat, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(13, 0, 0, 0), BackColor = active ? Color.FromArgb(39, 58, 89) : navy, ForeColor = active ? Color.White : Color.FromArgb(184, 197, 217), Font = new Font("Segoe UI", 10), Cursor = Cursors.Hand }; b.FlatAppearance.BorderSize = 0; sidebar.Controls.Add(b); }
        private void AddStat(Control parent, string title, string value, string detail, int x, int y, Color accent) { var p = new Panel { Location = new Point(x, y), Size = new Size(270, 150), BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle }; parent.Controls.Add(p); p.Controls.Add(new Panel { BackColor = accent, Location = new Point(0, 0), Size = new Size(5, 150) }); p.Controls.Add(new Label { Text = title, ForeColor = Color.FromArgb(106, 119, 141), Font = new Font("Segoe UI", 8, FontStyle.Bold), Location = new Point(20, 20), AutoSize = true }); p.Controls.Add(new Label { Text = value, ForeColor = navy, Font = new Font("Segoe UI", 26, FontStyle.Bold), Location = new Point(20, 48), AutoSize = true }); p.Controls.Add(new Label { Text = detail, ForeColor = Color.FromArgb(130, 141, 158), Font = new Font("Segoe UI", 8), Location = new Point(20, 108), Size = new Size(235, 30) }); }
    }
}
