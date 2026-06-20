using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace LexicalAnalyzer
{
    /// <summary>
    /// Main application window. Provides manual + file-based source input,
    /// runs the lexer, and displays the token stream, symbol table, and
    /// lexical errors in three result tabs.
    /// </summary>
    public class MainForm : Form
    {
        private RichTextBox _sourceBox;
        private Button _btnAnalyze;
        private Button _btnLoadFile;
        private Button _btnSample;
        private Button _btnClear;

        private DataGridView _tokenGrid;
        private DataGridView _symbolGrid;
        private DataGridView _errorGrid;
        private TabControl _tabs;
        private TabPage _tabErrors;

        private StatusStrip _statusStrip;
        private ToolStripStatusLabel _statusLabel;
        private SplitContainer _split;

        private readonly Lexer _lexer = new Lexer();
        private readonly SymbolTable _symbolTable = new SymbolTable();

        public MainForm()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            Text = "Lexical Analyzer  —  CS3510 Compiler Construction";
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1040, 700);
            MinimumSize = new Size(820, 560);
            Font = new Font("Segoe UI", 9F);

            // ---- Toolbar -------------------------------------------------------
            Panel toolbar = new Panel();
            toolbar.Dock = DockStyle.Top;
            toolbar.Height = 48;
            toolbar.BackColor = Color.FromArgb(33, 37, 43);
            toolbar.Padding = new Padding(8, 8, 8, 8);

            _btnLoadFile = MakeButton("Load File...", 0);
            _btnLoadFile.Click += OnLoadFile;

            _btnSample = MakeButton("Load Sample", 1);
            _btnSample.Click += OnLoadSample;

            _btnAnalyze = MakeButton("Analyze  \u25B6", 2);
            _btnAnalyze.BackColor = Color.FromArgb(46, 125, 50);
            _btnAnalyze.ForeColor = Color.White;
            _btnAnalyze.Click += OnAnalyze;

            _btnClear = MakeButton("Clear", 3);
            _btnClear.Click += OnClear;

            toolbar.Controls.Add(_btnLoadFile);
            toolbar.Controls.Add(_btnSample);
            toolbar.Controls.Add(_btnAnalyze);
            toolbar.Controls.Add(_btnClear);

            // ---- Split: source (left) | results (right) ------------------------
            _split = new SplitContainer();
            _split.Dock = DockStyle.Fill;
            _split.Orientation = Orientation.Vertical;
            _split.SplitterWidth = 6;

            // Left panel: source label + input box
            Panel leftPanel = new Panel();
            leftPanel.Dock = DockStyle.Fill;

            Label srcLabel = new Label();
            srcLabel.Text = "Source Code Input";
            srcLabel.Dock = DockStyle.Top;
            srcLabel.Height = 26;
            srcLabel.TextAlign = ContentAlignment.MiddleLeft;
            srcLabel.Padding = new Padding(8, 0, 0, 0);
            srcLabel.BackColor = Color.FromArgb(245, 245, 245);
            srcLabel.Font = new Font("Segoe UI", 9F, FontStyle.Bold);

            _sourceBox = new RichTextBox();
            _sourceBox.Dock = DockStyle.Fill;
            _sourceBox.Font = new Font("Consolas", 10.5F);
            _sourceBox.AcceptsTab = true;
            _sourceBox.WordWrap = false;
            _sourceBox.BorderStyle = BorderStyle.None;

            leftPanel.Controls.Add(_sourceBox);
            leftPanel.Controls.Add(srcLabel);

            // Right panel: tabbed results
            _tabs = new TabControl();
            _tabs.Dock = DockStyle.Fill;

            TabPage tabTokens = new TabPage("Token Stream");
            _tokenGrid = MakeGrid();
            _tokenGrid.Columns.Add(MakeColumn("Num", "#", 50));
            _tokenGrid.Columns.Add(MakeColumn("Lexeme", "Lexeme", 180));
            _tokenGrid.Columns.Add(MakeColumn("Type", "Token Type", 140));
            _tokenGrid.Columns.Add(MakeColumn("Line", "Line", 60));
            _tokenGrid.Columns.Add(MakeColumn("Col", "Col", 60));
            tabTokens.Controls.Add(_tokenGrid);

            TabPage tabSymbols = new TabPage("Symbol Table");
            _symbolGrid = MakeGrid();
            _symbolGrid.Columns.Add(MakeColumn("Num", "#", 50));
            _symbolGrid.Columns.Add(MakeColumn("Name", "Identifier", 200));
            _symbolGrid.Columns.Add(MakeColumn("Type", "Data Type", 120));
            _symbolGrid.Columns.Add(MakeColumn("FirstLine", "First Line", 90));
            _symbolGrid.Columns.Add(MakeColumn("Count", "Occurrences", 110));
            tabSymbols.Controls.Add(_symbolGrid);

            _tabErrors = new TabPage("Lexical Errors");
            _errorGrid = MakeGrid();
            _errorGrid.Columns.Add(MakeColumn("Num", "#", 50));
            _errorGrid.Columns.Add(MakeColumn("Line", "Line", 60));
            _errorGrid.Columns.Add(MakeColumn("Col", "Col", 60));
            _errorGrid.Columns.Add(MakeColumn("Message", "Error Message", 360));
            _tabErrors.Controls.Add(_errorGrid);

            _tabs.TabPages.Add(tabTokens);
            _tabs.TabPages.Add(tabSymbols);
            _tabs.TabPages.Add(_tabErrors);

            _split.Panel1.Controls.Add(leftPanel);
            _split.Panel2.Controls.Add(_tabs);

            // ---- Status bar ----------------------------------------------------
            _statusStrip = new StatusStrip();
            _statusLabel = new ToolStripStatusLabel("Ready. Type or load source code, then click Analyze.");
            _statusStrip.Items.Add(_statusLabel);

            // ---- Compose -------------------------------------------------------
            Controls.Add(_split);
            Controls.Add(_statusStrip);
            Controls.Add(toolbar);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            // Set the splitter position now that the container has a real size.
            try
            {
                _split.SplitterDistance = (int)(_split.Width * 0.42);
            }
            catch
            {
                // Ignore if the value is momentarily out of range.
            }
        }

        // ---- UI factory helpers ------------------------------------------------

        private Button MakeButton(string text, int index)
        {
            Button b = new Button();
            b.Text = text;
            b.Width = 120;
            b.Height = 32;
            b.Left = 8 + index * 128;
            b.Top = 8;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.BackColor = Color.FromArgb(60, 66, 75);
            b.ForeColor = Color.White;
            b.Cursor = Cursors.Hand;
            return b;
        }

        private DataGridView MakeGrid()
        {
            DataGridView g = new DataGridView();
            g.Dock = DockStyle.Fill;
            g.ReadOnly = true;
            g.AllowUserToAddRows = false;
            g.AllowUserToDeleteRows = false;
            g.RowHeadersVisible = false;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            g.BackgroundColor = Color.White;
            g.BorderStyle = BorderStyle.None;
            g.EnableHeadersVisualStyles = false;
            g.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(33, 37, 43);
            g.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            g.ColumnHeadersHeight = 30;
            g.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 249, 250);
            return g;
        }

        private DataGridViewTextBoxColumn MakeColumn(string name, string header, int width)
        {
            DataGridViewTextBoxColumn c = new DataGridViewTextBoxColumn();
            c.Name = name;
            c.HeaderText = header;
            c.FillWeight = width;
            return c;
        }

        // ---- Event handlers ----------------------------------------------------

        private void OnLoadFile(object sender, EventArgs e)
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Filter = "Source/Text files (*.c;*.cpp;*.txt;*.cs;*.java)|*.c;*.cpp;*.txt;*.cs;*.java|All files (*.*)|*.*";
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        _sourceBox.Text = File.ReadAllText(dlg.FileName);
                        _statusLabel.Text = "Loaded: " + Path.GetFileName(dlg.FileName);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Could not read file:\n" + ex.Message,
                            "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void OnLoadSample(object sender, EventArgs e)
        {
            _sourceBox.Text = SampleCode;
            _statusLabel.Text = "Sample program loaded. Click Analyze to scan it.";
        }

        private void OnClear(object sender, EventArgs e)
        {
            _sourceBox.Clear();
            _tokenGrid.Rows.Clear();
            _symbolGrid.Rows.Clear();
            _errorGrid.Rows.Clear();
            _tabErrors.Text = "Lexical Errors";
            _statusLabel.Text = "Cleared.";
        }

        private void OnAnalyze(object sender, EventArgs e)
        {
            string source = _sourceBox.Text;
            if (string.IsNullOrWhiteSpace(source))
            {
                MessageBox.Show("Please enter or load some source code first.",
                    "No Input", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            _lexer.Analyze(source);
            _symbolTable.Build(_lexer.Tokens);

            PopulateTokens(_lexer.Tokens);
            PopulateSymbols(_symbolTable.Entries);
            PopulateErrors(_lexer.Errors);

            int errCount = _lexer.Errors.Count;
            _tabErrors.Text = errCount > 0
                ? string.Format("Lexical Errors ({0})", errCount)
                : "Lexical Errors";

            _statusLabel.Text = string.Format(
                "Done.  Tokens: {0}   |   Identifiers: {1}   |   Errors: {2}",
                _lexer.Tokens.Count, _symbolTable.Entries.Count, errCount);
        }

        // ---- Grid population ---------------------------------------------------

        private void PopulateTokens(List<Token> tokens)
        {
            _tokenGrid.Rows.Clear();
            for (int i = 0; i < tokens.Count; i++)
            {
                Token t = tokens[i];
                int row = _tokenGrid.Rows.Add(
                    i + 1, t.Lexeme, t.TypeName, t.Line, t.Column);

                if (t.Type == TokenType.Invalid)
                    _tokenGrid.Rows[row].DefaultCellStyle.BackColor = Color.FromArgb(255, 224, 224);
                else if (t.Type == TokenType.Keyword)
                    _tokenGrid.Rows[row].Cells["Type"].Style.ForeColor = Color.FromArgb(0, 0, 200);
            }
        }

        private void PopulateSymbols(List<SymbolTableEntry> entries)
        {
            _symbolGrid.Rows.Clear();
            for (int i = 0; i < entries.Count; i++)
            {
                SymbolTableEntry s = entries[i];
                _symbolGrid.Rows.Add(s.Index, s.Name, s.DataType, s.FirstLine, s.Occurrences);
            }
        }

        private void PopulateErrors(List<LexicalError> errors)
        {
            _errorGrid.Rows.Clear();
            for (int i = 0; i < errors.Count; i++)
            {
                LexicalError err = errors[i];
                int row = _errorGrid.Rows.Add(i + 1, err.Line, err.Column, err.Message);
                _errorGrid.Rows[row].DefaultCellStyle.ForeColor = Color.FromArgb(180, 0, 0);
            }
        }

        // ---- Built-in sample program ------------------------------------------

        private const string SampleCode =
            "// Sample program for the lexical analyzer\r\n" +
            "int main() {\r\n" +
            "    int count = 10;\r\n" +
            "    float price = 3.14;\r\n" +
            "    string name = \"Faraz\";\r\n" +
            "    if (count >= 5 && price != 0) {\r\n" +
            "        count++;\r\n" +
            "        printf(\"hello\");\r\n" +
            "    }\r\n" +
            "\r\n" +
            "    /* the lines below contain deliberate lexical errors */\r\n" +
            "    int bad = 12abc;        // malformed number\r\n" +
            "    float wrong = 1.2.3;    // malformed float\r\n" +
            "    int @weird = 5;         // invalid character\r\n" +
            "    string broken = \"no end\r\n" +
            "}\r\n";
    }
}
