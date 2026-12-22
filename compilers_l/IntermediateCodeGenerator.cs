using System;
using System.Collections.Generic;

/// <summary>
/// مولد الكود الوسيط (Three-Address Code) للغة البرمجة العربية
/// يحول شجرة AST إلى تعليمات ثلاثية العناوين
/// </summary>
class IntermediateCodeGenerator
{
    List<string> instructions;
    int tempCount;
    int labelCount;

    public IntermediateCodeGenerator()
    {
        instructions = new List<string>();
        tempCount = 0;
        labelCount = 0;
    }

    string NewTemp()
    {
        tempCount++;
        return "t" + tempCount;
    }

    string NewLabel()
    {
        labelCount++;
        return "L" + labelCount;
    }

    /// <summary>
    /// توليد كود التعبير - يرجع اسم المتغير المؤقت الذي يحتوي على النتيجة
    /// </summary>
    string GenerateExpr(Node node)
    {
        if (node == null) return "0";

        switch (node.Type)
        {
            case NodeType.Literal:
                return node.Label;

            case NodeType.IdentifierRef:
                return node.Label;

            case NodeType.ArrayAccess:
                string arrayIndex = GenerateExpr(node.Children[0]);
                string arrayTemp = NewTemp();
                instructions.Add(arrayTemp + " = " + node.Label + "[" + arrayIndex + "]");
                return arrayTemp;

            case NodeType.RecordAccess:
                return node.Label; // اسم.حقل

            case NodeType.BinaryOp:
                string left = GenerateExpr(node.Children[0]);
                string right = GenerateExpr(node.Children[1]);
                string binTemp = NewTemp();

                string op = node.Label;
                // تحويل العمليات المنطقية العربية إلى رموز
                if (op == "و") op = "AND";
                else if (op == "او") op = "OR";

                instructions.Add(binTemp + " = " + left + " " + op + " " + right);
                return binTemp;

            case NodeType.UnaryOp:
                string operand = GenerateExpr(node.Children[0]);
                string unaryTemp = NewTemp();
                if (node.Label == "سالب")
                    instructions.Add(unaryTemp + " = -" + operand);
                else if (node.Label == "!" || node.Label == "ليس")
                    instructions.Add(unaryTemp + " = NOT " + operand);
                return unaryTemp;

            case NodeType.ProcedureCall:
                // توليد المعاملات
                for (int p = 0; p < node.Children.Count; p++)
                {
                    string paramResult = GenerateExpr(node.Children[p]);
                    instructions.Add("PARAM " + paramResult);
                }
                string callTemp = NewTemp();
                instructions.Add("CALL " + node.Label + ", " + node.Children.Count);
                instructions.Add(callTemp + " = RESULT");
                return callTemp;

            default:
                // عقدة بأطفال - محاولة معالجتها كتعبير
                if (node.Children.Count == 2)
                {
                    string l = GenerateExpr(node.Children[0]);
                    string r = GenerateExpr(node.Children[1]);
                    string t = NewTemp();
                    instructions.Add(t + " = " + l + " " + node.Label + " " + r);
                    return t;
                }
                if (node.Children.Count == 0)
                    return node.Label;
                return "0";
        }
    }

    /// <summary>
    /// توليد كود الجمل
    /// </summary>
    void GenerateStatement(Node node)
    {
        if (node == null) return;

        switch (node.Type)
        {
            case NodeType.Assign:
                GenerateAssignment(node);
                break;

            case NodeType.If:
                GenerateIf(node);
                break;

            case NodeType.While:
                GenerateWhile(node);
                break;

            case NodeType.Repeat:
                GenerateRepeat(node);
                break;

            case NodeType.Read:
                GenerateRead(node);
                break;

            case NodeType.Write:
                GenerateWrite(node);
                break;

            case NodeType.ProcedureCall:
                GenerateProcedureCall(node);
                break;

            case NodeType.ForLoop:
                GenerateFor(node);
                break;

            case NodeType.Block:
                // قائمة تعليمات { ... }
                foreach (Node blockStmt in node.Children)
                {
                    GenerateStatement(blockStmt);
                }
                break;
        }
    }

    /// <summary>
    /// توليد كود الإسناد
    /// </summary>
    void GenerateAssignment(Node node)
    {
        string name = node.Label;

        if (node.Children.Count == 2 && node.Children[0].Type == NodeType.ArrayAccess)
        {
            // إسناد لعنصر قائمة: arr[i] = expr
            string indexResult = GenerateExpr(node.Children[0].Children[0]);
            string valueResult = GenerateExpr(node.Children[1]);
            instructions.Add(name + "[" + indexResult + "] = " + valueResult);
        }
        else if (node.Children.Count > 0)
        {
            // إسناد عادي: name = expr
            string result = GenerateExpr(node.Children[0]);
            instructions.Add(name + " = " + result);
        }
    }

    /// <summary>
    /// توليد كود اذا/فان/والا
    /// </summary>
    void GenerateIf(Node node)
    {
        // الشرط
        string condResult = GenerateExpr(node.Children[0]);
        string elseLabel = NewLabel();
        string endLabel = NewLabel();

        instructions.Add("IFFALSE " + condResult + " GOTO " + elseLabel);

        // فرع "فان"
        if (node.Children.Count > 1)
        {
            foreach (Node stmt in node.Children[1].Children)
            {
                GenerateStatement(stmt);
            }
        }

        instructions.Add("GOTO " + endLabel);
        instructions.Add(elseLabel + ":");

        // فرع "والا"
        if (node.Children.Count > 2)
        {
            foreach (Node stmt in node.Children[2].Children)
            {
                GenerateStatement(stmt);
            }
        }

        instructions.Add(endLabel + ":");
    }

