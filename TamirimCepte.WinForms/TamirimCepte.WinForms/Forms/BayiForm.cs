using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows.Forms;
using TamirimCepte.Models;

namespace TamirimCepte.Forms
{
    /// <summary>Bayi (BranchAdmin) paneli: müşteri ekler, cihaz ekler, servis kaydı açar; durum / ilerleme / not günceller.</summary>
    internal sealed class BayiForm : PanelShell
    {
        // --- görünümler
        private readonly TableLayoutPanel ticketsView;
        private readonly TableLayoutPanel customersView;

        // --- servis kayıtları
        private readonly DataGridView ticketGrid = new DataGridView();
        private readonly TextBox searchBox = new TextBox();
        private readonly ComboBox statusFilter = new ComboBox();
        private List<Row> tickets = new List<Row>();
        private bool fillingTickets;
        private int currentTicketId;
        private bool loadingEditor;

        // --- düzenleme paneli
        private readonly Panel editorInner = new Panel { BackColor = Color.White, AutoScroll = true };
        private readonly Panel editorFields = new Panel { BackColor = Color.White, Visible = false };
        private readonly Label editorEmpty = new Label();
        private readonly Label edTitle = new Label();
        private readonly Label edDevice = new Label();
        private readonly Label edProblem = new Label();
        private readonly ComboBox edStatus = new ComboBox();
        private readonly TrackBar edProgress = new TrackBar();
        private readonly ProgressBarX edBar = new ProgressBarX();
        private readonly Label edPct = new Label();
        private readonly NumericUpDown edLabor = new NumericUpDown();
        private readonly NumericUpDown edParts = new NumericUpDown();
        private readonly Label edTotal = new Label();
        private readonly DateTimePicker edEta = new DateTimePicker();
        private readonly TextBox edNotes = new TextBox();
        private readonly Label edMessage = new Label();
        private readonly ModernButton edSave = new ModernButton();
        private readonly ModernButton edHistory = new ModernButton();

        // --- müşteriler
        private readonly DataGridView customerGrid = new DataGridView();
        private readonly DataGridView deviceGrid = new DataGridView();
        private readonly Label deviceHeading = new Label();
        private List<Row> customers = new List<Row>();
        private bool fillingCustomers;
        private int deviceRequest;
        private bool sessionLost;

        private readonly Font semiFont = new Font("Segoe UI Semibold", 10f);
        private NavButton navTickets;

        public BayiForm(LoginResult user) : base(user, "Bayi paneli", "Bayi paneli")
        {
            ticketsView = BuildTicketsView();
            customersView = BuildCustomersView();

            navTickets = AddNav("Servis kayıtları", "bolt", () => { ShowView(ticketsView); });
            AddNav("Müşteriler", "user", () => { ShowView(customersView); });
            var earningsView = new KazancimView(Client, CheckExpired, ShowError);
            AddNav("Kazancım", "bolt", async () => { ShowView(earningsView); await earningsView.LoadAsync(); });
            SelectNav(navTickets);
            ShowView(ticketsView);

            Shown += async (s, e) => { await LoadCustomersAsync(0); await LoadTicketsAsync(0); };
        }

