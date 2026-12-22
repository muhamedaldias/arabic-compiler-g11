using System;
using System.Collections.Generic;

/// <summary>
/// المحلل الدلالي (Semantic Analyzer) للغة البرمجة العربية
/// يتحقق من صحة الأنواع، التعريفات، والاستخدامات
/// </summary>
class SemanticAnalyzer
{
    SymbolTable symbolTable;
    List<string> errors;
    List<string> warnings;

    public SemanticAnalyzer()
    {
        symbolTable = new SymbolTable();
        errors = new List<string>();
        warnings = new List<string>();
    }

    public SymbolTable GetSymbolTable()
    {
        return symbolTable;
    }

    public List<string> GetErrors()
    {
        return errors;
    }

    public List<string> GetWarnings()
    {
        return warnings;
    }

    void Error(int line, string message)
    {
        errors.Add("[خطأ دلالي سطر " + line + "] " + message);
    }

    void Warning(int line, string message)
    {
        warnings.Add("[تحذير سطر " + line + "] " + message);
    }

    /// <summary>
    /// تحديد نوع العقدة التعبيرية
    /// </summary>
    string GetExprType(Node node)
    {
        if (node == null) return "مجهول";

        switch (node.Type)
        {
            case NodeType.Literal:
                string val = node.Label;
                if (val.StartsWith("\"") && val.EndsWith("\""))
                    return "خيط_رمزي";
                if (val.StartsWith("'") && val.EndsWith("'"))
                    return "حرفي";
                if (val == "صح" || val == "خطا")
                    return "منطقي";
                if (val.Contains("."))
                    return "حقيقي";
                // محاولة تحليل كرقم صحيح
                int dummy;
                if (int.TryParse(val, out dummy))
                    return "صحيح";
                double ddummy;
                if (double.TryParse(val, out ddummy))
                    return "حقيقي";
                return "مجهول";

            case NodeType.IdentifierRef:
                Symbol sym = symbolTable.Lookup(node.Label);
                if (sym != null)
                {
                    symbolTable.AddReference(node.Label, node.Line);
                    return sym.Type;
                }
                Error(node.Line, "المتغير '" + node.Label + "' غير معرّف!");
                return "مجهول";

            case NodeType.ArrayAccess:
                Symbol arrSym = symbolTable.Lookup(node.Label);
                if (arrSym != null)
                {
                    symbolTable.AddReference(node.Label, node.Line);
                    // التحقق من أن الفهرس صحيح
                    if (node.Children.Count > 0)
                    {
                        string indexType = GetExprType(node.Children[0]);
                        if (indexType != "صحيح" && indexType != "مجهول")
                        {
                            Error(node.Line, "فهرس القائمة يجب أن يكون من نوع 'صحيح' وليس '" + indexType + "'");
                        }
                    }
                    // نوع العنصر: للمصفوفات ذات الأنواع الأولية نعيد نوعها،
                    // وللأنواع المخصصة نمذهل حتى لا تُطلق إنذارات كاذبة
                    return SymbolTable.DataTypes.Contains(arrSym.Type) ? arrSym.Type : "مجهول";
                }
                Error(node.Line, "القائمة '" + node.Label + "' غير معرّفة!");
                return "مجهول";

            case NodeType.BinaryOp:
                string leftType = GetExprType(node.Children[0]);
                string rightType = GetExprType(node.Children[1]);
                string op = node.Label;

                // عمليات المقارنة ترجع منطقي دائماً
                if (op == "==" || op == "!=" || op == "<" || op == ">" ||
                    op == "<=" || op == ">=" || op == "<>" ||
                    op == "=>" || op == "=<" || op == "=!")
                {
                    // التحقق من تطابق الأنواع في المقارنة
                    if (leftType != rightType && leftType != "مجهول" && rightType != "مجهول")
                    {
                        // سماح بمقارنة صحيح مع حقيقي
                        if (!((leftType == "صحيح" && rightType == "حقيقي") ||
                              (leftType == "حقيقي" && rightType == "صحيح")))
                        {
                            Error(node.Line, "لا يمكن مقارنة '" + leftType + "' مع '" + rightType + "'");
                        }
                    }
                    return "منطقي";
                }

                // عمليات منطقية (||, &&, و, او)
                if (op == "و" || op == "او" || op == "||" || op == "&&")
                {
                    if (leftType != "منطقي" && leftType != "مجهول")
                        Error(node.Line, "العملية المنطقية '" + op + "' تتطلب قيم منطقية، وُجد '" + leftType + "'");
                    if (rightType != "منطقي" && rightType != "مجهول")
                        Error(node.Line, "العملية المنطقية '" + op + "' تتطلب قيم منطقية، وُجد '" + rightType + "'");
                    return "منطقي";
                }

                // عمليات حسابية
                if (op == "+" || op == "-" || op == "*" || op == "/" ||
                    op == "\\" || op == "%" || op == "^")
                {
                    // السماح بجمع النصوص
                    if (op == "+" && (leftType == "خيط_رمزي" || rightType == "خيط_رمزي"))
                    {
                        return "خيط_رمزي";
                    }

                    // التحقق من الأنواع الرقمية
                    if (leftType != "صحيح" && leftType != "حقيقي" && leftType != "مجهول")
                    {
                        Error(node.Line, "العملية الحسابية '" + op + "' لا تدعم النوع '" + leftType + "'");
                    }
                    if (rightType != "صحيح" && rightType != "حقيقي" && rightType != "مجهول")
                    {
                        Error(node.Line, "العملية الحسابية '" + op + "' لا تدعم النوع '" + rightType + "'");
                    }

                    // إذا أحد الطرفين حقيقي، النتيجة حقيقية
                    if (leftType == "حقيقي" || rightType == "حقيقي")
                        return "حقيقي";

                    // القسمة دائماً ترجع حقيقي
                    if (op == "/")
                        return "حقيقي";

                    return "صحيح";
                }

                return leftType;

            case NodeType.UnaryOp:
                if (node.Label == "ليس" || node.Label == "!")
                {
                    string operandType = GetExprType(node.Children[0]);
                    if (operandType != "منطقي" && operandType != "مجهول")
                        Error(node.Line, "العملية 'ليس/!' تتطلب قيمة منطقية، وُجد '" + operandType + "'");
                    return "منطقي";
                }
                if (node.Label == "سالب")
                {
                    string operandType = GetExprType(node.Children[0]);
                    if (operandType != "صحيح" && operandType != "حقيقي" && operandType != "مجهول")
                        Error(node.Line, "العملية السالب تتطلب قيمة رقمية، وُجد '" + operandType + "'");
                    return operandType;
                }
                return "مجهول";

            case NodeType.ProcedureCall:
                // التحقق من وجود الإجراء
                Symbol procSym = symbolTable.Lookup(node.Label);
                if (procSym == null)
                {
                    Error(node.Line, "الإجراء '" + node.Label + "' غير معرّف!");
                }
                else
                {
                    symbolTable.AddReference(node.Label, node.Line);
                }
                // الإجراءات لا ترجع قيم في هذه اللغة
                return "مجهول";

            default:
                return "مجهول";
        }
    }

