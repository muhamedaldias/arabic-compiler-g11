using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text;
using System.Diagnostics;

/// <summary>
/// مولد كود Assembly x86 وكود IL للغة البرمجة العربية
/// يحول تعليمات الكود الوسيط (TAC) إلى Assembly x86 نصي وكود .NET IL
/// </summary>
class AssemblyGenerator
{
    List<string> asmLines = new List<string>();

    static readonly HashSet<string> arithmeticOps = new HashSet<string>() { "+", "-", "*", "/", "\\", "%", "^" };
    static readonly HashSet<string> comparisonOps = new HashSet<string>() { "<", ">", "<=", ">=", "==", "!=", "<>", "=>", "=<", "=!" };
    static readonly HashSet<string> logicalOps = new HashSet<string>() { "AND", "OR", "NOT" };

    // ========== Assembly x86 ==========

    string Operand(string token)
    {
        // إذا كان رقماً
        int n;
        if (int.TryParse(token, out n))
        {
            return token;
        }
        // إذا كان سلسلة نصية
        if (token.StartsWith("\"") && token.EndsWith("\""))
        {
            return token;
        }
        return "[" + token + "]";
    }

    void GenerateArithmetic(string dest, string left, string op, string right)
    {
        asmLines.Add("    MOV EAX, " + Operand(left));

        switch (op)
        {
            case "+":
                asmLines.Add("    ADD EAX, " + Operand(right));
                break;
            case "-":
                asmLines.Add("    SUB EAX, " + Operand(right));
                break;
            case "*":
                asmLines.Add("    IMUL EAX, " + Operand(right));
                break;
            case "/":
                asmLines.Add("    CDQ");
                asmLines.Add("    MOV EBX, " + Operand(right));
                asmLines.Add("    IDIV EBX");
                break;
            case "\\":  // القسمة الصحيحة
                asmLines.Add("    CDQ");
                asmLines.Add("    MOV EBX, " + Operand(right));
                asmLines.Add("    IDIV EBX");
                break;
            case "%":  // باقي القسمة
                asmLines.Add("    CDQ");
                asmLines.Add("    MOV EBX, " + Operand(right));
                asmLines.Add("    IDIV EBX");
                asmLines.Add("    MOV EAX, EDX");  // باقي القسمة في EDX
                break;
            case "^":  // الرفع للأس (مبسط: حلقة ضرب)
                asmLines.Add("    ; POWER operation");
                asmLines.Add("    MOV ECX, " + Operand(right));
                asmLines.Add("    MOV EBX, EAX");
                asmLines.Add("    MOV EAX, 1");
                string powLoop = "_pow_" + dest;
                string powEnd = "_pow_end_" + dest;
                asmLines.Add(powLoop + ":");
                asmLines.Add("    CMP ECX, 0");
                asmLines.Add("    JLE " + powEnd);
                asmLines.Add("    IMUL EAX, EBX");
                asmLines.Add("    DEC ECX");
                asmLines.Add("    JMP " + powLoop);
                asmLines.Add(powEnd + ":");
                break;
        }

        asmLines.Add("    MOV [" + dest + "], EAX");
    }

    void GenerateComparison(string dest, string left, string op, string right)
    {
        asmLines.Add("    MOV EAX, " + Operand(left));
        asmLines.Add("    CMP EAX, " + Operand(right));

        string setcc = "SETE";
        switch (op)
        {
            case "<": setcc = "SETL"; break;
            case ">": setcc = "SETG"; break;
            case "<=": setcc = "SETLE"; break;
            case ">=": setcc = "SETGE"; break;
            case "==": setcc = "SETE"; break;
            case "!=": case "<>": setcc = "SETNE"; break;
            // الصيغة العربية RTL: => تعني أصغر من أو يساوي، =< تعني اكبر من أو يساوي
            case "=>": setcc = "SETLE"; break;
            case "=<": setcc = "SETGE"; break;
            case "=!": setcc = "SETNE"; break;
        }

        asmLines.Add("    " + setcc + " AL");
        asmLines.Add("    MOVZX EAX, AL");
        asmLines.Add("    MOV [" + dest + "], EAX");
    }

