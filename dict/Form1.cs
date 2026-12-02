using Microsoft.Data.Sqlite;

namespace dict;

public partial class Form1 : Form
{
    // DB file-uud exe-iin hajuud (bin\...) baina
    readonly string toliConn = $"Data Source={Path.Combine(Application.StartupPath, "toli.db")}";
    readonly string savedConn = $"Data Source={Path.Combine(Application.StartupPath, "saved.db")}";

    public Form1()
    {
        InitializeComponent();

        cmbLang.SelectedIndex = 0;

        txtSearch.TextChanged += (s, e) => LoadWords();
        cmbLang.SelectedIndexChanged += (s, e) => LoadWords();
        gridWords.SelectionChanged += gridWords_SelectionChanged;
        btnEdit.Click += btnEdit_Click;
        btnDel.Click += btnDel_Click;
        btnClear.Click += btnClear_Click;
        btnSave.Click += btnSave_Click;
        gridSaved.CellDoubleClick += gridSaved_CellDoubleClick;

        InitDatabases();
        LoadWords();
        LoadSaved();
    }

    // ---------- DB beltgel ----------
    void InitDatabases()
    {
        // Table baihgui uyed l uusgene (baigaa DB-d nuluulohgui)
        Exec(toliConn, @"CREATE TABLE IF NOT EXISTS words (
                            id INTEGER PRIMARY KEY AUTOINCREMENT,
                            eng TEXT NOT NULL,
                            mon TEXT NOT NULL,
                            rus TEXT NOT NULL)");
        Exec(savedConn, @"CREATE TABLE IF NOT EXISTS saved_words (
                            id INTEGER PRIMARY KEY AUTOINCREMENT,
                            eng TEXT NOT NULL,
                            mon TEXT NOT NULL,
                            rus TEXT NOT NULL,
                            saved_at TEXT DEFAULT CURRENT_TIMESTAMP,
                            UNIQUE(eng, mon, rus))");
    }

    static void Exec(string connStr, string sql, params (string, object?)[] ps)
    {
        using var con = new SqliteConnection(connStr);
        con.Open();
        using var cmd = new SqliteCommand(sql, con);
        foreach (var (name, val) in ps)
            cmd.Parameters.AddWithValue(name, val ?? DBNull.Value);
        cmd.ExecuteNonQuery();
    }