    /// <summary>
    /// تحليل جملة واحدة دلالياً
    /// </summary>
    void CheckStatement(Node node)
    {
        if (node == null) return;

        switch (node.Type)
        {
            case NodeType.Assign:
                CheckAssignment(node);
                break;
            case NodeType.If:
                CheckIf(node);
                break;
            case NodeType.While:
                CheckWhile(node);
                break;
            case NodeType.Repeat:
                CheckRepeat(node);
                break;
            case NodeType.Read:
                CheckRead(node);
                break;
            case NodeType.Write:
                CheckWrite(node);
                break;
            case NodeType.ProcedureCall:
                CheckProcedureCall(node);
                break;
            case NodeType.ForLoop:
                CheckForLoop(node);
                break;
            case NodeType.Block:
                // قائمة تعليمات { ... }
                foreach (Node blockStmt in node.Children)
                {
                    CheckStatement(blockStmt);
                }
                break;
        }
    }

    /// <summary>
    /// تحليل جملة الإسناد
    /// </summary>
    void CheckAssignment(Node node)
    {
        string name = node.Label;

        // التحقق من وجود المتغير مع دعم حقول السجل
        string lookupName = name;
        if (name.Contains("."))
        {
            lookupName = name.Substring(0, name.IndexOf('.'));
        }

        Symbol sym = symbolTable.Lookup(lookupName);
        if (sym == null)
        {
            Error(node.Line, "المتغير '" + lookupName + "' غير معرّف!");
            return;
        }

        // التحقق من أن المتغير ليس ثابتاً
        if (sym.IsConstant)
        {
            Error(node.Line, "لا يمكن تعديل الثابت '" + lookupName + "'!");
            return;
        }

        symbolTable.AddReference(lookupName, node.Line);

        // التحقق من تطابق الأنواع
        if (node.Children.Count > 0)
        {
            // إذا كان إسناد لعنصر قائمة
            Node valueNode;
            if (node.Children.Count == 2 && node.Children[0].Type == NodeType.ArrayAccess)
            {
                // التحقق من نوع الفهرس
                GetExprType(node.Children[0]);
                valueNode = node.Children[1];
            }
            else
            {
                valueNode = node.Children[0];
            }

            string exprType = GetExprType(valueNode);
            // فحص التطابق للأنواع الأولية فقط — العناصر المفهرسة وحقول السجلات
            // (أنواع مخصصة) يفحصها المفسّر بدقة وقت التشغيل
            if (SymbolTable.DataTypes.Contains(sym.Type) &&
                exprType != sym.Type && exprType != "مجهول")
            {
                // سماح بإسناد صحيح لحقيقي (ترقية ضمنية)
                if (sym.Type == "حقيقي" && exprType == "صحيح")
                {
                    // ترقية ضمنية مقبولة
                }
                else
                {
                    Error(node.Line, "عدم تطابق الأنواع: لا يمكن إسناد '" + exprType + "' إلى المتغير '" +
                        lookupName + "' من نوع '" + sym.Type + "'");
                }
            }
        }
    }

