using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows.Forms;
using TamirimCepte.Models;
using TamirimCepte.Services;

namespace TamirimCepte.Forms
{
    // =====================================================================
    //  Bayi / Müşteri / Yönetici panelleri için ortak arayüz parçaları
    //  (yalnızca görünüm; iş mantığı servis çağrılarıyla ilgili formlarda)
    // =====================================================================
    internal static class PanelKit
    {
        public static readonly Color Page = Color.FromArgb(244, 247, 251);
        public static readonly Color Border = Color.FromArgb(226, 232, 240);
        public static readonly Color Ink = Color.FromArgb(15, 23, 42);
        public static readonly Color Muted = Color.FromArgb(71, 85, 105);
        public static readonly Color Navy = Color.FromArgb(12, 24, 48);

        public static readonly string[] StatusCodes = { "Received", "Diagnosis", "WaitingApproval", "WaitingParts", "InRepair", "Testing", "ReadyForPickup", "Delivered", "Cancelled" };

        public static string StatusText(string code)
        {
            switch (code)
            {
                case "Received": return "Teslim alındı";
                case "Diagnosis": return "İnceleniyor";
                case "WaitingApproval": return "Onay bekliyor";
                case "WaitingParts": return "Parça bekleniyor";
                case "InRepair": return "Tamirde";
                case "Testing": return "Test ediliyor";
                case "ReadyForPickup": return "Teslime hazır";
                case "Delivered": return "Teslim edildi";
                case "Cancelled": return "İptal edildi";
                default: return code ?? "-";
            }
        }

        public static Color StatusColor(string code)
        {
            switch (code)
            {
                case "Received": return Color.FromArgb(71, 85, 105);
                case "Diagnosis": return Color.FromArgb(109, 40, 217);
                case "WaitingApproval": return Color.FromArgb(180, 83, 9);
                case "WaitingParts": return Color.FromArgb(180, 83, 9);
                case "InRepair": return Color.FromArgb(29, 78, 216);
                case "Testing": return Color.FromArgb(14, 116, 144);
                case "ReadyForPickup": return Color.FromArgb(21, 128, 61);
                case "Delivered": return Color.FromArgb(21, 128, 61);
                case "Cancelled": return Color.FromArgb(185, 28, 28);
                default: return Color.FromArgb(71, 85, 105);
            }
        }

        public static int SuggestedProgress(string code)
        {
            switch (code)
            {
                case "Received": return 10;
                case "Diagnosis": return 25;
                case "WaitingApproval": return 35;
                case "WaitingParts": return 45;
                case "InRepair": return 65;
                case "Testing": return 85;
                case "ReadyForPickup": return 95;
                case "Delivered": return 100;
                default: return -1;
            }
        }

        public static string RoleText(string role)
        {
            switch (role)
            {
                case "SystemAdmin": return "Sistem yöneticisi";
                case "BranchAdmin": return "Bayi";
                case "Customer": return "Müşteri";
                case "Technician": return "Teknisyen";
                default: return role ?? "-";
            }
        }

        public static string DeviceTypeText(string type) { return type == "Tablet" ? "Tablet" : type == "Phone" ? "Telefon" : (type ?? "-"); }

        /// <summary>Veritabanı UTC saatini yerel saate çevirir.</summary>
        public static string Local(DateTime? value)
        {
            if (!value.HasValue) return "-";
            DateTime utc = DateTime.SpecifyKind(value.Value, DateTimeKind.Utc);
            return utc.ToLocalTime().ToString("dd.MM.yyyy HH:mm", CultureInfo.CurrentCulture);
        }

        /// <summary>Kullanıcının girdiği tarih (UTC'ye çevrilmez).</summary>
        public static string Plain(DateTime? value)
        {
            return value.HasValue ? value.Value.ToString("dd.MM.yyyy HH:mm", CultureInfo.CurrentCulture) : "-";
        }

        public static TableLayoutPanel Layout(float[] columns, float[] rows)
        {
            var t = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = Color.Transparent, ColumnCount = columns.Length, RowCount = rows.Length, Margin = Padding.Empty, Padding = Padding.Empty };
            foreach (float c in columns) t.ColumnStyles.Add(c > 0 ? new ColumnStyle(SizeType.Absolute, c) : new ColumnStyle(SizeType.Percent, -c));
            foreach (float r in rows) t.RowStyles.Add(r > 0 ? new RowStyle(SizeType.Absolute, r) : new RowStyle(SizeType.Percent, -r));
            return t;
        }

