using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// المحلل النحوي (Recursive Descent Parser) للغة البرمجة العربية
/// يتوافق مع قواعد BNF المطلوبة ويدعم Error Recovery
/// </summary>
class Parser
{
    List<Token> tokens;
    int pos;
    List<string> errors;

    // أنواع البيانات المدعومة
    static readonly HashSet<string> dataTypes = new HashSet<string>()
    {
        "صحيح", "حقيقي", "منطقي", "حرفي", "خيط_رمزي"
    };

    // عمليات المقارنة (تشمل الصيغة العربية RTL)
    static readonly HashSet<string> comparisonOps = new HashSet<string>()
    {
        "<", ">", "<=", ">=", "==", "!=", "<>",
        "=>", "=<", "=!"  // صيغة عربية RTL
    };

    // معاملات الجمع (+ - || او)
    static bool IsAddOp(string v)
    {
        return v == "+" || v == "-" || v == "||" || v == "او";
    }

    // معاملات الضرب (^ * / \\ % && و)
    static bool IsMulOp(string v)
    {
        return v == "^" || v == "*" || v == "/" || v == "\\" || v == "%" || v == "&&" || v == "و";
    }

    public Parser(List<Token> tokens)
    {
        this.tokens = tokens;
        pos = 0;
        errors = new List<string>();
    }

    public List<string> GetErrors()
    {
        return errors;
    }

    // ========== أدوات مساعدة ==========

    Token Current
    {
        get
        {
            if (pos < tokens.Count)
                return tokens[pos];
            return tokens[tokens.Count - 1]; // EOF
        }
    }

    Token LookAhead(int offset = 1)
    {
        int idx = pos + offset;
        if (idx < tokens.Count)
            return tokens[idx];
        return tokens[tokens.Count - 1]; // EOF
    }

    bool AtEnd
    {
        get { return pos >= tokens.Count || Current.Type == TokenType.EOF; }
    }

    /// <summary>
    /// مطابقة رمز بقيمة محددة - إذا تطابق يتقدم ويرجع true
    /// </summary>
    bool Match(string value)
    {
        if (!AtEnd && Current.Value == value)
        {
            pos++;
            return true;
        }
        return false;
    }

    /// <summary>
    /// مطابقة رمز بنوع محدد
    /// </summary>
    bool MatchType(TokenType type)
    {
        if (!AtEnd && Current.Type == type)
        {
            pos++;
            return true;
        }
        return false;
    }

    /// <summary>
    /// يتوقع رمزاً بقيمة معينة - إذا لم يجده يسجل خطأ
    /// </summary>
    bool Expect(string value)
    {
        if (Match(value))
            return true;

        string msg = "[خطأ نحوي سطر " + Current.Line + ", عمود " + Current.Column + "] متوقع '" + value + "' ولكن وُجد '" + Current.Value + "'";
        errors.Add(msg);
        return false;
    }

    /// <summary>
    /// يتوقع معرّفاً - إذا لم يجده يسجل خطأ
    /// </summary>
    string ExpectIdentifier()
    {
        if (!AtEnd && Current.Type == TokenType.Identifier)
        {
            string name = Current.Value;
            pos++;
            return name;
        }

        string msg = "[خطأ نحوي سطر " + Current.Line + ", عمود " + Current.Column + "] متوقع اسم معرّف ولكن وُجد '" + Current.Value + "'";
        errors.Add(msg);
        return null;
    }

    /// <summary>
    /// Error Recovery: تخطي الرموز حتى الوصول لرمز آمن (الفاصلة المنقوطة أو نهاية الكتلة)
    /// </summary>
    void Synchronize()
    {
        while (!AtEnd)
        {
            // إذا وصلنا لفاصلة منقوطة، نتخطاها ونكمل
            if (Current.Value == "؛")
            {
                pos++;
                return;
            }

            // إذا وصلنا لكلمة محجوزة يمكن أن تبدأ جملة جديدة
            if (Current.Type == TokenType.Keyword)
            {
                string v = Current.Value;
                if (v == "اذا" || v == "طالما" || v == "كرر" || v == "اقرا" || v == "اطبع" ||
                    v == "نهاية" || v == "والا" || v == "متغير" || v == "ثابت" || v == "اجراء")
                {
                    return;
                }
            }

            pos++;
        }
    }

