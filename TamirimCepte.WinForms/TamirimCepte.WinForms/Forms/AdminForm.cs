using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows.Forms;
using TamirimCepte.Models;

namespace TamirimCepte.Forms
{
    /// <summary>Sistem yöneticisi: tüm kullanıcıları ve bayileri görür; parola sıfırlar, hesabı aktif/pasif yapar.</summary>
    internal sealed class AdminForm : PanelShell
    {
        private static readonly string[] RoleFilterCodes = { null, "Customer", "BranchAdmin", "SystemAdmin", "Technician" };
        private static readonly string[] RoleFilterTexts = { "Tüm roller", "Müşteri", "Bayi", "Sistem yöneticisi", "Teknisyen" };

        private readonly TableLayoutPanel view;
        private readonly DataGridView grid = new DataGridView();
        private readonly TextBox searchBox = new TextBox();
        private readonly ComboBox roleFilter = new ComboBox();
        private readonly Label statsLabel = new Label();
        private readonly ModernButton resetButton = new ModernButton();
        private readonly ModernButton toggleButton = new ModernButton();
        private readonly Font semiFont = new Font("Segoe UI Semibold", 10f);
        private List<Row> users = new List<Row>();
        private bool filling;
        private bool sessionLost;

        public AdminForm(LoginResult user) : base(user, "Yönetim paneli", "Kullanıcı yönetimi")
        {
            view = PanelKit.Layout(new[] { -100f }, new[] { 84f, 30f, 58f, -100f });

            // --- başlık
            var header = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
            header.Controls.Add(PanelKit.Text("Kullanıcı yönetimi", 20f, FontStyle.Bold, PanelKit.Ink));
            var subtitle = new Label { Location = new Point(2, 40), Height = 40, ForeColor = PanelKit.Muted, Font = new Font("Segoe UI", 10f), Text = "Parolalar güvenlik gereği özet (hash) olarak saklanır ve görüntülenemez. Parolasını unutan kullanıcı için geçici parola üretebilir, hesapları aktif/pasif yapabilirsiniz." };
            header.Controls.Add(subtitle);
            header.Resize += (s, e) => subtitle.Width = Math.Max(300, header.Width - 4);
            view.Controls.Add(header, 0, 0);

            // --- özet satırı
            statsLabel.Dock = DockStyle.Fill; statsLabel.ForeColor = PanelKit.Muted; statsLabel.Font = new Font("Segoe UI Semibold", 9.5f); statsLabel.TextAlign = ContentAlignment.MiddleLeft;
            view.Controls.Add(statsLabel, 0, 1);

            // --- araç çubuğu
            var bar = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
            searchBox.Font = new Font("Segoe UI", 11f);
            searchBox.PlaceholderTextCompat("Ad, kullanıcı adı, e-posta veya telefon ara");
            searchBox.TextChanged += (s, e) => ApplyFilter(0);
            bar.Controls.Add(new RoundedInput(searchBox, "search") { Location = new Point(0, 4), Size = new Size(340, 46) });

            roleFilter.DropDownStyle = ComboBoxStyle.DropDownList; roleFilter.Font = new Font("Segoe UI", 11f); roleFilter.Width = 190; roleFilter.Location = new Point(356, 12);
            roleFilter.Items.AddRange(RoleFilterTexts); roleFilter.SelectedIndex = 0;
            roleFilter.SelectedIndexChanged += (s, e) => ApplyFilter(0);
            bar.Controls.Add(roleFilter);

            var refresh = new ModernButton { Text = "Yenile", Primary = false, Size = new Size(96, 46), Font = new Font("Segoe UI", 10f, FontStyle.Bold) };
            refresh.Click += async (s, e) => await LoadAsync(0);
            toggleButton.Text = "Aktif/Pasif yap"; toggleButton.Primary = false; toggleButton.Size = new Size(160, 46); toggleButton.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            toggleButton.Click += async (s, e) => await ToggleActiveAsync();
            resetButton.Text = "Parolayı sıfırla"; resetButton.Size = new Size(170, 46); resetButton.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            resetButton.Click += async (s, e) => await ResetPasswordAsync();
            bar.Controls.Add(refresh); bar.Controls.Add(toggleButton); bar.Controls.Add(resetButton);
            bar.Resize += (s, e) =>
            {
                refresh.Location = new Point(bar.Width - 96, 4);
                toggleButton.Location = new Point(refresh.Left - 10 - 160, 4);
                resetButton.Location = new Point(toggleButton.Left - 10 - 170, 4);
            };
            view.Controls.Add(bar, 0, 2);

            // --- tablo
            PanelKit.StyleGrid(grid);
            grid.Dock = DockStyle.Fill;
            PanelKit.AddColumn(grid, "id", "Id", 6);
            PanelKit.AddColumn(grid, "userName", "Kullanıcı adı", 15);
            PanelKit.AddColumn(grid, "fullName", "Ad soyad", 18);
            PanelKit.AddColumn(grid, "role", "Rol", 12);
            PanelKit.AddColumn(grid, "branch", "Bayi", 14);
            PanelKit.AddColumn(grid, "email", "E-posta", 20);
            PanelKit.AddColumn(grid, "phone", "Telefon", 12);
            PanelKit.AddColumn(grid, "status", "Durum", 12);
            PanelKit.AddColumn(grid, "created", "Kayıt tarihi", 14);
            grid.SelectionChanged += (s, e) => { if (!filling) UpdateButtons(); };
            grid.CellFormatting += (s, e) =>
            {
                if (e.RowIndex < 0 || grid.Columns[e.ColumnIndex].Name != "status") return;
                var row = grid.Rows[e.RowIndex].Tag as Row;
                if (row == null) return;
                e.CellStyle.Font = semiFont;
                e.CellStyle.ForeColor = StatusColor(row);
            };
            var gridCard = new Panel { Dock = DockStyle.Fill, BackColor = PanelKit.Border, Padding = new Padding(1) };
            gridCard.Controls.Add(grid);
            view.Controls.Add(gridCard, 0, 3);

            NavButton nav = AddNav("Kullanıcılar", "user", () => { });
            SelectNav(nav);
            ShowView(view);
            UpdateButtons();
            Shown += async (s, e) => await LoadAsync(0);
        }