    /// <summary>
    /// توليد كود طالما/كرر
    /// </summary>
    void GenerateWhile(Node node)
    {
        string startLabel = NewLabel();
        string endLabel = NewLabel();

        instructions.Add(startLabel + ":");

        // الشرط
        string condResult = GenerateExpr(node.Children[0]);
        instructions.Add("IFFALSE " + condResult + " GOTO " + endLabel);

        // جسم الحلقة
        if (node.Children.Count > 1)
        {
            foreach (Node stmt in node.Children[1].Children)
            {
                GenerateStatement(stmt);
            }
        }

        instructions.Add("GOTO " + startLabel);
        instructions.Add(endLabel + ":");
    }

    /// <summary>
    /// توليد كود كرر...حتى
    /// </summary>
    void GenerateRepeat(Node node)
    {
        string startLabel = NewLabel();

        instructions.Add(startLabel + ":");

        // جسم الحلقة (يُنفذ مرة واحدة على الأقل)
        if (node.Children.Count > 0)
        {
            foreach (Node stmt in node.Children[0].Children)
            {
                GenerateStatement(stmt);
            }
        }

        // الشرط (يتوقف عندما يصبح صحيحاً)
        if (node.Children.Count > 1)
        {
            string condResult = GenerateExpr(node.Children[1]);
            instructions.Add("IFFALSE " + condResult + " GOTO " + startLabel);
        }
    }

    /// <summary>
    /// توليد كود حلقة كرر (For Loop)
    /// كرر(متغير = بداية الى نهاية [اضف خطوة]) تعليمة
    /// </summary>
    void GenerateFor(Node node)
    {
        string varName = node.Label;
        string startLabel = NewLabel();
        string endLabel = NewLabel();

        // Children: [0]=start, [1]=end, [2]=step(optional), last=body
        string startVal = GenerateExpr(node.Children[0]);
        instructions.Add(varName + " = " + startVal);

        string endVal = GenerateExpr(node.Children[1]);

        bool hasStep = node.Children.Count == 4; // start, end, step, body
        Node bodyNode = node.Children[node.Children.Count - 1];

        instructions.Add(startLabel + ":");

        // شرط الاستمرار
        string cmpTemp = NewTemp();
        instructions.Add(cmpTemp + " = " + varName + " > " + endVal);
        instructions.Add("IFFALSE " + cmpTemp + " GOTO " + endLabel);

        // معكوس: IFFALSE (var > end) يعني var <= end فيستمر
        // لكن نريد العكس: إذا var > end نخرج
        // فنستخدم IFTRUE
        instructions.RemoveAt(instructions.Count - 1);
        instructions.Add("IFTRUE " + cmpTemp + " GOTO " + endLabel);

        // جسم الحلقة
        foreach (Node stmt in bodyNode.Children)
        {
            GenerateStatement(stmt);
        }

        // زيادة العداد
        string stepVal;
        if (hasStep)
        {
            stepVal = GenerateExpr(node.Children[2]);
        }
        else
        {
            stepVal = "1";
        }
        string addTemp = NewTemp();
        instructions.Add(addTemp + " = " + varName + " + " + stepVal);
        instructions.Add(varName + " = " + addTemp);

        instructions.Add("GOTO " + startLabel);
        instructions.Add(endLabel + ":");
    }

    /// <summary>
    /// توليد كود اقرا
    /// </summary>
    void GenerateRead(Node node)
    {
        foreach (Node varRef in node.Children)
        {
            instructions.Add("READ " + varRef.Label);
        }
    }

    /// <summary>
    /// توليد كود اطبع
    /// </summary>
    void GenerateWrite(Node node)
    {
        foreach (Node expr in node.Children)
        {
            string result = GenerateExpr(expr);
            instructions.Add("WRITE " + result);
        }
    }

    /// <summary>
    /// توليد كود استدعاء إجراء
    /// </summary>
    void GenerateProcedureCall(Node node)
    {
        for (int p = 0; p < node.Children.Count; p++)
        {
            string paramResult = GenerateExpr(node.Children[p]);
            instructions.Add("PARAM " + paramResult);
        }
        instructions.Add("CALL " + node.Label + ", " + node.Children.Count);
    }

    /// <summary>
    /// توليد كود الإجراءات
    /// </summary>
    void GenerateProcedure(Node node)
    {
        instructions.Add("PROC " + node.Label + ":");

        foreach (Node child in node.Children)
        {
            if (child.Type == NodeType.Body)
            {
                foreach (Node stmt in child.Children)
                {
                    GenerateStatement(stmt);
                }
            }
        }

        instructions.Add("ENDPROC " + node.Label);
    }

    /// <summary>
    /// توليد الكود الوسيط من شجرة AST الكاملة
    /// </summary>
    public List<string> Generate(Node root)
    {
        instructions.Clear();
        tempCount = 0;
        labelCount = 0;

        if (root == null) return instructions;

        foreach (Node child in root.Children)
        {
            switch (child.Type)
            {
                case NodeType.Procedure:
                    GenerateProcedure(child);
                    break;

                case NodeType.Body:
                    // الجسم الرئيسي
                    foreach (Node stmt in child.Children)
                    {
                        GenerateStatement(stmt);
                    }
                    break;

                // التعريفات (ثوابت ومتغيرات) لا تولّد كوداً وسيطاً
                case NodeType.Block:
                case NodeType.ConstDef:
                case NodeType.VarDecl:
                case NodeType.TypeDef:
                    break;
            }
        }

        return instructions;
    }
}