    // ========== التعابير الرياضية حسب BNF الدقيقة ==========
    // <تعبير> := <تعبير_بسيط> [ <معامل_ربط> <تعبير_بسيط> ]
    // <تعبير_بسيط> := [+|-] <حد> ( <معامل_جمع> <حد> )*
    // <حد> := <عامل> ( <معامل_ضرب> <عامل> )*
    // <عامل> := <قيمة> | (<تعبير>) | ! <عامل>

    /// <summary>
    /// التعبير: تعبير_بسيط [معامل_ربط تعبير_بسيط]
    /// معاملات الربط: > < => =< == =! != <= >= <>
    /// </summary>
    Node ParseExpression()
    {
        Node left = ParseSimpleExpression();

        if (!AtEnd && comparisonOps.Contains(Current.Value))
        {
            string op = Current.Value;
            int opLine = Current.Line;
            pos++;
            Node right = ParseSimpleExpression();

            Node node = new Node(op, NodeType.BinaryOp);
            node.Line = opLine;
            node.Children.Add(left);
            node.Children.Add(right);
            left = node;
        }

        return left;
    }

    /// <summary>
    /// التعبير البسيط: [إشارة] حد (معامل_جمع حد)*
    /// معاملات الجمع: + - || او
    /// </summary>
    Node ParseSimpleExpression()
    {
        // إشارة اختيارية
        bool negate = false;
        int signLine = 0;
        if (!AtEnd && (Current.Value == "+" || Current.Value == "-"))
        {
            if (Current.Value == "-")
            {
                negate = true;
                signLine = Current.Line;
            }
            pos++;
        }

        Node left = ParseTerm();

        if (negate)
        {
            Node negNode = new Node("سالب", NodeType.UnaryOp);
            negNode.Line = signLine;
            negNode.Children.Add(left);
            left = negNode;
        }

        while (!AtEnd && IsAddOp(Current.Value))
        {
            string op = Current.Value;
            int opLine = Current.Line;
            pos++;
            Node right = ParseTerm();

            // توحيد المعاملات المنطقية
            if (op == "او") op = "||";

            Node node = new Node(op, NodeType.BinaryOp);
            node.Line = opLine;
            node.Children.Add(left);
            node.Children.Add(right);
            left = node;
        }

        return left;
    }

    /// <summary>
    /// الحد: عامل (معامل_ضرب عامل)*
    /// معاملات الضرب: ^ * / \ % && و
    /// </summary>
    Node ParseTerm()
    {
        Node left = ParseFactor();

        while (!AtEnd && IsMulOp(Current.Value))
        {
            string op = Current.Value;
            int opLine = Current.Line;
            pos++;
            Node right = ParseFactor();

            // توحيد المعاملات المنطقية
            if (op == "و") op = "&&";

            Node node = new Node(op, NodeType.BinaryOp);
            node.Line = opLine;
            node.Children.Add(left);
            node.Children.Add(right);
            left = node;
        }

        return left;
    }