        // =================================================================
        //  SERVİS KAYITLARI GÖRÜNÜMÜ
        // =================================================================
        private TableLayoutPanel BuildTicketsView()
        {
            var root = PanelKit.Layout(new[] { -100f }, new[] { 78f, 58f, -100f });

            // başlık + düğmeler
            var header = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
            header.Controls.Add(PanelKit.Text("Servis kayıtları", 20f, FontStyle.Bold, PanelKit.Ink));
            var sub = PanelKit.Text("Cihazların durumunu, ilerlemesini ve notlarını güncelleyin. Müşteri yalnızca durum ve ilerlemeyi görür.", 10f, FontStyle.Regular, PanelKit.Muted);
            sub.Location = new Point(2, 42);
            header.Controls.Add(sub);
            var btnNew = new ModernButton { Text = "Yeni servis kaydı", Size = new Size(180, 44), Font = new Font("Segoe UI", 10f, FontStyle.Bold) };
            var btnRefresh = new ModernButton { Text = "Yenile", Primary = false, Size = new Size(100, 44), Font = new Font("Segoe UI", 10f, FontStyle.Bold) };
            btnNew.Click += async (s, e) => await NewTicketAsync(null);
            btnRefresh.Click += async (s, e) => { await LoadTicketsAsync(currentTicketId); };
            header.Controls.Add(btnNew); header.Controls.Add(btnRefresh);
            header.Resize += (s, e) => { btnNew.Location = new Point(header.Width - 180, 0); btnRefresh.Location = new Point(btnNew.Left - 110, 0); };
            root.Controls.Add(header, 0, 0);

            // filtre çubuğu
            var filter = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
            searchBox.Font = new Font("Segoe UI", 11f);
            searchBox.PlaceholderTextCompat("Kayıt no, müşteri veya cihaz ara");
            searchBox.TextChanged += (s, e) => ApplyTicketFilter(0);
            filter.Controls.Add(new RoundedInput(searchBox, "search") { Location = new Point(0, 4), Size = new Size(340, 46) });
            statusFilter.DropDownStyle = ComboBoxStyle.DropDownList; statusFilter.Font = new Font("Segoe UI", 11f); statusFilter.Width = 200; statusFilter.Location = new Point(356, 12);
            statusFilter.Items.Add("Tüm durumlar");
            foreach (string code in PanelKit.StatusCodes) statusFilter.Items.Add(PanelKit.StatusText(code));
            statusFilter.SelectedIndex = 0;
            statusFilter.SelectedIndexChanged += (s, e) => ApplyTicketFilter(0);
            filter.Controls.Add(statusFilter);
            root.Controls.Add(filter, 0, 1);

            // gövde: tablo + düzenleme paneli
            var body = PanelKit.Layout(new[] { -100f, 430f }, new[] { -100f });

            PanelKit.StyleGrid(ticketGrid);
            ticketGrid.Dock = DockStyle.Fill;
            PanelKit.AddColumn(ticketGrid, "no", "Kayıt no", 17);
            PanelKit.AddColumn(ticketGrid, "customer", "Müşteri", 20);
            PanelKit.AddColumn(ticketGrid, "device", "Cihaz", 20);
            PanelKit.AddColumn(ticketGrid, "status", "Durum", 17);
            PanelKit.AddColumn(ticketGrid, "pct", "%", 7);
            PanelKit.AddColumn(ticketGrid, "updated", "Güncelleme", 19);
            ticketGrid.SelectionChanged += (s, e) => { if (!fillingTickets) OnTicketSelected(); };
            ticketGrid.CellFormatting += (s, e) =>
            {
                if (e.RowIndex < 0 || ticketGrid.Columns[e.ColumnIndex].Name != "status") return;
                var row = ticketGrid.Rows[e.RowIndex].Tag as Row;
                if (row == null) return;
                e.CellStyle.Font = semiFont;
                e.CellStyle.ForeColor = PanelKit.StatusColor(row.S("CurrentStatus"));
            };
            var gridCard = new Panel { Dock = DockStyle.Fill, BackColor = PanelKit.Border, Padding = new Padding(1) };
            gridCard.Controls.Add(ticketGrid);
            body.Controls.Add(gridCard, 0, 0);

            BuildEditor();
            var editorCard = new Panel { Dock = DockStyle.Fill, BackColor = PanelKit.Border, Padding = new Padding(1), Margin = new Padding(16, 0, 0, 0) };
            editorCard.Controls.Add(editorInner);
            editorInner.Dock = DockStyle.Fill;
            body.Controls.Add(editorCard, 1, 0);

            root.Controls.Add(body, 0, 2);
            return root;
        }