    /// <summary>
    /// تحليل جملة اذا
    /// </summary>
    void CheckIf(Node node)
    {
        // التحقق من الشرط
        if (node.Children.Count > 0)
        {
            string condType = GetExprType(node.Children[0]);
            if (condType != "منطقي" && condType != "مجهول")
            {
                Warning(node.Line, "شرط 'اذا' يجب أن يكون من نوع 'منطقي'، وُجد '" + condType + "'");
            }
        }

        // تحليل فرع "فان"
        if (node.Children.Count > 1)
        {
            foreach (Node stmt in node.Children[1].Children)
            {
                CheckStatement(stmt);
            }
        }

        // تحليل فرع "والا"
        if (node.Children.Count > 2)
        {
            foreach (Node stmt in node.Children[2].Children)
            {
                CheckStatement(stmt);
            }
        }
    }

    /// <summary>
    /// تحليل جملة طالما
    /// </summary>
    void CheckWhile(Node node)
    {
        // التحقق من الشرط
        if (node.Children.Count > 0)
        {
            string condType = GetExprType(node.Children[0]);
            if (condType != "منطقي" && condType != "مجهول")
            {
                Warning(node.Line, "شرط 'طالما' يجب أن يكون من نوع 'منطقي'، وُجد '" + condType + "'");
            }
        }

        // تحليل جسم الحلقة
        if (node.Children.Count > 1)
        {
            foreach (Node stmt in node.Children[1].Children)
            {
                CheckStatement(stmt);
            }
        }
    }

    /// <summary>
    /// تحليل جملة كرر...حتى
    /// </summary>
    void CheckRepeat(Node node)
    {
        // تحليل جسم الحلقة
        if (node.Children.Count > 0)
        {
            foreach (Node stmt in node.Children[0].Children)
            {
                CheckStatement(stmt);
            }
        }

        // التحقق من الشرط
        if (node.Children.Count > 1)
        {
            string condType = GetExprType(node.Children[1]);
            if (condType != "منطقي" && condType != "مجهول")
            {
                Warning(node.Line, "شرط 'حتى' يجب أن يكون من نوع 'منطقي'، وُجد '" + condType + "'");
            }
        }
    }