    /// <summary>
    /// العامل حسب BNF:
    /// <عامل> := <قيمة_ثابت> | <متغير_وصول> | (<تعبير>) | ! <عامل>
    /// </summary>
    Node ParseFactor()
    {
        if (AtEnd)
        {
            errors.Add("[خطأ نحوي] نهاية غير متوقعة للملف - متوقع قيمة");
            return new Node("خطأ", NodeType.Literal);
        }

        Token tok = Current;

        // معامل NOT: ! أو ليس
        if (tok.Value == "!" || tok.Value == "ليس")
        {
            int opLine = tok.Line;
            pos++;
            Node operand = ParseFactor();
            Node notNode = new Node("!", NodeType.UnaryOp);
            notNode.Line = opLine;
            notNode.Children.Add(operand);
            return notNode;
        }

        // الأقواس
        if (Match("("))
        {
            Node expr = ParseExpression();
            Expect(")");
            return expr;
        }

        // الأعداد الصحيحة
        if (tok.Type == TokenType.IntegerLiteral)
        {
            pos++;
            Node node = new Node(tok.Value, NodeType.Literal);
            node.Line = tok.Line;
            node.Column = tok.Column;
            return node;
        }

        // الأعداد الحقيقية
        if (tok.Type == TokenType.RealLiteral)
        {
            pos++;
            Node node = new Node(tok.Value, NodeType.Literal);
            node.Line = tok.Line;
            node.Column = tok.Column;
            return node;
        }

        // السلاسل النصية
        if (tok.Type == TokenType.StringLiteral)
        {
            pos++;
            Node node = new Node("\"" + tok.Value + "\"", NodeType.Literal);
            node.Line = tok.Line;
            node.Column = tok.Column;
            return node;
        }

        // الأحرف المفردة
        if (tok.Type == TokenType.CharLiteral)
        {
            pos++;
            Node node = new Node("'" + tok.Value + "'", NodeType.Literal);
            node.Line = tok.Line;
            node.Column = tok.Column;
            return node;
        }

        // القيم المنطقية
        if (tok.Type == TokenType.BooleanLiteral)
        {
            pos++;
            Node node = new Node(tok.Value, NodeType.Literal);
            node.Line = tok.Line;
            node.Column = tok.Column;
            return node;
        }

        // المعرّفات (متغيرات أو استدعاء إجراء)
        if (tok.Type == TokenType.Identifier)
        {
            string name = tok.Value;
            int refLine = tok.Line;
            int refCol = tok.Column;
            pos++;

            // وصول لعنصر قائمة: اسم[تعبير]
            if (!AtEnd && Current.Value == "[")
            {
                pos++;
                Node indexExpr = ParseExpression();
                Expect("]");

                Node arrayNode = new Node(name, NodeType.ArrayAccess);
                arrayNode.Line = refLine;
                arrayNode.Column = refCol;
                arrayNode.Children.Add(indexExpr);
                return arrayNode;
            }

            // وصول لحقل سجل: اسم.حقل
            if (!AtEnd && Current.Value == ".")
            {
                pos++;
                string field = ExpectIdentifier();
                Node recordNode = new Node(name + "." + (field ?? "?"), NodeType.RecordAccess);
                recordNode.Line = refLine;
                recordNode.Column = refCol;
                return recordNode;
            }

            // استدعاء إجراء: اسم(...)
            if (!AtEnd && Current.Value == "(")
            {
                pos++;
                Node callNode = new Node(name, NodeType.ProcedureCall);
                callNode.Line = refLine;
                callNode.Column = refCol;

                if (!AtEnd && Current.Value != ")")
                {
                    callNode.Children.Add(ParseExpression());
                    while (!AtEnd && Match("،"))
                    {
                        callNode.Children.Add(ParseExpression());
                    }
                }
                Expect(")");
                return callNode;
            }

            // معرّف بسيط (مرجع لمتغير)
            Node idNode = new Node(name, NodeType.IdentifierRef);
            idNode.Line = refLine;
            idNode.Column = refCol;
            return idNode;
        }

        // خطأ: رمز غير متوقع
        errors.Add("[خطأ نحوي سطر " + tok.Line + ", عمود " + tok.Column + "] رمز غير متوقع '" + tok.Value + "' - متوقع قيمة أو تعبير");
        pos++;
        Node errNode = new Node("خطأ", NodeType.Literal);
        errNode.Line = tok.Line;
        return errNode;
    }

    // ========== الجمل (Statements) ==========

    /// <summary>
    /// جملة الإسناد: متغير = تعبير ؛
    /// </summary>
    Node ParseAssignment(string name, int nameLine, int nameCol)
    {
        Expect("=");
        Node expr = ParseExpression();
        Expect("؛");

        Node node = new Node(name, NodeType.Assign);
        node.Line = nameLine;
        node.Column = nameCol;
        node.Children.Add(expr);
        return node;
    }

    /// <summary>
    /// جملة الإسناد لعنصر قائمة: متغير[فهرس] = تعبير ؛
    /// </summary>
    Node ParseArrayAssignment(string name, int nameLine, int nameCol)
    {
        pos++; // تخطي [
        Node indexExpr = ParseExpression();
        Expect("]");
        Expect("=");
        Node valueExpr = ParseExpression();
        Expect("؛");

        Node node = new Node(name, NodeType.Assign);
        node.Line = nameLine;
        node.Column = nameCol;

        Node arrayAccess = new Node(name, NodeType.ArrayAccess);
        arrayAccess.Children.Add(indexExpr);
        node.Children.Add(arrayAccess);
        node.Children.Add(valueExpr);
        return node;
    }

