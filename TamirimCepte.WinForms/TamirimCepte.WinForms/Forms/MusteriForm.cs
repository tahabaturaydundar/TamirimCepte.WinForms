using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using TamirimCepte.Models;

namespace TamirimCepte.Forms
{
    /// <summary>Müşteri ekranı: yalnızca kendi cihazlarının servis durumunu görür (salt okunur).</summary>
    internal sealed class MusteriForm : PanelShell
    {
        private readonly FlowLayoutPanel list = new FlowLayoutPanel();
        private readonly Panel view = new Panel { BackColor = PanelKit.Page };

        public MusteriForm(LoginResult user) : base(user, "Müşteri paneli", "Cihazlarım")
        {
            var header = new Panel { Dock = DockStyle.Top, Height = 84, BackColor = PanelKit.Page };
            string firstName = (user.FullName ?? "").Trim();
            int space = firstName.IndexOf(' ');
            if (space > 0) firstName = firstName.Substring(0, space);
            header.Controls.Add(PanelKit.Text("Cihazlarım", 20f, FontStyle.Bold, PanelKit.Ink));
            var subtitle = PanelKit.Text("Merhaba " + firstName + ", servisteki cihazlarınızın güncel durumu aşağıdadır. Ayrıntı için karta tıklayın.", 10.5f, FontStyle.Regular, PanelKit.Muted);
            subtitle.Location = new Point(2, 44);
            header.Controls.Add(subtitle);
            var refresh = new ModernButton { Text = "Yenile", Primary = false, Size = new Size(110, 42), Font = new Font("Segoe UI", 10f, FontStyle.Bold) };
            refresh.Click += async (s, e) => await LoadAsync();
            header.Controls.Add(refresh);
            header.Resize += (s, e) => refresh.Location = new Point(header.Width - 110, 0);

            list.FlowDirection = FlowDirection.TopDown;
            list.WrapContents = false;
            list.AutoScroll = true;
            list.BackColor = PanelKit.Page;
            list.Dock = DockStyle.Fill;
            list.Resize += (s, e) => ResizeCards();

            view.Controls.Add(header);
            view.Controls.Add(list);
            list.BringToFront();

            NavButton nav = AddNav("Cihazlarım", "phone", () => { var ignored = LoadAsync(); });
            SelectNav(nav);
            ShowView(view);
            Shown += async (s, e) => await LoadAsync();
        }

        private int CardWidth()
        {
            return Math.Max(300, list.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 6);
        }

        private void ResizeCards()
        {
            int w = CardWidth();
            foreach (Control c in list.Controls) c.Width = w;
        }

        private void AddInfo(string text)
        {
            list.Controls.Add(new Label { Text = text, AutoSize = false, Width = CardWidth(), Height = 70, ForeColor = PanelKit.Muted, Font = new Font("Segoe UI", 10.5f), TextAlign = ContentAlignment.MiddleLeft });
        }

        private async Task LoadAsync()
        {
            list.Controls.Clear();
            AddInfo("Cihazlarınız yükleniyor...");
            ListResult result = await Client.GetCustomerTicketsAsync(User.UserId);
            if (IsDisposed) return;
            if (CheckExpired(result.SessionExpired)) return;
            list.Controls.Clear();
            if (!result.Success) { AddInfo(result.Message ?? "Cihaz bilgileri alınamadı."); return; }
            if (result.Rows.Count == 0) { AddInfo("Henüz servis kaydınız bulunmuyor. Cihazınızı bayiye teslim ettiğinizde burada görünecek."); return; }

            list.SuspendLayout();
            foreach (Row row in result.Rows)
            {
                var card = new TicketCard(row) { Width = CardWidth() };
                card.Click += async (s, e) => await PanelKit.ShowHistory(this, Client, card.TicketId, card.Title);
                list.Controls.Add(card);
            }
            list.ResumeLayout();
        }
    }
}
