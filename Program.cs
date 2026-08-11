using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AnagraficaClientiFornitori;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}

internal sealed class Soggetto
{
    public int Codice { get; set; }
    public string Tipo { get; set; } = "Cliente";
    public string RagioneSociale { get; set; } = "";
    public string Indirizzo { get; set; } = "";
    public string Cap { get; set; } = "";
    public string Citta { get; set; } = "";
    public string Provincia { get; set; } = "";
    public string Telefono { get; set; } = "";
    public string Fax { get; set; } = "";
    public string CodiceFiscale { get; set; } = "";
    public string PartitaIva { get; set; } = "";
    public string Email { get; set; } = "";
    public string Pec { get; set; } = "";
    public string CodiceSdi { get; set; } = "";
}

internal sealed class MainForm : Form
{
    private readonly string dataDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Coherentia", "AnagraficaClientiFornitori");
    private string DataFile => Path.Combine(dataDir, "anagrafiche.json");
    private string BackupDir => Path.Combine(dataDir, "Backup");

    private readonly List<Soggetto> records = [];
    private readonly DataGridView grid = new();
    private readonly TextBox searchBox = new();
    private readonly ComboBox filterType = new();
    private readonly Label countLabel = new();
    private readonly Dictionary<string, TextBox> fields = new();
    private readonly ComboBox tipoBox = new();
    private readonly Label codeValue = new();
    private readonly Panel contentHost = new();
    private readonly Panel homePage = new();
    private readonly Panel anagraficaPage = new();
    private readonly Label headerTitle = new();
    private int? editingCode;