    // ---------- Unshih ----------
    void LoadWords()
    {
        string q = txtSearch.Text.Trim();
        string where = cmbLang.SelectedIndex switch
        {
            1 => "eng LIKE @q",
            2 => "mon LIKE @q",
            3 => "rus LIKE @q",
            _ => "eng LIKE @q OR mon LIKE @q OR rus LIKE @q"
        };

        gridWords.Rows.Clear();
        try
        {
            using var con = new SqliteConnection(toliConn);
            con.Open();
            using var cmd = new SqliteCommand(
                $"SELECT id, eng, mon, rus FROM words WHERE {where} ORDER BY eng", con);
            cmd.Parameters.AddWithValue("@q", "%" + q + "%");
            using var rd = cmd.ExecuteReader();
            int n = 1;
            while (rd.Read())
            {
                int idx = gridWords.Rows.Add(n++,
                    rd["eng"]?.ToString(), rd["mon"]?.ToString(), rd["rus"]?.ToString());
                gridWords.Rows[idx].Tag = Convert.ToInt32(rd["id"]);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show("Unshihad aldaa: " + ex.Message);
        }
        UpdateStatus();
    }

    void LoadSaved()
    {
        gridSaved.Rows.Clear();
        try
        {
            using var con = new SqliteConnection(savedConn);
            con.Open();
            using var cmd = new SqliteCommand(
                "SELECT id, eng, mon, rus FROM saved_words ORDER BY id DESC", con);
            using var rd = cmd.ExecuteReader();
            while (rd.Read())
            {
                string text = $"{rd["eng"]} · {rd["mon"]} · {rd["rus"]}";
                int idx = gridSaved.Rows.Add(text);
                gridSaved.Rows[idx].Tag = Convert.ToInt32(rd["id"]);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show("Sanasan ug unshihad aldaa: " + ex.Message);
        }

        if (gridSaved.Rows.Count == 0)
        {
            int idx = gridSaved.Rows.Add("Хоосон");
            gridSaved.Rows[idx].DefaultCellStyle.ForeColor = Color.FromArgb(120, 120, 120);
            gridSaved.Rows[idx].DefaultCellStyle.SelectionForeColor = Color.FromArgb(120, 120, 120);
        }
        gridSaved.ClearSelection();
        UpdateStatus();
    }

    void UpdateStatus()
    {
        int saved = gridSaved.Rows.Cast<DataGridViewRow>().Count(r => r.Tag != null);
        lblStatus.Text = $"Нийт: {gridWords.Rows.Count} үг · Санасан: {saved}";
    }

    // ---------- Tovchnuud ----------
    private void btnAdd_Click(object sender, EventArgs e)
    {
        // eng, mon, rus gurav NOT NULL: gurvuulaa bolon bichne
        if (string.IsNullOrWhiteSpace(txtEn.Text) ||
            string.IsNullOrWhiteSpace(txtMn.Text) ||
            string.IsNullOrWhiteSpace(txtRu.Text))
        {
            MessageBox.Show("Англи, Монгол, Орос гурван талбарыг бүгдийг нь бөглөнө үү.");
            return;
        }

        Exec(toliConn, "INSERT INTO words (eng, mon, rus) VALUES (@e, @m, @r)",
            ("@e", txtEn.Text.Trim()), ("@m", txtMn.Text.Trim()), ("@r", txtRu.Text.Trim()));

        ClearInputs();
        LoadWords();
    }

    private void btnEdit_Click(object? sender, EventArgs e)
    {
        if (gridWords.CurrentRow?.Tag is not int id)
        {
            MessageBox.Show("Засах үгээ жагсаалтаас сонгоно уу.");
            return;
        }
        if (string.IsNullOrWhiteSpace(txtEn.Text) ||
            string.IsNullOrWhiteSpace(txtMn.Text) ||
            string.IsNullOrWhiteSpace(txtRu.Text))
        {
            MessageBox.Show("Гурван талбарыг бүгдийг нь бөглөнө үү.");
            return;
        }

        Exec(toliConn, "UPDATE words SET eng=@e, mon=@m, rus=@r WHERE id=@id",
            ("@e", txtEn.Text.Trim()), ("@m", txtMn.Text.Trim()),
            ("@r", txtRu.Text.Trim()), ("@id", id));

        LoadWords();
    }

    private void btnDel_Click(object? sender, EventArgs e)
    {
        if (gridWords.CurrentRow?.Tag is not int id)
        {
            MessageBox.Show("Устгах үгээ жагсаалтаас сонгоно уу.");
            return;
        }

        if (MessageBox.Show("Энэ үгийг устгах уу?", "Баталгаажуулалт",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        Exec(toliConn, "DELETE FROM words WHERE id=@id", ("@id", id));
        ClearInputs();
        LoadWords();
    }

    private void btnClear_Click(object? sender, EventArgs e)
    {
        ClearInputs();
        txtSearch.Clear();
        gridWords.ClearSelection();
    }

    // "Санах": songoson ugiig saved.db-d hadgalna
    private void btnSave_Click(object? sender, EventArgs e)
    {
        var row = gridWords.CurrentRow;
        if (row == null || row.Tag == null)
        {
            MessageBox.Show("Санах үгээ жагсаалтаас сонгоно уу.");
            return;
        }

        Exec(savedConn,
            "INSERT OR IGNORE INTO saved_words (eng, mon, rus) VALUES (@e, @m, @r)",
            ("@e", row.Cells["colEn"].Value?.ToString() ?? ""),
            ("@m", row.Cells["colMn"].Value?.ToString() ?? ""),
            ("@r", row.Cells["colRu"].Value?.ToString() ?? ""));

        LoadSaved();
    }

    // Sanasan ug deer 2 daraad jagsaaltaas hasna
    void gridSaved_CellDoubleClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || gridSaved.Rows[e.RowIndex].Tag is not int id) return;

        if (MessageBox.Show("Санасан жагсаалтаас хасах уу?", "Баталгаажуулалт",
                MessageBoxButtons.YesNo) != DialogResult.Yes) return;

        Exec(savedConn, "DELETE FROM saved_words WHERE id=@id", ("@id", id));
        LoadSaved();
    }

    void gridWords_SelectionChanged(object? sender, EventArgs e)
    {
        var row = gridWords.CurrentRow;
        if (row == null || row.Tag == null) return;
        txtEn.Text = row.Cells["colEn"].Value?.ToString();
        txtMn.Text = row.Cells["colMn"].Value?.ToString();
        txtRu.Text = row.Cells["colRu"].Value?.ToString();
    }

    void ClearInputs()
    {
        txtEn.Clear();
        txtMn.Clear();
        txtRu.Clear();
    }

    private void gridWords_CellContentClick(object sender, DataGridViewCellEventArgs e)
    {

    }

    private void Form1_Load(object sender, EventArgs e)
    {

    }

    private void textBox1_TextChanged(object sender, EventArgs e)
    {

    }
}