        private void BuildEditor()
        {
            editorEmpty.Text = "Düzenlemek için soldaki listeden bir servis kaydı seçin.";
            editorEmpty.Dock = DockStyle.Fill; editorEmpty.TextAlign = ContentAlignment.MiddleCenter; editorEmpty.ForeColor = PanelKit.Muted; editorEmpty.Font = new Font("Segoe UI", 10.5f);
            editorInner.Controls.Add(editorEmpty);

            editorFields.Location = new Point(0, 0);
            editorFields.Size = new Size(400, 660);
            editorInner.Controls.Add(editorFields);
            editorInner.AutoScrollMinSize = new Size(0, 670);
            editorInner.Resize += (s, e) => editorFields.Width = Math.Max(380, editorInner.ClientSize.Width);

            const int x = 20;
            const int w = 360;

            edTitle.Location = new Point(x, 16); edTitle.Size = new Size(w, 26); edTitle.Font = new Font("Segoe UI", 12.5f, FontStyle.Bold); edTitle.ForeColor = PanelKit.Ink;
            edDevice.Location = new Point(x, 44); edDevice.Size = new Size(w, 22); edDevice.ForeColor = PanelKit.Muted; edDevice.Font = new Font("Segoe UI", 10f);
            edProblem.Location = new Point(x, 68); edProblem.Size = new Size(w, 46); edProblem.ForeColor = PanelKit.Muted; edProblem.Font = new Font("Segoe UI", 9.5f);
            editorFields.Controls.Add(edTitle); editorFields.Controls.Add(edDevice); editorFields.Controls.Add(edProblem);

            AddEditorLabel("Durum", x, 120);
            edStatus.DropDownStyle = ComboBoxStyle.DropDownList; edStatus.Font = new Font("Segoe UI", 11f); edStatus.Location = new Point(x, 144); edStatus.Width = w;
            foreach (string code in PanelKit.StatusCodes) edStatus.Items.Add(PanelKit.StatusText(code));
            edStatus.SelectedIndexChanged += (s, e) =>
            {
                if (loadingEditor || edStatus.SelectedIndex < 0) return;
                int suggested = PanelKit.SuggestedProgress(PanelKit.StatusCodes[edStatus.SelectedIndex]);
                if (suggested >= 0) SetProgress(suggested);
            };
            editorFields.Controls.Add(edStatus);

            AddEditorLabel("Tamamlanma durumu", x, 186);
            edProgress.Minimum = 0; edProgress.Maximum = 100; edProgress.TickFrequency = 10; edProgress.SmallChange = 5; edProgress.LargeChange = 10;
            edProgress.Location = new Point(x - 6, 208); edProgress.Width = w + 12; edProgress.Height = 40;
            edProgress.ValueChanged += (s, e) => { edBar.Value = edProgress.Value; edPct.Text = "%" + edProgress.Value; };
            edBar.Location = new Point(x, 252); edBar.Size = new Size(w - 60, 12);
            edPct.Location = new Point(x + w - 52, 246); edPct.Size = new Size(52, 22); edPct.TextAlign = ContentAlignment.MiddleRight; edPct.Font = new Font("Segoe UI Semibold", 10f); edPct.ForeColor = PanelKit.Ink; edPct.Text = "%0";
            editorFields.Controls.Add(edProgress); editorFields.Controls.Add(edBar); editorFields.Controls.Add(edPct);

            AddEditorLabel("İşçilik (₺)", x, 282); AddEditorLabel("Parça (₺)", x + 190, 282);
            StyleMoney(edLabor, x, 306, 170); StyleMoney(edParts, x + 190, 306, 170);
            edTotal.Location = new Point(x, 342); edTotal.Size = new Size(w, 22); edTotal.Font = new Font("Segoe UI Semibold", 10f); edTotal.ForeColor = PanelKit.Ink; edTotal.Text = "Toplam: 0,00 ₺";
            editorFields.Controls.Add(edTotal);

            AddEditorLabel("Tahmini teslim tarihi", x, 374);
            edEta.Format = DateTimePickerFormat.Custom; edEta.CustomFormat = "dd.MM.yyyy HH:mm"; edEta.ShowCheckBox = true; edEta.Font = new Font("Segoe UI", 11f); edEta.Location = new Point(x, 398); edEta.Width = w;
            editorFields.Controls.Add(edEta);

            AddEditorLabel("Cihaz notu (yalnızca bayi görür)", x, 440);
            edNotes.Multiline = true; edNotes.Font = new Font("Segoe UI", 10.5f); edNotes.Height = 84; edNotes.ForeColor = PanelKit.Ink;
            editorFields.Controls.Add(new RoundedInput(edNotes, "") { Location = new Point(x, 464), Size = new Size(w, 108), LeftPad = 14 });

            edMessage.Location = new Point(x, 580); edMessage.Size = new Size(w, 22); edMessage.Font = new Font("Segoe UI", 9.5f); edMessage.ForeColor = PanelKit.Muted;
            editorFields.Controls.Add(edMessage);

            edSave.Text = "Kaydet"; edSave.Location = new Point(x, 608); edSave.Size = new Size(220, 46); edSave.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
            edSave.Click += async (s, e) => await SaveTicketAsync();
            edHistory.Text = "Geçmiş"; edHistory.Primary = false; edHistory.Location = new Point(x + 232, 608); edHistory.Size = new Size(128, 46); edHistory.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
            edHistory.Click += async (s, e) => { if (currentTicketId > 0) await PanelKit.ShowHistory(this, Client, currentTicketId, edTitle.Text); };
            editorFields.Controls.Add(edSave); editorFields.Controls.Add(edHistory);
        }