        private static bool IsPendingDealer(Row r) { return r.S("RoleName") == "BranchAdmin" && !r.B("IsActive"); }

        private static string StatusText(Row r) { return r.B("IsActive") ? "Aktif" : (IsPendingDealer(r) ? "Onay bekliyor" : "Pasif"); }

        private static Color StatusColor(Row r)
        {
            if (r.B("IsActive")) return Color.FromArgb(21, 128, 61);
            return IsPendingDealer(r) ? Color.FromArgb(180, 83, 9) : Color.FromArgb(185, 28, 28);
        }

        private async Task LoadAsync(int keepUserId)
        {
            ListResult result = await Client.AdminGetUsersAsync();
            if (IsDisposed) return;
            if (CheckExpired(result.SessionExpired)) return;
            if (!result.Success) { ShowError(result.Message ?? "Kullanıcılar alınamadı."); return; }
            users = result.Rows;
            int customers = 0, dealers = 0, pending = 0;
            foreach (Row r in users)
            {
                if (r.S("RoleName") == "Customer") customers++;
                if (r.S("RoleName") == "BranchAdmin") dealers++;
                if (IsPendingDealer(r)) pending++;
            }
            statsLabel.Text = "Toplam " + users.Count + " kullanıcı   •   " + customers + " müşteri   •   " + dealers + " bayi   •   " + pending + " onay bekleyen bayi";
            ApplyFilter(keepUserId);
        }