        public static Label Text(string text, float size, FontStyle style, Color color)
        {
            return new Label { Text = text, AutoSize = true, Font = new Font("Segoe UI", size, style), ForeColor = color, BackColor = Color.Transparent };
        }

        public static void StyleGrid(DataGridView g)
        {
            g.BorderStyle = BorderStyle.None;
            g.BackgroundColor = Color.White;
            g.GridColor = Border;
            g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            g.EnableHeadersVisualStyles = false;
            g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            g.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            g.ColumnHeadersDefaultCellStyle.ForeColor = Muted;
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(248, 250, 252);
            g.ColumnHeadersDefaultCellStyle.SelectionForeColor = Muted;
            g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 9f);
            g.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 0, 0, 0);
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            g.ColumnHeadersHeight = 40;
            g.RowHeadersVisible = false;
            g.AllowUserToAddRows = false;
            g.AllowUserToDeleteRows = false;
            g.AllowUserToResizeRows = false;
            g.ReadOnly = true;
            g.MultiSelect = false;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            g.RowTemplate.Height = 44;
            g.DefaultCellStyle.Font = new Font("Segoe UI", 10f);
            g.DefaultCellStyle.ForeColor = Ink;
            g.DefaultCellStyle.BackColor = Color.White;
            g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(232, 240, 254);
            g.DefaultCellStyle.SelectionForeColor = Ink;
            g.DefaultCellStyle.Padding = new Padding(8, 0, 0, 0);
        }

        public static void AddColumn(DataGridView g, string name, string header, float weight)
        {
            g.Columns.Add(new DataGridViewTextBoxColumn { Name = name, HeaderText = header, FillWeight = weight, SortMode = DataGridViewColumnSortMode.Automatic });
        }

        /// <summary>Parola değiştirme penceresi (zorunlu değişimde de kullanılır).</summary>
        public static bool ChangePassword(IWin32Window owner, ServiceClient client, bool forced)
        {
            var fields = new[]
            {
                FieldSpec.Pass(forced ? "Geçici parola" : "Mevcut parola", forced ? "Size verilen geçici parola" : "Mevcut parolanız"),
                FieldSpec.Pass("Yeni parola", "En az 8 karakter"),
                FieldSpec.Pass("Yeni parola (tekrar)", "Yeni parolayı tekrar girin")
            };
            using (var dialog = new PromptDialog(
                forced ? "Parolanızı belirleyin" : "Parolamı değiştir",
                forced ? "Güvenliğiniz için geçici parolanızı değiştirmeniz gerekiyor." : "Yeni parolanız en az 8 karakter olmalıdır.",
                "Parolayı değiştir", fields,
                async values =>
                {
                    if (values[1] != values[2]) return "Yeni parolalar eşleşmiyor.";
                    if (values[1].Length < 8) return "Yeni parola en az 8 karakter olmalıdır.";
                    ApiResult result = await client.ChangePasswordAsync(values[0], values[1]);
                    return result.Success ? null : (result.Message ?? "Parola değiştirilemedi.");
                }))
            {
                return dialog.ShowDialog(owner) == DialogResult.OK;
            }
        }

        /// <summary>Servis kaydının durum geçmişini gösterir.</summary>
        public static async Task ShowHistory(Form owner, ServiceClient client, int ticketId, string title)
        {
            ListResult result = await client.GetTicketHistoryAsync(ticketId);
            if (!result.Success) { MessageBox.Show(owner, result.Message ?? "Geçmiş alınamadı.", "Durum geçmişi", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            using (var form = new Form())
            {
                form.Text = "Durum geçmişi - " + title;
                form.StartPosition = FormStartPosition.CenterParent;
                form.ClientSize = new Size(760, 420);
                form.BackColor = Color.White;
                form.Font = new Font("Segoe UI", 10f);
                form.ShowInTaskbar = false;
                var grid = new DataGridView { Dock = DockStyle.Fill };
                StyleGrid(grid);
                AddColumn(grid, "date", "Tarih", 22); AddColumn(grid, "status", "Durum", 22); AddColumn(grid, "pct", "%", 8); AddColumn(grid, "by", "İşlemi yapan", 20); AddColumn(grid, "note", "Not", 40);
                foreach (Row r in result.Rows)
                    grid.Rows.Add(Local(r.Dt("ChangedAt")), StatusText(r.S("NewStatus")), r.I("ProgressPercent").ToString(CultureInfo.InvariantCulture), r.S("ChangedByName") ?? "-", r.S("Note") ?? "");
                if (result.Rows.Count == 0) form.Controls.Add(new Label { Text = "Henüz kayıtlı bir geçmiş yok.", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Muted });
                else form.Controls.Add(grid);
                form.ShowDialog(owner);
            }
        }
    }

    // ---------------------------------------------------------------------
    internal sealed class ProgressBarX : Control
    {
        private int value;
        public int Value { get { return value; } set { this.value = Math.Max(0, Math.Min(100, value)); Invalidate(); } }

        public ProgressBarX()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Color.White;
            Height = 10;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float h = Height - 1f;
            using (var track = UiKit.RoundRect(new RectangleF(0, 0, Width - 1f, h), h / 2f))
            using (var b = new SolidBrush(Color.FromArgb(226, 232, 240))) g.FillPath(b, track);
            if (value <= 0) return;
            float w = Math.Max(h, (Width - 1f) * value / 100f);
            using (var fill = UiKit.RoundRect(new RectangleF(0, 0, w, h), h / 2f))
            using (var b = new SolidBrush(value >= 100 ? Color.FromArgb(22, 163, 74) : UiKit.Blue)) g.FillPath(b, fill);
        }
    }

    // ---------------------------------------------------------------------
    internal sealed class NavButton : Control
    {
        public string IconName = "";
        private bool selected;
        private bool hover;
        public bool Selected { get { return selected; } set { selected = value; Invalidate(); } }

        public NavButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI Semibold", 10f);
            Size = new Size(202, 44);
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (selected || hover)
            {
                using (var path = UiKit.RoundRect(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 10f))
                using (var b = new SolidBrush(Color.FromArgb(selected ? 40 : 20, 255, 255, 255))) g.FillPath(b, path);
            }
            Color fore = selected ? Color.White : Color.FromArgb(203, 213, 225);
            UiKit.DrawIcon(g, IconName, new Rectangle(14, (Height - 20) / 2, 20, 20), selected ? Color.FromArgb(103, 232, 249) : fore, 2f);
            TextRenderer.DrawText(g, Text, Font, new Rectangle(46, 0, Width - 52, Height), fore, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }
    }

    // ---------------------------------------------------------------------
    internal sealed class SegmentedToggle : Control
    {
        private readonly string[] items;
        private int selectedIndex;
        public event EventHandler Changed;
        public int SelectedIndex { get { return selectedIndex; } set { selectedIndex = value; Invalidate(); } }

        public SegmentedToggle(string[] items)
        {
            this.items = items;
            SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Color.White;
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI Semibold", 10f);
            Height = 44;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            int index = Math.Min(items.Length - 1, Math.Max(0, e.X * items.Length / Math.Max(1, Width)));
            if (index == selectedIndex) return;
            selectedIndex = index;
            Invalidate();
            if (Changed != null) Changed(this, EventArgs.Empty);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var outer = UiKit.RoundRect(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 10f))
            {
                using (var b = new SolidBrush(Color.FromArgb(241, 245, 249))) g.FillPath(b, outer);
                using (var p = new Pen(UiKit.Line, 1f)) g.DrawPath(p, outer);
            }
            float w = (Width - 8f) / items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                var rect = new RectangleF(4f + i * w, 4f, w, Height - 8f);
                if (i == selectedIndex)
                {
                    using (var path = UiKit.RoundRect(rect, 8f))
                    using (var b = new SolidBrush(UiKit.Blue)) g.FillPath(b, path);
                }
                TextRenderer.DrawText(g, items[i], Font, Rectangle.Round(rect), i == selectedIndex ? Color.White : PanelKit.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
        }
    }

    // ---------------------------------------------------------------------
    internal enum FieldKind { Text, Multi, Combo, Date, Pass }

    internal sealed class FieldSpec
    {
        public FieldKind Kind;
        public string Label;
        public string Hint;
        public bool Optional;
        public string[] Options;
        public string[] Values;

        public static FieldSpec Text(string label, string hint, bool optional) { return new FieldSpec { Kind = FieldKind.Text, Label = label, Hint = hint, Optional = optional }; }
        public static FieldSpec Multi(string label, string hint) { return new FieldSpec { Kind = FieldKind.Multi, Label = label, Hint = hint }; }
        public static FieldSpec Pass(string label, string hint) { return new FieldSpec { Kind = FieldKind.Pass, Label = label, Hint = hint }; }
        public static FieldSpec Date(string label) { return new FieldSpec { Kind = FieldKind.Date, Label = label, Optional = true }; }
        public static FieldSpec Combo(string label, string[] options, string[] values) { return new FieldSpec { Kind = FieldKind.Combo, Label = label, Options = options, Values = values }; }
    }

    /// <summary>Alanları FieldSpec ile tanımlanan genel amaçlı giriş penceresi. submit null dönerse kapanır, metin dönerse hata olarak gösterir.</summary>
    internal sealed class PromptDialog : Form
    {
        private readonly FieldSpec[] fields;
        private readonly Control[] inputs;
        private readonly Func<string[], Task<string>> submit;
        private readonly Label errorLabel = new Label();
        private readonly ModernButton okButton = new ModernButton();
        private readonly ModernButton cancelButton = new ModernButton();

        public PromptDialog(string title, string subtitle, string okText, FieldSpec[] fields, Func<string[], Task<string>> submit)
        {
            this.fields = fields;
            this.submit = submit;
            inputs = new Control[fields.Length];

            Text = title;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 10f);

            int y = 24;
            Controls.Add(new Label { Text = title, Font = new Font("Segoe UI", 16f, FontStyle.Bold), ForeColor = PanelKit.Ink, AutoSize = true, Location = new Point(26, y) });
            y += 40;
            if (!string.IsNullOrEmpty(subtitle))
            {
                Controls.Add(new Label { Text = subtitle, ForeColor = PanelKit.Muted, Font = new Font("Segoe UI", 9.5f), Location = new Point(28, y), Size = new Size(404, 40) });
                y += 46;
            }

            for (int i = 0; i < fields.Length; i++)
            {
                FieldSpec f = fields[i];
                Controls.Add(new Label { Text = f.Label + (f.Optional && f.Kind != FieldKind.Date ? " (isteğe bağlı)" : ""), AutoSize = true, ForeColor = Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI Semibold", 9.5f), Location = new Point(28, y) });
                y += 24;
                if (f.Kind == FieldKind.Combo)
                {
                    var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 11f), Location = new Point(28, y), Width = 404 };
                    combo.Items.AddRange(f.Options);
                    if (combo.Items.Count > 0) combo.SelectedIndex = 0;
                    Controls.Add(combo); inputs[i] = combo; y += 46;
                }
                else if (f.Kind == FieldKind.Date)
                {
                    var picker = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd.MM.yyyy HH:mm", ShowCheckBox = true, Checked = false, Font = new Font("Segoe UI", 11f), Location = new Point(28, y), Width = 404, Value = DateTime.Now.AddDays(3) };
                    Controls.Add(picker); inputs[i] = picker; y += 46;
                }
                else
                {
                    bool multi = f.Kind == FieldKind.Multi;
                    var box = new TextBox { Font = new Font("Segoe UI", 11f), Multiline = multi, UseSystemPasswordChar = f.Kind == FieldKind.Pass, ForeColor = PanelKit.Ink };
                    if (multi) box.Height = 76;
                    if (!string.IsNullOrEmpty(f.Hint)) box.PlaceholderTextCompat(f.Hint);
                    var shell = new RoundedInput(box, "") { Location = new Point(28, y), Size = new Size(404, multi ? 100 : 46), LeftPad = 14 };
                    Controls.Add(shell); inputs[i] = box; y += (multi ? 100 : 46) + 12;
                }
            }

            errorLabel.ForeColor = Color.FromArgb(185, 28, 28); errorLabel.Font = new Font("Segoe UI", 9.5f);
            errorLabel.Location = new Point(28, y); errorLabel.Size = new Size(404, 38);
            Controls.Add(errorLabel);
            y += 42;

            okButton.Text = okText; okButton.Size = new Size(170, 46); okButton.Location = new Point(432 - 170, y); okButton.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
            okButton.Click += async (s, e) => await OnOkAsync();
            cancelButton.Text = "Vazgeç"; cancelButton.Primary = false; cancelButton.Size = new Size(110, 46); cancelButton.Location = new Point(432 - 170 - 120, y); cancelButton.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
            cancelButton.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(okButton); Controls.Add(cancelButton);
            AcceptButton = okButton; CancelButton = cancelButton;
            ClientSize = new Size(460, y + 46 + 24);
        }

        private string[] Collect()
        {
            var values = new string[fields.Length];
            for (int i = 0; i < fields.Length; i++)
            {
                FieldSpec f = fields[i];
                switch (f.Kind)
                {
                    case FieldKind.Combo:
                        var combo = (ComboBox)inputs[i];
                        if (combo.SelectedIndex < 0) { errorLabel.Text = f.Label + " seçin."; return null; }
                        values[i] = f.Values[combo.SelectedIndex];
                        break;
                    case FieldKind.Date:
                        var picker = (DateTimePicker)inputs[i];
                        values[i] = picker.Checked ? picker.Value.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture) : null;
                        break;
                    default:
                        string text = inputs[i].Text ?? "";
                        if (f.Kind != FieldKind.Pass) text = text.Trim();
                        if (!f.Optional && text.Length == 0) { errorLabel.Text = f.Label + " alanı zorunludur."; inputs[i].Focus(); return null; }
                        values[i] = text;
                        break;
                }
            }
            return values;
        }

        private async Task OnOkAsync()
        {
            errorLabel.Text = "";
            string[] values = Collect();
            if (values == null) return;
            okButton.Enabled = false; cancelButton.Enabled = false;
            string original = okButton.Text;
            okButton.Text = "Lütfen bekleyin...";
            string error;
            try { error = await submit(values); }
            catch (Exception ex) { error = "Beklenmeyen hata: " + ex.Message; }
            if (IsDisposed) return;
            okButton.Text = original; okButton.Enabled = true; cancelButton.Enabled = true;
            if (error == null) { DialogResult = DialogResult.OK; Close(); }
            else errorLabel.Text = error;
        }
    }

    // ---------------------------------------------------------------------
    /// <summary>Oluşturulan kullanıcı adı / geçici parolayı bir kez gösterir.</summary>
    internal sealed class CredentialDialog : Form
    {
        public CredentialDialog(string title, string intro, string userName, string tempPassword)
        {
            Text = title;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 10f);
            ClientSize = new Size(480, 360);

            Controls.Add(new Label { Text = title, Font = new Font("Segoe UI", 16f, FontStyle.Bold), ForeColor = PanelKit.Ink, AutoSize = true, Location = new Point(26, 24) });
            Controls.Add(new Label { Text = intro, ForeColor = PanelKit.Muted, Location = new Point(28, 66), Size = new Size(424, 44) });

            int y = 118;
            if (!string.IsNullOrEmpty(userName)) { AddRow("Kullanıcı adı", userName, y); y += 78; }
            AddRow("Geçici parola", tempPassword, y); y += 78;

            Controls.Add(new Label { Text = "Bu parola yalnızca şimdi gösterilir ve tekrar görüntülenemez. Kullanıcı ilk girişte parolasını değiştirmek zorundadır.", ForeColor = Color.FromArgb(180, 83, 9), Font = new Font("Segoe UI", 9.5f), Location = new Point(28, y), Size = new Size(424, 44) });
            var ok = new ModernButton { Text = "Tamam", Size = new Size(140, 46), Location = new Point(480 - 28 - 140, 360 - 24 - 46), Font = new Font("Segoe UI", 10.5f, FontStyle.Bold) };
            ok.Click += (s, e) => { DialogResult = DialogResult.OK; Close(); };
            Controls.Add(ok);
            AcceptButton = ok;
        }

        private void AddRow(string label, string value, int y)
        {
            Controls.Add(new Label { Text = label, AutoSize = true, ForeColor = Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI Semibold", 9.5f), Location = new Point(28, y) });
            var box = new TextBox { Text = value, ReadOnly = true, Font = new Font("Consolas", 12f), BackColor = Color.White, ForeColor = PanelKit.Ink };
            var shell = new RoundedInput(box, "") { Location = new Point(28, y + 24), Size = new Size(330, 46), LeftPad = 14 };
            Controls.Add(shell);
            var copy = new ModernButton { Text = "Kopyala", Primary = false, Size = new Size(94, 46), Location = new Point(28 + 330 + 8, y + 24), Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
            copy.Click += (s, e) => { try { Clipboard.SetText(value); copy.Text = "Kopyalandı"; } catch (Exception) { copy.Text = "Kopyalanamadı"; } };
            Controls.Add(copy);
        }
    }

    // ---------------------------------------------------------------------
    /// <summary>Soldaki kenar çubuğu + sağdaki içerik alanı olan ortak panel penceresi.</summary>
    internal abstract class PanelShell : Form
    {
        protected readonly LoginResult User;
        protected readonly ServiceClient Client = new ServiceClient();
        protected readonly Panel Content;
        private readonly BufferedPanel side;
        private readonly List<NavButton> navs = new List<NavButton>();
        private readonly Label nameLabel;
        private readonly Label roleLabel;
        private readonly NavButton passwordNav;
        private readonly NavButton logoutNav;
        private int navY = 118;

        protected PanelShell(LoginResult user, string roleText, string title)
        {
            User = user;
            Text = "Tamirim Cepte | " + title;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1200, 740);
            MinimumSize = new Size(1060, 660);
            BackColor = PanelKit.Page;
            Font = new Font("Segoe UI", 10F);

            side = new BufferedPanel { Dock = DockStyle.Left, Width = 250, BackColor = PanelKit.Navy };
            side.Paint += (s, e) => UiKit.PaintHero(e.Graphics, side.ClientRectangle);
            Controls.Add(side);

            side.Controls.Add(new IconTile { IconName = "t", FillColor = Color.FromArgb(63, 211, 230), IconColor = PanelKit.Navy, Stroke = 2.8f, Radius = 11, Location = new Point(24, 28), Size = new Size(42, 42) });
            side.Controls.Add(UiKit.HeroLabel("Tamirim Cepte", new Font("Segoe UI", 13f, FontStyle.Bold), Color.White, 76, 26, 170, 26));
            side.Controls.Add(UiKit.HeroLabel(roleText.ToUpperInvariant(), new Font("Segoe UI", 7.5f, FontStyle.Bold), Color.FromArgb(165, 243, 252), 77, 52, 170, 16));

            nameLabel = UiKit.HeroLabel(user.FullName ?? user.UserName ?? "", new Font("Segoe UI Semibold", 10.5f), Color.White, 24, 0, 206, 22);
            roleLabel = UiKit.HeroLabel(PanelKit.RoleText(user.RoleName), new Font("Segoe UI", 9f), Color.FromArgb(147, 197, 253), 24, 0, 206, 18);
            passwordNav = new NavButton { Text = "Parolamı değiştir", IconName = "lock", Location = new Point(24, 0) };
            logoutNav = new NavButton { Text = "Çıkış yap", IconName = "arrow", Location = new Point(24, 0) };
            passwordNav.Click += (s, e) => PanelKit.ChangePassword(this, Client, false);
            logoutNav.Click += (s, e) => { DialogResult = DialogResult.Retry; Close(); };
            side.Controls.Add(nameLabel); side.Controls.Add(roleLabel); side.Controls.Add(passwordNav); side.Controls.Add(logoutNav);
            side.Resize += (s, e) => PositionBottom();

            Content = new Panel { Dock = DockStyle.Fill, BackColor = PanelKit.Page, Padding = new Padding(28, 24, 28, 20) };
            Controls.Add(Content);
            Content.BringToFront();

            Shown += (s, e) => PositionBottom();
            FormClosed += (s, e) => { var ignored = Client.LogoutAsync(); };
        }

        private void PositionBottom()
        {
            int h = side.Height;
            logoutNav.Top = h - 24 - 44;
            passwordNav.Top = logoutNav.Top - 50;
            roleLabel.Top = passwordNav.Top - 14 - 18;
            nameLabel.Top = roleLabel.Top - 22;
        }

        protected NavButton AddNav(string text, string icon, Action onClick)
        {
            var button = new NavButton { Text = text, IconName = icon, Location = new Point(24, navY) };
            navY += 50;
            button.Click += (s, e) => { SelectNav(button); onClick(); };
            navs.Add(button);
            side.Controls.Add(button);
            return button;
        }

        protected void SelectNav(NavButton selected)
        {
            foreach (NavButton n in navs) n.Selected = n == selected;
        }

        protected void ShowView(Control view)
        {
            Content.Controls.Clear();
            view.Dock = DockStyle.Fill;
            Content.Controls.Add(view);
        }

        /// <summary>Oturum süresi dolduysa kullanıcıyı giriş ekranına döndürür.</summary>
        protected bool CheckExpired(bool expired)
        {
            if (!expired) return false;
            MessageBox.Show(this, "Oturumunuzun süresi doldu. Lütfen yeniden giriş yapın.", "Oturum", MessageBoxButtons.OK, MessageBoxIcon.Information);
            DialogResult = DialogResult.Retry;
            Close();
            return true;
        }

        protected void ShowError(string message)
        {
            MessageBox.Show(this, message, "İşlem tamamlanamadı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    // ---------------------------------------------------------------------
    /// <summary>Müşteri ekranındaki cihaz durum kartı.</summary>
    internal sealed class TicketCard : Control
    {
        private readonly Row row;
        private bool hover;
        public int TicketId { get { return row.I("TicketId"); } }
        public string Title { get { return ((row.S("Brand") ?? "") + " " + (row.S("Model") ?? "")).Trim(); } }

        public TicketCard(Row row)
        {
            this.row = row;
            SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = PanelKit.Page;
            Height = 156;
            Cursor = Cursors.Hand;
            Margin = new Padding(0, 0, 0, 14);
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var card = UiKit.RoundRect(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 14f))
            {
                using (var b = new SolidBrush(Color.White)) g.FillPath(b, card);
                using (var p = new Pen(hover ? UiKit.Blue : PanelKit.Border, hover ? 1.6f : 1f)) g.DrawPath(p, card);
            }

            using (var tile = UiKit.RoundRect(new RectangleF(22, 22, 48, 48), 12f))
            using (var b = new SolidBrush(Color.FromArgb(239, 246, 255))) g.FillPath(b, tile);
            UiKit.DrawIcon(g, "phone", new Rectangle(34, 34, 24, 24), UiKit.Blue, 2f);

            var titleFont = new Font("Segoe UI Semibold", 12.5f);
            var small = new Font("Segoe UI", 9f);
            var semi = new Font("Segoe UI Semibold", 9f);
            TextRenderer.DrawText(g, Title, titleFont, new Rectangle(86, 20, Width - 280, 26), PanelKit.Ink, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, (PanelKit.DeviceTypeText(row.S("DeviceType")) + "  •  Kayıt no: " + (row.S("TicketNumber") ?? "-")), small, new Rectangle(86, 46, Width - 280, 20), PanelKit.Muted, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

            string status = row.S("CurrentStatus");
            string statusText = PanelKit.StatusText(status);
            Color sc = PanelKit.StatusColor(status);
            Size ts = TextRenderer.MeasureText(g, statusText, semi, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding);
            var badge = new RectangleF(Width - 22 - ts.Width - 26, 24, ts.Width + 26, 28);
            using (var path = UiKit.RoundRect(badge, 14f))
            using (var b = new SolidBrush(Color.FromArgb(28, sc))) g.FillPath(b, path);
            TextRenderer.DrawText(g, statusText, semi, Rectangle.Round(badge), sc, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            TextRenderer.DrawText(g, "Arıza: " + (row.S("ProblemDescription") ?? "-"), small, new Rectangle(86, 74, Width - 110, 20), PanelKit.Muted, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

            int pct = Math.Max(0, Math.Min(100, row.I("ProgressPercent")));
            float barW = Width - 86 - 80;
            using (var track = UiKit.RoundRect(new RectangleF(86, 104, barW, 10), 5f))
            using (var b = new SolidBrush(Color.FromArgb(226, 232, 240))) g.FillPath(b, track);
            if (pct > 0)
            {
                using (var fill = UiKit.RoundRect(new RectangleF(86, 104, Math.Max(10f, barW * pct / 100f), 10), 5f))
                using (var b = new SolidBrush(pct >= 100 ? Color.FromArgb(22, 163, 74) : UiKit.Blue)) g.FillPath(b, fill);
            }
            TextRenderer.DrawText(g, "%" + pct, semi, new Rectangle(86 + (int)barW + 10, 98, 60, 22), PanelKit.Ink, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            string est = row.Dt("EstimatedDeliveryAt").HasValue ? PanelKit.Plain(row.Dt("EstimatedDeliveryAt")) : "Belirlenmedi";
            TextRenderer.DrawText(g, "Tahmini teslim: " + est + "     Son güncelleme: " + PanelKit.Local(row.Dt("UpdatedAt")), small, new Rectangle(86, 126, Width - 110, 20), PanelKit.Muted, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            titleFont.Dispose(); small.Dispose(); semi.Dispose();
        }
    }
}
