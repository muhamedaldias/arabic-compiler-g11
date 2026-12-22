using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;

/// <summary>
/// نقطة الدخول الرئيسية للمترجم العربي
/// الأوضاع:
///   compilers_l.exe                          — عرض كل مراحل الترجمة لبرنامج تجريبي مدمج
///   compilers_l.exe ملف.arb                  — عرض كل مراحل الترجمة للملف
///   compilers_l.exe ملف.arb --run            — تنفيذ البرنامج فعلياً بعد نجاح كل المراحل
///   compilers_l.exe ملف.arb --json-output DIR — بروتوكول المحرر (ملفات نصية + output.exe عند النجاح)
/// </summary>
class Program
{
    // علامة فصل مخرجات البرنامج في وضع --run (يعتمد عليها المحرر وعدّة الاختبارات)
    const string RunMarker = "=== مخرجات البرنامج ===";

    static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;

        // ===== وضع التنفيذ المباشر: يمر عبر كل مراحل المترجم ثم ينفذ شجرة الإعراب =====
        bool runMode = false;
        string runPath = null;
        foreach (string arg in args)
        {
            if (arg == "--run")
                runMode = true;
            else if (arg != "--json-output" && runPath == null && File.Exists(arg))
                runPath = arg;
        }
        if (runMode)
        {
            if (runPath == null)
            {
                Console.Error.WriteLine("[خطأ] وضع --run يتطلب مسار ملف مصدري موجوداً");
                return 2;
            }
            return RunMode(runPath);
        }

        // ========== الكود العربي الاختباري ==========
        string code = @"
برنامج حساب_المعدل ؛

ثابت
    الحد_الاقصى = 100 ؛
    الحد_الادنى = 0 ؛

متغير
    الدرجة1، الدرجة2، الدرجة3 : صحيح ؛
    المجموع : صحيح ؛
    المعدل : حقيقي ؛
    النتيجة : خيط_رمزي ؛
    ناجح : منطقي ؛
    العداد : صحيح ؛

{
    // قراءة الدرجات من المستخدم
    اطبع(""أدخل الدرجة الأولى:"") ؛
    اقرا(الدرجة1) ؛

    اطبع(""أدخل الدرجة الثانية:"") ؛
    اقرا(الدرجة2) ؛

    اطبع(""أدخل الدرجة الثالثة:"") ؛
    اقرا(الدرجة3) ؛

    // حساب المجموع والمعدل
    المجموع = الدرجة1 + الدرجة2 + الدرجة3 ؛
    المعدل = المجموع / 3 ؛

    // تحديد النتيجة - صيغة BNF: اذا(شرط) فان تعليمة ؛ والا تعليمة
    اذا(المعدل >= 90) فان {
        النتيجة = ""ممتاز"" ؛
        ناجح = صح ؛
    } ؛ والا اذا(المعدل >= 60) فان {
        النتيجة = ""ناجح"" ؛
        ناجح = صح ؛
    } ؛ والا {
        النتيجة = ""راسب"" ؛
        ناجح = خطا ؛
    }

    // طباعة النتائج
    اطبع(""المجموع:"") ؛
    اطبع(المجموع) ؛
    اطبع(""المعدل:"") ؛
    اطبع(المعدل) ؛
    اطبع(النتيجة) ؛

    // حلقة طالما (صيغة BNF: طالما(شرط) استمر تعليمة)
    العداد = 5 ؛
    طالما(العداد > 0) استمر {
        اطبع(العداد) ؛
        العداد = العداد - 1 ؛
    }

    // حلقة اعد...حتى (صيغة BNF: اعد تعليمة حتى(شرط))
    العداد = 1 ؛
    اعد {
        اطبع(العداد) ؛
        العداد = العداد + 1 ؛
    } حتى(العداد > 3)

    // حلقة كرر For Loop (صيغة BNF: كرر(عداد = بداية الى نهاية) تعليمة)
    كرر(العداد = 1 الى 5) {
        اطبع(العداد) ؛
    }

} .
";