    /// <summary>
    /// تحليل حلقة كرر (For Loop)
    /// </summary>
    void CheckForLoop(Node node)
    {
        // التحقق من وجود متغير العداد
        string varName = node.Label;
        Symbol sym = symbolTable.Lookup(varName);
        if (sym == null)
        {
            Error(node.Line, "متغير العداد '" + varName + "' غير معرّف!");
        }
        else if (sym.Type != "صحيح" && sym.Type != "مجهول")
        {
            Error(node.Line, "متغير العداد '" + varName + "' يجب أن يكون من نوع 'صحيح'");
        }

        // التحقق من تعبيرات البداية والنهاية
        if (node.Children.Count > 0)
        {
            string startType = GetExprType(node.Children[0]);
            if (startType != "صحيح" && startType != "مجهول")
                Warning(node.Line, "قيمة بداية حلقة 'كرر' يجب أن تكون 'صحيح'");
        }
        if (node.Children.Count > 1)
        {
            string endType = GetExprType(node.Children[1]);
            if (endType != "صحيح" && endType != "مجهول")
                Warning(node.Line, "قيمة نهاية حلقة 'كرر' يجب أن تكون 'صحيح'");
        }

        // تحليل جسم الحلقة
        Node bodyNode = node.Children[node.Children.Count - 1];
        if (bodyNode.Type == NodeType.Body)
        {
            foreach (Node stmt in bodyNode.Children)
            {
                CheckStatement(stmt);
            }
        }
        else
        {
            CheckStatement(bodyNode);
        }
    }

    /// <summary>
    /// تحليل جملة اقرا
    /// </summary>
    void CheckRead(Node node)
    {
        foreach (Node varRef in node.Children)
        {
            Symbol sym = symbolTable.Lookup(varRef.Label);
            if (sym == null)
            {
                Error(varRef.Line, "المتغير '" + varRef.Label + "' في جملة 'اقرا' غير معرّف!");
            }
            else
            {
                if (sym.IsConstant)
                {
                    Error(varRef.Line, "لا يمكن القراءة في الثابت '" + varRef.Label + "'!");
                }
                symbolTable.AddReference(varRef.Label, varRef.Line);
            }
        }
    }

    /// <summary>
    /// تحليل جملة اطبع
    /// </summary>
    void CheckWrite(Node node)
    {
        foreach (Node expr in node.Children)
        {
            GetExprType(expr);
        }
    }

    /// <summary>
    /// تحليل استدعاء إجراء
    /// </summary>
    void CheckProcedureCall(Node node)
    {
        Symbol procSym = symbolTable.Lookup(node.Label);
        if (procSym == null)
        {
            Error(node.Line, "الإجراء '" + node.Label + "' غير معرّف!");
            return;
        }
        symbolTable.AddReference(node.Label, node.Line);

        // تحليل المعاملات
        foreach (Node arg in node.Children)
        {
            GetExprType(arg);
        }
    }

    /// <summary>
    /// تسجيل التعريفات في جدول الرموز (الثوابت والمتغيرات)
    /// </summary>
    void RegisterDeclarations(Node node)
    {
        if (node == null) return;

        switch (node.Type)
        {
            case NodeType.ConstDef:
                string constVal = node.Children.Count > 0 ? node.Children[0].Label : "";
                string constType = InferType(constVal);
                if (!symbolTable.Add(node.Label, constType, constVal, node.Line, true))
                {
                    Error(node.Line, "الثابت '" + node.Label + "' معرّف مسبقاً!");
                }
                break;

            case NodeType.VarDecl:
                string varType = node.Children.Count > 0 ? node.Children[0].Label : "مجهول";
                if (!SymbolTable.DataTypes.Contains(varType) && varType != "مجهول")
                {
                    // قد يكون نوع مخصص (سجل أو قائمة)
                    Symbol typeSym = symbolTable.Lookup(varType);
                    if (typeSym == null)
                    {
                        Warning(node.Line, "النوع '" + varType + "' قد يكون نوعاً مخصصاً غير مسجل");
                    }
                }
                if (!symbolTable.Add(node.Label, varType, "", node.Line, false))
                {
                    Error(node.Line, "المتغير '" + node.Label + "' معرّف مسبقاً!");
                }
                break;

            case NodeType.Procedure:
                // تسجيل الإجراء في النطاق العام
                if (!symbolTable.Add(node.Label, "اجراء", "", node.Line, false))
                {
                    Error(node.Line, "الإجراء '" + node.Label + "' معرّف مسبقاً!");
                }

                // الدخول لنطاق الإجراء
                symbolTable.EnterScope(node.Label);

                // تسجيل المعاملات
                foreach (Node child in node.Children)
                {
                    if (child.Type == NodeType.Parameter)
                    {
                        string paramType = child.Children.Count > 0 ? child.Children[0].Label : "مجهول";
                        symbolTable.Add(child.Label, paramType, "", child.Line, false);
                    }
                    else if (child.Type == NodeType.Block)
                    {
                        // تعريفات محلية
                        foreach (Node localDef in child.Children)
                        {
                            RegisterDeclarationsBlock(localDef);
                        }
                    }
                    else if (child.Type == NodeType.Body)
                    {
                        // تحليل جمل الإجراء
                        foreach (Node stmt in child.Children)
                        {
                            CheckStatement(stmt);
                        }
                    }
                }

                // الخروج من نطاق الإجراء
                symbolTable.ExitScope();
                break;

            case NodeType.Block:
                RegisterDeclarationsBlock(node);
                break;
        }
    }