    /// <summary>
    /// جملة القراءة: اقرا(متغير1، متغير2، ...) ؛
    /// </summary>
    Node ParseReadStatement()
    {
        int stmtLine = Current.Line;
        Expect("اقرا");
        Expect("(");

        Node readNode = new Node("اقرا", NodeType.Read);
        readNode.Line = stmtLine;

        // قراءة قائمة المتغيرات
        string varName = ExpectIdentifier();
        if (varName != null)
        {
            Node varRef = new Node(varName, NodeType.IdentifierRef);
            varRef.Line = stmtLine;
            readNode.Children.Add(varRef);
        }

        while (!AtEnd && Match("،"))
        {
            varName = ExpectIdentifier();
            if (varName != null)
            {
                Node varRef = new Node(varName, NodeType.IdentifierRef);
                varRef.Line = stmtLine;
                readNode.Children.Add(varRef);
            }
        }

        Expect(")");
        Expect("؛");
        return readNode;
    }

    /// <summary>
    /// جملة الطباعة: اطبع(تعبير1، تعبير2، ...) ؛
    /// </summary>
    Node ParseWriteStatement()
    {
        int stmtLine = Current.Line;
        Expect("اطبع");
        Expect("(");

        Node writeNode = new Node("اطبع", NodeType.Write);
        writeNode.Line = stmtLine;

        writeNode.Children.Add(ParseExpression());

        while (!AtEnd && Match("،"))
        {
            writeNode.Children.Add(ParseExpression());
        }

        Expect(")");
        Expect("؛");
        return writeNode;
    }

    /// <summary>
    /// تحليل تعليمة واحدة (قد تكون قائمة تعليمات { })
    /// </summary>
    Node ParseSingleStatement()
    {
        // إذا كانت قائمة تعليمات { ... } أو ابدا ... نهاية
        if (!AtEnd && (Current.Value == "{" || Current.Value == "ابدا"))
            return ParseStatementList();
        return ParseStatement();
    }

    /// <summary>
    /// قائمة تعليمات محاطة بأقواس مجموعة: { تعليمة ؛ ... تعليمة }
    /// </summary>
    Node ParseStatementList()
    {
        int stmtLine = Current.Line;
        // دعم { أو ابدا كبداية للكتلة
        if (!Match("{"))
        {
            if (!Match("ابدا"))
                Expect("{"); // سيسجل خطأ
        }

        Node block = new Node("قائمة_تعليمات", NodeType.Block);
        block.Line = stmtLine;

        while (!AtEnd && Current.Value != "}" && Current.Value != "نهاية")
        {
            int beforePos = pos;
            Node stmt = ParseStatement();
            if (stmt != null)
                block.Children.Add(stmt);
            // ضمان التقدم: يمنع حلقة لا نهائية عندما يتوقف الاسترجاع عند
            // كلمة تعريف (متغير/ثابت/اجراء) داخل قائمة تعليمات بعد خلل سابق
            if (pos == beforePos)
                pos++;
        }

        // دعم } أو نهاية كنهاية للكتلة
        if (!Match("}"))
        {
            if (!Match("نهاية"))
                Expect("}"); // سيسجل خطأ
        }
        return block;
    }

    /// <summary>
    /// جملة اذا حسب BNF:
    /// اذا(شرط) فان تعليمة [والا تعليمة]
    /// اذا(شرط) فان تعليمة ؛ والا اذا(شرط) فان تعليمة ... [والا تعليمة]
    /// </summary>
    Node ParseIfStatement()
    {
        int stmtLine = Current.Line;
        Expect("اذا");

        // الشرط داخل أقواس (اختياري لدعم الصيغتين)
        bool hasParens = Match("(");
        Node condition = ParseExpression();
        if (hasParens) Expect(")");

        Expect("فان");

        // تعليمة واحدة بعد فان (قد تكون { } لقائمة تعليمات)
        Node thenStmt = ParseSingleStatement();

        Node ifNode = new Node("اذا", NodeType.If);
        ifNode.Line = stmtLine;
        ifNode.Children.Add(condition);

        Node thenBranch = new Node("فان", NodeType.ThenBranch);
        thenBranch.Line = stmtLine;
        if (thenStmt != null) thenBranch.Children.Add(thenStmt);
        ifNode.Children.Add(thenBranch);

        // والا (else / else-if)
        // في BNF: اذا والا اذا تكون بـ ؛ والا اذا
        if (Match("؛"))
        {
            if (!AtEnd && Current.Value == "والا")
            {
                pos++; // تخطي والا
                if (!AtEnd && Current.Value == "اذا")
                {
                    // else-if chain: والا اذا(...) فان ...
                    Node elseIfNode = ParseIfStatement();
                    Node elseBranch = new Node("والا", NodeType.ElseBranch);
                    elseBranch.Line = Current.Line;
                    elseBranch.Children.Add(elseIfNode);
                    ifNode.Children.Add(elseBranch);
                }
                else
                {
                    // else: والا تعليمة
                    Node elseStmt = ParseSingleStatement();
                    Node elseBranch = new Node("والا", NodeType.ElseBranch);
                    elseBranch.Line = Current.Line;
                    if (elseStmt != null) elseBranch.Children.Add(elseStmt);
                    ifNode.Children.Add(elseBranch);
                }
            }
        }
        else if (!AtEnd && Current.Value == "والا")
        {
            pos++; // تخطي والا
            if (!AtEnd && Current.Value == "اذا")
            {
                Node elseIfNode = ParseIfStatement();
                Node elseBranch = new Node("والا", NodeType.ElseBranch);
                elseBranch.Line = Current.Line;
                elseBranch.Children.Add(elseIfNode);
                ifNode.Children.Add(elseBranch);
            }
            else
            {
                Node elseStmt = ParseSingleStatement();
                Node elseBranch = new Node("والا", NodeType.ElseBranch);
                elseBranch.Line = Current.Line;
                if (elseStmt != null) elseBranch.Children.Add(elseStmt);
                ifNode.Children.Add(elseBranch);
            }
        }

        return ifNode;
    }