    void GenerateLogical(string dest, string left, string op, string right)
    {
        asmLines.Add("    MOV EAX, " + Operand(left));
        switch (op)
        {
            case "AND":
                asmLines.Add("    AND EAX, " + Operand(right));
                break;
            case "OR":
                asmLines.Add("    OR EAX, " + Operand(right));
                break;
        }
        asmLines.Add("    MOV [" + dest + "], EAX");
    }

    /// <summary>
    /// توليد Assembly x86 من الكود الوسيط (TAC)
    /// </summary>
    public List<string> Generate(List<string> tac)
    {
        asmLines.Clear();
        asmLines.Add("; ================================================");
        asmLines.Add("; كود Assembly x86 - مُولَّد تلقائياً من المترجم العربي");
        asmLines.Add("; ================================================");
        asmLines.Add("section .data");
        asmLines.Add("    ; متغيرات البيانات يتم تعريفها هنا");
        asmLines.Add("");
        asmLines.Add("section .text");
        asmLines.Add("    global _start");
        asmLines.Add("");
        asmLines.Add("_start:");

        for (int idx = 0; idx < tac.Count; idx++)
        {
            string line = tac[idx];

            // تخطي تعريفات الإجراءات المبدئية والنهائية
            if (line.StartsWith("PROC "))
            {
                asmLines.Add("");
                asmLines.Add("; --- إجراء: " + line.Substring(5) + " ---");
                asmLines.Add(line.Substring(5));
                continue;
            }

            if (line.StartsWith("ENDPROC "))
            {
                asmLines.Add("    RET");
                asmLines.Add("; --- نهاية الإجراء ---");
                asmLines.Add("");
                continue;
            }

            // التسميات (Labels)
            if (line.EndsWith(":"))
            {
                asmLines.Add(line);
                continue;
            }

            // القفز غير المشروط
            if (line.StartsWith("GOTO "))
            {
                string label = line.Substring("GOTO ".Length);
                asmLines.Add("    JMP " + label);
                continue;
            }

            // القفز المشروط (IFFALSE)
            if (line.StartsWith("IFFALSE "))
            {
                string rest = line.Substring("IFFALSE ".Length);
                string[] parts = rest.Split(new string[] { " GOTO " }, StringSplitOptions.None);

                asmLines.Add("    MOV EAX, " + Operand(parts[0]));
                asmLines.Add("    CMP EAX, 0");
                asmLines.Add("    JE " + parts[1]);
                continue;
            }

            // القفز المشروط (IFTRUE)
            if (line.StartsWith("IFTRUE "))
            {
                string rest = line.Substring("IFTRUE ".Length);
                string[] parts = rest.Split(new string[] { " GOTO " }, StringSplitOptions.None);

                asmLines.Add("    MOV EAX, " + Operand(parts[0]));
                asmLines.Add("    CMP EAX, 0");
                asmLines.Add("    JNE " + parts[1]);
                continue;
            }

            // الطباعة (WRITE)
            if (line.StartsWith("WRITE "))
            {
                string value = line.Substring("WRITE ".Length);
                asmLines.Add("    ; اطبع " + value);
                asmLines.Add("    PUSH " + Operand(value));
                asmLines.Add("    CALL _print_int");
                asmLines.Add("    ADD ESP, 4");
                continue;
            }

            // القراءة (READ)
            if (line.StartsWith("READ "))
            {
                string varName = line.Substring("READ ".Length);
                asmLines.Add("    ; اقرا " + varName);
                asmLines.Add("    LEA EAX, [" + varName + "]");
                asmLines.Add("    PUSH EAX");
                asmLines.Add("    CALL _read_int");
                asmLines.Add("    ADD ESP, 4");
                continue;
            }

            // معاملات الإجراء (PARAM)
            if (line.StartsWith("PARAM "))
            {
                string param = line.Substring("PARAM ".Length);
                asmLines.Add("    PUSH " + Operand(param));
                continue;
            }

            // استدعاء إجراء (CALL)
            if (line.StartsWith("CALL "))
            {
                string rest = line.Substring("CALL ".Length);
                string[] parts = rest.Split(new string[] { ", " }, StringSplitOptions.None);
                string procName = parts[0];
                asmLines.Add("    CALL " + procName);
                if (parts.Length > 1)
                {
                    int paramCount;
                    if (int.TryParse(parts[1], out paramCount) && paramCount > 0)
                    {
                        asmLines.Add("    ADD ESP, " + (paramCount * 4));
                    }
                }
                continue;
            }

            // العملية الأحادية NOT
            if (line.Contains(" = NOT "))
            {
                string[] sides = line.Split(new string[] { " = NOT " }, StringSplitOptions.None);
                asmLines.Add("    MOV EAX, " + Operand(sides[1]));
                asmLines.Add("    XOR EAX, 1");
                asmLines.Add("    MOV [" + sides[0] + "], EAX");
                continue;
            }

            // العملية الأحادية السالب
            if (line.Contains(" = -") && !line.Contains(" = - "))
            {
                string[] sides = line.Split(new string[] { " = -" }, StringSplitOptions.None);
                if (sides.Length == 2)
                {
                    asmLines.Add("    MOV EAX, " + Operand(sides[1]));
                    asmLines.Add("    NEG EAX");
                    asmLines.Add("    MOV [" + sides[0] + "], EAX");
                    continue;
                }
            }

            // عمليات الإسناد والعمليات الثنائية
            if (line.Contains(" = "))
            {
                string[] sides = line.Split(new string[] { " = " }, 2, StringSplitOptions.None);
                string dest = sides[0].Trim();
                string rhs = sides[1].Trim();

                // تخطي RESULT
                if (rhs == "RESULT") continue;

                string[] rhsParts = rhs.Split(' ');

                if (rhsParts.Length == 3)
                {
                    string leftOp = rhsParts[0];
                    string op = rhsParts[1];
                    string rightOp = rhsParts[2];

                    // تحسين: دمج مع الجملة التالية إذا كانت إسناد مباشر
                    string finalDest = dest;
                    if (idx + 1 < tac.Count)
                    {
                        string[] nextSides = tac[idx + 1].Split(new string[] { " = " }, StringSplitOptions.None);
                        if (nextSides.Length == 2 && nextSides[1].Trim() == dest)
                        {
                            finalDest = nextSides[0].Trim();
                            idx++;
                        }
                    }

                    if (arithmeticOps.Contains(op))
                    {
                        GenerateArithmetic(finalDest, leftOp, op, rightOp);
                    }
                    else if (comparisonOps.Contains(op))
                    {
                        GenerateComparison(finalDest, leftOp, op, rightOp);
                    }
                    else if (logicalOps.Contains(op))
                    {
                        GenerateLogical(finalDest, leftOp, op, rightOp);
                    }
                }
                else if (rhsParts.Length == 1)
                {
                    // إسناد بسيط
                    asmLines.Add("    MOV EAX, " + Operand(rhsParts[0]));
                    asmLines.Add("    MOV [" + dest + "], EAX");
                }
            }
        }

        // نهاية البرنامج
        asmLines.Add("");
        asmLines.Add("    ; إنهاء البرنامج");
        asmLines.Add("    MOV EAX, 1       ; sys_exit");
        asmLines.Add("    XOR EBX, EBX     ; return 0");
        asmLines.Add("    INT 0x80");

        return asmLines;
    }