        private void ApplyFilter(int keepUserId)
        {
            if (keepUserId == 0) keepUserId = SelectedUserId();
            string q = (searchBox.Text ?? "").Trim();
            string role = roleFilter.SelectedIndex > 0 ? RoleFilterCodes[roleFilter.SelectedIndex] : null;
            filling = true;
            grid.Rows.Clear();
            int selectIndex = -1;
            foreach (Row r in users)
            {
                if (role != null && r.S("RoleName") != role) continue;
                if (q.Length > 0 && !Contains(r, q)) continue;
                int i = grid.Rows.Add(
                    r.I("UserId").ToString(CultureInfo.InvariantCulture), r.S("UserName") ?? "-", r.S("FullName"), PanelKit.RoleText(r.S("RoleName")),
                    r.S("BranchName") ?? "-", r.S("Email"), r.S("Phone") ?? "-", StatusText(r), PanelKit.Local(r.Dt("CreatedAt")));
                grid.Rows[i].Tag = r;
                if (r.I("UserId") == keepUserId) selectIndex = i;
            }
            filling = false;
            if (grid.Rows.Count > 0)
            {
                grid.ClearSelection();
                int idx = selectIndex >= 0 ? selectIndex : 0;
                grid.Rows[idx].Selected = true;
                grid.CurrentCell = grid.Rows[idx].Cells[1];
            }
            UpdateButtons();
        }

        private static bool Contains(Row r, string q)
        {
            string[] fields = { r.S("UserName"), r.S("FullName"), r.S("Email"), r.S("Phone"), r.S("BranchName") };
            foreach (string f in fields)
                if (f != null && f.IndexOf(q, StringComparison.CurrentCultureIgnoreCase) >= 0) return true;
            return false;
        }

        private Row SelectedRow()
        {
            return grid.CurrentRow == null ? null : grid.CurrentRow.Tag as Row;
        }

        private int SelectedUserId() { Row r = SelectedRow(); return r == null ? 0 : r.I("UserId"); }

        private void UpdateButtons()
        {
            Row r = SelectedRow();
            resetButton.Enabled = r != null;
            toggleButton.Enabled = r != null;
            if (r == null) { toggleButton.Text = "Aktif/Pasif yap"; return; }
            toggleButton.Text = r.B("IsActive") ? "Pasif yap" : (IsPendingDealer(r) ? "Onayla ve aktif et" : "Aktif yap");
        }

        private async Task ToggleActiveAsync()
        {
            Row r = SelectedRow();
            if (r == null) return;
            int id = r.I("UserId");
            if (id == User.UserId) { ShowError("Kendi hesabınızı pasif yapamazsınız."); return; }
            bool makeActive = !r.B("IsActive");
            string question = makeActive
                ? r.S("FullName") + " hesabı aktif edilsin mi?"
                : r.S("FullName") + " hesabı pasif yapılsın mı? Açık oturumları kapatılır ve giriş yapamaz.";
            if (MessageBox.Show(this, question, "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            toggleButton.Enabled = false;
            ApiResult result = await Client.AdminSetUserActiveAsync(id, makeActive);
            if (IsDisposed) return;
            if (CheckExpired(result.SessionExpired)) return;
            if (!result.Success) { ShowError(result.Message ?? "İşlem tamamlanamadı."); UpdateButtons(); return; }
            await LoadAsync(id);
        }

        private async Task ResetPasswordAsync()
        {
            Row r = SelectedRow();
            if (r == null) return;
            int id = r.I("UserId");
            if (id == User.UserId) { ShowError("Kendi parolanızı sol menüdeki 'Parolamı değiştir' ile değiştirin."); return; }
            string question = r.S("FullName") + " için yeni bir geçici parola oluşturulsun mu? Mevcut parolası geçersiz olur ve açık oturumları kapanır.";
            if (MessageBox.Show(this, question, "Parola sıfırlama", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            resetButton.Enabled = false;
            ApiResult result = await Client.AdminResetPasswordAsync(id);
            if (IsDisposed) return;
            resetButton.Enabled = true;
            if (CheckExpired(result.SessionExpired)) return;
            if (!result.Success) { ShowError(result.Message ?? "Parola sıfırlanamadı."); return; }
            using (var dialog = new CredentialDialog("Geçici parola oluşturuldu", r.S("FullName") + " için yeni geçici parola aşağıdadır. Kullanıcıya güvenli bir yolla iletin.", r.S("UserName"), result.TempPassword))
                dialog.ShowDialog(this);
        }
    }
}