    /// <summary>
    /// جملة طالما حسب BNF:
    /// طالما(شرط) استمر تعليمة
    /// </summary>
    Node ParseWhileStatement()
    {
        int stmtLine = Current.Line;
        Expect("طالما");

        // الشرط داخل أقواس
        bool hasParens = Match("(");
        Node condition = ParseExpression();
        if (hasParens) Expect(")");

        // استمر (أو كرر للتوافق العكسي)
        if (!Match("استمر"))
            Match("كرر"); // توافق عكسي

        Node body = ParseSingleStatement();

        Node whileNode = new Node("طالما", NodeType.While);
        whileNode.Line = stmtLine;
        whileNode.Children.Add(condition);

        Node bodyNode = new Node("جسم", NodeType.Body);
        bodyNode.Line = stmtLine;
        if (body != null) bodyNode.Children.Add(body);
        whileNode.Children.Add(bodyNode);
        return whileNode;
    }

    /// <summary>
    /// جملة اعد...حتى حسب BNF:
    /// اعد تعليمة حتى(شرط)
    /// </summary>
    Node ParseRepeatStatement()
    {
        int stmtLine = Current.Line;
        Expect("اعد");

        Node body = ParseSingleStatement();

        Expect("حتى");

        bool hasParens = Match("(");
        Node condition = ParseExpression();
        if (hasParens) Expect(")");

        Node repeatNode = new Node("اعد_حتى", NodeType.Repeat);
        repeatNode.Line = stmtLine;

        Node bodyNode = new Node("جسم", NodeType.Body);
        bodyNode.Line = stmtLine;
        if (body != null) bodyNode.Children.Add(body);
        repeatNode.Children.Add(bodyNode);
        repeatNode.Children.Add(condition);
        return repeatNode;
    }

    /// <summary>
    /// حلقة كرر (For Loop) حسب BNF:
    /// كرر(متغير = بداية الى نهاية [اضف خطوة]) تعليمة
    /// </summary>
    Node ParseForLoop()
    {
        int stmtLine = Current.Line;
        Expect("كرر");
        Expect("(");

        // متغير = تعبير_بداية الى تعبير_نهاية [اضف تعبير_خطوة]
        string varName = ExpectIdentifier();
        Expect("=");
        Node startExpr = ParseExpression();
        Expect("الى");
        Node endExpr = ParseExpression();

        Node stepExpr = null;
        if (!AtEnd && Current.Value == "اضف")
        {
            pos++;
            stepExpr = ParseExpression();
        }

        Expect(")");

        Node body = ParseSingleStatement();

        Node forNode = new Node(varName ?? "?", NodeType.ForLoop);
        forNode.Line = stmtLine;
        forNode.Children.Add(startExpr);  // [0] بداية
        forNode.Children.Add(endExpr);    // [1] نهاية
        if (stepExpr != null)
            forNode.Children.Add(stepExpr); // [2] خطوة (اختياري)

        Node bodyNode = new Node("جسم", NodeType.Body);
        bodyNode.Line = stmtLine;
        if (body != null) bodyNode.Children.Add(body);
        forNode.Children.Add(bodyNode);   // [2] أو [3] الجسم

        return forNode;
    }