    public void SaveToFile(List<string> asm, string path)
    {
        File.WriteAllLines(path, asm, Encoding.UTF8);
    }

    // ========== IL Code (.NET) ==========

    bool IsNumber(string token)
    {
        int n;
        return int.TryParse(token, out n);
    }

    bool IsStringLiteral(string token)
    {
        return token.StartsWith("\"") && token.EndsWith("\"");
    }

    bool IsTemp(string name)
    {
        if (!name.StartsWith("t") || name.Length < 2) return false;
        for (int k = 1; k < name.Length; k++)
        {
            if (!char.IsDigit(name[k])) return false;
        }
        return true;
    }

    string LoadOperand(string token)
    {
        if (IsNumber(token))
        {
            return "ldc.i4 " + token;
        }
        if (IsStringLiteral(token))
        {
            return "ldstr " + token;
        }
        return "ldloc " + IlName(token);
    }

    /// <summary>
    /// اقتباس اسم معرف في كود IL — ilasm يرفض الأسماء العربية غير المقتبسة
    /// </summary>
    static string IlName(string name)
    {
        foreach (char c in name)
        {
            if (c > 127)
                return "'" + name + "'";
        }
        return name;
    }

    string ILOperator(string op)
    {
        switch (op)
        {
            case "+": return "add";
            case "-": return "sub";
            case "*": return "mul";
            case "/": return "div";
            case "\\": return "div";
            case "%": return "rem";
            case "<": return "clt";
            case ">": return "cgt";
            case "==": return "ceq";
            case "<=": return "cgt\n    ldc.i4.0\n    ceq";
            case ">=": return "clt\n    ldc.i4.0\n    ceq";
            case "!=": case "<>": case "=!": return "ceq\n    ldc.i4.0\n    ceq";
            // الصيغة العربية RTL
            case "=>": return "cgt\n    ldc.i4.0\n    ceq"; // أصغر من أو يساوي
            case "=<": return "clt\n    ldc.i4.0\n    ceq"; // اكبر من أو يساوي
            case "AND": return "and";
            case "OR": return "or";
            default: return "nop";
        }
    }