        // إذا تم تمرير مسار ملف كمعامل، اقرأ الكود منه
        string outputDir = "";
        bool jsonMode = false;

        // مسح مسبق لوضع JSON حتى لا يتسرب رأس التحميل إلى قناة البروتوكول
        foreach (string arg in args)
        {
            if (arg == "--json-output")
            {
                jsonMode = true;
                break;
            }
        }

        // معالجة المعاملات
        for (int a = 0; a < args.Length; a++)
        {
            if (args[a] == "--json-output" && a + 1 < args.Length)
            {
                outputDir = args[a + 1];
                jsonMode = true;
                a++;
            }
            else if (File.Exists(args[a]))
            {
                code = File.ReadAllText(args[a], Encoding.UTF8);
                if (!jsonMode)
                    Console.WriteLine("=== تم تحميل الملف: " + args[a] + " ===");
            }
        }

        if (!jsonMode)
        {
            Console.WriteLine("╔══════════════════════════════════════════════════╗");
            Console.WriteLine("║        المترجم العربي - Arabic Compiler         ║");
            Console.WriteLine("║          مترجمات - مشروع عملي                    ║");
            Console.WriteLine("╚══════════════════════════════════════════════════╝");
            Console.WriteLine();
        }

        int totalErrors = 0;

        // ===== المرحلة 1: التحليل المعجمي (Lexical Analysis) =====
        if (!jsonMode)
        {
            Console.WriteLine("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
            Console.WriteLine("  المرحلة 1: التحليل المعجمي (Lexical Analysis)");
            Console.WriteLine("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
        }

        Lexer lexer = new Lexer(code);
        List<Token> tokens = lexer.Tokenize();
        List<string> lexerErrors = lexer.GetErrors();

        if (!jsonMode)
        {
            Console.WriteLine();
            Console.WriteLine("--- Tokens ({0} رمز) ---", tokens.Count);
            Console.WriteLine("{0,-6} {1,-18} {2,-15} {3,-6}", "رقم", "القيمة", "النوع", "الموقع");
            Console.WriteLine(new string('-', 55));

            for (int i = 0; i < tokens.Count; i++)
            {
                Token t = tokens[i];
                string locationStr = "س" + t.Line + ":ع" + t.Column;
                Console.WriteLine("{0,-6} {1,-18} {2,-15} {3,-6}", (i + 1), t.Value, t.Type, locationStr);
            }

            if (lexerErrors.Count > 0)
            {
                Console.WriteLine();
                Console.WriteLine("--- أخطاء معجمية ({0}) ---", lexerErrors.Count);
                foreach (string err in lexerErrors)
                {
                    Console.WriteLine("  ✗ " + err);
                }
                totalErrors += lexerErrors.Count;
            }
            else
            {
                Console.WriteLine();
                Console.WriteLine("[✓] لا توجد أخطاء معجمية.");
            }
        }
        else
        {
            totalErrors += lexerErrors.Count;
        }

        // ===== المرحلة 2: التحليل النحوي (Syntax Analysis) =====
        if (!jsonMode)
        {
            Console.WriteLine();
            Console.WriteLine("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
            Console.WriteLine("  المرحلة 2: التحليل النحوي (Syntax Analysis)");
            Console.WriteLine("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
        }

        Parser parser = new Parser(tokens);
        Node root = parser.Parse();
        List<string> parserErrors = parser.GetErrors();

        if (!jsonMode)
        {
            Console.WriteLine();
            Console.WriteLine("--- شجرة الإعراب (Parse Tree) ---");
            if (root != null)
            {
                Console.Write(root.TreeString());
            }

            if (parserErrors.Count > 0)
            {
                Console.WriteLine();
                Console.WriteLine("--- أخطاء نحوية ({0}) ---", parserErrors.Count);
                foreach (string err in parserErrors)
                {
                    Console.WriteLine("  ✗ " + err);
                }
                totalErrors += parserErrors.Count;
            }
            else
            {
                Console.WriteLine();
                Console.WriteLine("[✓] لا توجد أخطاء نحوية.");
            }
        }
        else
        {
            totalErrors += parserErrors.Count;
        }

        // ===== المرحلة 3: التحليل الدلالي (Semantic Analysis) =====
        if (!jsonMode)
        {
            Console.WriteLine();
            Console.WriteLine("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
            Console.WriteLine("  المرحلة 3: التحليل الدلالي (Semantic Analysis)");
            Console.WriteLine("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
        }

        SemanticAnalyzer semanticAnalyzer = new SemanticAnalyzer();
        semanticAnalyzer.Analyze(root);
        if (!jsonMode)
            semanticAnalyzer.PrintResults();

        List<string> semanticErrors = semanticAnalyzer.GetErrors();
        totalErrors += semanticErrors.Count;

        // ===== المرحلة 4: توليد الكود الوسيط (Intermediate Code - TAC) =====
        if (!jsonMode)
        {
            Console.WriteLine();
            Console.WriteLine("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
            Console.WriteLine("  المرحلة 4: الكود الوسيط (Three-Address Code)");
            Console.WriteLine("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
        }

        IntermediateCodeGenerator icg = new IntermediateCodeGenerator();
        List<string> tac = icg.Generate(root);

        if (!jsonMode)
        {
            Console.WriteLine();
            Console.WriteLine("--- TAC ({0} تعليمة) ---", tac.Count);
            for (int i = 0; i < tac.Count; i++)
            {
                string lineNum = (i + 1).ToString().PadLeft(4);
                Console.WriteLine("  " + lineNum + ": " + tac[i]);
            }
        }

        // ===== المرحلة 5: توليد Assembly x86 =====
        if (!jsonMode)
        {
            Console.WriteLine();
            Console.WriteLine("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
            Console.WriteLine("  المرحلة 5: كود Assembly x86");
            Console.WriteLine("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
        }

        AssemblyGenerator asmGen = new AssemblyGenerator();
        List<string> asm = asmGen.Generate(tac);

        if (!jsonMode)
        {
            Console.WriteLine();
            foreach (string asmLine in asm)
            {
                Console.WriteLine("  " + asmLine);
            }
        }

        // حفظ ملف Assembly
        string asmPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "output.asm");
        asmGen.SaveToFile(asm, asmPath);
        if (!jsonMode)
        {
            Console.WriteLine();
            Console.WriteLine("[✓] تم حفظ كود Assembly في: " + asmPath);
        }

        // ===== المرحلة 6: توليد كود .NET IL =====
        if (!jsonMode)
        {
            Console.WriteLine();
            Console.WriteLine("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
            Console.WriteLine("  المرحلة 6: كود .NET IL");
            Console.WriteLine("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
        }

        string ilCode = asmGen.GenerateIL(tac);

        if (!jsonMode)
        {
            Console.WriteLine();
            Console.WriteLine(ilCode);
        }

        // حفظ ملف IL
        string ilPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "output.il");
        File.WriteAllText(ilPath, ilCode, Encoding.UTF8);
        if (!jsonMode)
            Console.WriteLine("[✓] تم حفظ كود IL في: " + ilPath);

        // ===== المرحلة 7: حالة جاهزية الملف التنفيذي =====
        // ينتج المترجم كود IL جاهزاً للتجميع (il_code.txt)؛ ملف summary يوضح
        // هل البنية مدعومة للتجميع المباشر أم تحتاج أصلاً غير مدعوم في مولد IL
        string exeStatus = "manual_assembly";
        string exeReason = "";
        if (jsonMode && totalErrors == 0)
        {
            string unsupportedReason;
            if (!IsTacSupportedForExe(tac, out unsupportedReason))
            {
                exeStatus = "skipped";
                exeReason = unsupportedReason;
            }
        }

        // ===== وضع JSON: كتابة النتائج في ملفات =====
        if (jsonMode)
        {
            // تطبيع المسار إلى شكله المطلق الكامل قبل أي كتابة (يحل أي ../ ويوحّد الشكل)
            outputDir = Path.GetFullPath(outputDir);
            Directory.CreateDirectory(outputDir);

            // 1. Tokens
            StringBuilder sbTokens = new StringBuilder();
            sbTokens.AppendLine(String.Format("{0,-5} {1,-20} {2,-15} {3,-8}", "رقم", "القيمة", "النوع", "الموقع"));
            sbTokens.AppendLine(new string('─', 55));
            for (int i = 0; i < tokens.Count; i++)
            {
                Token t = tokens[i];
                string loc = "س" + t.Line + ":ع" + t.Column;
                sbTokens.AppendLine(String.Format("{0,-5} {1,-20} {2,-15} {3,-8}", (i + 1), t.Value, t.Type, loc));
            }
            File.WriteAllText(Path.Combine(outputDir, "tokens.txt"), sbTokens.ToString(), Encoding.UTF8);

            // 2. Parse Tree
            string treeStr = root != null ? root.TreeString() : "(فارغ)";
            File.WriteAllText(Path.Combine(outputDir, "parse_tree.txt"), treeStr, Encoding.UTF8);

            // 3. Symbol Table
            SymbolTable symTable = semanticAnalyzer.GetSymbolTable();
            StringBuilder sbSym = new StringBuilder();
            sbSym.AppendLine(String.Format("{0,-20} {1,-15} {2,-10} {3,-10} {4,-6}", "الاسم", "النوع", "الصنف", "النطاق", "السطر"));
            sbSym.AppendLine(new string('─', 65));
            foreach (var sym in symTable.GetAllSymbols())
            {
                sbSym.AppendLine(String.Format("{0,-20} {1,-15} {2,-10} {3,-10} {4,-6}",
                    sym.Name, sym.Type,
                    sym.IsConstant ? "ثابت" : "متغير",
                    sym.Scope, sym.LineDeclared));
            }
            File.WriteAllText(Path.Combine(outputDir, "symbol_table.txt"), sbSym.ToString(), Encoding.UTF8);

            // 4. TAC
            StringBuilder sbTac = new StringBuilder();
            for (int i = 0; i < tac.Count; i++)
            {
                sbTac.AppendLine(String.Format("{0,3}: {1}", (i + 1), tac[i]));
            }
            File.WriteAllText(Path.Combine(outputDir, "tac.txt"), sbTac.ToString(), Encoding.UTF8);

            // 5. Assembly
            File.WriteAllText(Path.Combine(outputDir, "assembly.txt"), string.Join("\r\n", asm), Encoding.UTF8);

            // 6. IL Code
            File.WriteAllText(Path.Combine(outputDir, "il_code.txt"), ilCode, Encoding.UTF8);

            // 7. Errors
            StringBuilder sbErrors = new StringBuilder();
            foreach (string err in lexerErrors) sbErrors.AppendLine("[معجمي] " + err);
            foreach (string err in parserErrors) sbErrors.AppendLine("[نحوي] " + err);
            foreach (string err in semanticErrors) sbErrors.AppendLine("[دلالي] " + err);
            foreach (string warn in semanticAnalyzer.GetWarnings()) sbErrors.AppendLine("[تحذير] " + warn);
            File.WriteAllText(Path.Combine(outputDir, "errors.txt"), sbErrors.ToString(), Encoding.UTF8);

            // 8. Summary
            StringBuilder sbSummary = new StringBuilder();
            sbSummary.AppendLine("tokens_count=" + tokens.Count);
            sbSummary.AppendLine("lexer_errors=" + lexerErrors.Count);
            sbSummary.AppendLine("parser_errors=" + parserErrors.Count);
            sbSummary.AppendLine("semantic_errors=" + semanticErrors.Count);
            sbSummary.AppendLine("warnings=" + semanticAnalyzer.GetWarnings().Count);
            sbSummary.AppendLine("tac_count=" + tac.Count);
            sbSummary.AppendLine("asm_count=" + asm.Count);
            sbSummary.AppendLine("total_errors=" + totalErrors);
            File.WriteAllText(Path.Combine(outputDir, "summary.txt"), sbSummary.ToString(), Encoding.UTF8);

            // نتيجة الإخراج — حالة جاهزية EXE تُرفق بسطر OK (قابلة للتحليل من المحرر والعدّة)
            Console.WriteLine("OK:" + totalErrors + ";exe=" + exeStatus +
                (exeReason != "" ? "(" + exeReason + ")" : ""));
        }
        else
        {
            // ===== الملخص النهائي =====
            Console.WriteLine();
            Console.WriteLine("══════════════════════════════════════════════════");
            Console.WriteLine("  الملخص النهائي");
            Console.WriteLine("══════════════════════════════════════════════════");
            Console.WriteLine("  عدد الرموز (Tokens):           " + tokens.Count);
            Console.WriteLine("  أخطاء معجمية (Lexer):          " + lexerErrors.Count);
            Console.WriteLine("  أخطاء نحوية (Parser):          " + parserErrors.Count);
            Console.WriteLine("  أخطاء دلالية (Semantic):       " + semanticErrors.Count);
            Console.WriteLine("  تحذيرات:                       " + semanticAnalyzer.GetWarnings().Count);
            Console.WriteLine("  تعليمات الكود الوسيط (TAC):    " + tac.Count);
            Console.WriteLine("  تعليمات Assembly:              " + asm.Count);
            Console.WriteLine("  إجمالي الأخطاء:                " + totalErrors);
            Console.WriteLine("══════════════════════════════════════════════════");

            if (totalErrors == 0)
            {
                Console.WriteLine("  [✓] الترجمة تمت بنجاح بدون أخطاء!");
            }
            else
            {
                Console.WriteLine("  [✗] توجد " + totalErrors + " خطأ(أخطاء) تحتاج إلى إصلاح.");
            }

            Console.WriteLine();
        }

        return 0;
    }

    // ============================================================
    // وضع التنفيذ المباشر (--run): مراحل المترجم كاملة ثم تنفيذ الشجرة
    // ============================================================
    static int RunMode(string srcPath)
    {
        // تطبيع مسار الملف المصدر قبل قراءته
        srcPath = Path.GetFullPath(srcPath);
        string code = File.ReadAllText(srcPath, Encoding.UTF8);

        // المرحلة 1: التحليل المعجمي
        Lexer lexer = new Lexer(code);
        List<Token> tokens = lexer.Tokenize();

        // المرحلة 2: التحليل النحوي
        Parser parser = new Parser(tokens);
        Node root = parser.Parse();

        // المرحلة 3: التحليل الدلالي
        SemanticAnalyzer semantic = new SemanticAnalyzer();
        semantic.Analyze(root);

        // أي خطأ في أي مرحلة يوقف التنفيذ
        List<string> errors = new List<string>();
        errors.AddRange(lexer.GetErrors());
        errors.AddRange(parser.GetErrors());
        errors.AddRange(semantic.GetErrors());
        if (errors.Count > 0)
        {
            foreach (string err in errors)
                Console.WriteLine("✗ " + err);
            Console.WriteLine("التنفيذ متوقف: " + errors.Count + " خطأ(أخطاء).");
            return 1;
        }

        // المرحلة 4: التنفيذ عبر المفسّر
        Console.WriteLine(RunMarker);
        Interpreter interpreter = new Interpreter();
        try
        {
            interpreter.Run(root);
            return 0;
        }
        catch (RuntimeException ex)
        {
            Console.WriteLine("[خطأ تشغيلي" + (ex.Line > 0 ? " سطر " + ex.Line : "") + "] " + ex.Message);
            return 1;
        }
        catch (Exception ex)
        {
            Console.WriteLine("[خطأ داخلي] " + ex.Message);
            return 1;
        }
    }

    // ============================================================
    // أدوات توليد الملف التنفيذي EXE (تجميع IL عبر ilasm)
    // ============================================================

    /// <summary>
    /// مسار مخرجات مقيّد: يطبّع المسار ويتأكد أن الناتج يقع داخل مجلد
    /// المخرجات المصرح به حصراً — ويرفض أي محاولة تجاوزه
    /// </summary>
    static string SafeOutputPath(string outputDir, string fileName)
    {
        string fullBase = Path.GetFullPath(outputDir);
        string combined = Path.GetFullPath(Path.Combine(fullBase, fileName));
        if (!combined.StartsWith(fullBase, StringComparison.OrdinalIgnoreCase))
            throw new IOException("مسار مخرجات غير صالح: " + fileName);
        return combined;
    }

    /// <summary>
    /// البحث عن ilasm.exe (يأتي مع .NET Framework المضمّن في ويندوز)
    /// </summary>
    static string FindIlasm()
    {
        string windowsDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        string[] candidates =
        {
            Path.Combine(windowsDir, "Microsoft.NET", "Framework64", "v4.0.30319", "ilasm.exe"),
            Path.Combine(windowsDir, "Microsoft.NET", "Framework", "v4.0.30319", "ilasm.exe")
        };
        foreach (string candidate in candidates)
        {
            if (File.Exists(candidate))
                return candidate;
        }
        return null;
    }

    /// <summary>
    /// فحص دعم تجميع EXE من كود IL المولد: مولد IL الحالي يتعامل مع الأعداد
    /// الصحيحة فقط، والقسمة الحقيقية / الأس / الإجراءات / القوائم / السجلات
    /// غير مدعومة فيه — نعلّم الحالة بدل توليد ملف ناقص بصمت
    /// </summary>
    static bool IsTacSupportedForExe(List<string> tac, out string reason)
    {
        foreach (string line in tac)
        {
            if (line.StartsWith("PROC ") || line.StartsWith("CALL ") || line.StartsWith("PARAM "))
            {
                reason = "unsupported_procedures";
                return false;
            }
            if (line.Contains("["))
            {
                reason = "unsupported_arrays";
                return false;
            }

            // فحص إسناد: الوجهة سجل؟ أو معاملات غير مدعومة؟
            int eq = line.IndexOf(" = ");
            if (eq > 0)
            {
                string dest = line.Substring(0, eq).Trim();
                if (dest.Contains("."))
                {
                    reason = "unsupported_records";
                    return false;
                }
                string[] rhs = line.Substring(eq + 3).Trim().Split(' ');
                foreach (string token in rhs)
                {
                    // القسمة الحقيقية والأس لا تتطابقان مع دلالات int32 في IL
                    if (token == "/" || token == "^")
                    {
                        reason = "unsupported_arithmetic";
                        return false;
                    }
                    // قيمة حقيقية حرفية (مثل 2.5) لا يعبر عنها IL الحالي بشكل صحيح
                    if (token.Length > 1 && token.Contains("."))
                    {
                        double realValue;
                        if (double.TryParse(token, System.Globalization.NumberStyles.Float,
                            System.Globalization.CultureInfo.InvariantCulture, out realValue))
                        {
                            reason = "unsupported_real_literals";
                            return false;
                        }
                    }
                }
            }

            // قيمة نصية تُسند لمتغير (الطباعة المباشرة للنصوص مدعومة فقط)
            if (line.Contains("\"") && !line.StartsWith("WRITE "))
            {
                reason = "unsupported_string_values";
                return false;
            }

            // طباعة قيمة غير نصية تحتوي نقطة: سجل أو عدد حقيقي
            if (line.StartsWith("WRITE "))
            {
                string val = line.Substring(6).Trim();
                if (!val.StartsWith("\"") && val.Contains(".") && !int.TryParse(val, out _))
                {
                    double realValue;
                    reason = double.TryParse(val, System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out realValue)
                        ? "unsupported_real_literals"
                        : "unsupported_records";
                    return false;
                }
            }
        }
        reason = "";
        return true;
    }
}