    /// <summary>
    /// تحليل جملة واحدة
    /// </summary>
    Node ParseStatement()
    {
        if (AtEnd)
            return null;

        try
        {
            Token tok = Current;

            // قائمة تعليمات { ... } أو ابدا ... نهاية
            if (tok.Value == "{" || tok.Value == "ابدا")
                return ParseStatementList();

            // جملة اقرا
            if (tok.Value == "اقرا")
                return ParseReadStatement();

            // جملة اطبع
            if (tok.Value == "اطبع")
                return ParseWriteStatement();

            // جملة اذا
            if (tok.Value == "اذا")
                return ParseIfStatement();

            // جملة طالما
            if (tok.Value == "طالما")
                return ParseWhileStatement();

            // جملة كرر (For Loop)
            if (tok.Value == "كرر")
                return ParseForLoop();

            // جملة اعد...حتى (Repeat-Until)
            if (tok.Value == "اعد")
                return ParseRepeatStatement();

            // جملة إسناد أو استدعاء إجراء
            if (tok.Type == TokenType.Identifier)
            {
                string name = tok.Value;
                int nameLine = tok.Line;
                int nameCol = tok.Column;
                pos++;

                // إسناد لعنصر قائمة
                if (!AtEnd && Current.Value == "[")
                    return ParseArrayAssignment(name, nameLine, nameCol);

                // إسناد عادي
                if (!AtEnd && Current.Value == "=")
                    return ParseAssignment(name, nameLine, nameCol);

                // استدعاء إجراء كجملة: اسم(...)؛
                if (!AtEnd && Current.Value == "(")
                {
                    pos++;
                    Node callNode = new Node(name, NodeType.ProcedureCall);
                    callNode.Line = nameLine;
                    callNode.Column = nameCol;

                    if (!AtEnd && Current.Value != ")")
                    {
                        callNode.Children.Add(ParseExpression());
                        while (!AtEnd && Match("،"))
                        {
                            callNode.Children.Add(ParseExpression());
                        }
                    }
                    Expect(")");
                    Expect("؛");
                    return callNode;
                }

                // إسناد لحقل سجل: سجل.حقل = تعبير ؛
                if (!AtEnd && Current.Value == ".")
                {
                    pos++;
                    string field = ExpectIdentifier();
                    Expect("=");
                    Node valueExpr = ParseExpression();
                    Expect("؛");

                    Node assignNode = new Node(name + "." + (field ?? "?"), NodeType.Assign);
                    assignNode.Line = nameLine;
                    assignNode.Children.Add(valueExpr);
                    return assignNode;
                }

                errors.Add("[خطأ نحوي سطر " + nameLine + "] متوقع '=' أو '(' بعد المعرّف '" + name + "'");
                Synchronize();
                return null;
            }

            // فاصلة منقوطة فارغة (تعليمة فراغ)
            if (tok.Value == "؛")
            {
                pos++;
                return null;
            }

            // رمز غير متوقع
            errors.Add("[خطأ نحوي سطر " + tok.Line + ", عمود " + tok.Column + "] جملة غير متوقعة تبدأ بـ '" + tok.Value + "'");
            Synchronize();
            return null;
        }
        catch (Exception)
        {
            Synchronize();
            return null;
        }
    }

    // ========== التعريفات ==========

    /// <summary>
    /// تعريف الثوابت: ثابت اسم = قيمة ؛ ...
    /// </summary>
    Node ParseConstantDefs()
    {
        Node constBlock = new Node("تعريف_ثوابت", NodeType.Block);
        constBlock.Line = Current.Line;

        Expect("ثابت");

        while (!AtEnd && Current.Type == TokenType.Identifier)
        {
            int defLine = Current.Line;
            string name = ExpectIdentifier();
            Expect("=");

            Node valueExpr = ParseExpression();
            Expect("؛");

            Node constNode = new Node(name ?? "?", NodeType.ConstDef);
            constNode.Line = defLine;
            constNode.Children.Add(valueExpr);
            constBlock.Children.Add(constNode);
        }

        return constBlock;
    }