        private void AddEditorLabel(string text, int x, int y)
        {
            editorFields.Controls.Add(new Label { Text = text, AutoSize = true, Location = new Point(x, y), ForeColor = Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI Semibold", 9.5f) });
        }

        private void StyleMoney(NumericUpDown box, int x, int y, int width)
        {
            box.DecimalPlaces = 2; box.Minimum = 0; box.Maximum = 10000000; box.Increment = 10; box.ThousandsSeparator = true;
            box.Font = new Font("Segoe UI", 11f); box.Location = new Point(x, y); box.Width = width; box.TextAlign = HorizontalAlignment.Right;
            box.ValueChanged += (s, e) => edTotal.Text = "Toplam: " + (edLabor.Value + edParts.Value).ToString("N2", CultureInfo.CurrentCulture) + " ₺";
            editorFields.Controls.Add(box);
        }

        private void SetProgress(int value)
        {
            edProgress.Value = Math.Max(0, Math.Min(100, value));
            edBar.Value = edProgress.Value;
            edPct.Text = "%" + edProgress.Value;
        }

        private async Task LoadTicketsAsync(int keepTicketId)
        {
            ListResult result = await Client.GetBranchTicketsAsync();
            if (IsDisposed) return;
            if (CheckExpired(result.SessionExpired)) return;
            if (!result.Success) { ShowError(result.Message ?? "Servis kayıtları alınamadı."); return; }
            tickets = result.Rows;
            ApplyTicketFilter(keepTicketId);
        }

        private void ApplyTicketFilter(int keepTicketId)
        {
            if (keepTicketId == 0) keepTicketId = currentTicketId;
            string q = (searchBox.Text ?? "").Trim();
            string status = statusFilter.SelectedIndex > 0 ? PanelKit.StatusCodes[statusFilter.SelectedIndex - 1] : null;
            fillingTickets = true;
            ticketGrid.Rows.Clear();
            int selectIndex = -1;
            foreach (Row r in tickets)
            {
                if (status != null && r.S("CurrentStatus") != status) continue;
                string device = ((r.S("Brand") ?? "") + " " + (r.S("Model") ?? "")).Trim();
                if (q.Length > 0 && !(Has(r.S("TicketNumber"), q) || Has(r.S("CustomerName"), q) || Has(device, q))) continue;
                int i = ticketGrid.Rows.Add(r.S("TicketNumber"), r.S("CustomerName"), device, PanelKit.StatusText(r.S("CurrentStatus")), r.I("ProgressPercent").ToString(CultureInfo.InvariantCulture) + "%", PanelKit.Local(r.Dt("UpdatedAt")));
                ticketGrid.Rows[i].Tag = r;
                if (r.I("TicketId") == keepTicketId) selectIndex = i;
            }
            fillingTickets = false;
            ticketGrid.ClearSelection();
            if (selectIndex >= 0)
            {
                ticketGrid.Rows[selectIndex].Selected = true;
                ticketGrid.CurrentCell = ticketGrid.Rows[selectIndex].Cells[0];
            }
            OnTicketSelected();
        }

        private static bool Has(string value, string q) { return value != null && value.IndexOf(q, StringComparison.CurrentCultureIgnoreCase) >= 0; }

        private void OnTicketSelected()
        {
            Row row = (ticketGrid.SelectedRows.Count > 0) ? ticketGrid.SelectedRows[0].Tag as Row : null;
            if (row == null)
            {
                currentTicketId = 0;
                editorFields.Visible = false; editorEmpty.Visible = true;
                return;
            }
            LoadEditor(row);
        }

        private void LoadEditor(Row r)
        {
            loadingEditor = true;
            currentTicketId = r.I("TicketId");
            edTitle.Text = (r.S("TicketNumber") ?? "") + "  •  " + (r.S("CustomerName") ?? "");
            edDevice.Text = ((r.S("Brand") ?? "") + " " + (r.S("Model") ?? "")).Trim() + "  (" + PanelKit.DeviceTypeText(r.S("DeviceType")) + ")";
            edProblem.Text = "Arıza: " + (r.S("ProblemDescription") ?? "-");
            int idx = Array.IndexOf(PanelKit.StatusCodes, r.S("CurrentStatus"));
            edStatus.SelectedIndex = idx >= 0 ? idx : 0;
            SetProgress(r.I("ProgressPercent"));
            edLabor.Value = Math.Min(edLabor.Maximum, Math.Max(0, r.M("LaborCost")));
            edParts.Value = Math.Min(edParts.Maximum, Math.Max(0, r.M("PartsCost")));
            edTotal.Text = "Toplam: " + (edLabor.Value + edParts.Value).ToString("N2", CultureInfo.CurrentCulture) + " ₺";
            DateTime? eta = r.Dt("EstimatedDeliveryAt");
            if (eta.HasValue && eta.Value > edEta.MinDate && eta.Value < edEta.MaxDate) { edEta.Value = eta.Value; edEta.Checked = true; }
            else { edEta.Value = DateTime.Now.AddDays(3); edEta.Checked = false; }
            edNotes.Text = r.S("TechnicianNotes") ?? "";
            edMessage.Text = "";
            editorEmpty.Visible = false; editorFields.Visible = true;
            loadingEditor = false;
        }

        private async Task SaveTicketAsync()
        {
            if (currentTicketId <= 0 || edStatus.SelectedIndex < 0) return;
            string code = PanelKit.StatusCodes[edStatus.SelectedIndex];
            DateTime? eta = edEta.Checked ? (DateTime?)edEta.Value : null;
            edSave.Enabled = false;
            edMessage.ForeColor = PanelKit.Muted; edMessage.Text = "Kaydediliyor...";
            int ticketId = currentTicketId;
            ApiResult result = await Client.UpdateTicketStatusAsync(ticketId, code, edProgress.Value, edLabor.Value, edParts.Value, eta, edNotes.Text);
            if (IsDisposed) return;
            edSave.Enabled = true;
            if (CheckExpired(result.SessionExpired)) return;
            if (!result.Success) { edMessage.ForeColor = Color.FromArgb(185, 28, 28); edMessage.Text = result.Message ?? "Kaydedilemedi."; return; }
            edMessage.ForeColor = Color.FromArgb(21, 128, 61); edMessage.Text = "Kaydedildi.";
            await LoadTicketsAsync(ticketId);
            edMessage.ForeColor = Color.FromArgb(21, 128, 61); edMessage.Text = "Kaydedildi.";
        }

        // =================================================================
        //  MÜŞTERİLER GÖRÜNÜMÜ
        // =================================================================
        private TableLayoutPanel BuildCustomersView()
        {
            var root = PanelKit.Layout(new[] { -100f }, new[] { 78f, -58f, 46f, -42f });

            var header = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
            header.Controls.Add(PanelKit.Text("Müşteriler", 20f, FontStyle.Bold, PanelKit.Ink));
            var sub = PanelKit.Text("Müşteri ekleyin, cihazlarını kaydedin ve servis kaydı açın.", 10f, FontStyle.Regular, PanelKit.Muted);
            sub.Location = new Point(2, 42);
            header.Controls.Add(sub);
            var btnAdd = new ModernButton { Text = "Müşteri ekle", Size = new Size(150, 44), Font = new Font("Segoe UI", 10f, FontStyle.Bold) };
            var btnDevice = new ModernButton { Text = "Cihaz ekle", Primary = false, Size = new Size(120, 44), Font = new Font("Segoe UI", 10f, FontStyle.Bold) };
            var btnTicket = new ModernButton { Text = "Servis kaydı aç", Primary = false, Size = new Size(150, 44), Font = new Font("Segoe UI", 10f, FontStyle.Bold) };
            var btnRefresh = new ModernButton { Text = "Yenile", Primary = false, Size = new Size(90, 44), Font = new Font("Segoe UI", 10f, FontStyle.Bold) };
            btnAdd.Click += async (s, e) => await AddCustomerAsync();
            btnDevice.Click += async (s, e) => await AddDeviceAsync();
            btnTicket.Click += async (s, e) => { Row c = SelectedCustomer(); if (c == null) { ShowError("Önce listeden bir müşteri seçin."); return; } await NewTicketAsync(c); };
            btnRefresh.Click += async (s, e) => await LoadCustomersAsync(SelectedCustomerId());
            header.Controls.Add(btnAdd); header.Controls.Add(btnDevice); header.Controls.Add(btnTicket); header.Controls.Add(btnRefresh);
            header.Resize += (s, e) =>
            {
                btnRefresh.Location = new Point(header.Width - 90, 0);
                btnTicket.Location = new Point(btnRefresh.Left - 10 - 150, 0);
                btnDevice.Location = new Point(btnTicket.Left - 10 - 120, 0);
                btnAdd.Location = new Point(btnDevice.Left - 10 - 150, 0);
            };
            root.Controls.Add(header, 0, 0);

            PanelKit.StyleGrid(customerGrid);
            customerGrid.Dock = DockStyle.Fill;
            PanelKit.AddColumn(customerGrid, "name", "Ad soyad", 24);
            PanelKit.AddColumn(customerGrid, "user", "Kullanıcı adı", 18);
            PanelKit.AddColumn(customerGrid, "phone", "Telefon", 16);
            PanelKit.AddColumn(customerGrid, "mail", "E-posta", 26);
            PanelKit.AddColumn(customerGrid, "created", "Kayıt tarihi", 16);
            customerGrid.SelectionChanged += async (s, e) => { if (!fillingCustomers) await LoadDevicesAsync(); };
            var customerCard = new Panel { Dock = DockStyle.Fill, BackColor = PanelKit.Border, Padding = new Padding(1) };
            customerCard.Controls.Add(customerGrid);
            root.Controls.Add(customerCard, 0, 1);

            deviceHeading.Dock = DockStyle.Fill; deviceHeading.TextAlign = ContentAlignment.BottomLeft; deviceHeading.Font = new Font("Segoe UI Semibold", 10.5f); deviceHeading.ForeColor = PanelKit.Ink;
            deviceHeading.Text = "Seçili müşterinin cihazları";
            deviceHeading.Padding = new Padding(2, 0, 0, 6);
            var deviceBar = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
            var btnReset = new ModernButton { Text = "Müşteri parolasını sıfırla", Primary = false, Dock = DockStyle.Right, Width = 230, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
            btnReset.Click += async (s, e) => await ResetCustomerPasswordAsync();
            deviceBar.Controls.Add(deviceHeading); deviceBar.Controls.Add(btnReset);
            root.Controls.Add(deviceBar, 0, 2);

            PanelKit.StyleGrid(deviceGrid);
            deviceGrid.Dock = DockStyle.Fill;
            deviceGrid.RowTemplate.Height = 38;
            PanelKit.AddColumn(deviceGrid, "type", "Tür", 10);
            PanelKit.AddColumn(deviceGrid, "brand", "Marka", 16);
            PanelKit.AddColumn(deviceGrid, "model", "Model", 22);
            PanelKit.AddColumn(deviceGrid, "serial", "Seri no", 22);
            PanelKit.AddColumn(deviceGrid, "imei", "IMEI", 18);
            PanelKit.AddColumn(deviceGrid, "created", "Eklenme", 14);
            var deviceCard = new Panel { Dock = DockStyle.Fill, BackColor = PanelKit.Border, Padding = new Padding(1) };
            deviceCard.Controls.Add(deviceGrid);
            root.Controls.Add(deviceCard, 0, 3);
            return root;
        }

        private Row SelectedCustomer()
        {
            return customerGrid.SelectedRows.Count > 0 ? customerGrid.SelectedRows[0].Tag as Row : null;
        }

        private int SelectedCustomerId() { Row r = SelectedCustomer(); return r == null ? 0 : r.I("UserId"); }

        private async Task LoadCustomersAsync(int keepUserId)
        {
            ListResult result = await Client.GetBranchCustomersAsync();
            if (IsDisposed) return;
            if (CheckExpired(result.SessionExpired)) return;
            if (!result.Success) { ShowError(result.Message ?? "Müşteriler alınamadı."); return; }
            customers = result.Rows;
            fillingCustomers = true;
            customerGrid.Rows.Clear();
            int selectIndex = -1;
            foreach (Row r in customers)
            {
                int i = customerGrid.Rows.Add(r.S("FullName"), r.S("UserName") ?? "-", r.S("Phone") ?? "-", r.S("Email"), PanelKit.Local(r.Dt("CreatedAt")));
                customerGrid.Rows[i].Tag = r;
                if (r.I("UserId") == keepUserId) selectIndex = i;
            }
            fillingCustomers = false;
            customerGrid.ClearSelection();
            if (customerGrid.Rows.Count > 0)
            {
                int idx = selectIndex >= 0 ? selectIndex : 0;
                customerGrid.Rows[idx].Selected = true;
                customerGrid.CurrentCell = customerGrid.Rows[idx].Cells[0];
            }
            await LoadDevicesAsync();
        }

        private async Task LoadDevicesAsync()
        {
            Row customer = SelectedCustomer();
            int request = ++deviceRequest;
            deviceGrid.Rows.Clear();
            if (customer == null) { deviceHeading.Text = "Seçili müşterinin cihazları"; return; }
            deviceHeading.Text = customer.S("FullName") + " - cihazlar";
            ListResult result = await Client.GetCustomerDevicesAsync(customer.I("UserId"));
            if (IsDisposed || request != deviceRequest) return;
            if (CheckExpired(result.SessionExpired)) return;
            if (!result.Success) { deviceHeading.Text = result.Message ?? "Cihazlar alınamadı."; return; }
            foreach (Row d in result.Rows)
                deviceGrid.Rows.Add(PanelKit.DeviceTypeText(d.S("DeviceType")), d.S("Brand"), d.S("Model"), d.S("SerialNumber"), d.S("IMEI") ?? "-", PanelKit.Local(d.Dt("CreatedAt")));
            if (result.Rows.Count == 0) deviceHeading.Text = customer.S("FullName") + " - henüz cihaz eklenmemiş";
        }

        // =================================================================
        //  İŞLEMLER (diyaloglar)
        // =================================================================
        private async Task AddCustomerAsync()
        {
            ApiResult created = null;
            sessionLost = false;
            var fields = new[]
            {
                FieldSpec.Text("Ad soyad", "Müşterinin adı ve soyadı", false),
                FieldSpec.Text("Telefon", "05xx xxx xx xx", false),
                FieldSpec.Text("E-posta", "ornek@eposta.com", false)
            };
            using (var dialog = new PromptDialog("Müşteri ekle", "Müşteri için kullanıcı adı ve geçici parola oluşturulur; müşteri ilk girişte parolasını değiştirir.", "Müşteriyi ekle", fields,
                async v =>
                {
                    ApiResult r = await Client.AddCustomerAsync(v[0], v[2], v[1]);
                    if (r.SessionExpired) { sessionLost = true; return "Oturum süresi doldu."; }
                    if (!r.Success) return r.Message ?? "Müşteri eklenemedi.";
                    created = r;
                    return null;
                }))
            {
                DialogResult outcome = dialog.ShowDialog(this);
                if (CheckExpired(sessionLost)) return;
                if (outcome != DialogResult.OK || created == null) return;
            }
            using (var credentials = new CredentialDialog("Müşteri oluşturuldu", "Müşteriye aşağıdaki giriş bilgilerini iletin. Müşteri bu bilgilerle kendi cihazlarının durumunu görebilir.", created.UserName, created.TempPassword))
                credentials.ShowDialog(this);
            await LoadCustomersAsync(created.UserId);
        }

        private async Task ResetCustomerPasswordAsync()
        {
            Row customer = SelectedCustomer();
            if (customer == null) { ShowError("Önce listeden bir müşteri seçin."); return; }
            string question = customer.S("FullName") + " için geçici parola oluşturulsun mu? Eski parolası geçersiz olur. Müşterinin kimliğini doğruladığınızdan emin olun.";
            if (MessageBox.Show(this, question, "Parola sıfırlama", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            ApiResult result = await Client.CallAsync("BranchResetCustomerPassword", "customerUserId", customer.I("UserId").ToString());
            if (IsDisposed || CheckExpired(result.SessionExpired)) return;
            if (!result.Success) { ShowError(result.Message ?? "Parola sıfırlanamadı."); return; }
            using (var dialog = new CredentialDialog("Geçici parola oluşturuldu", "Müşteri ilk girişte yeni parola belirleyecek.", customer.S("UserName"), result.TempPassword))
                dialog.ShowDialog(this);
        }

        private async Task AddDeviceAsync()
        {
            Row customer = SelectedCustomer();
            if (customer == null) { ShowError("Önce listeden bir müşteri seçin."); return; }
            sessionLost = false;
            bool added = false;
            var fields = new[]
            {
                FieldSpec.Combo("Cihaz türü", new[] { "Telefon", "Tablet" }, new[] { "Phone", "Tablet" }),
                FieldSpec.Text("Marka", "Örn. Apple, Samsung", false),
                FieldSpec.Text("Model", "Örn. iPhone 13", false),
                FieldSpec.Text("Seri numarası", "Cihazın seri numarası", false),
                FieldSpec.Text("IMEI", "15 haneli IMEI", true)
            };
            int customerId = customer.I("UserId");
            using (var dialog = new PromptDialog("Cihaz ekle", customer.S("FullName") + " için yeni cihaz kaydı.", "Cihazı ekle", fields,
                async v =>
                {
                    ApiResult r = await Client.AddDeviceAsync(customerId, v[0], v[1], v[2], v[3], v[4]);
                    if (r.SessionExpired) { sessionLost = true; return "Oturum süresi doldu."; }
                    if (!r.Success) return r.Message ?? "Cihaz eklenemedi.";
                    added = true;
                    return null;
                }))
            {
                DialogResult outcome = dialog.ShowDialog(this);
                if (CheckExpired(sessionLost)) return;
                if (outcome != DialogResult.OK) return;
            }
            if (added) await LoadDevicesAsync();
        }

        /// <summary>Servis kaydı aç: müşteri verilmediyse önce müşteri seçtirir, sonra cihaz + arıza bilgisini alır.</summary>
        private async Task NewTicketAsync(Row customer)
        {
            if (customer == null)
            {
                if (customers.Count == 0) await LoadCustomersAsync(0);
                if (customers.Count == 0) { ShowError("Önce 'Müşteriler' bölümünden bir müşteri ekleyin."); return; }
                var names = new string[customers.Count];
                var ids = new string[customers.Count];
                for (int i = 0; i < customers.Count; i++)
                {
                    names[i] = customers[i].S("FullName") + " (" + (customers[i].S("UserName") ?? "-") + ")";
                    ids[i] = customers[i].I("UserId").ToString(CultureInfo.InvariantCulture);
                }
                string chosen = null;
                using (var pick = new PromptDialog("Yeni servis kaydı", "Önce cihazı servise gelen müşteriyi seçin.", "Devam",
                    new[] { FieldSpec.Combo("Müşteri", names, ids) },
                    v => { chosen = v[0]; return Task.FromResult<string>(null); }))
                {
                    if (pick.ShowDialog(this) != DialogResult.OK || chosen == null) return;
                }
                int chosenId = int.Parse(chosen, CultureInfo.InvariantCulture);
                customer = customers.Find(c => c.I("UserId") == chosenId);
                if (customer == null) return;
            }

            ListResult devices = await Client.GetCustomerDevicesAsync(customer.I("UserId"));
            if (IsDisposed) return;
            if (CheckExpired(devices.SessionExpired)) return;
            if (!devices.Success) { ShowError(devices.Message ?? "Cihazlar alınamadı."); return; }
            if (devices.Rows.Count == 0)
            {
                ShowError(customer.S("FullName") + " için kayıtlı cihaz yok. Önce 'Müşteriler' bölümünden 'Cihaz ekle' ile cihazı kaydedin.");
                return;
            }
            var deviceNames = new string[devices.Rows.Count];
            var deviceIds = new string[devices.Rows.Count];
            for (int i = 0; i < devices.Rows.Count; i++)
            {
                Row d = devices.Rows[i];
                deviceNames[i] = PanelKit.DeviceTypeText(d.S("DeviceType")) + " - " + d.S("Brand") + " " + d.S("Model") + " (" + d.S("SerialNumber") + ")";
                deviceIds[i] = d.I("DeviceId").ToString(CultureInfo.InvariantCulture);
            }

            sessionLost = false;
            int newTicketId = 0;
            var fields = new[]
            {
                FieldSpec.Combo("Cihaz", deviceNames, deviceIds),
                FieldSpec.Multi("Arıza açıklaması", "Müşterinin bildirdiği sorunu yazın (en az 5 karakter)"),
                FieldSpec.Date("Tahmini teslim tarihi")
            };
            using (var dialog = new PromptDialog("Servis kaydı aç", customer.S("FullName") + " için yeni servis kaydı.", "Servis kaydı aç", fields,
                async v =>
                {
                    DateTime? eta = v[2] == null ? (DateTime?)null : DateTime.Parse(v[2], CultureInfo.InvariantCulture);
                    ApiResult r = await Client.CreateTicketAsync(int.Parse(v[0], CultureInfo.InvariantCulture), v[1], eta);
                    if (r.SessionExpired) { sessionLost = true; return "Oturum süresi doldu."; }
                    if (!r.Success) return r.Message ?? "Servis kaydı açılamadı.";
                    newTicketId = r.NewId;
                    return null;
                }))
            {
                DialogResult outcome = dialog.ShowDialog(this);
                if (CheckExpired(sessionLost)) return;
                if (outcome != DialogResult.OK) return;
            }
            SelectNavTickets();
            await LoadTicketsAsync(newTicketId);
        }

        private void SelectNavTickets()
        {
            SelectNav(navTickets);
            ShowView(ticketsView);
        }
    }
}
