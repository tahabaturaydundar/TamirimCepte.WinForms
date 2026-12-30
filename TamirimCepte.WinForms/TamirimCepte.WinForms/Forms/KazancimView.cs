using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using TamirimCepte.Models;
using TamirimCepte.Services;

namespace TamirimCepte.Forms
{
    /// <summary>Bayinin teslim edilen işlerden kazancı. Tarih olarak kaydın son güncellenme (teslim) tarihi alınır.</summary>
    internal sealed class KazancimView : Panel
    {
        private static readonly CultureInfo Tr = new CultureInfo("tr-TR");
        private readonly ServiceClient client;
        private readonly Func<bool, bool> expired;
        private readonly Action<string> error;
        private readonly ComboBox year = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 100 };
        private readonly Label[] cards = new Label[4];
        private readonly Panel chart = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
        private readonly DataGridView months = new DataGridView();
        private readonly DataGridView jobs = new DataGridView();
        private List<Row> delivered = new List<Row>();
        private readonly decimal[] labor = new decimal[12], parts = new decimal[12];
        private bool filling;

        public KazancimView(ServiceClient client, Func<bool, bool> expired, Action<string> error)
        {
            this.client = client; this.expired = expired; this.error = error;
            var root = PanelKit.Layout(new[] { -100f }, new[] { 50f, 84f, -45f, -55f });

            var top = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
            var title = PanelKit.Text("Kazancım", 20f, FontStyle.Bold, PanelKit.Ink); title.Margin = new Padding(0, 0, 24, 0);
            var export = new ModernButton { Text = "Excel'e aktar (CSV)", Primary = false, Size = new Size(180, 38), Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
            year.Margin = new Padding(0, 8, 12, 0);
            year.SelectedIndexChanged += (s, e) => { if (!filling) Fill(); };
            export.Click += (s, e) => Export();
            top.Controls.Add(title); top.Controls.Add(year); top.Controls.Add(export);
            root.Controls.Add(top, 0, 0);

            var row = PanelKit.Layout(new[] { -25f, -25f, -25f, -25f }, new[] { -100f });
            for (int i = 0; i < 4; i++)
            {
                cards[i] = new Label { Dock = DockStyle.Fill, BackColor = Color.White, ForeColor = PanelKit.Ink, Font = new Font("Segoe UI Semibold", 11f), TextAlign = ContentAlignment.MiddleCenter };
                row.Controls.Add(cards[i], i, 0);
            }
            root.Controls.Add(row, 0, 1);

            chart.Paint += DrawChart; chart.Resize += (s, e) => chart.Invalidate();
            root.Controls.Add(chart, 0, 2);

            var tables = PanelKit.Layout(new[] { -45f, -55f }, new[] { -100f });
            Setup(months, "Ay", "İş", "İşçilik", "Parça", "Ciro");
            Setup(jobs, "Kayıt no", "Müşteri", "Cihaz", "İşçilik", "Parça");
            months.SelectionChanged += (s, e) => { if (!filling) FillJobs(); };
            tables.Controls.Add(months, 0, 0); tables.Controls.Add(jobs, 1, 0);
            root.Controls.Add(tables, 0, 3);
            Controls.Add(root);
        }

        private static void Setup(DataGridView g, params string[] headers)
        {
            PanelKit.StyleGrid(g); g.Dock = DockStyle.Fill;
            for (int i = 0; i < headers.Length; i++) PanelKit.AddColumn(g, "c" + i, headers[i], 20);
        }

        private static DateTime When(Row r)
        {
            DateTime d = r.Dt("UpdatedAt") ?? r.Dt("CreatedAt") ?? DateTime.MinValue;
            return DateTime.SpecifyKind(d, DateTimeKind.Utc).ToLocalTime();
        }

        private static string Money(decimal v) { return v.ToString("N2", Tr) + " ₺"; }

        public async Task LoadAsync()
        {
            ListResult result = await client.GetBranchTicketsAsync();
            if (IsDisposed || expired(result.SessionExpired)) return;
            if (!result.Success) { error(result.Message ?? "Kazanç bilgisi alınamadı."); return; }
            delivered = result.Rows.Where(r => r.S("CurrentStatus") == "Delivered").ToList();

            int selected = year.SelectedItem is int ? (int)year.SelectedItem : DateTime.Now.Year;
            var years = delivered.Select(r => When(r).Year).Concat(new[] { DateTime.Now.Year }).Distinct().OrderByDescending(y => y).ToList();
            filling = true;
            year.Items.Clear();
            foreach (int y in years) year.Items.Add(y);
            year.SelectedItem = years.Contains(selected) ? selected : years[0];
            filling = false;
            Fill();
        }

        private void Fill()
        {
            int y = (int)year.SelectedItem;
            filling = true;
            months.Rows.Clear();
            for (int m = 0; m < 12; m++)
            {
                var list = delivered.Where(r => When(r).Year == y && When(r).Month == m + 1).ToList();
                labor[m] = list.Sum(r => r.M("LaborCost"));
                parts[m] = list.Sum(r => r.M("PartsCost"));
                months.Rows.Add(Tr.DateTimeFormat.GetMonthName(m + 1), list.Count, Money(labor[m]), Money(parts[m]), Money(labor[m] + parts[m]));
            }
            DateTime now = DateTime.Now;
            cards[0].Text = "Bu ay işçilik\n" + Money(delivered.Where(r => When(r).Year == now.Year && When(r).Month == now.Month).Sum(r => r.M("LaborCost")));
            cards[1].Text = y + " işçilik\n" + Money(labor.Sum());
            cards[2].Text = y + " toplam ciro\n" + Money(labor.Sum() + parts.Sum());
            cards[3].Text = "Tüm zamanlar ciro\n" + Money(delivered.Sum(r => r.M("LaborCost") + r.M("PartsCost")));
            months.ClearSelection();
            months.CurrentCell = months.Rows[y == now.Year ? now.Month - 1 : 11].Cells[0];
            months.CurrentRow.Selected = true;
            filling = false;
            FillJobs();
            chart.Invalidate();
        }

        private void FillJobs()
        {
            jobs.Rows.Clear();
            if (months.CurrentRow == null || !(year.SelectedItem is int)) return;
            int y = (int)year.SelectedItem, m = months.CurrentRow.Index + 1;
            foreach (Row r in delivered.Where(t => When(t).Year == y && When(t).Month == m))
                jobs.Rows.Add(r.S("TicketNumber"), r.S("CustomerName"), r.S("Brand") + " " + r.S("Model"), Money(r.M("LaborCost")), Money(r.M("PartsCost")));
        }

        private void DrawChart(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            decimal max = Enumerable.Range(0, 12).Max(i => labor[i] + parts[i]);
            float slot = (chart.Width - 24) / 12f, floor = chart.Height - 24, space = floor - 30;
            using (var blue = new SolidBrush(Color.FromArgb(47, 111, 237)))
            using (var cyan = new SolidBrush(Color.FromArgb(63, 211, 230)))
            using (var font = new Font("Segoe UI", 8f))
            {
                g.FillRectangle(blue, 12, 8, 10, 10); g.DrawString("İşçilik", font, Brushes.Black, 25, 5);
                g.FillRectangle(cyan, 90, 8, 10, 10); g.DrawString("Parça", font, Brushes.Black, 103, 5);
                g.DrawString("En yüksek ay: " + Money(max), font, Brushes.DimGray, 170, 5);
                for (int i = 0; i < 12; i++)
                {
                    float x = 12 + i * slot + slot * 0.2f, w = slot * 0.6f;
                    float h1 = max == 0 ? 0 : (float)(labor[i] / max) * space, h2 = max == 0 ? 0 : (float)(parts[i] / max) * space;
                    g.FillRectangle(blue, x, floor - h1, w, h1);
                    g.FillRectangle(cyan, x, floor - h1 - h2, w, h2);
                    g.DrawString(Tr.DateTimeFormat.GetAbbreviatedMonthName(i + 1), font, Brushes.DimGray, x, floor + 4);
                }
            }
        }

        private void Export()
        {
            if (!(year.SelectedItem is int)) return;
            using (var dialog = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = "Kazanc_" + year.SelectedItem + ".csv" })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                var text = new StringBuilder("Ay;İş;İşçilik;Parça;Ciro\r\n");
                foreach (DataGridViewRow r in months.Rows)
                    text.AppendLine(string.Join(";", r.Cells.Cast<DataGridViewCell>().Select(c => Convert.ToString(c.Value)).ToArray()));
                try { File.WriteAllText(dialog.FileName, text.ToString(), Encoding.UTF8); }
                catch (IOException ex) { error("Dosya yazılamadı: " + ex.Message); }
            }
        }
    }
}