    /// <summary>
    /// توليد كود .NET IL من الكود الوسيط
    /// </summary>
    public string GenerateIL(List<string> tac)
    {
        // المرحلة 1: جمع المتغيرات المحلية والمتغيرات المطبوعة
        List<string> locals = new List<string>();
        List<string> writeVars = new List<string>();
        List<string> readVars = new List<string>();

        foreach (string line in tac)
        {
            // تخطي الإجراءات مؤقتاً
            if (line.StartsWith("PROC ") || line.StartsWith("ENDPROC ")) continue;
            if (line.EndsWith(":")) continue;
            if (line.StartsWith("GOTO ")) continue;

            if (line.StartsWith("IFFALSE "))
            {
                string cond = line.Substring("IFFALSE ".Length).Split(new string[] { " GOTO " }, StringSplitOptions.None)[0];
                if (!IsNumber(cond) && !IsStringLiteral(cond) && !locals.Contains(cond)) locals.Add(cond);
                continue;
            }

            if (line.StartsWith("IFTRUE "))
            {
                string cond = line.Substring("IFTRUE ".Length).Split(new string[] { " GOTO " }, StringSplitOptions.None)[0];
                if (!IsNumber(cond) && !IsStringLiteral(cond) && !locals.Contains(cond)) locals.Add(cond);
                continue;
            }

            if (line.StartsWith("WRITE "))
            {
                string val = line.Substring("WRITE ".Length);
                if (!IsNumber(val) && !IsStringLiteral(val) && !locals.Contains(val)) locals.Add(val);
                if (!writeVars.Contains(val)) writeVars.Add(val);
                continue;
            }

            if (line.StartsWith("READ "))
            {
                string varName = line.Substring("READ ".Length);
                if (!locals.Contains(varName)) locals.Add(varName);
                if (!readVars.Contains(varName)) readVars.Add(varName);
                continue;
            }

            if (line.StartsWith("PARAM "))
            {
                string param = line.Substring("PARAM ".Length);
                if (!IsNumber(param) && !IsStringLiteral(param) && !locals.Contains(param)) locals.Add(param);
                continue;
            }

            if (line.StartsWith("CALL ")) continue;

            if (line.Contains(" = NOT "))
            {
                string[] sides = line.Split(new string[] { " = NOT " }, StringSplitOptions.None);
                if (!locals.Contains(sides[0])) locals.Add(sides[0]);
                if (!IsNumber(sides[1]) && !locals.Contains(sides[1])) locals.Add(sides[1]);
                continue;
            }

            if (line.Contains(" = -") && !line.Contains(" = - "))
            {
                string[] sides = line.Split(new string[] { " = -" }, StringSplitOptions.None);
                if (sides.Length == 2)
                {
                    if (!locals.Contains(sides[0])) locals.Add(sides[0]);
                    if (!IsNumber(sides[1]) && !locals.Contains(sides[1])) locals.Add(sides[1]);
                    continue;
                }
            }

            if (line.Contains(" = "))
            {
                string[] sides = line.Split(new string[] { " = " }, 2, StringSplitOptions.None);
                string dest = sides[0].Trim();
                if (dest.Contains("[")) continue; // تخطي الوصول للمصفوفات مؤقتاً
                if (!locals.Contains(dest)) locals.Add(dest);

                string[] rhs = sides[1].Trim().Split(' ');
                foreach (string token in rhs)
                {
                    if (token == "+" || token == "-" || token == "*" || token == "/" ||
                        token == "\\" || token == "%" || token == "^" ||
                        token == "<" || token == ">" || token == "<=" || token == ">=" ||
                        token == "==" || token == "!=" || token == "<>" ||
                        token == "AND" || token == "OR" || token == "RESULT") continue;

                    if (!IsNumber(token) && !IsStringLiteral(token) && !locals.Contains(token))
                    {
                        locals.Add(token);
                    }
                }
            }
        }

        // المرحلة 2: بناء كود IL
        StringBuilder il = new StringBuilder();

        il.AppendLine("// ================================================");
        il.AppendLine("// كود .NET IL - مُولَّد تلقائياً من المترجم العربي");
        il.AppendLine("// ================================================");
        il.AppendLine(".assembly extern mscorlib {}");
        il.AppendLine(".assembly output {}");
        il.AppendLine(".module output.exe");
        il.AppendLine();
        il.AppendLine(".method static void Main() cil managed");
        il.AppendLine("{");
        il.AppendLine("    .entrypoint");
        il.AppendLine("    .maxstack 8");

        // تعريف المتغيرات المحلية
        if (locals.Count > 0)
        {
            il.Append("    .locals init (");
            for (int idx = 0; idx < locals.Count; idx++)
            {
                il.Append("int32 " + IlName(locals[idx]));
                if (idx < locals.Count - 1) il.Append(", ");
            }
            il.AppendLine(")");
        }
        il.AppendLine();

        // توليد التعليمات
        foreach (string line in tac)
        {
            // تخطي الإجراءات
            if (line.StartsWith("PROC ") || line.StartsWith("ENDPROC ")) continue;

            // التسميات
            if (line.EndsWith(":"))
            {
                il.AppendLine("    " + line);
                continue;
            }

            // القفز غير المشروط
            if (line.StartsWith("GOTO "))
            {
                string label = line.Substring("GOTO ".Length);
                il.AppendLine("    br " + label);
                continue;
            }

            // القفز المشروط (IFFALSE)
            if (line.StartsWith("IFFALSE "))
            {
                string rest = line.Substring("IFFALSE ".Length);
                string[] parts = rest.Split(new string[] { " GOTO " }, StringSplitOptions.None);
                il.AppendLine("    " + LoadOperand(parts[0]));
                il.AppendLine("    brfalse " + parts[1]);
                continue;
            }

            // القفز المشروط (IFTRUE)
            if (line.StartsWith("IFTRUE "))
            {
                string rest = line.Substring("IFTRUE ".Length);
                string[] parts = rest.Split(new string[] { " GOTO " }, StringSplitOptions.None);
                il.AppendLine("    " + LoadOperand(parts[0]));
                il.AppendLine("    brtrue " + parts[1]);
                continue;
            }

            // الطباعة الحقيقية (WRITE)
            if (line.StartsWith("WRITE "))
            {
                string val = line.Substring("WRITE ".Length);
                if (IsStringLiteral(val))
                {
                    il.AppendLine("    ldstr " + val);
                    il.AppendLine("    call void [mscorlib]System.Console::WriteLine(string)");
                }
                else
                {
                    il.AppendLine("    " + LoadOperand(val));
                    il.AppendLine("    call void [mscorlib]System.Console::WriteLine(int32)");
                }
                continue;
            }

            // القراءة الحقيقية (READ)
            if (line.StartsWith("READ "))
            {
                string varName = line.Substring("READ ".Length);
                il.AppendLine("    call string [mscorlib]System.Console::ReadLine()");
                il.AppendLine("    call int32 [mscorlib]System.Int32::Parse(string)");
                il.AppendLine("    stloc " + IlName(varName));
                continue;
            }

            // PARAM و CALL (مبسط)
            if (line.StartsWith("PARAM ") || line.StartsWith("CALL ")) continue;

            // العملية الأحادية NOT
            if (line.Contains(" = NOT "))
            {
                string[] sides = line.Split(new string[] { " = NOT " }, StringSplitOptions.None);
                il.AppendLine("    " + LoadOperand(sides[1]));
                il.AppendLine("    ldc.i4.0");
                il.AppendLine("    ceq");
                il.AppendLine("    stloc " + IlName(sides[0]));
                continue;
            }

            // العملية الأحادية السالب
            if (line.Contains(" = -") && !line.Contains(" = - "))
            {
                string[] sides = line.Split(new string[] { " = -" }, StringSplitOptions.None);
                if (sides.Length == 2)
                {
                    il.AppendLine("    " + LoadOperand(sides[1]));
                    il.AppendLine("    neg");
                    il.AppendLine("    stloc " + IlName(sides[0]));
                    continue;
                }
            }

            // عمليات الإسناد
            if (line.Contains(" = "))
            {
                string[] sides = line.Split(new string[] { " = " }, 2, StringSplitOptions.None);
                string dest = sides[0].Trim();
                string rhs = sides[1].Trim();

                if (rhs == "RESULT") continue;
                if (dest.Contains("[")) continue; // تخطي المصفوفات

                string[] rhsParts = rhs.Split(' ');

                if (rhsParts.Length == 3)
                {
                    il.AppendLine("    " + LoadOperand(rhsParts[0]));
                    il.AppendLine("    " + LoadOperand(rhsParts[2]));
                    il.AppendLine("    " + ILOperator(rhsParts[1]));
                    il.AppendLine("    stloc " + IlName(dest));
                }
                else if (rhsParts.Length == 1)
                {
                    il.AppendLine("    " + LoadOperand(rhsParts[0]));
                    il.AppendLine("    stloc " + IlName(dest));
                }
            }
        }

        il.AppendLine();
        il.AppendLine("    ret");
        il.AppendLine("}");

        return il.ToString();
    }