    public MainForm()
    {
        Text = "Anagrafica clienti e fornitori";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1120, 700);
        Size = new Size(1280, 780);
        Font = new Font("Segoe UI", 9.5f);
        BackColor = Color.FromArgb(246, 248, 251);
        BuildUi();
        LoadRecords();
        NewRecord();
        RefreshGrid();
        ShowHome();
    }

    private void BuildUi()
    {
        var shell = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1, Margin = Padding.Empty, Padding = Padding.Empty };
        shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(shell);

        var header = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(24, 62, 104), Margin = Padding.Empty };
        var menuButton = MakeButton("☰  Menu principale", Color.FromArgb(45, 82, 122), 160);
        menuButton.Location = new Point(20, 18);
        menuButton.Height = 36;
        menuButton.Click += (_, _) => ShowHome();
        header.Controls.Add(menuButton);
        headerTitle.Text = "MENU PRINCIPALE";
        headerTitle.ForeColor = Color.White;
        headerTitle.Font = new Font("Segoe UI Semibold", 17f);
        headerTitle.AutoSize = true;
        headerTitle.Location = new Point(205, 19);
        header.Controls.Add(headerTitle);
        shell.Controls.Add(header, 0, 0);

        contentHost.Dock = DockStyle.Fill;
        contentHost.Margin = Padding.Empty;
        contentHost.BackColor = BackColor;
        shell.Controls.Add(contentHost, 0, 1);

        BuildHomePage();
        BuildAnagraficaPage();
    }

    private void BuildHomePage()
    {
        homePage.Dock = DockStyle.Fill;
        homePage.BackColor = Color.FromArgb(246, 248, 251);
        var title = new Label { Text = "Menu principale", AutoSize = true, Font = new Font("Segoe UI Semibold", 22f), ForeColor = Color.FromArgb(35, 48, 62), Location = new Point(50, 44) };
        var subtitle = new Label { Text = "Scegli la funzione da utilizzare", AutoSize = true, Font = new Font("Segoe UI", 11f), ForeColor = Color.FromArgb(95, 105, 116), Location = new Point(53, 88) };
        homePage.Controls.Add(title);
        homePage.Controls.Add(subtitle);

        var card = new Button
        {
            Text = "👥\r\n\r\nANAGRAFICA\r\nClienti e fornitori",
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI Semibold", 14f),
            ForeColor = Color.White,
            BackColor = Color.FromArgb(30, 104, 165),
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand,
            Size = new Size(280, 190),
            Location = new Point(52, 140)
        };
        card.FlatAppearance.BorderSize = 0;
        card.Click += (_, _) => ShowAnagrafica();
        homePage.Controls.Add(card);

        var paymentsCard = new Button
        {
            Text = "💳\r\n\r\nPAGAMENTI\r\nTabella tipologie",
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI Semibold", 14f),
            ForeColor = Color.White,
            BackColor = Color.FromArgb(91, 85, 154),
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand,
            Size = new Size(250, 190),
            Location = new Point(352, 140)
        };
        paymentsCard.FlatAppearance.BorderSize = 0;
        paymentsCard.Click += (_, _) => new PagamentiForm(dataDir).ShowDialog(this);
        homePage.Controls.Add(paymentsCard);

        var quotesCard = new Button
        {
            Text = "📄\r\n\r\nPREVENTIVI\r\nCreazione e gestione",
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI Semibold", 14f),
            ForeColor = Color.White,
            BackColor = Color.FromArgb(190, 112, 41),
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand,
            Size = new Size(250, 190),
            Location = new Point(622, 140)
        };
        quotesCard.FlatAppearance.BorderSize = 0;
        quotesCard.Click += (_, _) => new PreventiviForm(dataDir, records).ShowDialog(this);
        homePage.Controls.Add(quotesCard);
        contentHost.Controls.Add(homePage);
    }

    private void BuildAnagraficaPage()
    {
        anagraficaPage.Dock = DockStyle.Fill;
        anagraficaPage.BackColor = BackColor;

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            SplitterDistance = 690,
            FixedPanel = FixedPanel.Panel2,
            BackColor = Color.FromArgb(220, 225, 232)
        };
        anagraficaPage.Controls.Add(split);

        BuildListPanel(split.Panel1);
        BuildEditPanel(split.Panel2);
        contentHost.Controls.Add(anagraficaPage);
    }

    private void ShowHome()
    {
        headerTitle.Text = "MENU PRINCIPALE";
        homePage.BringToFront();
        homePage.Visible = true;
    }

    private void ShowAnagrafica()
    {
        headerTitle.Text = "ANAGRAFICA CLIENTI E FORNITORI";
        anagraficaPage.BringToFront();
        anagraficaPage.Visible = true;
    }

    private void BuildListPanel(Control parent)
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 4, ColumnCount = 1, Margin = Padding.Empty, Padding = Padding.Empty };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        parent.Controls.Add(layout);

        var toolbar = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 14, 16, 8), BackColor = BackColor, Margin = Padding.Empty };
        searchBox.PlaceholderText = "Cerca ragione sociale, codice, P. IVA o C.F...";
        searchBox.Width = 360;
        searchBox.Location = new Point(16, 17);
        searchBox.TextChanged += (_, _) => RefreshGrid();
        toolbar.Controls.Add(searchBox);

        filterType.DropDownStyle = ComboBoxStyle.DropDownList;
        filterType.Items.AddRange(["Tutti", "Cliente", "Fornitore", "Cliente e fornitore"]);
        filterType.SelectedIndex = 0;
        filterType.Width = 170;
        filterType.Location = new Point(388, 17);
        filterType.SelectedIndexChanged += (_, _) => RefreshGrid();
        toolbar.Controls.Add(filterType);

        var export = MakeButton("Esporta CSV", Color.FromArgb(65, 117, 160));
        export.Location = new Point(568, 15);
        export.Click += (_, _) => ExportCsv();
        toolbar.Controls.Add(export);
        layout.Controls.Add(toolbar, 0, 0);

        var commands = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty };
        var add = MakeButton("＋  Nuovo", Color.FromArgb(30, 125, 83), 120);
        add.Location = new Point(16, 9);
        add.Click += (_, _) => { NewRecord(); fields[nameof(Soggetto.RagioneSociale)].Focus(); };
        commands.Controls.Add(add);
        var edit = MakeButton("✎  Modifica", Color.FromArgb(65, 117, 160), 120);
        edit.Location = new Point(146, 9);
        edit.Click += (_, _) => EditSelected();
        commands.Controls.Add(edit);
        var delete = MakeButton("✕  Elimina", Color.FromArgb(181, 64, 64), 120);
        delete.Location = new Point(276, 9);
        delete.Click += (_, _) => DeleteSelected();
        commands.Controls.Add(delete);
        layout.Controls.Add(commands, 0, 1);

        grid.Dock = DockStyle.Fill;
        grid.BackgroundColor = Color.White;
        grid.BorderStyle = BorderStyle.None;
        grid.ReadOnly = true;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.AllowUserToResizeRows = false;
        grid.AutoGenerateColumns = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.MultiSelect = false;
        grid.RowHeadersVisible = false;
        grid.ColumnHeadersHeight = 38;
        grid.RowTemplate.Height = 34;
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 233, 247);
        grid.DefaultCellStyle.SelectionForeColor = Color.Black;
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Codice", DataPropertyName = "Codice", Width = 70 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Tipo", DataPropertyName = "Tipo", Width = 120 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Ragione sociale", DataPropertyName = "RagioneSociale", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = 180 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Partita IVA", DataPropertyName = "PartitaIva", Width = 115 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Città", DataPropertyName = "Citta", Width = 120 });
        grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) EditSelected(); };
        layout.Controls.Add(grid, 0, 2);

        var footer = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 8, 16, 8), BackColor = Color.White, Margin = Padding.Empty };
        countLabel.AutoSize = true;
        countLabel.Location = new Point(16, 13);
        footer.Controls.Add(countLabel);
        footer.Controls.Add(new Label { Text = "Doppio clic su una riga per modificarla", AutoSize = true, ForeColor = Color.Gray, Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(430, 13) });
        layout.Controls.Add(footer, 0, 3);
    }

    private void BuildEditPanel(Control parent)
    {
        var panel = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(24), BackColor = Color.White };
        parent.Controls.Add(panel);
        int y = 18;
        panel.Controls.Add(new Label { Text = "Scheda anagrafica", AutoSize = true, Font = new Font("Segoe UI Semibold", 14f), Location = new Point(24, y) });
        y += 44;

        AddLabel(panel, "Codice", y);
        codeValue.Text = "AUTO";
        codeValue.AutoSize = true;
        codeValue.Font = new Font("Segoe UI Semibold", 10f);
        codeValue.Location = new Point(190, y + 2);
        panel.Controls.Add(codeValue);
        y += 36;

        AddLabel(panel, "Tipo *", y);
        tipoBox.Items.AddRange(["Cliente", "Fornitore", "Cliente e fornitore"]);
        tipoBox.DropDownStyle = ComboBoxStyle.DropDownList;
        tipoBox.Width = 300;
        tipoBox.Location = new Point(190, y - 3);
        panel.Controls.Add(tipoBox);
        y += 38;

        AddField(panel, "Ragione sociale *", nameof(Soggetto.RagioneSociale), ref y);
        AddField(panel, "Indirizzo", nameof(Soggetto.Indirizzo), ref y);
        AddField(panel, "C.A.P.", nameof(Soggetto.Cap), ref y, 110);
        AddField(panel, "Città", nameof(Soggetto.Citta), ref y);
        AddField(panel, "Provincia", nameof(Soggetto.Provincia), ref y, 70);
        AddField(panel, "Telefono", nameof(Soggetto.Telefono), ref y);
        AddField(panel, "Fax", nameof(Soggetto.Fax), ref y);
        AddField(panel, "Codice fiscale", nameof(Soggetto.CodiceFiscale), ref y);
        AddField(panel, "Partita IVA", nameof(Soggetto.PartitaIva), ref y);
        AddField(panel, "E-mail", nameof(Soggetto.Email), ref y);
        AddField(panel, "PEC", nameof(Soggetto.Pec), ref y);
        AddField(panel, "Codice univoco SDI", nameof(Soggetto.CodiceSdi), ref y, 150);

        var buttons = new FlowLayoutPanel { Location = new Point(190, y + 8), Width = 360, Height = 50, FlowDirection = FlowDirection.LeftToRight };
        var save = MakeButton("✓  Salva", Color.FromArgb(30, 125, 83), 110);
        save.Click += (_, _) => SaveCurrent();
        var clear = MakeButton("＋  Nuovo", Color.FromArgb(90, 100, 112), 110);
        clear.Click += (_, _) => NewRecord();
        buttons.Controls.Add(save);
        buttons.Controls.Add(clear);
        panel.Controls.Add(buttons);
    }

    private static Button MakeButton(string text, Color color, int width = 100) => new()
    {
        Text = text,
        Width = width,
        Height = 34,
        FlatStyle = FlatStyle.Flat,
        BackColor = color,
        ForeColor = Color.White,
        Cursor = Cursors.Hand,
        FlatAppearance = { BorderSize = 0 }
    };

    private static void AddLabel(Control panel, string text, int y) => panel.Controls.Add(new Label
    {
        Text = text,
        AutoSize = true,
        Location = new Point(24, y + 2)
    });

    private void AddField(Control panel, string label, string key, ref int y, int width = 300)
    {
        AddLabel(panel, label, y);
        var box = new TextBox { Width = width, Location = new Point(190, y - 3), MaxLength = 150 };
        if (key == nameof(Soggetto.Provincia)) box.MaxLength = 2;
        if (key == nameof(Soggetto.Cap)) box.MaxLength = 5;
        if (key == nameof(Soggetto.PartitaIva)) box.MaxLength = 13;
        if (key == nameof(Soggetto.CodiceFiscale)) box.MaxLength = 16;
        if (key == nameof(Soggetto.CodiceSdi)) box.MaxLength = 7;
        fields[key] = box;
        panel.Controls.Add(box);
        y += 36;
    }

    private void LoadRecords()
    {
        try
        {
            Directory.CreateDirectory(dataDir);
            if (File.Exists(DataFile))
                records.AddRange(JsonSerializer.Deserialize<List<Soggetto>>(File.ReadAllText(DataFile)) ?? []);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Impossibile leggere l'archivio: " + ex.Message, "Errore", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void SaveArchive()
    {
        Directory.CreateDirectory(dataDir);
        Directory.CreateDirectory(BackupDir);
        if (File.Exists(DataFile))
        {
            var backup = Path.Combine(BackupDir, $"anagrafiche_{DateTime.Now:yyyyMMdd_HHmmss}.json");
            File.Copy(DataFile, backup, true);
            foreach (var old in new DirectoryInfo(BackupDir).GetFiles("*.json").OrderByDescending(f => f.CreationTime).Skip(20)) old.Delete();
        }
        var temp = DataFile + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(records.OrderBy(r => r.Codice), new JsonSerializerOptions { WriteIndented = true }));
        File.Move(temp, DataFile, true);
    }

    private void RefreshGrid()
    {
        var term = Normalize(searchBox.Text);
        var type = filterType.SelectedItem?.ToString() ?? "Tutti";
        var shown = records.Where(r =>
            (type == "Tutti" || r.Tipo == type) &&
            (term.Length == 0 || Normalize($"{r.Codice} {r.RagioneSociale} {r.PartitaIva} {r.CodiceFiscale} {r.Citta}").Contains(term)))
            .OrderBy(r => r.RagioneSociale, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        grid.DataSource = null;
        grid.DataSource = shown;
        countLabel.Text = shown.Count == 1 ? "1 anagrafica" : $"{shown.Count} anagrafiche";
    }

    private void NewRecord()
    {
        editingCode = null;
        codeValue.Text = "AUTO";
        tipoBox.SelectedIndex = 0;
        foreach (var box in fields.Values) box.Clear();
        fields[nameof(Soggetto.RagioneSociale)].Focus();
    }

    private void EditSelected()
    {
        if (grid.CurrentRow?.DataBoundItem is not Soggetto r) return;
        editingCode = r.Codice;
        codeValue.Text = r.Codice.ToString("D5");
        tipoBox.SelectedItem = r.Tipo;
        Set(nameof(Soggetto.RagioneSociale), r.RagioneSociale);
        Set(nameof(Soggetto.Indirizzo), r.Indirizzo);
        Set(nameof(Soggetto.Cap), r.Cap);
        Set(nameof(Soggetto.Citta), r.Citta);
        Set(nameof(Soggetto.Provincia), r.Provincia);
        Set(nameof(Soggetto.Telefono), r.Telefono);
        Set(nameof(Soggetto.Fax), r.Fax);
        Set(nameof(Soggetto.CodiceFiscale), r.CodiceFiscale);
        Set(nameof(Soggetto.PartitaIva), r.PartitaIva);
        Set(nameof(Soggetto.Email), r.Email);
        Set(nameof(Soggetto.Pec), r.Pec);
        Set(nameof(Soggetto.CodiceSdi), r.CodiceSdi);
    }

    private void Set(string key, string value) => fields[key].Text = value;
    private string Get(string key) => fields[key].Text.Trim();

    private void SaveCurrent()
    {
        var name = Get(nameof(Soggetto.RagioneSociale));
        var vat = OnlyLettersDigits(Get(nameof(Soggetto.PartitaIva))).ToUpperInvariant();
        var tax = OnlyLettersDigits(Get(nameof(Soggetto.CodiceFiscale))).ToUpperInvariant();
        var sdi = OnlyLettersDigits(Get(nameof(Soggetto.CodiceSdi))).ToUpperInvariant();
        var province = Get(nameof(Soggetto.Provincia)).ToUpperInvariant();
        var cap = Get(nameof(Soggetto.Cap));
        var email = Get(nameof(Soggetto.Email));
        var pec = Get(nameof(Soggetto.Pec));

        if (name.Length == 0) { Warn("Inserire la ragione sociale."); return; }
        if (vat.Length > 0 && !Regex.IsMatch(vat, "^(IT)?[0-9]{11}$")) { Warn("La Partita IVA deve contenere 11 cifre, con eventuale prefisso IT."); return; }
        if (tax.Length > 0 && !Regex.IsMatch(tax, "^([A-Z0-9]{16}|[0-9]{11})$")) { Warn("Il Codice fiscale deve contenere 16 caratteri oppure 11 cifre."); return; }
        if (sdi.Length > 0 && !Regex.IsMatch(sdi, "^[A-Z0-9]{6,7}$")) { Warn("Il codice univoco SDI deve contenere 6 o 7 caratteri."); return; }
        if (province.Length > 0 && !Regex.IsMatch(province, "^[A-Z]{2}$")) { Warn("La provincia deve contenere 2 lettere."); return; }
        if (cap.Length > 0 && !Regex.IsMatch(cap, "^[0-9]{5}$")) { Warn("Il CAP deve contenere 5 cifre."); return; }
        if (email.Length > 0 && !IsEmail(email)) { Warn("L'indirizzo e-mail non sembra valido."); return; }
        if (pec.Length > 0 && !IsEmail(pec)) { Warn("L'indirizzo PEC non sembra valido."); return; }
        if (vat.Length > 0 && records.Any(r => r.Codice != editingCode && NormalizeVat(r.PartitaIva) == NormalizeVat(vat))) { Warn("Esiste già un'anagrafica con questa Partita IVA."); return; }
        if (tax.Length > 0 && records.Any(r => r.Codice != editingCode && OnlyLettersDigits(r.CodiceFiscale).Equals(tax, StringComparison.OrdinalIgnoreCase))) { Warn("Esiste già un'anagrafica con questo Codice fiscale."); return; }

        var r = editingCode.HasValue ? records.First(x => x.Codice == editingCode.Value) : new Soggetto { Codice = records.Count == 0 ? 1 : records.Max(x => x.Codice) + 1 };
        r.Tipo = tipoBox.SelectedItem?.ToString() ?? "Cliente";
        r.RagioneSociale = name;
        r.Indirizzo = Get(nameof(Soggetto.Indirizzo));
        r.Cap = cap;
        r.Citta = Get(nameof(Soggetto.Citta));
        r.Provincia = province;
        r.Telefono = Get(nameof(Soggetto.Telefono));
        r.Fax = Get(nameof(Soggetto.Fax));
        r.CodiceFiscale = tax;
        r.PartitaIva = vat;
        r.Email = email;
        r.Pec = pec;
        r.CodiceSdi = sdi;
        if (!editingCode.HasValue) records.Add(r);

        try
        {
            SaveArchive();
            RefreshGrid();
            NewRecord();
            MessageBox.Show("Anagrafica salvata correttamente.", "Salvataggio", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) { Warn("Impossibile salvare l'archivio: " + ex.Message); }
    }

    private void DeleteSelected()
    {
        if (grid.CurrentRow?.DataBoundItem is not Soggetto r) return;
        if (MessageBox.Show($"Eliminare l'anagrafica “{r.RagioneSociale}”?", "Conferma eliminazione", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        records.RemoveAll(x => x.Codice == r.Codice);
        try { SaveArchive(); RefreshGrid(); NewRecord(); }
        catch (Exception ex) { Warn("Impossibile salvare l'archivio: " + ex.Message); }
    }

    private void ExportCsv()
    {
        using var dialog = new SaveFileDialog { Filter = "File CSV per Excel (*.csv)|*.csv", FileName = $"anagrafiche_{DateTime.Now:yyyyMMdd}.csv" };
        if (dialog.ShowDialog() != DialogResult.OK) return;
        var sb = new StringBuilder();
        sb.AppendLine("Codice;Tipo;Ragione sociale;Indirizzo;CAP;Città;Provincia;Telefono;Fax;Codice fiscale;Partita IVA;Email;PEC;Codice SDI");
        foreach (var r in records.OrderBy(x => x.RagioneSociale))
            sb.AppendLine(string.Join(';', new[] { r.Codice.ToString(), r.Tipo, r.RagioneSociale, r.Indirizzo, r.Cap, r.Citta, r.Provincia, r.Telefono, r.Fax, r.CodiceFiscale, r.PartitaIva, r.Email, r.Pec, r.CodiceSdi }.Select(Csv)));
        try { File.WriteAllText(dialog.FileName, sb.ToString(), new UTF8Encoding(true)); MessageBox.Show("Esportazione completata.", "CSV", MessageBoxButtons.OK, MessageBoxIcon.Information); }
        catch (Exception ex) { Warn("Impossibile esportare il file: " + ex.Message); }
    }

    private static string Csv(string value) => '"' + value.Replace("\"", "\"\"") + '"';
    private static string OnlyLettersDigits(string value) => Regex.Replace(value, "[^A-Za-z0-9]", "");
    private static string NormalizeVat(string value) => Regex.Replace(value.ToUpperInvariant(), "^IT", "").Trim();
    private static string Normalize(string value) => value.Trim().ToUpperInvariant();
    private static bool IsEmail(string value) => Regex.IsMatch(value, "^[^\\s@]+@[^\\s@]+\\.[^\\s@]+$");
    private static void Warn(string message) => MessageBox.Show(message, "Attenzione", MessageBoxButtons.OK, MessageBoxIcon.Warning);
}
