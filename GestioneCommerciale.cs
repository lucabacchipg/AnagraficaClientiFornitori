using System.Globalization;
using System.Text.Json;

namespace AnagraficaClientiFornitori;

internal sealed class Pagamento
{
    public string Codice { get; set; } = "";
    public string Descrizione { get; set; } = "";
    public override string ToString() => $"{Codice} - {Descrizione}";
}

internal sealed class Preventivo
{
    public int Numero { get; set; }
    public int? ClienteCodice { get; set; }
    public string Cliente { get; set; } = "";
    public string Oggetto { get; set; } = "";
    public DateTime DataCreazione { get; set; } = DateTime.Today;
    public string CodicePagamento { get; set; } = "";
    public List<RigaPreventivo> Righe { get; set; } = [];
    public decimal CostoTotale => Righe.Sum(r => r.CostoTotale);
    public decimal RicavoTotale => Righe.Sum(r => r.RicavoTotale);
    public decimal Margine => RicavoTotale - CostoTotale;
    public decimal RicaricoPercentuale => CostoTotale == 0 ? 0 : Margine / CostoTotale * 100m;
}

internal sealed class RigaPreventivo
{
    public string CodiceProdotto { get; set; } = "";
    public string Descrizione { get; set; } = "";
    public decimal CostoUnitario { get; set; }
    public decimal RicavoUnitario { get; set; }
    public decimal RicaricoPercentuale { get; set; }
    public decimal Quantita { get; set; } = 1;
    public decimal CostoTotale { get; set; }
    public decimal RicavoTotale { get; set; }
}

internal static class ArchivioCommerciale
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static List<T> Load<T>(string path)
    {
        try
        {
            return File.Exists(path) ? JsonSerializer.Deserialize<List<T>>(File.ReadAllText(path)) ?? [] : [];
        }
        catch (Exception ex)
        {
            MessageBox.Show("Impossibile leggere l'archivio:\r\n" + ex.Message, "Errore", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return [];
        }
    }

    public static void Save<T>(string path, List<T> values)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(values, JsonOptions));
        File.Move(temp, path, true);
    }

    public static Button Button(string text, Color color, int width = 110) => new()
    {
        Text = text, Width = width, Height = 36, BackColor = color, ForeColor = Color.White,
        FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, FlatAppearance = { BorderSize = 0 }
    };
}

internal sealed class PagamentiForm : Form
{
    private readonly string filePath;
    private readonly List<Pagamento> payments;
    private readonly DataGridView grid = new();
    private readonly TextBox code = new() { MaxLength = 10, CharacterCasing = CharacterCasing.Upper };
    private readonly TextBox description = new() { MaxLength = 50 };
    private string? editingCode;

    public PagamentiForm(string dataDir)
    {
        filePath = Path.Combine(dataDir, "pagamenti.json");
        payments = ArchivioCommerciale.Load<Pagamento>(filePath);
        Text = "Tabella pagamenti";
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(850, 560);
        MinimumSize = new Size(760, 500);
        Font = new Font("Segoe UI", 10f);
        BuildUi();
        RefreshGrid();
        NewPayment();
    }