    /// <summary>
    /// حفظ كود IL ومحاولة تجميعه إلى ملف تنفيذي
    /// </summary>
    public void CompileAndRun(string ilCode, string ilPath, string exePath)
    {
        File.WriteAllText(ilPath, ilCode, Encoding.UTF8);
        Console.WriteLine("[معلومة] تم حفظ كود IL في: " + ilPath);

        try
        {
            ProcessStartInfo ilasmInfo = new ProcessStartInfo();
            ilasmInfo.FileName = "ilasm.exe";
            ilasmInfo.Arguments = "\"" + ilPath + "\" /exe /output=\"" + exePath + "\"";
            ilasmInfo.UseShellExecute = false;
            ilasmInfo.RedirectStandardOutput = true;
            ilasmInfo.RedirectStandardError = true;

            Process ilasmProcess = Process.Start(ilasmInfo);
            if (ilasmProcess != null)
            {
                ilasmProcess.WaitForExit();
                string output = ilasmProcess.StandardOutput.ReadToEnd();
                string error = ilasmProcess.StandardError.ReadToEnd();

                if (ilasmProcess.ExitCode == 0)
                {
                    Console.WriteLine("[✓] تم تجميع البرنامج بنجاح!");

                    if (File.Exists(exePath))
                    {
                        Console.WriteLine("[معلومة] تشغيل البرنامج...");
                        Console.WriteLine("--- مخرجات البرنامج ---");

                        ProcessStartInfo runInfo = new ProcessStartInfo();
                        runInfo.FileName = exePath;
                        runInfo.UseShellExecute = false;
                        runInfo.RedirectStandardOutput = true;

                        Process runProcess = Process.Start(runInfo);
                        if (runProcess != null)
                        {
                            Console.WriteLine(runProcess.StandardOutput.ReadToEnd());
                            runProcess.WaitForExit();
                        }

                        Console.WriteLine("--- نهاية المخرجات ---");
                    }
                }
                else
                {
                    Console.WriteLine("[✗] فشل التجميع:");
                    if (!string.IsNullOrEmpty(output)) Console.WriteLine(output);
                    if (!string.IsNullOrEmpty(error)) Console.WriteLine(error);
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("[تحذير] تعذر تشغيل ilasm.exe: " + ex.Message);
            Console.WriteLine("[معلومة] يمكنك تجميع الملف يدوياً باستخدام: ilasm.exe \"" + ilPath + "\"");
        }
    }
}