    /// <summary>
    /// تسجيل تعريفات كتلة (ثوابت أو متغيرات)
    /// </summary>
    void RegisterDeclarationsBlock(Node block)
    {
        if (block == null) return;
        foreach (Node child in block.Children)
        {
            RegisterDeclarations(child);
        }
    }

    /// <summary>
    /// استنتاج نوع قيمة حرفية
    /// </summary>
    string InferType(string value)
    {
        if (value.StartsWith("\"") && value.EndsWith("\""))
            return "خيط_رمزي";
        if (value.StartsWith("'") && value.EndsWith("'"))
            return "حرفي";
        if (value == "صح" || value == "خطا")
            return "منطقي";
        if (value.Contains("."))
        {
            double d;
            if (double.TryParse(value, out d))
                return "حقيقي";
        }
        int n;
        if (int.TryParse(value, out n))
            return "صحيح";
        return "مجهول";
    }

    /// <summary>
    /// تحليل البرنامج كاملاً دلالياً
    /// </summary>
    public void Analyze(Node root)
    {
        if (root == null) return;

        // المرحلة 1: تسجيل جميع التعريفات (الثوابت، المتغيرات، الإجراءات)
        foreach (Node child in root.Children)
        {
            if (child.Type == NodeType.Block || child.Type == NodeType.ConstDef ||
                child.Type == NodeType.VarDecl || child.Type == NodeType.TypeDef ||
                child.Type == NodeType.Procedure)
            {
                RegisterDeclarations(child);
            }
        }

        // المرحلة 2: تحليل جمل الجسم الرئيسي
        foreach (Node child in root.Children)
        {
            if (child.Type == NodeType.Body)
            {
                foreach (Node stmt in child.Children)
                {
                    CheckStatement(stmt);
                }
            }
        }

        // المرحلة 3: التحذيرات (متغيرات غير مستخدمة)
        foreach (Symbol sym in symbolTable.GetAllSymbols())
        {
            if (sym.LineReferences.Count == 0 && sym.Type != "اجراء")
            {
                Warning(sym.LineDeclared, "المتغير '" + sym.Name + "' معرّف ولكنه غير مستخدم");
            }
        }
    }

    /// <summary>
    /// طباعة نتائج التحليل الدلالي
    /// </summary>
    public void PrintResults()
    {
        Console.WriteLine("===== التحليل الدلالي (Semantic Analysis) =====");

        if (errors.Count == 0 && warnings.Count == 0)
        {
            Console.WriteLine("[✓] لا توجد أخطاء دلالية.");
        }
        else
        {
            foreach (string error in errors)
            {
                Console.WriteLine("  ✗ " + error);
            }
            foreach (string warning in warnings)
            {
                Console.WriteLine("  ⚠ " + warning);
            }
        }

        Console.WriteLine("-----------------------------");
        Console.WriteLine("[النتيجة] " + errors.Count + " خطأ(أخطاء) دلالية، " + warnings.Count + " تحذير(تحذيرات)");
        Console.WriteLine();

        symbolTable.PrintConsole();
    }
}