    private void BuildUi()
    {
        var shell = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1, Padding = new Padding(20), BackColor = Color.FromArgb(246, 248, 251) };
        shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 115));
        shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        Controls.Add(shell);

        var form = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
        form.Controls.Add(new Label { Text = "Codice pagamento *", AutoSize = true, Location = new Point(18, 20) });
        code.Location = new Point(165, 17); code.Width = 150; form.Controls.Add(code);
        form.Controls.Add(new Label { Text = "Descrizione *", AutoSize = true, Location = new Point(18, 62) });
        description.Location = new Point(165, 59); description.Width = 450; form.Controls.Add(description);
        var save = ArchivioCommerciale.Button("Salva", Color.FromArgb(30, 125, 83));
        save.Location = new Point(635, 56); save.Click += (_, _) => SavePayment(); form.Controls.Add(save);
        shell.Controls.Add(form, 0, 0);

        grid.Dock = DockStyle.Fill; grid.BackgroundColor = Color.White; grid.BorderStyle = BorderStyle.None;
        grid.ReadOnly = true; grid.AllowUserToAddRows = false; grid.RowHeadersVisible = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect; grid.MultiSelect = false; grid.AutoGenerateColumns = false;
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Codice", DataPropertyName = "Codice", Width = 180 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Descrizione", DataPropertyName = "Descrizione", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
        grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) EditPayment(); };
        shell.Controls.Add(grid, 0, 1);

        var bar = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(0, 7, 0, 0) };
        var add = ArchivioCommerciale.Button("Nuovo", Color.FromArgb(30, 125, 83)); add.Click += (_, _) => NewPayment();
        var edit = ArchivioCommerciale.Button("Modifica", Color.FromArgb(65, 117, 160)); edit.Click += (_, _) => EditPayment();
        var delete = ArchivioCommerciale.Button("Elimina", Color.FromArgb(181, 64, 64)); delete.Click += (_, _) => DeletePayment();
        var close = ArchivioCommerciale.Button("Chiudi", Color.FromArgb(90, 100, 112)); close.Click += (_, _) => Close();
        bar.Controls.AddRange([add, edit, delete, close]); shell.Controls.Add(bar, 0, 2);
    }

    private void RefreshGrid()
    {
        grid.DataSource = null;
        grid.DataSource = payments.OrderBy(p => p.Codice).ToList();
    }

    private void NewPayment() { editingCode = null; code.Clear(); description.Clear(); code.ReadOnly = false; code.Focus(); }

    private void EditPayment()
    {
        if (grid.CurrentRow?.DataBoundItem is not Pagamento p) return;
        editingCode = p.Codice; code.Text = p.Codice; description.Text = p.Descrizione; code.ReadOnly = true; description.Focus();
    }

    private void SavePayment()
    {
        var c = code.Text.Trim().ToUpperInvariant(); var d = description.Text.Trim();
        if (c.Length == 0 || d.Length == 0) { Warn("Codice e descrizione sono obbligatori."); return; }
        if (c.Length > 10 || d.Length > 50) { Warn("Il codice può avere massimo 10 caratteri e la descrizione massimo 50."); return; }
        if (editingCode is null && payments.Any(p => p.Codice.Equals(c, StringComparison.OrdinalIgnoreCase))) { Warn("Il codice pagamento esiste già."); return; }
        if (editingCode is null) payments.Add(new Pagamento { Codice = c, Descrizione = d });
        else payments.First(p => p.Codice == editingCode).Descrizione = d;
        try { ArchivioCommerciale.Save(filePath, payments); RefreshGrid(); NewPayment(); }
        catch (Exception ex) { Warn(ex.Message); }
    }

    private void DeletePayment()
    {
        if (grid.CurrentRow?.DataBoundItem is not Pagamento p) return;
        if (MessageBox.Show($"Eliminare il pagamento {p.Codice}?", "Conferma", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        payments.RemoveAll(x => x.Codice == p.Codice);
        try { ArchivioCommerciale.Save(filePath, payments); RefreshGrid(); NewPayment(); } catch (Exception ex) { Warn(ex.Message); }
    }

    private static void Warn(string text) => MessageBox.Show(text, "Attenzione", MessageBoxButtons.OK, MessageBoxIcon.Warning);
}

internal sealed class PreventiviForm : Form
{
    private readonly string filePath;
    private readonly string dataDir;
    private readonly List<Soggetto> customers;
    private readonly List<Preventivo> quotes;
    private readonly DataGridView grid = new();

    public PreventiviForm(string dataDir, List<Soggetto> customers)
    {
        this.dataDir = dataDir; this.customers = customers;
        filePath = Path.Combine(dataDir, "preventivi.json");
        quotes = ArchivioCommerciale.Load<Preventivo>(filePath);
        Text = "Gestione preventivi"; StartPosition = FormStartPosition.CenterParent;
        Size = new Size(1100, 650); MinimumSize = new Size(900, 550); Font = new Font("Segoe UI", 10f);
        BuildUi(); RefreshGrid();
    }

    private void BuildUi()
    {
        var shell = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1, Padding = new Padding(20), BackColor = Color.FromArgb(246, 248, 251) };
        shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 60)); shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 55)); Controls.Add(shell);
        shell.Controls.Add(new Label { Text = "Preventivi", Font = new Font("Segoe UI Semibold", 20f), AutoSize = true, ForeColor = Color.FromArgb(35, 48, 62), Margin = new Padding(0, 8, 0, 0) }, 0, 0);
        grid.Dock = DockStyle.Fill; grid.BackgroundColor = Color.White; grid.BorderStyle = BorderStyle.None; grid.ReadOnly = true; grid.AllowUserToAddRows = false;
        grid.RowHeadersVisible = false; grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect; grid.MultiSelect = false; grid.AutoGenerateColumns = false;
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Numero", DataPropertyName = "NumeroVisuale", Width = 90 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Data", DataPropertyName = "DataVisuale", Width = 100 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Cliente", DataPropertyName = "Cliente", Width = 220 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Oggetto", DataPropertyName = "Oggetto", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = 180 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Pagamento", DataPropertyName = "CodicePagamento", Width = 120 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Costo", DataPropertyName = "CostoVisuale", Width = 105 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Ricavo", DataPropertyName = "RicavoVisuale", Width = 105 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Margine %", DataPropertyName = "MargineVisuale", Width = 95 });
        grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) EditSelected(); };
        shell.Controls.Add(grid, 0, 1);
        var bar = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(0, 9, 0, 0) };
        var add = ArchivioCommerciale.Button("Nuovo", Color.FromArgb(30, 125, 83)); add.Click += (_, _) => NewQuote();
        var edit = ArchivioCommerciale.Button("Modifica", Color.FromArgb(65, 117, 160)); edit.Click += (_, _) => EditSelected();
        var delete = ArchivioCommerciale.Button("Elimina", Color.FromArgb(181, 64, 64)); delete.Click += (_, _) => DeleteSelected();
        var close = ArchivioCommerciale.Button("Chiudi", Color.FromArgb(90, 100, 112)); close.Click += (_, _) => Close();
        bar.Controls.AddRange([add, edit, delete, close]); shell.Controls.Add(bar, 0, 2);
    }

    private void RefreshGrid()
    {
        grid.DataSource = null;
        grid.DataSource = quotes.OrderByDescending(q => q.Numero).Select(q => new
        {
            Quote = q, NumeroVisuale = q.Numero.ToString("D5"), DataVisuale = q.DataCreazione.ToString("dd/MM/yyyy"), q.Cliente, q.Oggetto, q.CodicePagamento,
            CostoVisuale = q.CostoTotale.ToString("C2"), RicavoVisuale = q.RicavoTotale.ToString("C2"), MargineVisuale = q.RicaricoPercentuale.ToString("N2") + "%"
        }).ToList();
    }

    private Preventivo? SelectedQuote()
    {
        if (grid.CurrentRow?.DataBoundItem is null) return null;
        var prop = grid.CurrentRow.DataBoundItem.GetType().GetProperty("Quote");
        return prop?.GetValue(grid.CurrentRow.DataBoundItem) as Preventivo;
    }

    private void NewQuote()
    {
        var next = quotes.Count == 0 ? 1 : quotes.Max(q => q.Numero) + 1;
        if (next > 99999)
        {
            MessageBox.Show("È stato raggiunto il limite del numeratore a 5 cifre.", "Attenzione", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        var q = new Preventivo { Numero = next };
        using var form = new PreventivoEditor(q, customers, LoadPayments());
        if (form.ShowDialog(this) != DialogResult.OK) return;
        quotes.Add(q); SaveAndRefresh();
    }

    private void EditSelected()
    {
        var q = SelectedQuote(); if (q is null) return;
        using var form = new PreventivoEditor(q, customers, LoadPayments());
        if (form.ShowDialog(this) == DialogResult.OK) SaveAndRefresh();
    }

    private void DeleteSelected()
    {
        var q = SelectedQuote(); if (q is null) return;
        if (MessageBox.Show($"Eliminare il preventivo {q.Numero:D5}?", "Conferma", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        quotes.Remove(q); SaveAndRefresh();
    }

    private List<Pagamento> LoadPayments() => ArchivioCommerciale.Load<Pagamento>(Path.Combine(dataDir, "pagamenti.json"));
    private void SaveAndRefresh() { try { ArchivioCommerciale.Save(filePath, quotes); RefreshGrid(); } catch (Exception ex) { MessageBox.Show(ex.Message, "Errore", MessageBoxButtons.OK, MessageBoxIcon.Error); } }
}

internal sealed class PreventivoEditor : Form
{
    private readonly Preventivo quote;
    private readonly ComboBox customer = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox payment = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox subject = new() { MaxLength = 250 };
    private readonly DateTimePicker date = new() { Format = DateTimePickerFormat.Short };
    private readonly DataGridView lines = new();
    private readonly Label totals = new();
    private bool calculating;

    public PreventivoEditor(Preventivo quote, List<Soggetto> customers, List<Pagamento> payments)
    {
        this.quote = quote;
        Text = $"Preventivo {quote.Numero:D5}"; StartPosition = FormStartPosition.CenterParent;
        Size = new Size(1320, 720); MinimumSize = new Size(1100, 620); Font = new Font("Segoe UI", 9.5f);
        BuildUi();
        customer.Items.Add(new CustomerItem(null, "(Nessun cliente selezionato)"));
        foreach (var c in customers.OrderBy(c => c.RagioneSociale)) customer.Items.Add(new CustomerItem(c.Codice, c.RagioneSociale));
        customer.SelectedIndex = Math.Max(0, customer.Items.Cast<CustomerItem>().ToList().FindIndex(x => x.Code == quote.ClienteCodice));
        payment.Items.Add(new Pagamento { Codice = "", Descrizione = "(Nessun pagamento selezionato)" });
        foreach (var p in payments.OrderBy(p => p.Codice)) payment.Items.Add(p);
        var paymentIndex = payment.Items.Cast<Pagamento>().ToList().FindIndex(p => p.Codice == quote.CodicePagamento);
        payment.SelectedIndex = paymentIndex >= 0 ? paymentIndex : 0;
        subject.Text = quote.Oggetto; date.Value = quote.DataCreazione;
        foreach (var r in quote.Righe) AddLine(r);
        UpdateTotals();
    }

    private void BuildUi()
    {
        var shell = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 4, ColumnCount = 1, Padding = new Padding(16), BackColor = Color.FromArgb(246, 248, 251) };
        shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 130)); shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 42)); shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 50)); Controls.Add(shell);
        var head = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
        head.Controls.Add(new Label { Text = $"Numero: {quote.Numero:D5}", Font = new Font("Segoe UI Semibold", 12f), AutoSize = true, Location = new Point(18, 16) });
        head.Controls.Add(new Label { Text = "Data creazione", AutoSize = true, Location = new Point(220, 19) }); date.Location = new Point(330, 15); date.Width = 120; head.Controls.Add(date);
        head.Controls.Add(new Label { Text = "Cliente", AutoSize = true, Location = new Point(18, 58) }); customer.Location = new Point(100, 54); customer.Width = 420; head.Controls.Add(customer);
        head.Controls.Add(new Label { Text = "Pagamento", AutoSize = true, Location = new Point(550, 58) }); payment.Location = new Point(650, 54); payment.Width = 360; head.Controls.Add(payment);
        head.Controls.Add(new Label { Text = "Oggetto *", AutoSize = true, Location = new Point(18, 96) }); subject.Location = new Point(100, 92); subject.Width = 910; head.Controls.Add(subject);
        shell.Controls.Add(head, 0, 0);

        ConfigureLines(); shell.Controls.Add(lines, 0, 1);
        var totalsBar = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
        totals.AutoSize = true; totals.Font = new Font("Segoe UI Semibold", 11f); totals.Location = new Point(18, 11); totalsBar.Controls.Add(totals); shell.Controls.Add(totalsBar, 0, 2);
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0), FlowDirection = FlowDirection.LeftToRight };
        var add = ArchivioCommerciale.Button("Aggiungi riga", Color.FromArgb(65, 117, 160), 130); add.Click += (_, _) => lines.Rows.Add("", "", 0m, 0m, 0m, 1m, 0m, 0m);
        var remove = ArchivioCommerciale.Button("Elimina riga", Color.FromArgb(181, 64, 64), 130); remove.Click += (_, _) => { if (lines.CurrentRow is { IsNewRow: false }) lines.Rows.Remove(lines.CurrentRow); UpdateTotals(); };
        var save = ArchivioCommerciale.Button("Salva preventivo", Color.FromArgb(30, 125, 83), 150); save.Click += (_, _) => SaveQuote();
        var cancel = ArchivioCommerciale.Button("Annulla", Color.FromArgb(90, 100, 112)); cancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
        buttons.Controls.AddRange([add, remove, save, cancel]); shell.Controls.Add(buttons, 0, 3);
    }

    private void ConfigureLines()
    {
        lines.Dock = DockStyle.Fill; lines.BackgroundColor = Color.White; lines.BorderStyle = BorderStyle.None; lines.RowHeadersVisible = false;
        lines.AllowUserToAddRows = true; lines.AllowUserToDeleteRows = true; lines.EditMode = DataGridViewEditMode.EditOnKeystrokeOrF2;
        lines.Columns.Add(TextColumn("Codice", "Codice prodotto", 130));
        lines.Columns.Add(TextColumn("Descrizione", "Descrizione", 260, true));
        lines.Columns.Add(NumberColumn("CostoUnitario", "Costo unitario", 105));
        lines.Columns.Add(NumberColumn("RicavoUnitario", "Ricavo unitario", 105));
        lines.Columns.Add(NumberColumn("Ricarico", "Ricarico %", 90));
        lines.Columns.Add(NumberColumn("Quantita", "Quantità", 80));
        lines.Columns.Add(NumberColumn("CostoTotale", "Costo totale", 105));
        lines.Columns.Add(NumberColumn("RicavoTotale", "Ricavo totale", 105));
        lines.CellEndEdit += (_, e) => RecalculateRow(e.RowIndex, e.ColumnIndex);
        lines.RowsRemoved += (_, _) => UpdateTotals();
    }

    private static DataGridViewTextBoxColumn TextColumn(string name, string header, int width, bool fill = false) => new()
    {
        Name = name, HeaderText = header, Width = width, AutoSizeMode = fill ? DataGridViewAutoSizeColumnMode.Fill : DataGridViewAutoSizeColumnMode.None
    };
    private static DataGridViewTextBoxColumn NumberColumn(string name, string header, int width) => new()
    {
        Name = name, HeaderText = header, Width = width, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight }
    };

    private void AddLine(RigaPreventivo r) => lines.Rows.Add(r.CodiceProdotto, r.Descrizione, r.CostoUnitario, r.RicavoUnitario, r.RicaricoPercentuale, r.Quantita, r.CostoTotale, r.RicavoTotale);

    private void RecalculateRow(int rowIndex, int columnIndex)
    {
        if (calculating || rowIndex < 0 || rowIndex >= lines.Rows.Count || lines.Rows[rowIndex].IsNewRow) return;
        calculating = true;
        try
        {
            var row = lines.Rows[rowIndex];
            var cost = DecimalValue(row.Cells["CostoUnitario"].Value); var revenue = DecimalValue(row.Cells["RicavoUnitario"].Value);
            var markup = DecimalValue(row.Cells["Ricarico"].Value); var qty = DecimalValue(row.Cells["Quantita"].Value);
            var edited = lines.Columns[columnIndex].Name;
            if (edited is "CostoUnitario" or "Ricarico")
            {
                revenue = Math.Round(cost * (1m + markup / 100m), 2, MidpointRounding.AwayFromZero);
                row.Cells["RicavoUnitario"].Value = revenue;
            }
            else if (edited == "RicavoUnitario" && cost != 0)
            {
                markup = Math.Round((revenue / cost - 1m) * 100m, 2, MidpointRounding.AwayFromZero);
                row.Cells["Ricarico"].Value = markup;
            }
            if (edited is "CostoUnitario" or "RicavoUnitario" or "Ricarico" or "Quantita")
            {
                row.Cells["CostoTotale"].Value = Math.Round(cost * qty, 2, MidpointRounding.AwayFromZero);
                row.Cells["RicavoTotale"].Value = Math.Round(revenue * qty, 2, MidpointRounding.AwayFromZero);
            }
        }
        finally { calculating = false; UpdateTotals(); }
    }

    private void UpdateTotals()
    {
        decimal cost = 0, revenue = 0;
        foreach (DataGridViewRow row in lines.Rows) if (!row.IsNewRow) { cost += DecimalValue(row.Cells["CostoTotale"].Value); revenue += DecimalValue(row.Cells["RicavoTotale"].Value); }
        var margin = revenue - cost;
        var markup = cost == 0 ? 0 : margin / cost * 100m;
        totals.Text = $"Totale costo: {cost:C2}     Totale ricavo: {revenue:C2}     Margine: {margin:C2}     Ricarico: {markup:N2}%";
    }

    private void SaveQuote()
    {
        if (subject.Text.Trim().Length == 0) { MessageBox.Show("Inserire l'oggetto del preventivo.", "Attenzione", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
        var result = new List<RigaPreventivo>();
        foreach (DataGridViewRow row in lines.Rows)
        {
            if (row.IsNewRow) continue;
            var productCode = Convert.ToString(row.Cells["Codice"].Value)?.Trim() ?? "";
            var description = Convert.ToString(row.Cells["Descrizione"].Value)?.Trim() ?? "";
            if (productCode.Length == 0 && description.Length == 0) continue;
            if (productCode.Length > 20) { MessageBox.Show("Il codice prodotto può contenere massimo 20 caratteri.", "Attenzione", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            result.Add(new RigaPreventivo
            {
                CodiceProdotto = productCode, Descrizione = description,
                CostoUnitario = DecimalValue(row.Cells["CostoUnitario"].Value), RicavoUnitario = DecimalValue(row.Cells["RicavoUnitario"].Value),
                RicaricoPercentuale = DecimalValue(row.Cells["Ricarico"].Value), Quantita = DecimalValue(row.Cells["Quantita"].Value),
                CostoTotale = DecimalValue(row.Cells["CostoTotale"].Value), RicavoTotale = DecimalValue(row.Cells["RicavoTotale"].Value)
            });
        }
        var selectedCustomer = customer.SelectedItem as CustomerItem; var selectedPayment = payment.SelectedItem as Pagamento;
        quote.ClienteCodice = selectedCustomer?.Code; quote.Cliente = selectedCustomer?.Code is null ? "" : selectedCustomer.Name;
        quote.Oggetto = subject.Text.Trim(); quote.DataCreazione = date.Value.Date; quote.CodicePagamento = selectedPayment?.Codice ?? ""; quote.Righe = result;
        DialogResult = DialogResult.OK; Close();
    }

    private static decimal DecimalValue(object? value)
    {
        if (value is decimal d) return d;
        var text = Convert.ToString(value)?.Trim();
        if (decimal.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out d)) return d;
        if (decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out d)) return d;
        return 0m;
    }

    private sealed record CustomerItem(int? Code, string Name) { public override string ToString() => Name; }
}
