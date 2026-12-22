namespace ArabicCompilerEditor
{
    partial class Form1
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            // ===== الألوان =====
            Color bgDark = Color.FromArgb(30, 30, 46);
            Color bgPanel = Color.FromArgb(40, 42, 58);
            Color bgEditor = Color.FromArgb(24, 24, 37);
            Color bgButton = Color.FromArgb(137, 180, 250);
            Color bgButtonHover = Color.FromArgb(116, 199, 236);
            Color fgText = Color.FromArgb(205, 214, 244);
            Color fgGreen = Color.FromArgb(166, 227, 161);
            Color fgRed = Color.FromArgb(243, 139, 168);
            Color fgYellow = Color.FromArgb(249, 226, 175);
            Color fgLineNum = Color.FromArgb(88, 91, 112);
            Color borderColor = Color.FromArgb(69, 71, 90);

            Font codeFont = new Font("Consolas", 12F, FontStyle.Regular);
            Font uiFont = new Font("Segoe UI", 10F, FontStyle.Regular);
            Font headerFont = new Font("Segoe UI", 11F, FontStyle.Bold);
            Font btnFont = new Font("Segoe UI", 10F, FontStyle.Bold);

            // ===== الأدوات =====
            this.toolStrip = new ToolStrip();
            this.btnNew = new ToolStripButton();
            this.btnOpen = new ToolStripButton();
            this.btnSave = new ToolStripButton();
            this.btnSaveAs = new ToolStripButton();
            this.btnCompile = new ToolStripButton();
            this.btnRun = new ToolStripButton();
            this.autocompleteBox = new ListBox();
            this.syntaxTimer = new System.Windows.Forms.Timer(this.components ?? new System.ComponentModel.Container());
            this.splitMain = new SplitContainer();
            this.splitLeft = new SplitContainer();
            this.txtLineNumbers = new RichTextBox();
            this.txtCode = new RichTextBox();
            this.tabOutput = new TabControl();
            this.tabPageOutput = new TabPage();
            this.tabPageErrors = new TabPage();
            this.tabPageConsole = new TabPage();
            this.splitRight = new SplitContainer();
            this.tabResults = new TabControl();
            this.tabPageTokens = new TabPage();
            this.tabPageParseTree = new TabPage();
            this.tabPageSymbolTable = new TabPage();
            this.tabCodeGen = new TabControl();
            this.tabPageTAC = new TabPage();
            this.tabPageAssembly = new TabPage();
            this.txtOutput = new RichTextBox();
            this.txtErrors = new RichTextBox();
            this.txtConsole = new RichTextBox();
            this.txtConsoleInput = new TextBox();
            this.txtTokens = new RichTextBox();
            this.txtParseTree = new RichTextBox();
            this.txtSymbolTable = new RichTextBox();
            this.txtTAC = new RichTextBox();
            this.txtAssembly = new RichTextBox();
            this.statusStrip = new StatusStrip();
            this.statusLabel = new ToolStripStatusLabel();

            this.SuspendLayout();

            // ===== شريط الأدوات =====
            toolStrip.BackColor = bgPanel;
            toolStrip.ForeColor = fgText;
            toolStrip.RenderMode = ToolStripRenderMode.System;
            toolStrip.Padding = new Padding(8, 4, 8, 4);
            toolStrip.Font = btnFont;
            toolStrip.GripStyle = ToolStripGripStyle.Hidden;
            toolStrip.ImageScalingSize = new Size(20, 20);

            btnNew.Text = "📄 جديد";
            btnNew.DisplayStyle = ToolStripItemDisplayStyle.Text;
            btnNew.ForeColor = fgText;
            btnNew.Margin = new Padding(4, 2, 4, 2);
            btnNew.Click += new EventHandler(btnNew_Click);

            btnOpen.Text = "📂 فتح";
            btnOpen.DisplayStyle = ToolStripItemDisplayStyle.Text;
            btnOpen.ForeColor = fgText;
            btnOpen.Margin = new Padding(4, 2, 4, 2);
            btnOpen.Click += new EventHandler(btnOpen_Click);

            btnSave.Text = "💾 حفظ";
            btnSave.DisplayStyle = ToolStripItemDisplayStyle.Text;
            btnSave.ForeColor = fgText;
            btnSave.Margin = new Padding(4, 2, 4, 2);
            btnSave.Click += new EventHandler(btnSave_Click);

            btnSaveAs.Text = "📋 حفظ باسم";
            btnSaveAs.DisplayStyle = ToolStripItemDisplayStyle.Text;
            btnSaveAs.ForeColor = fgText;
            btnSaveAs.Margin = new Padding(4, 2, 4, 2);
            btnSaveAs.Click += new EventHandler(btnSaveAs_Click);

            btnCompile.Text = "▶ ترجم";
            btnCompile.DisplayStyle = ToolStripItemDisplayStyle.Text;
            btnCompile.ForeColor = fgGreen;
            btnCompile.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            btnCompile.Margin = new Padding(20, 2, 4, 2);
            btnCompile.Click += new EventHandler(btnCompile_Click);

            btnRun.Text = "⏯ تشغيل";
            btnRun.DisplayStyle = ToolStripItemDisplayStyle.Text;
            btnRun.ForeColor = fgYellow;
            btnRun.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            btnRun.Margin = new Padding(4, 2, 4, 2);
            btnRun.Click += new EventHandler(btnRun_Click);

            toolStrip.Items.AddRange(new ToolStripItem[] {
                btnNew,
                new ToolStripSeparator(),
                btnOpen,
                btnSave,
                btnSaveAs,
                new ToolStripSeparator(),
                btnCompile,
                btnRun
            });

            // ===== التقسيم الرئيسي (أفقي: يسار=كود، يمين=نتائج) =====
            splitMain.Dock = DockStyle.Fill;
            splitMain.SplitterDistance = 600;
            splitMain.BackColor = bgDark;
            splitMain.SplitterWidth = 4;

            // ===== الجانب الأيسر: كود + مخرجات =====
            splitLeft.Dock = DockStyle.Fill;
            splitLeft.Orientation = Orientation.Horizontal;
            splitLeft.SplitterDistance = 500;
            splitLeft.BackColor = bgDark;
            splitLeft.SplitterWidth = 4;

            // === أرقام الأسطر ===
            txtLineNumbers.Dock = DockStyle.Left;
            txtLineNumbers.Width = 50;
            txtLineNumbers.BackColor = bgEditor;
            txtLineNumbers.ForeColor = fgLineNum;
            txtLineNumbers.Font = codeFont;
            txtLineNumbers.ReadOnly = true;
            txtLineNumbers.BorderStyle = BorderStyle.None;
            txtLineNumbers.ScrollBars = RichTextBoxScrollBars.None;
            txtLineNumbers.RightToLeft = RightToLeft.No;
            txtLineNumbers.Text = "1\n";
            txtLineNumbers.Cursor = Cursors.Default;
            txtLineNumbers.SelectionAlignment = HorizontalAlignment.Right;

            // === محرر الكود ===
            txtCode.Dock = DockStyle.Fill;
            txtCode.BackColor = bgEditor;
            txtCode.ForeColor = fgText;
            txtCode.Font = codeFont;
            txtCode.BorderStyle = BorderStyle.None;
            txtCode.AcceptsTab = true;
            txtCode.RightToLeft = RightToLeft.Yes;
            txtCode.ScrollBars = RichTextBoxScrollBars.Both;
            txtCode.WordWrap = false;
            txtCode.TextChanged += new EventHandler(txtCode_TextChanged);
            txtCode.VScroll += new EventHandler(txtCode_VScroll);
            txtCode.KeyDown += new KeyEventHandler(txtCode_KeyDown);
            txtCode.KeyPress += new KeyPressEventHandler(txtCode_KeyPress);

            // === نافذة الإكمال التلقائي ===
            autocompleteBox.Visible = false;
            autocompleteBox.Font = codeFont;
            autocompleteBox.BackColor = bgPanel;
            autocompleteBox.ForeColor = fgText;
            autocompleteBox.RightToLeft = RightToLeft.Yes;
            autocompleteBox.BorderStyle = BorderStyle.FixedSingle;
            autocompleteBox.Click += new EventHandler(autocompleteBox_Click);
            autocompleteBox.KeyDown += new KeyEventHandler(autocompleteBox_KeyDown);
            this.Controls.Add(autocompleteBox);

            // === مؤقت الأخطاء النحوية ===
            syntaxTimer.Interval = 500;
            syntaxTimer.Tick += new EventHandler(syntaxTimer_Tick);

            // === تبويبات المخرجات ===
            tabOutput.Dock = DockStyle.Fill;
            tabOutput.Font = uiFont;
            tabOutput.RightToLeftLayout = true;

            tabPageOutput.Text = "📋 المخرجات";
            tabPageOutput.BackColor = bgPanel;
            txtOutput.Dock = DockStyle.Fill;
            txtOutput.BackColor = bgEditor;
            txtOutput.ForeColor = fgGreen;
            txtOutput.Font = codeFont;
            txtOutput.ReadOnly = true;
            txtOutput.BorderStyle = BorderStyle.None;
            txtOutput.RightToLeft = RightToLeft.Yes;
            tabPageOutput.Controls.Add(txtOutput);

            tabPageErrors.Text = "⚠ الأخطاء";
            tabPageErrors.BackColor = bgPanel;
            txtErrors.Dock = DockStyle.Fill;
            txtErrors.BackColor = bgEditor;
            txtErrors.ForeColor = fgRed;
            txtErrors.Font = codeFont;
            txtErrors.ReadOnly = true;
            txtErrors.BorderStyle = BorderStyle.None;
            txtErrors.RightToLeft = RightToLeft.Yes;
            tabPageErrors.Controls.Add(txtErrors);

            tabPageConsole.Text = "🖥 الكونسول";
            tabPageConsole.BackColor = bgPanel;
            Panel consolePanel = new Panel();
            consolePanel.Dock = DockStyle.Fill;
            consolePanel.BackColor = bgEditor;
            txtConsole.Dock = DockStyle.Fill;
            txtConsole.BackColor = Color.FromArgb(15, 15, 25);
            txtConsole.ForeColor = Color.FromArgb(166, 227, 161);
            txtConsole.Font = codeFont;
            txtConsole.ReadOnly = true;
            txtConsole.BorderStyle = BorderStyle.None;
            txtConsole.RightToLeft = RightToLeft.No;
            txtConsole.WordWrap = true;
            Panel inputPanel = new Panel();
            inputPanel.Dock = DockStyle.Bottom;
            inputPanel.Height = 32;
            inputPanel.BackColor = Color.FromArgb(40, 42, 58);
            inputPanel.Padding = new Padding(4, 4, 4, 4);
            Label inputLabel = new Label();
            inputLabel.Text = "إدخال ▶";
            inputLabel.Dock = DockStyle.Right;
            inputLabel.Width = 60;
            inputLabel.ForeColor = fgYellow;
            inputLabel.Font = uiFont;
            inputLabel.TextAlign = ContentAlignment.MiddleCenter;
            txtConsoleInput.Dock = DockStyle.Fill;
            txtConsoleInput.BackColor = Color.FromArgb(24, 24, 37);
            txtConsoleInput.ForeColor = Color.White;
            txtConsoleInput.Font = codeFont;
            txtConsoleInput.BorderStyle = BorderStyle.FixedSingle;
            txtConsoleInput.RightToLeft = RightToLeft.No;
            txtConsoleInput.KeyDown += new KeyEventHandler(txtConsoleInput_KeyDown);
            inputPanel.Controls.Add(txtConsoleInput);
            inputPanel.Controls.Add(inputLabel);
            consolePanel.Controls.Add(txtConsole);
            consolePanel.Controls.Add(inputPanel);
            tabPageConsole.Controls.Add(consolePanel);

            tabOutput.TabPages.Add(tabPageOutput);
            tabOutput.TabPages.Add(tabPageErrors);
            tabOutput.TabPages.Add(tabPageConsole);

            // === تجميع الجانب الأيسر ===
            Panel codePanel = new Panel();
            codePanel.Dock = DockStyle.Fill;
            codePanel.BackColor = bgEditor;
            codePanel.Controls.Add(txtCode);
            codePanel.Controls.Add(txtLineNumbers);

            splitLeft.Panel1.Controls.Add(codePanel);
            splitLeft.Panel2.Controls.Add(tabOutput);

            splitMain.Panel1.Controls.Add(splitLeft);

            // ===== الجانب الأيمن: تحليل + توليد =====
            splitRight.Dock = DockStyle.Fill;
            splitRight.Orientation = Orientation.Horizontal;
            splitRight.SplitterDistance = 350;
            splitRight.BackColor = bgDark;
            splitRight.SplitterWidth = 4;

            // تبويبات التحليل
            tabResults.Dock = DockStyle.Fill;
            tabResults.Font = uiFont;
            tabResults.RightToLeftLayout = true;

            tabPageTokens.Text = "🔤 الرموز";
            tabPageTokens.BackColor = bgPanel;
            txtTokens.Dock = DockStyle.Fill;
            txtTokens.BackColor = bgEditor;
            txtTokens.ForeColor = fgText;
            txtTokens.Font = codeFont;
            txtTokens.ReadOnly = true;
            txtTokens.BorderStyle = BorderStyle.None;
            txtTokens.RightToLeft = RightToLeft.No;
            txtTokens.WordWrap = false;
            tabPageTokens.Controls.Add(txtTokens);

            tabPageParseTree.Text = "🌳 شجرة التحليل";
            tabPageParseTree.BackColor = bgPanel;
            txtParseTree.Dock = DockStyle.Fill;
            txtParseTree.BackColor = bgEditor;
            txtParseTree.ForeColor = fgYellow;
            txtParseTree.Font = codeFont;
            txtParseTree.ReadOnly = true;
            txtParseTree.BorderStyle = BorderStyle.None;
            txtParseTree.RightToLeft = RightToLeft.No;
            txtParseTree.WordWrap = false;
            tabPageParseTree.Controls.Add(txtParseTree);

            tabPageSymbolTable.Text = "📊 جدول الرموز";
            tabPageSymbolTable.BackColor = bgPanel;
            txtSymbolTable.Dock = DockStyle.Fill;
            txtSymbolTable.BackColor = bgEditor;
            txtSymbolTable.ForeColor = fgText;
            txtSymbolTable.Font = codeFont;
            txtSymbolTable.ReadOnly = true;
            txtSymbolTable.BorderStyle = BorderStyle.None;
            txtSymbolTable.RightToLeft = RightToLeft.No;
            txtSymbolTable.WordWrap = false;
            tabPageSymbolTable.Controls.Add(txtSymbolTable);

            tabResults.TabPages.Add(tabPageTokens);
            tabResults.TabPages.Add(tabPageParseTree);
            tabResults.TabPages.Add(tabPageSymbolTable);

            // تبويبات التوليد
            tabCodeGen.Dock = DockStyle.Fill;
            tabCodeGen.Font = uiFont;
            tabCodeGen.RightToLeftLayout = true;

            tabPageTAC.Text = "📝 الكود الوسيط";
            tabPageTAC.BackColor = bgPanel;
            txtTAC.Dock = DockStyle.Fill;
            txtTAC.BackColor = bgEditor;
            txtTAC.ForeColor = fgText;
            txtTAC.Font = codeFont;
            txtTAC.ReadOnly = true;
            txtTAC.BorderStyle = BorderStyle.None;
            txtTAC.RightToLeft = RightToLeft.No;
            txtTAC.WordWrap = false;
            tabPageTAC.Controls.Add(txtTAC);

            tabPageAssembly.Text = "⚙ Assembly & IL";
            tabPageAssembly.BackColor = bgPanel;
            txtAssembly.Dock = DockStyle.Fill;
            txtAssembly.BackColor = bgEditor;
            txtAssembly.ForeColor = fgText;
            txtAssembly.Font = codeFont;
            txtAssembly.ReadOnly = true;
            txtAssembly.BorderStyle = BorderStyle.None;
            txtAssembly.RightToLeft = RightToLeft.No;
            txtAssembly.WordWrap = false;
            tabPageAssembly.Controls.Add(txtAssembly);

            tabCodeGen.TabPages.Add(tabPageTAC);
            tabCodeGen.TabPages.Add(tabPageAssembly);

            splitRight.Panel1.Controls.Add(tabResults);
            splitRight.Panel2.Controls.Add(tabCodeGen);

            splitMain.Panel2.Controls.Add(splitRight);

            // ===== شريط الحالة =====
            statusStrip.BackColor = bgPanel;
            statusStrip.ForeColor = fgText;
            statusStrip.Font = uiFont;
            statusLabel.Text = "جاهز | المترجم العربي";
            statusLabel.ForeColor = fgText;
            statusStrip.Items.Add(statusLabel);

            // ===== النافذة =====
            this.BackColor = bgDark;
            this.ClientSize = new Size(1400, 900);
            this.MinimumSize = new Size(900, 600);
            this.Controls.Add(splitMain);
            this.Controls.Add(toolStrip);
            this.Controls.Add(statusStrip);
            autocompleteBox.BringToFront();

            // اختصارات لوحة المفاتيح
            this.KeyPreview = true;
            this.KeyDown += (s, e) =>
            {
                if (e.Control && e.KeyCode == Keys.S)
                {
                    btnSave_Click(s, e);
                    e.Handled = true;
                }
                else if (e.Control && e.KeyCode == Keys.O)
                {
                    btnOpen_Click(s, e);
                    e.Handled = true;
                }
                else if (e.Control && e.KeyCode == Keys.N)
                {
                    btnNew_Click(s, e);
                    e.Handled = true;
                }
                else if (e.KeyCode == Keys.F5)
                {
                    btnCompile_Click(s, e);
                    e.Handled = true;
                }
            };

            this.ResumeLayout(false);
            this.PerformLayout();

            // وضع كود افتراضي
            txtCode.Text = GetTemplateCode();
            isModified = false;
            UpdateLineNumbers();
        }

        // ===== الحقول =====
        private ToolStrip toolStrip;
        private ToolStripButton btnNew;
        private ToolStripButton btnOpen;
        private ToolStripButton btnSave;
        private ToolStripButton btnSaveAs;
        private ToolStripButton btnCompile;
        private ToolStripButton btnRun;
        private ListBox autocompleteBox;
        private System.Windows.Forms.Timer syntaxTimer;
        private SplitContainer splitMain;
        private SplitContainer splitLeft;
        private SplitContainer splitRight;
        private RichTextBox txtLineNumbers;
        private RichTextBox txtCode;
        private TabControl tabOutput;
        private TabPage tabPageOutput;
        private TabPage tabPageErrors;
        private TabPage tabPageConsole;
        private TabControl tabResults;
        private TabPage tabPageTokens;
        private TabPage tabPageParseTree;
        private TabPage tabPageSymbolTable;
        private TabControl tabCodeGen;
        private TabPage tabPageTAC;
        private TabPage tabPageAssembly;
        private RichTextBox txtOutput;
        private RichTextBox txtErrors;
        private RichTextBox txtConsole;
        private TextBox txtConsoleInput;
        private RichTextBox txtTokens;
        private RichTextBox txtParseTree;
        private RichTextBox txtSymbolTable;
        private RichTextBox txtTAC;
        private RichTextBox txtAssembly;
        private StatusStrip statusStrip;
        private ToolStripStatusLabel statusLabel;
    }
}