    /// <summary>
    /// تعريف الأنواع: نوع اسم = تعريف_النوع ؛ ...
    /// </summary>
    Node ParseTypeDefs()
    {
        Node typeBlock = new Node("تعريف_أنواع", NodeType.Block);
        typeBlock.Line = Current.Line;

        Expect("نوع");

        while (!AtEnd && Current.Type == TokenType.Identifier)
        {
            int defLine = Current.Line;
            string name = ExpectIdentifier();
            Expect("=");

            Node typeDef;
            if (Current.Value == "قائمة")
            {
                typeDef = ParseArrayTypeDef();
            }
            else if (Current.Value == "سجل")
            {
                typeDef = ParseRecordTypeDef();
            }
            else
            {
                typeDef = new Node(Current.Value, NodeType.TypeDef);
                typeDef.Line = defLine;
                pos++;
            }

            Expect("؛");

            Node typeNode = new Node(name ?? "?", NodeType.TypeDef);
            typeNode.Line = defLine;
            typeNode.Children.Add(typeDef);
            typeBlock.Children.Add(typeNode);
        }

        return typeBlock;
    }

    /// <summary>
    /// تعريف نوع قائمة — صيغتان:
    /// قائمة [عدد] من نوع        (حجم: الفهرسة من 0 إلى العدد-1، حسب BNF)
    /// قائمة [أدنى..أعلى] من نوع (امتداد: مجال فهرسة صريح)
    /// </summary>
    Node ParseArrayTypeDef()
    {
        int defLine = Current.Line;
        Expect("قائمة");
        Expect("[");
        Node lower = ParseExpression();
        Node upper = null;
        if (Match(".."))
        {
            upper = ParseExpression();
        }
        Expect("]");
        Expect("من");

        string elemType = Current.Value;
        pos++;

        Node arrayType = new Node("قائمة", NodeType.TypeDef);
        arrayType.Line = defLine;
        arrayType.Children.Add(lower);
        if (upper != null)
            arrayType.Children.Add(upper);
        arrayType.Children.Add(new Node(elemType, NodeType.Literal));
        return arrayType;
    }

    /// <summary>
    /// تعريف نوع سجل حسب BNF:
    /// سجل { حقل : نوع ؛ ... }
    /// </summary>
    Node ParseRecordTypeDef()
    {
        int defLine = Current.Line;
        Expect("سجل");

        Node recordType = new Node("سجل", NodeType.TypeDef);
        recordType.Line = defLine;

        // دعم { } أو نهاية
        bool useBraces = Match("{");
        string endToken = useBraces ? "}" : "نهاية";

        while (!AtEnd && Current.Value != endToken)
        {
            // حقول متعددة من نفس النوع: حقل1، حقل2 : نوع
            List<string> fieldNames = new List<string>();
            string fn = ExpectIdentifier();
            if (fn != null) fieldNames.Add(fn);

            while (!AtEnd && Match("،"))
            {
                fn = ExpectIdentifier();
                if (fn != null) fieldNames.Add(fn);
            }

            Expect(":");
            string fieldType = Current.Value;
            pos++;

            foreach (string fieldName in fieldNames)
            {
                Node fieldNode = new Node(fieldName + ":" + fieldType, NodeType.VarDecl);
                fieldNode.Line = Current.Line;
                recordType.Children.Add(fieldNode);
            }

            if (!Match("؛"))
                break;
        }

        if (useBraces)
            Expect("}");
        else
            Expect("نهاية");
        return recordType;
    }

    /// <summary>
    /// تعريف المتغيرات: متغير اسم1، اسم2 : نوع ؛ ...
    /// </summary>
    Node ParseVarDefs()
    {
        Node varBlock = new Node("تعريف_متغيرات", NodeType.Block);
        varBlock.Line = Current.Line;

        Expect("متغير");

        while (!AtEnd && Current.Type == TokenType.Identifier)
        {
            int defLine = Current.Line;
            List<string> names = new List<string>();

            // قراءة أسماء المتغيرات (مفصولة بفواصل)
            string firstName = ExpectIdentifier();
            if (firstName != null) names.Add(firstName);

            while (!AtEnd && Match("،"))
            {
                string nextName = ExpectIdentifier();
                if (nextName != null) names.Add(nextName);
            }

            Expect(":");

            // قراءة النوع
            string varType = Current.Value;
            pos++;

            Expect("؛");

            // إنشاء عقدة لكل متغير
            foreach (string name in names)
            {
                Node varNode = new Node(name, NodeType.VarDecl);
                varNode.Line = defLine;
                varNode.Children.Add(new Node(varType, NodeType.Literal)); // نوع المتغير
                varBlock.Children.Add(varNode);
            }
        }

        return varBlock;
    }

