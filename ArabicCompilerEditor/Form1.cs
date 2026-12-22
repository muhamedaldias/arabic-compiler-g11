using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace ArabicCompilerEditor
{
    public partial class Form1 : Form
    {
        string currentFilePath = "";
        bool isModified = false;
        string compilerPath = "";
        Process? runningProcess = null;

        public Form1()
        {
            InitializeComponent();
            this.Text = "محرر اللغة العربية - Arabic Language Editor";
            this.StartPosition = FormStartPosition.CenterScreen;
            this.WindowState = FormWindowState.Maximized;
            FindCompiler();
            UpdateTitle();
        }

        void FindCompiler()
        {
            string editorDir = AppDomain.CurrentDomain.BaseDirectory;
            // 1. نفس المجلد
            if (File.Exists(Path.Combine(editorDir, "compilers_l.exe"))) { compilerPath = Path.Combine(editorDir, "compilers_l.exe"); return; }
            // 2. مجلد أعلى
            if (File.Exists(Path.Combine(editorDir, "..", "compilers_l.exe"))) { compilerPath = Path.GetFullPath(Path.Combine(editorDir, "..", "compilers_l.exe")); return; }
            // 3. مسار التطوير: ArabicCompilerEditor/bin/Debug/net6.0-windows/../../../../compilers_l/bin/Debug/net6.0/
            string devExe = Path.GetFullPath(Path.Combine(editorDir, "..", "..", "..", "..", "compilers_l", "bin", "Debug", "net6.0", "compilers_l.exe"));
            if (File.Exists(devExe)) { compilerPath = devExe; return; }
            // 4. مجلد شقيق مباشر (c:\project_compilers\compilers_l\bin\Debug\net6.0\)
            string siblingExe = Path.GetFullPath(Path.Combine(editorDir, "..", "..", "..", "compilers_l", "bin", "Debug", "net6.0", "compilers_l.exe"));
            if (File.Exists(siblingExe)) { compilerPath = siblingExe; return; }
            // 5. البحث النسبي من جذر المشروع
            string rootSearch = Path.GetFullPath(Path.Combine(editorDir, ".."));
            for (int i = 0; i < 5; i++)
            {
                string candidate = Path.Combine(rootSearch, "compilers_l", "bin", "Debug", "net6.0", "compilers_l.exe");
                if (File.Exists(candidate)) { compilerPath = candidate; return; }
                candidate = Path.Combine(rootSearch, "compilers_l.exe");
                if (File.Exists(candidate)) { compilerPath = candidate; return; }
                rootSearch = Path.GetFullPath(Path.Combine(rootSearch, ".."));
            }
        }

        void UpdateTitle()
        {
            string fileName = string.IsNullOrEmpty(currentFilePath)
                ? "ملف جديد"
                : Path.GetFileName(currentFilePath);
            string modified = isModified ? " *" : "";
            this.Text = fileName + modified + " - محرر اللغة العربية";
        }

        // ========== أحداث الأزرار ==========

        void btnNew_Click(object sender, EventArgs e)
        {
            if (isModified)
            {
                var result = MessageBox.Show("هل تريد حفظ التغييرات؟", "حفظ",
                    MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question,
                    MessageBoxDefaultButton.Button1, MessageBoxOptions.RtlReading);
                if (result == DialogResult.Yes) btnSave_Click(sender, e);
                if (result == DialogResult.Cancel) return;
            }

            txtCode.Text = GetTemplateCode();
            currentFilePath = "";
            isModified = false;
            ClearOutputs();
            UpdateTitle();
        }

        void btnOpen_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = "ملفات عربي (*.arb)|*.arb|ملفات نصية (*.txt)|*.txt|كل الملفات (*.*)|*.*";
                ofd.Title = "فتح ملف";
                // يفتح الحوار على مجلد برامج الاختبار المرفق إن وُجد، لإيجاد الأمثلة مباشرة
                string samplesDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "test_programs");
                ofd.InitialDirectory = Directory.Exists(samplesDir)
                    ? samplesDir
                    : AppDomain.CurrentDomain.BaseDirectory;
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    txtCode.Text = File.ReadAllText(ofd.FileName, Encoding.UTF8);
                    currentFilePath = ofd.FileName;
                    isModified = false;
                    ClearOutputs();
                    UpdateTitle();
                }
            }
        }

        void btnSave_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(currentFilePath))
            {
                btnSaveAs_Click(sender, e);
                return;
            }
            File.WriteAllText(currentFilePath, txtCode.Text, Encoding.UTF8);
            isModified = false;
            UpdateTitle();
            AddToOutput("✓ تم حفظ الملف: " + currentFilePath);
        }

        void btnSaveAs_Click(object sender, EventArgs e)
        {
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Filter = "ملفات عربي (*.arb)|*.arb|ملفات نصية (*.txt)|*.txt";
                sfd.Title = "حفظ باسم";
                sfd.FileName = "برنامج.arb";
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    currentFilePath = sfd.FileName;
                    File.WriteAllText(currentFilePath, txtCode.Text, Encoding.UTF8);
                    isModified = false;
                    UpdateTitle();
                    AddToOutput("✓ تم حفظ الملف: " + currentFilePath);
                }
            }
        }

        void btnCompile_Click(object sender, EventArgs e)
        {
            ClearOutputs();
            string code = ConvertArabicDigitsToEnglish(txtCode.Text);

            if (string.IsNullOrWhiteSpace(code))
            {
                AddToOutput("⚠ لا يوجد كود للترجمة!");
                return;
            }

            if (string.IsNullOrEmpty(compilerPath) || !File.Exists(compilerPath))
            {
                AddToError("لم يتم العثور على برنامج المترجم (compilers_l.exe)");
                AddToError("الرجاء وضع الملف التنفيذي في المجلد المجاور");

                // محاولة البحث مرة أخرى
                FindCompiler();
                if (string.IsNullOrEmpty(compilerPath))
                    return;
            }

            try
            {
                AddToOutput("━━━ استدعاء المترجم كبرنامج منفصل ━━━");
                AddToOutput("مسار المترجم: " + compilerPath);

                // 1. حفظ الكود في ملف مؤقت
                string tempDir = Path.Combine(Path.GetTempPath(), "ArabicCompiler_" + Guid.NewGuid().ToString("N").Substring(0, 8));
                string tempFile = Path.Combine(tempDir, "input.arb");
                string outputDir = Path.Combine(tempDir, "output");
                Directory.CreateDirectory(tempDir);

                File.WriteAllText(tempFile, code, Encoding.UTF8);

                // 2. استدعاء المترجم كـ Process منفصل
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = compilerPath;
                psi.Arguments = "\"" + tempFile + "\" --json-output \"" + outputDir + "\"";
                psi.UseShellExecute = false;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                psi.CreateNoWindow = true;
                psi.StandardOutputEncoding = Encoding.UTF8;
                psi.StandardErrorEncoding = Encoding.UTF8;

                AddToOutput("أمر التشغيل: " + psi.FileName + " " + psi.Arguments);
                AddToOutput("جاري الترجمة...");

                Process? proc = Process.Start(psi);
                if (proc == null)
                {
                    AddToError("فشل تشغيل المترجم!");
                    return;
                }

                // قراءة المخرجات بشكل غير متزامن لتجنب deadlock
                StringBuilder sbOut = new StringBuilder();
                StringBuilder sbErr = new StringBuilder();
                proc.OutputDataReceived += (s2, args) => { if (args.Data != null) sbOut.AppendLine(args.Data); };
                proc.ErrorDataReceived += (s2, args) => { if (args.Data != null) sbErr.AppendLine(args.Data); };
                proc.BeginOutputReadLine();
                proc.BeginErrorReadLine();

                bool exited = proc.WaitForExit(30000);
                if (!exited)
                {
                    try { proc.Kill(); } catch { }
                    AddToError("فشل! المترجم استغرق وقتاً طويلاً (أكثر من 30 ثانية).");
                }

                string stdout = sbOut.ToString();
                string stderr = sbErr.ToString();
                AddToOutput("كود الخروج: " + proc.ExitCode);

                if (!string.IsNullOrEmpty(stderr))
                {
                    AddToError("خطأ من المترجم: " + stderr);
                }

                // 3. قراءة النتائج من الملفات
                if (Directory.Exists(outputDir))
                {
                    // Tokens
                    string tokensFile = Path.Combine(outputDir, "tokens.txt");
                    if (File.Exists(tokensFile))
                        txtTokens.Text = File.ReadAllText(tokensFile, Encoding.UTF8);

                    // Parse Tree
                    string treeFile = Path.Combine(outputDir, "parse_tree.txt");
                    if (File.Exists(treeFile))
                        txtParseTree.Text = File.ReadAllText(treeFile, Encoding.UTF8);

                    // Symbol Table
                    string symFile = Path.Combine(outputDir, "symbol_table.txt");
                    if (File.Exists(symFile))
                        txtSymbolTable.Text = File.ReadAllText(symFile, Encoding.UTF8);

                    // TAC
                    string tacFile = Path.Combine(outputDir, "tac.txt");
                    if (File.Exists(tacFile))
                        txtTAC.Text = File.ReadAllText(tacFile, Encoding.UTF8);

                    // Assembly + IL
                    string asmFile = Path.Combine(outputDir, "assembly.txt");
                    string ilFile = Path.Combine(outputDir, "il_code.txt");
                    string asmText = "";
                    if (File.Exists(asmFile))
                        asmText = File.ReadAllText(asmFile, Encoding.UTF8);
                    if (File.Exists(ilFile))
                        asmText += "\r\n\r\n// ========== .NET IL ==========\r\n" + File.ReadAllText(ilFile, Encoding.UTF8);
                    txtAssembly.Text = asmText;

                    // Errors
                    string errFile = Path.Combine(outputDir, "errors.txt");
                    if (File.Exists(errFile))
                    {
                        string errContent = File.ReadAllText(errFile, Encoding.UTF8).Trim();
                        if (!string.IsNullOrEmpty(errContent))
                        {
                            foreach (string line in errContent.Split('\n'))
                            {
                                string l = line.Trim();
                                if (l.Contains("[تحذير]"))
                                    AddToWarning(l);
                                else if (!string.IsNullOrEmpty(l))
                                    AddToError(l);
                            }
                        }
                    }

                    // Summary
                    string sumFile = Path.Combine(outputDir, "summary.txt");
                    if (File.Exists(sumFile))
                    {
                        string sumContent = File.ReadAllText(sumFile, Encoding.UTF8);
                        AddToOutput("\n══════════════════════════════════════");
                        AddToOutput("  الملخص النهائي (من المترجم):");

                        foreach (string line in sumContent.Split('\n'))
                        {
                            string l = line.Trim();
                            if (!string.IsNullOrEmpty(l))
                            {
                                string[] parts = l.Split('=');
                                if (parts.Length == 2)
                                {
                                    string key = parts[0].Trim();
                                    string val = parts[1].Trim();
                                    switch (key)
                                    {
                                        case "tokens_count": AddToOutput("  رموز: " + val); break;
                                        case "lexer_errors": AddToOutput("  أخطاء معجمية: " + val); break;
                                        case "parser_errors": AddToOutput("  أخطاء نحوية: " + val); break;
                                        case "semantic_errors": AddToOutput("  أخطاء دلالية: " + val); break;
                                        case "warnings": AddToOutput("  تحذيرات: " + val); break;
                                        case "tac_count": AddToOutput("  تعليمات TAC: " + val); break;
                                        case "total_errors":
                                            int totalErr = 0;
                                            int.TryParse(val, out totalErr);
                                            if (totalErr == 0)
                                                AddToOutput("  ✓ الترجمة تمت بنجاح!");
                                            else
                                                AddToError("  ✗ يوجد " + totalErr + " خطأ!");
                                            break;
                                    }
                                }
                            }
                        }
                        AddToOutput("══════════════════════════════════════");
                    }
                }
                else
                {
                    AddToOutput("stdout: " + stdout);
                }

                // تنظيف الملفات المؤقتة
                try 
                { 
                    if (txtErrors.Text.Length == 0 && File.Exists(Path.Combine(outputDir, "output.exe")) && !string.IsNullOrEmpty(currentFilePath))
                    {
                        string outExe = Path.Combine(Path.GetDirectoryName(currentFilePath), Path.GetFileNameWithoutExtension(currentFilePath) + ".exe");
                        File.Copy(Path.Combine(outputDir, "output.exe"), outExe, true);
                        AddToOutput("✓ تم بناء البرنامج التنفيذي: " + outExe);
                        
                        // User requested that compiling also launches the separate console screen if successful!
                        btnRun_Click(sender, e);
                    }
                    Directory.Delete(tempDir, true); 
                } catch { }

                // التبديل التلقائي للتبويب المناسب
                if (txtErrors.Text.Length > 0)
                {
                    tabOutput.SelectedTab = tabPageErrors;
                    statusLabel.Text = "✗ يوجد أخطاء - راجع تبويب الأخطاء";
                    statusLabel.ForeColor = Color.FromArgb(243, 139, 168);
                }
                else
                {
                    tabOutput.SelectedTab = tabPageOutput;
                    statusLabel.Text = "✓ الترجمة تمت بنجاح!";
                    statusLabel.ForeColor = Color.FromArgb(166, 227, 161);
                }
            }
            catch (Exception ex)
            {
                AddToError("خطأ غير متوقع: " + ex.Message);
                tabOutput.SelectedTab = tabPageErrors;
                statusLabel.Text = "✗ خطأ غير متوقع";
                statusLabel.ForeColor = Color.FromArgb(243, 139, 168);
            }
        }

        void btnRun_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtCode.Text)) return;

            // إيقاف أي عملية سابقة
            if (runningProcess != null && !runningProcess.HasExited)
            {
                try { runningProcess.Kill(true); } catch { }
                runningProcess = null;
            }

            // تنظيف الكونسول والتبديل إليه
            txtConsole.Text = "";
            tabOutput.SelectedTab = tabPageConsole;
            AddToConsole("▶ جاري بناء وتشغيل الكود...\n", Color.FromArgb(249, 226, 175));

            try
            {
                string code = ConvertArabicDigitsToEnglish(txtCode.Text);

                // على الأجهزة بدون .NET SDK: التشغيل عبر المترجم المدمج (كل المراحل + المفسّر)
                // حتى يعمل المحرر كاملاً على أي جهاز دون أي تثبيت مسبق
                if (!HasDotnetSdk())
                {
                    RunViaCompiler(code);
                    return;
                }

                // ===== ترجمة القواعد العربية إلى C# =====
                // ملاحظة جوهرية: كل الاستبدالات تتم خارج السلاسل النصية فقط
                // حتى لا تفسد نصوص الطباعة مثل "الجواب صح" أو "درجة => ممتاز"

                // 0. إزالة التعليقات
                code = System.Text.RegularExpressions.Regex.Replace(code, @"//.*", "");

                // أنواع المتغيرات المكتشفة — تستخدم لتوليد اقرا بالتحويل الصحيح لكل نوع
                var varTypes = new Dictionary<string, string>();

                // 1. بنية البرنامج + التعريفات + التحكم + الحلقات (خارج السلاسل النصية)
                code = MapOutsideStrings(code, segment =>
                {
                    // بنية البرنامج الرئيسية
                    segment = System.Text.RegularExpressions.Regex.Replace(segment, @"\bبرنامج\b[^؛]*؛", "using System; using System.Text; class Program { static void Main() { Console.OutputEncoding = Encoding.UTF8; Console.InputEncoding = Encoding.UTF8;");
                    segment = System.Text.RegularExpressions.Regex.Replace(segment, @"\bنهاية\s*\.", "} }");
                    segment = System.Text.RegularExpressions.Regex.Replace(segment, @"\bابدا\b", " ");

                    // أقسام التعريفات
                    segment = System.Text.RegularExpressions.Regex.Replace(segment, @"\bثابت\b", " ");
                    segment = System.Text.RegularExpressions.Regex.Replace(segment, @"\bمتغير\b", " ");

                    // التحكم
                    segment = System.Text.RegularExpressions.Regex.Replace(segment, @"\bوالا اذا\b", "else if");
                    segment = System.Text.RegularExpressions.Regex.Replace(segment, @"\bاذا\b", "if");
                    segment = System.Text.RegularExpressions.Regex.Replace(segment, @"\bفان\b", " ");
                    segment = System.Text.RegularExpressions.Regex.Replace(segment, @"\bوالا\b", "else");

                    // الحلقات (مع دعم خطوة كرر: اضف، الموجبة والسالبة)
                    segment = System.Text.RegularExpressions.Regex.Replace(segment, @"\bطالما\b", "while");
                    segment = System.Text.RegularExpressions.Regex.Replace(segment, @"\bاستمر\b", " ");
                    segment = System.Text.RegularExpressions.Regex.Replace(segment, @"\bاعد\b", "do");
                    segment = System.Text.RegularExpressions.Regex.Replace(segment, @"\bحتى\b\s*(\(.*\))", "while $1;");
                    segment = System.Text.RegularExpressions.Regex.Replace(segment, @"\bكرر\b\s*\(\s*([\u0600-\u06FFa-zA-Z_][\u0600-\u06FFa-zA-Z0-9_]*)\s*=\s*(.*?)\s+الى\s+(.*?)(?:\s+اضف\s+(.*?)\s*)?\)", m => {
                        string loopVar = m.Groups[1].Value;
                        string start = m.Groups[2].Value.Trim();
                        string end = m.Groups[3].Value.Trim();
                        string step = m.Groups[4].Success ? m.Groups[4].Value.Trim() : "1";
                        string comparison = step.StartsWith("-") ? ">=" : "<=";
                        return "for (" + loopVar + " = " + start + "; " + loopVar + " " + comparison + " " + end + "; " + loopVar + " += " + step + ")";
                    });

                    return segment;
                });

                // 2. أنواع البيانات (مع تسجيل نوع كل متغير واعتماد الفاصلة المنقوطة العربية)
                code = System.Text.RegularExpressions.Regex.Replace(code, @"([\u0600-\u06FFa-zA-Z_][\u0600-\u06FFa-zA-Z0-9_]*(?:\s*،\s*[\u0600-\u06FFa-zA-Z_][\u0600-\u06FFa-zA-Z0-9_]*)*)\s*:\s*صحيح\s*؛", m => {
                    string vars = m.Groups[1].Value;
                    string[] names = vars.Split('،');
                    var declarations = new List<string>();
                    foreach (var n in names) { declarations.Add("int " + n.Trim() + ";"); varTypes[n.Trim()] = "int"; }
                    return string.Join(" ", declarations);
                });
                code = System.Text.RegularExpressions.Regex.Replace(code, @"([\u0600-\u06FFa-zA-Z_][\u0600-\u06FFa-zA-Z0-9_]*(?:\s*،\s*[\u0600-\u06FFa-zA-Z_][\u0600-\u06FFa-zA-Z0-9_]*)*)\s*:\s*حقيقي\s*؛", m => {
                    string vars = m.Groups[1].Value;
                    string[] names = vars.Split('،');
                    var declarations = new List<string>();
                    foreach (var n in names) { declarations.Add("double " + n.Trim() + ";"); varTypes[n.Trim()] = "double"; }
                    return string.Join(" ", declarations);
                });
                code = System.Text.RegularExpressions.Regex.Replace(code, @"([\u0600-\u06FFa-zA-Z_][\u0600-\u06FFa-zA-Z0-9_]*(?:\s*،\s*[\u0600-\u06FFa-zA-Z_][\u0600-\u06FFa-zA-Z0-9_]*)*)\s*:\s*خيط_رمزي\s*؛", m => {
                    string vars = m.Groups[1].Value;
                    string[] names = vars.Split('،');
                    var declarations = new List<string>();
                    foreach (var n in names) { declarations.Add("string " + n.Trim() + " = \"\";"); varTypes[n.Trim()] = "string"; }
                    return string.Join(" ", declarations);
                });
                code = System.Text.RegularExpressions.Regex.Replace(code, @"([\u0600-\u06FFa-zA-Z_][\u0600-\u06FFa-zA-Z0-9_]*(?:\s*،\s*[\u0600-\u06FFa-zA-Z_][\u0600-\u06FFa-zA-Z0-9_]*)*)\s*:\s*منطقي\s*؛", m => {
                    string vars = m.Groups[1].Value;
                    string[] names = vars.Split('،');
                    var declarations = new List<string>();
                    foreach (var n in names) { declarations.Add("bool " + n.Trim() + ";"); varTypes[n.Trim()] = "bool"; }
                    return string.Join(" ", declarations);
                });

                // 3. الثوابت: اسم = قيمة ؛ (داخل قسم ثابت المُزال)
                code = System.Text.RegularExpressions.Regex.Replace(code, @"([\u0600-\u06FFa-zA-Z_][\u0600-\u06FFa-zA-Z0-9_]*)\s*=\s*(\d+)\s*؛", "int $1 = $2;");

                // 4. العمليات والرموز — خارج السلاسل النصية فقط
                code = MapOutsideStrings(code, segment =>
                {
                    segment = segment.Replace("؛", ";");
                    segment = segment.Replace("،", ",");
                    segment = segment.Replace("=>", ">=");
                    segment = segment.Replace("=<", "<=");
                    segment = segment.Replace("=!", "!=");
                    segment = System.Text.RegularExpressions.Regex.Replace(segment, @"\bصح\b", "true");
                    segment = System.Text.RegularExpressions.Regex.Replace(segment, @"\bخطا\b", "false");
                    return segment;
                });

                // 5. الإدخال والإخراج — اقرا تحول حسب نوع المتغير المسجل
                code = System.Text.RegularExpressions.Regex.Replace(code, @"\bاطبع\b\s*(\(.*\))\s*;", "Console.WriteLine$1;");
                code = System.Text.RegularExpressions.Regex.Replace(code, @"\bاقرا\b\s*\(\s*([\u0600-\u06FFa-zA-Z_][\u0600-\u06FFa-zA-Z0-9_]*)\s*\)\s*;", m => {
                    string name = m.Groups[1].Value;
                    string csType;
                    if (!varTypes.TryGetValue(name, out csType))
                        csType = "int";
                    string readExpression;
                    switch (csType)
                    {
                        case "double":
                            readExpression = "Convert.ToDouble(Console.ReadLine(), System.Globalization.CultureInfo.InvariantCulture)";
                            break;
                        case "string":
                            readExpression = "(Console.ReadLine() ?? \"\")";
                            break;
                        case "bool":
                            readExpression = "(Console.ReadLine() == \"صح\")";
                            break;
                        default:
                            readExpression = "int.Parse(Console.ReadLine())";
                            break;
                    }
                    return name + " = " + readExpression + ";";
                });

                // 6. إغلاق البرنامج (احتياطي إذا لم يوجد نهاية .)
                if (!code.TrimEnd().EndsWith("}"))
                    code += "\n} }";

                // ===== إنشاء مشروع مؤقت =====
                string tempDir = Path.Combine(Path.GetTempPath(), "ArabCompRun_" + Guid.NewGuid().ToString("N").Substring(0, 8));
                Directory.CreateDirectory(tempDir);
                File.WriteAllText(Path.Combine(tempDir, "Program.cs"), code, Encoding.UTF8);
                File.WriteAllText(Path.Combine(tempDir, "Run.csproj"), "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net6.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings></PropertyGroup></Project>");

                // ===== المرحلة 1: البناء (Build) =====
                AddToConsole("━━━ مرحلة البناء ━━━\n", Color.FromArgb(137, 180, 250));

                ProcessStartInfo buildPsi = new ProcessStartInfo("dotnet", "build --nologo -v q");
                buildPsi.WorkingDirectory = tempDir;
                buildPsi.UseShellExecute = false;
                buildPsi.RedirectStandardOutput = true;
                buildPsi.RedirectStandardError = true;
                buildPsi.CreateNoWindow = true;
                buildPsi.StandardOutputEncoding = Encoding.UTF8;
                buildPsi.StandardErrorEncoding = Encoding.UTF8;

                Process? buildProc = Process.Start(buildPsi);
                if (buildProc == null)
                {
                    AddToConsole("❌ فشل تشغيل dotnet build!\n", Color.FromArgb(243, 139, 168));
                    return;
                }

                string buildOut = buildProc.StandardOutput.ReadToEnd();
                string buildErr = buildProc.StandardError.ReadToEnd();
                buildProc.WaitForExit(15000);

                if (buildProc.ExitCode != 0)
                {
                    AddToConsole("❌ فشل البناء! الأخطاء:\n", Color.FromArgb(243, 139, 168));
                    if (!string.IsNullOrWhiteSpace(buildOut))
                        AddToConsole(buildOut + "\n", Color.FromArgb(243, 139, 168));
                    if (!string.IsNullOrWhiteSpace(buildErr))
                        AddToConsole(buildErr + "\n", Color.FromArgb(243, 139, 168));

                    // عرض الأخطاء أيضاً في تبويب الأخطاء
                    AddToError("خطأ في البناء (dotnet build):");
                    if (!string.IsNullOrWhiteSpace(buildOut))
                    {
                        foreach (string line in buildOut.Split('\n'))
                        {
                            string l = line.Trim();
                            if (!string.IsNullOrEmpty(l) && (l.Contains("error") || l.Contains("Error") || l.Contains("خطأ")))
                                AddToError(l);
                        }
                    }
                    if (!string.IsNullOrWhiteSpace(buildErr))
                        AddToError(buildErr);

                    try { Directory.Delete(tempDir, true); } catch { }
                    return;
                }

                AddToConsole("✓ تم البناء بنجاح!\n\n", Color.FromArgb(166, 227, 161));

                // ===== المرحلة 2: التشغيل (Run) =====
                AddToConsole("━━━ مخرجات البرنامج ━━━\n", Color.FromArgb(137, 180, 250));

                // البحث عن الملف التنفيذي
                string exePath = Path.Combine(tempDir, "bin", "Debug", "net6.0", "Run.exe");
                if (!File.Exists(exePath))
                    exePath = Path.Combine(tempDir, "bin", "Debug", "net6.0", "Run.dll");

                ProcessStartInfo runPsi;
                if (exePath.EndsWith(".dll"))
                    runPsi = new ProcessStartInfo("dotnet", "\"" + exePath + "\"");
                else
                    runPsi = new ProcessStartInfo(exePath);

                runPsi.WorkingDirectory = tempDir;
                runPsi.UseShellExecute = false;
                runPsi.RedirectStandardOutput = true;
                runPsi.RedirectStandardError = true;
                runPsi.RedirectStandardInput = true;
                runPsi.CreateNoWindow = true;
                runPsi.StandardOutputEncoding = Encoding.UTF8;
                runPsi.StandardErrorEncoding = Encoding.UTF8;

                Process? proc = Process.Start(runPsi);
                if (proc == null)
                {
                    AddToConsole("❌ فشل تشغيل البرنامج!\n", Color.FromArgb(243, 139, 168));
                    try { Directory.Delete(tempDir, true); } catch { }
                    return;
                }

                runningProcess = proc;
                string runTempDir = tempDir;

                // قراءة المخرجات بشكل غير متزامن
                proc.OutputDataReceived += (s, args) =>
                {
                    if (args.Data != null)
                    {
                        this.BeginInvoke(new Action(() =>
                        {
                            AddToConsole(args.Data + "\n", Color.FromArgb(166, 227, 161));
                        }));
                    }
                };

                proc.ErrorDataReceived += (s, args) =>
                {
                    if (args.Data != null)
                    {
                        this.BeginInvoke(new Action(() =>
                        {
                            AddToConsole(args.Data + "\n", Color.FromArgb(243, 139, 168));
                        }));
                    }
                };

                proc.EnableRaisingEvents = true;
                proc.Exited += (s, args) =>
                {
                    this.BeginInvoke(new Action(() =>
                    {
                        int exitCode = -1;
                        try { exitCode = proc.ExitCode; } catch { }

                        AddToConsole("\n━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━\n", Color.FromArgb(88, 91, 112));
                        if (exitCode == 0)
                            AddToConsole("✓ انتهى البرنامج بنجاح (كود الخروج: 0)\n", Color.FromArgb(166, 227, 161));
                        else
                            AddToConsole("✗ انتهى البرنامج (كود الخروج: " + exitCode + ")\n", Color.FromArgb(249, 226, 175));

                        runningProcess = null;

                        // تنظيف الملفات المؤقتة
                        try { Directory.Delete(runTempDir, true); } catch { }
                    }));
                };

                proc.BeginOutputReadLine();
                proc.BeginErrorReadLine();

                // تفعيل مربع الإدخال
                txtConsoleInput.Enabled = true;
                txtConsoleInput.Focus();
            }
            catch (Exception ex)
            {
                AddToConsole("❌ خطأ غير متوقع: " + ex.Message + "\n", Color.FromArgb(243, 139, 168));
                AddToError(ex.Message);
            }
        }

        /// <summary>
        /// تطبيق تحويل على الكود خارج حدود السلاسل النصية فقط —
        /// محتوى "..." يمر كما هو دون أي استبدال
        /// </summary>
        static string MapOutsideStrings(string code, Func<string, string> transform)
        {
            var result = new System.Text.StringBuilder();
            var segment = new System.Text.StringBuilder();
            bool inString = false;

            for (int i = 0; i < code.Length; i++)
            {
                char c = code[i];
                if (c == '"' && (i == 0 || code[i - 1] != '\\'))
                {
                    if (inString)
                        result.Append(segment.ToString()); // السلسلة تمر كما هي
                    else
                        result.Append(transform(segment.ToString()));
                    segment.Clear();
                    inString = !inString;
                    result.Append(c);
                    continue;
                }
                segment.Append(c);
            }

            if (segment.Length > 0)
                result.Append(inString ? segment.ToString() : transform(segment.ToString()));
            return result.ToString();
        }

        void txtConsoleInput_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;

                if (runningProcess != null && !runningProcess.HasExited)
                {
                    string input = txtConsoleInput.Text;
                    AddToConsole(input + "\n", Color.White);
                    try
                    {
                        runningProcess.StandardInput.WriteLine(input);
                        runningProcess.StandardInput.Flush();
                    }
                    catch { }
                    txtConsoleInput.Text = "";
                }
                else
                {
                    AddToConsole("⚠ لا يوجد برنامج قيد التشغيل.\n", Color.FromArgb(249, 226, 175));
                }
            }
        }

        bool lockHighlights = false;
        List<string> undoBuffer = new List<string>();
        int undoIndex = -1;

        void txtCode_TextChanged(object sender, EventArgs e)
        {
            if (lockHighlights) return;

            isModified = true;
            UpdateTitle();
            UpdateLineNumbers();

            // Record Undo Buffer strictly for standard key events
            if (undoIndex < undoBuffer.Count - 1) 
                undoBuffer.RemoveRange(undoIndex + 1, undoBuffer.Count - undoIndex - 1);
            undoBuffer.Add(txtCode.Text);
            if (undoBuffer.Count > 50) 
                undoBuffer.RemoveAt(0);
            else 
                undoIndex = undoBuffer.Count - 1;

            // Restart syntax check debounce timer
            syntaxTimer.Stop();
            syntaxTimer.Start();

            // Auto-complete suggestions
            SuggestAutoComplete();
        }

        void UpdateLineNumbers()
        {
            int lineCount = txtCode.Lines.Length;
            if (lineCount == 0) lineCount = 1;

            StringBuilder sb = new StringBuilder();
            for (int i = 1; i <= lineCount; i++)
            {
                sb.AppendLine(i.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
            if (txtLineNumbers.Text != sb.ToString())
            {
                txtLineNumbers.Text = sb.ToString();
                txtLineNumbers.SelectAll();
                txtLineNumbers.SelectionAlignment = HorizontalAlignment.Right;
                txtLineNumbers.DeselectAll();
            }
        }

        void txtCode_KeyPress(object sender, KeyPressEventArgs e)
        {
            // تحويل الأرقام العربية-المشرقية (٠-٩) إلى أرقام إنجليزية (0-9) أثناء الكتابة
            if (e.KeyChar >= '٠' && e.KeyChar <= '٩')
            {
                e.KeyChar = (char)('0' + (e.KeyChar - '٠'));
            }
        }

        void txtCode_VScroll(object sender, EventArgs e)
        {
            int pos = GetScrollPos(txtCode.Handle, 1);
            SetScrollPos(txtLineNumbers.Handle, 1, pos, true);
            SendMessage(txtLineNumbers.Handle, 0x00B6, (IntPtr)pos, IntPtr.Zero);
        }

        // Win32 API for scroll sync
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern int GetScrollPos(IntPtr hWnd, int nBar);
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern int SetScrollPos(IntPtr hWnd, int nBar, int nPos, bool bRedraw);
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern IntPtr SendMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        void ClearOutputs()
        {
            txtOutput.Text = "";
            txtErrors.Text = "";
            txtConsole.Text = "";
            txtTokens.Text = "";
            txtParseTree.Text = "";
            txtSymbolTable.Text = "";
            txtTAC.Text = "";
            txtAssembly.Text = "";
        }

        string[] keywords = new string[] { "برنامج", "متغير", "اذا", "فان", "والا", "طالما", "استمر", "كرر", "الى", "اضف", "اعد", "حتى", "اطبع", "اقرا", "صحيح", "منطقي", "اجراء", "صح", "خطا" };

        void SuggestAutoComplete()
        {
            string text = txtCode.Text;
            int pos = txtCode.SelectionStart;
            if (pos == 0) { autocompleteBox.Visible = false; return; }
            int start = pos - 1;
            while (start >= 0 && (char.IsLetterOrDigit(text[start]) || text[start] == '_')) start--;
            start++;
            string currentWord = text.Substring(start, pos - start);
            if (currentWord.Length > 0)
            {
                var matches = Array.FindAll(keywords, k => k.StartsWith(currentWord) && k != currentWord);
                if (matches.Length > 0)
                {
                    autocompleteBox.Items.Clear();
                    autocompleteBox.Items.AddRange(matches);
                    autocompleteBox.SelectedIndex = 0;
                    Point p = txtCode.GetPositionFromCharIndex(pos);
                    p.Y += (int)(txtCode.Font.Height * 1.2);
                    autocompleteBox.Location = p;
                    autocompleteBox.Width = 150;
                    autocompleteBox.Height = Math.Min(matches.Length * 25, 120);
                    autocompleteBox.Visible = true;
                    autocompleteBox.BringToFront();
                }
                else
                {
                    autocompleteBox.Visible = false;
                }
            }
            else
            {
                autocompleteBox.Visible = false;
            }
        }

        void txtCode_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.Z)
            {
                if (undoIndex > 0)
                {
                    undoIndex--;
                    lockHighlights = true;
                    int selStart = txtCode.SelectionStart;
                    txtCode.Text = undoBuffer[undoIndex];
                    if (selStart <= txtCode.Text.Length) txtCode.SelectionStart = selStart;
                    lockHighlights = false;
                    HighlightSyntax(); // Immediately repaint syntax on Undo
                }
                e.Handled = true;
                return;
            }

            if (autocompleteBox.Visible)
            {
                if (e.KeyCode == Keys.Down) { autocompleteBox.Focus(); e.Handled = true; }
                else if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Tab)
                {
                    InsertAutoComplete();
                    e.Handled = true;
                }
                else if (e.KeyCode == Keys.Escape)
                {
                    autocompleteBox.Visible = false;
                    e.Handled = true;
                }
            }
        }

        void autocompleteBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Tab) { InsertAutoComplete(); e.Handled = true; }
            else if (e.KeyCode == Keys.Escape) { autocompleteBox.Visible = false; txtCode.Focus(); }
            else if (e.KeyCode == Keys.Up && autocompleteBox.SelectedIndex == 0) { txtCode.Focus(); e.Handled = true; }
        }

        void autocompleteBox_Click(object sender, EventArgs e)
        {
            InsertAutoComplete();
        }

        void InsertAutoComplete()
        {
            if (autocompleteBox.SelectedItem != null)
            {
                string word = autocompleteBox.SelectedItem.ToString();
                int pos = txtCode.SelectionStart;
                string text = txtCode.Text;
                int start = pos - 1;
                while (start >= 0 && (char.IsLetterOrDigit(text[start]) || text[start] == '_')) start--;
                start++;
                txtCode.Select(start, pos - start);
                txtCode.SelectedText = word + " ";
                autocompleteBox.Visible = false;
                txtCode.Focus();
            }
        }

        void syntaxTimer_Tick(object sender, EventArgs e)
        {
            syntaxTimer.Stop();
            if (string.IsNullOrWhiteSpace(txtCode.Text)) return;
            
            // 1. Colorize syntax instantly at the tick
            HighlightSyntax();

            if (string.IsNullOrEmpty(compilerPath) || !File.Exists(compilerPath)) return;
            
            // 2. Run silent parsing for semantic/syntax errors
            try
            {
                string tempDir = Path.Combine(Path.GetTempPath(), "ArabCompSyntax_" + Guid.NewGuid().ToString("N").Substring(0, 8));
                string tempFile = Path.Combine(tempDir, "input.arb");
                string outputDir = Path.Combine(tempDir, "output");
                Directory.CreateDirectory(tempDir);
                File.WriteAllText(tempFile, txtCode.Text, Encoding.UTF8);

                System.Threading.Tasks.Task.Run(() => {
                    ProcessStartInfo psi = new ProcessStartInfo();
                    psi.FileName = compilerPath;
                    psi.Arguments = "\"" + tempFile + "\" --json-output \"" + outputDir + "\"";
                    psi.UseShellExecute = false;
                    psi.RedirectStandardOutput = true;
                    psi.RedirectStandardError = true;
                    psi.CreateNoWindow = true;
                    try {
                        Process? proc = Process.Start(psi);
                        if (proc != null)
                        {
                            // تفريغ stdout/stderr لتجنب deadlock
                            proc.OutputDataReceived += (s2, args) => { };
                            proc.ErrorDataReceived += (s2, args) => { };
                            proc.BeginOutputReadLine();
                            proc.BeginErrorReadLine();
                            bool exited = proc.WaitForExit(15000);
                            if (!exited) { try { proc.Kill(); } catch { } }
                            string errFile = Path.Combine(outputDir, "errors.txt");
                            this.Invoke(new Action(() => HighlightErrors(errFile)));
                        }
                    } catch { }
                    try { Directory.Delete(tempDir, true); } catch { }
                });
            }
            catch { }
        }

        void HighlightSyntax()
        {
            lockHighlights = true;
            int selStart = txtCode.SelectionStart;
            int selLen = txtCode.SelectionLength;
            SendMessage(txtCode.Handle, 0x000B /*WM_SETREDRAW*/, (IntPtr)0, IntPtr.Zero);
            
            // Base Reset
            txtCode.SelectAll();
            txtCode.SelectionColor = Color.FromArgb(205, 214, 244); // Text color
            txtCode.SelectionFont = txtCode.Font;

            string text = txtCode.Text;
            
            // Color map
            Color colorKeyword = Color.FromArgb(203, 166, 247); // Purple
            Color colorString = Color.FromArgb(250, 179, 135);  // Orange
            Color colorNumber = Color.FromArgb(148, 226, 213);  // Teal
            Color colorOperator = Color.FromArgb(137, 180, 250); // Blue
            
            // 1. Strings
            var m_strings = System.Text.RegularExpressions.Regex.Matches(text, "\"[^\"]*\"");
            foreach (System.Text.RegularExpressions.Match m in m_strings) { txtCode.Select(m.Index, m.Length); txtCode.SelectionColor = colorString; }
            
            // 2. Numbers
            var m_nums = System.Text.RegularExpressions.Regex.Matches(text, @"\b\d+\b");
            foreach (System.Text.RegularExpressions.Match m in m_nums) { txtCode.Select(m.Index, m.Length); txtCode.SelectionColor = colorNumber; }
            
            // 3. Operators
            var m_ops = System.Text.RegularExpressions.Regex.Matches(text, @"=>|=<|=!|==|&&|\|\||\+|-|\*|/|>|<|=");
            foreach (System.Text.RegularExpressions.Match m in m_ops) { txtCode.Select(m.Index, m.Length); txtCode.SelectionColor = colorOperator; }
            
            // 4. Keywords
            string pattern = @"\b(برنامج|متغير|اذا|فان|والا|طالما|استمر|كرر|الى|اضف|اعد|حتى|اطبع|اقرا|صحيح|منطقي|اجراء|صح|خطا)\b";
            var m_keys = System.Text.RegularExpressions.Regex.Matches(text, pattern);
            foreach (System.Text.RegularExpressions.Match m in m_keys) { txtCode.Select(m.Index, m.Length); txtCode.SelectionColor = colorKeyword; txtCode.SelectionFont = new Font(txtCode.Font, FontStyle.Bold); }

            txtCode.Select(selStart, selLen);
            SendMessage(txtCode.Handle, 0x000B /*WM_SETREDRAW*/, (IntPtr)1, IntPtr.Zero);
            txtCode.Invalidate();
            lockHighlights = false;
        }

        void HighlightErrors(string errFile)
        {
            lockHighlights = true;
            // Resetting highlight while keeping cursor and preventing flashing is tricky in RichTextBox. LockWindowUpdate helps.
            int selStart = txtCode.SelectionStart;
            int selLen = txtCode.SelectionLength;
            
            SendMessage(txtCode.Handle, 0x000B /*WM_SETREDRAW*/, (IntPtr)0, IntPtr.Zero);
            
            // We do NOT reset default font here since HighlightSyntax already painted it!
            // Just apply red lines over the beautiful syntax coloring!

            if (File.Exists(errFile))
            {
                string[] errors = File.ReadAllLines(errFile, Encoding.UTF8);
                foreach (string err in errors)
                {
                    // Assuming error mentions line number like "(السطر X)" or similar. In this compiler format: "[السطر 5] خطأ كذا..."
                    int lineIndex = -1;
                    if (err.Contains("[السطر") && err.Contains("]"))
                    {
                        var parts = err.Split(']');
                        var s = parts[0].Replace("[السطر", "").Trim();
                        if (int.TryParse(s, out int l)) lineIndex = l - 1;
                    }
                    if (lineIndex >= 0 && lineIndex < txtCode.Lines.Length)
                    {
                        int lineStart = txtCode.GetFirstCharIndexFromLine(lineIndex);
                        int lineLength = txtCode.Lines[lineIndex].Length;
                        txtCode.Select(lineStart, lineLength);
                        txtCode.SelectionColor = Color.Red;
                        txtCode.SelectionFont = new Font(txtCode.Font, FontStyle.Underline | FontStyle.Bold);
                    }
                }
            }
            
            txtCode.Select(selStart, selLen);
            SendMessage(txtCode.Handle, 0x000B /*WM_SETREDRAW*/, (IntPtr)1, IntPtr.Zero);
            txtCode.Invalidate();
            lockHighlights = false;
        }

        void AddToOutput(string msg)
        {
            txtOutput.AppendText(msg + "\r\n");
        }

        void AddToError(string msg)
        {
            txtErrors.AppendText("❌ " + msg + "\r\n");
        }

        void AddToWarning(string msg)
        {
            txtErrors.AppendText("⚠ " + msg + "\r\n");
        }

        void AddToConsole(string msg, Color color)
        {
            txtConsole.SelectionStart = txtConsole.TextLength;
            txtConsole.SelectionLength = 0;
            txtConsole.SelectionColor = color;
            txtConsole.AppendText(msg);
            txtConsole.SelectionColor = txtConsole.ForeColor;
            txtConsole.ScrollToCaret();
        }

        static string ConvertArabicDigitsToEnglish(string input)
        {
            if (string.IsNullOrEmpty(input)) return input;
            char[] arr = input.ToCharArray();
            for (int i = 0; i < arr.Length; i++)
            {
                if (arr[i] >= '٠' && arr[i] <= '٩')
                {
                    arr[i] = (char)('0' + (arr[i] - '٠'));
                }
            }
            return new string(arr);
        }

        string GetTemplateCode()
        {
            return "برنامج مثال ؛\r\n\r\nمتغير\r\n    س : صحيح ؛\r\n\r\nابدا\r\n    اطبع(\"مرحبا بالعالم!\") ؛\r\n    اقرا(س) ؛\r\n    اطبع(س) ؛\r\nنهاية .\r\n";
        }
    }
}