    /// <summary>
    /// تعريف إجراء: اجراء اسم(المعاملات) ؛ [التعريفات] ابدا الجمل نهاية ؛
    /// </summary>
    Node ParseProcedure()
    {
        int defLine = Current.Line;
        Expect("اجراء");

        string procName = ExpectIdentifier();

        Node procNode = new Node(procName ?? "?", NodeType.Procedure);
        procNode.Line = defLine;

        // المعاملات (اختياري)
        if (Match("("))
        {
            while (!AtEnd && Current.Value != ")")
            {
                // بالقيمة أو بالمرجع
                string passMode = "بالقيمة"; // الافتراضي
                if (Current.Value == "بالقيمة" || Current.Value == "بالمرجع")
                {
                    passMode = Current.Value;
                    pos++;
                }

                // أسماء المعاملات
                List<string> paramNames = new List<string>();
                string paramName = ExpectIdentifier();
                if (paramName != null) paramNames.Add(paramName);

                while (!AtEnd && Match("،"))
                {
                    paramName = ExpectIdentifier();
                    if (paramName != null) paramNames.Add(paramName);
                }

                Expect(":");
                string paramType = Current.Value;
                pos++;

                foreach (string pn in paramNames)
                {
                    Node paramNode = new Node(pn, NodeType.Parameter);
                    paramNode.Line = defLine;
                    paramNode.Children.Add(new Node(paramType, NodeType.Literal));
                    paramNode.Children.Add(new Node(passMode, NodeType.Literal));
                    procNode.Children.Add(paramNode);
                }

                if (!Match("؛"))
                {
                    if (Current.Value != ")")
                        break;
                }
            }
            Expect(")");
        }

        Expect("؛");

        // تعريفات محلية
        Node localDefs = new Node("تعريفات_محلية", NodeType.Block);
        localDefs.Line = Current.Line;

        if (!AtEnd && Current.Value == "ثابت")
            localDefs.Children.Add(ParseConstantDefs());
        if (!AtEnd && Current.Value == "متغير")
            localDefs.Children.Add(ParseVarDefs());

        if (localDefs.Children.Count > 0)
            procNode.Children.Add(localDefs);

        // جسم الإجراء
        Node procBody = ParseStatementList();
        procBody.Label = "جسم_إجراء";
        // نوع Body ضروري: مراحل الكود الوسيط والدلالي تبحث عنه لتفحص جسم الإجراء
        procBody.Type = NodeType.Body;
        Expect("؛");

        procNode.Children.Add(procBody);
        return procNode;
    }

    // ========== البرنامج الرئيسي ==========

    /// <summary>
    /// تحليل البرنامج الكامل حسب BNF:
    /// برنامج اسم ؛ [تعريفات] { تعليمات } .
    /// </summary>
    public Node Parse()
    {
        Node root = new Node("البرنامج", NodeType.Program);
        root.Line = 1;

        // برنامج اسم ؛
        Expect("برنامج");

        string progName = ExpectIdentifier();
        if (progName != null)
        {
            root.Label = "برنامج: " + progName;
        }

        Expect("؛");

        // قسم التعريفات (اختياري)
        // 1. الثوابت
        if (!AtEnd && Current.Value == "ثابت")
        {
            root.Children.Add(ParseConstantDefs());
        }

        // 2. الأنواع
        if (!AtEnd && Current.Value == "نوع")
        {
            root.Children.Add(ParseTypeDefs());
        }

        // 3. المتغيرات
        if (!AtEnd && Current.Value == "متغير")
        {
            root.Children.Add(ParseVarDefs());
        }

        // 4. الإجراءات
        while (!AtEnd && Current.Value == "اجراء")
        {
            root.Children.Add(ParseProcedure());
        }

        // قائمة التعليمات: { ... }
        Node mainBody = ParseStatementList();
        mainBody.Label = "الجسم_الرئيسي";
        // نوع Body ضروري: مراحل الكود الوسيط والتحليل الدلالي تبحث عنه لمعالجة
        // الجسم الرئيسي — تركه Block كان يسبب TAC فارغاً وتحليلاً دلالياً معطلاً
        mainBody.Type = NodeType.Body;

        root.Children.Add(mainBody);

        // نقطة النهاية (اختيارية)
        Match(".");

        return root;
    }
}