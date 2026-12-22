using System;
using System.Collections.Generic;
using System.Globalization;

/// <summary>
/// خطأ وقت تشغيل — يحمل رقم السطر لعرضه للمستخدم
/// </summary>
class RuntimeException : Exception
{
    public int Line { get; private set; }

    public RuntimeException(string message, int line)
        : base(message)
    {
        Line = line;
    }
}

/// <summary>
/// المفسّر (Interpreter): تنفيذ شجرة الإعراب مباشرة بعد نجاح مراحل الفحص كافة.
/// بهذا يصبح تشغيل البرنامج ناتجاً عن المترجم نفسه (تحليل معجمي ← نحوي ← دلالي ← تنفيذ)
/// بدلاً من مسار موازٍ، ويدعم كل ما يدعمه المحلل: الإجراءات (بالقيمة/بالمرجع)،
/// القوائم، السجلات، والحلقات الثلاث بخطواتها الموجبة والسالبة.
/// </summary>
class Interpreter
{
    // ===== حد أمان: يمنع تجميد الواجهة عند حلقة لا نهائية في كود المستخدم =====
    const long MaxSteps = 100000000;

    // ===== قيم وقت التشغيل =====

    /// <summary>قائمة: عناصر متجاورة مع حدود فهرسة صريحة</summary>
    class ArabicList
    {
        public object[] Items;
        public int Lower;      // أول فهرس مسموح
        public string ElemType;
    }

    /// <summary>سجل: حقول مسماة بأنواعها</summary>
    class ArabicRecord
    {
        public Dictionary<string, object> Fields = new Dictionary<string, object>();
        public Dictionary<string, string> FieldTypes = new Dictionary<string, string>();
    }

    /// <summary>نطاق تنفيذ (البرنامج الرئيسي أو استدعاء إجراء)</summary>
    class Frame
    {
        public Dictionary<string, object> Values = new Dictionary<string, object>();
        public Dictionary<string, string> Types = new Dictionary<string, string>();
        public HashSet<string> Constants = new HashSet<string>();
        // التمرير بالمرجع: اسم المعامل => (قاموس المضيف، المفتاح فيه)
        public Dictionary<string, KeyValuePair<Dictionary<string, object>, string>> Aliases
            = new Dictionary<string, KeyValuePair<Dictionary<string, object>, string>>();
    }

    List<Frame> frames = new List<Frame>();
    Dictionary<string, Node> procedures = new Dictionary<string, Node>();
    Dictionary<string, Node> types = new Dictionary<string, Node>();
    long steps;

    Frame Top
    {
        get { return frames[frames.Count - 1]; }
    }

    public Interpreter()
    {
        frames.Add(new Frame()); // النطاق العام
    }

    // ===== نقطة الدخول =====

    /// <summary>تنفيذ البرنامج كاملاً من جذر شجرة الإعراب</summary>
    public void Run(Node root)
    {
        if (root == null)
            throw new RuntimeException("شجرة الإعراب فارغة", 0);

        // 1) جمع الأنواع المعرّفة والإجراءات
        // عقد الأنواع متداخلة داخل كتلة "تعريف_أنواع" وليست أبناء مباشرة للجذر
        foreach (Node child in root.Children)
        {
            if (child.Type == NodeType.TypeDef)
            {
                types[child.Label] = child;
            }
            else if (child.Type == NodeType.Procedure)
            {
                procedures[child.Label] = child;
            }
            else if (child.Type == NodeType.Block)
            {
                foreach (Node def in child.Children)
                {
                    if (def.Type == NodeType.TypeDef)
                        types[def.Label] = def;
                }
            }
        }

        // 2) تسجيل تعريفات النطاق العام (ثوابت ثم متغيرات)
        foreach (Node child in root.Children)
        {
            if (child.Type == NodeType.Block)
                RegisterBlock(child);
        }

        // 3) تنفيذ الجسم الرئيسي
        foreach (Node child in root.Children)
        {
            if (child.Type == NodeType.Body)
            {
                foreach (Node stmt in child.Children)
                    ExecStatement(stmt);
            }
        }
    }

    // ===== التعريفات =====

    void RegisterBlock(Node block)
    {
        foreach (Node def in block.Children)
        {
            if (def.Type == NodeType.ConstDef)
            {
                object value = Eval(def.Children[0]);
                Top.Values[def.Label] = value;
                Top.Types[def.Label] = ValueTypeName(value);
                Top.Constants.Add(def.Label);
            }
            else if (def.Type == NodeType.VarDecl)
            {
                string varType = def.Children.Count > 0 ? def.Children[0].Label : "مجهول";
                Top.Values[def.Label] = DefaultValue(varType);
                Top.Types[def.Label] = varType;
            }
        }
    }

    /// <summary>إنشاء القيمة الابتدائية حسب النوع (مع إنشاء القوائم والسجلات)</summary>
    object DefaultValue(string typeName)
    {
        switch (typeName)
        {
            case "صحيح": return 0;
            case "حقيقي": return 0.0;
            case "منطقي": return false;
            case "خيط_رمزي": return "";
            case "حرفي": return '\0';
        }

        // نوع مركب معرف: قائمة أو سجل أو اسم مستعار
        if (types.ContainsKey(typeName))
            return InstantiateType(types[typeName].Children[0]);

        throw new RuntimeException("النوع '" + typeName + "' غير معرّف", 0);
    }

    object InstantiateType(Node typeDef)
    {
        if (typeDef.Label == "قائمة")
        {
            // الأبناء: [0] الحد الأدنى أو الحجم، [1] الحد الأعلى (اختياري)، [آخر] نوع العنصر
            int first = ToInt(Eval(typeDef.Children[0]));
            bool hasUpper = typeDef.Children.Count > 2;
            int lower, count;
            if (hasUpper)
            {
                int upper = ToInt(Eval(typeDef.Children[1]));
                if (upper < first)
                    throw new RuntimeException("حدود القائمة مقلوبة: الأعلى " + upper + " أصغر من الأدنى " + first, typeDef.Line);
                lower = first;
                count = upper - first + 1;
            }
            else
            {
                // صيغة BNF: قائمة [عدد] من نوع — الفهرسة من 0 إلى العدد-1
                if (first < 0)
                    throw new RuntimeException("حجم القائمة لا يمكن أن يكون سالباً", typeDef.Line);
                lower = 0;
                count = first;
            }

            string elemType = typeDef.Children[typeDef.Children.Count - 1].Label;
            var list = new ArabicList
            {
                Items = new object[count],
                Lower = lower,
                ElemType = elemType
            };
            object elemDefault = DefaultValue(elemType);
            for (int i = 0; i < count; i++)
                list.Items[i] = elemDefault;
            return list;
        }

        if (typeDef.Label == "سجل")
        {
            var record = new ArabicRecord();
            // الأبناء عقد VarDecl بعنوان مركب "الحقل:النوع"
            foreach (Node field in typeDef.Children)
            {
                int sep = field.Label.IndexOf(':');
                string fieldName = sep > 0 ? field.Label.Substring(0, sep) : field.Label;
                string fieldType = sep > 0 ? field.Label.Substring(sep + 1) : "مجهول";
                record.Fields[fieldName] = DefaultValue(fieldType);
                record.FieldTypes[fieldName] = fieldType;
            }
            return record;
        }

        // اسم مستعار لنوع آخر
        return DefaultValue(typeDef.Label);
    }

    // ===== الجمل =====

    void ExecStatement(Node node)
    {
        if (node == null)
            return;

        // حماية من الحلقات اللانهائية
        steps++;
        if (steps > MaxSteps)
            throw new RuntimeException("تجاوز البرنامج الحد الأقصى للخطوات (حماية من حلقة لا نهائية)", node.Line);

        switch (node.Type)
        {
            case NodeType.Assign:
                ExecAssign(node);
                break;

            case NodeType.If:
                ExecIf(node);
                break;

            case NodeType.While:
                ExecWhile(node);
                break;

            case NodeType.Repeat:
                ExecRepeat(node);
                break;

            case NodeType.ForLoop:
                ExecFor(node);
                break;

            case NodeType.Read:
                ExecRead(node);
                break;

            case NodeType.Write:
                ExecWrite(node);
                break;

            case NodeType.Block:
            case NodeType.Body:
                foreach (Node stmt in node.Children)
                    ExecStatement(stmt);
                break;

            case NodeType.ProcedureCall:
                CallProcedure(node.Label, node.Children, node.Line);
                break;
        }
    }

    void ExecAssign(Node node)
    {
        // إسناد لعنصر قائمة: children[0]=ArrayAccess، children[1]=القيمة
        if (node.Children.Count == 2 && node.Children[0].Type == NodeType.ArrayAccess)
        {
            Node access = node.Children[0];
            object listObj = ReadValue(access.Label, node.Line);
            var list = listObj as ArabicList;
            if (list == null)
                throw new RuntimeException("'" + access.Label + "' ليست قائمة", node.Line);

            int index = ToInt(Eval(access.Children[0]));
            if (index < list.Lower || index >= list.Lower + list.Items.Length)
                throw new RuntimeException("فهرس القائمة خارج الحدود: " + index +
                    " (المجال " + list.Lower + " إلى " + (list.Lower + list.Items.Length - 1) + ")", node.Line);

            object value = Eval(node.Children[1]);
            list.Items[index - list.Lower] = Coerce(value, list.ElemType, node.Line);
            return;
        }

        // إسناد لحقل سجل: العنوان "سجل.حقل"
        int dot = node.Label.IndexOf('.');
        if (dot > 0)
        {
            object recObj = ReadValue(node.Label.Substring(0, dot), node.Line);
            var record = recObj as ArabicRecord;
            if (record == null)
                throw new RuntimeException("'" + node.Label.Substring(0, dot) + "' ليس سجلاً", node.Line);

            string field = node.Label.Substring(dot + 1);
            if (!record.Fields.ContainsKey(field))
                throw new RuntimeException("السجل لا يحتوي حقلاً باسم '" + field + "'", node.Line);

            object value = Eval(node.Children[0]);
            record.Fields[field] = Coerce(value, record.FieldTypes[field], node.Line);
            return;
        }

        // إسناد عادي — مع منع تعديل الثوابت
        if (IsConstant(node.Label))
            throw new RuntimeException("لا يمكن تعديل الثابت '" + node.Label + "'", node.Line);

        string declaredType = DeclaredType(node.Label);
        StoreValue(node.Label, Eval(node.Children[0]), declaredType, node.Line);
    }

    void ExecIf(Node node)
    {
        bool condition = ToBool(Eval(node.Children[0]), node.Line);
        if (condition)
        {
            foreach (Node stmt in node.Children[1].Children)
                ExecStatement(stmt);
        }
        else if (node.Children.Count > 2)
        {
            foreach (Node stmt in node.Children[2].Children)
                ExecStatement(stmt);
        }
    }

    void ExecWhile(Node node)
    {
        while (ToBool(Eval(node.Children[0]), node.Line))
        {
            // حماية إضافية: حتى الحلقة ذات الجسم الفارغ تُحسب
            steps++;
            if (steps > MaxSteps)
                throw new RuntimeException("تجاوز البرنامج الحد الأقصى للخطوات (حماية من حلقة لا نهائية)", node.Line);

            foreach (Node stmt in node.Children[1].Children)
                ExecStatement(stmt);
        }
    }

    void ExecRepeat(Node node)
    {
        // جسم الحلقة ينفذ مرة واحدة على الأقل ثم يتكرر حتى يصبح الشرط صح
        do
        {
            steps++;
            if (steps > MaxSteps)
                throw new RuntimeException("تجاوز البرنامج الحد الأقصى للخطوات (حماية من حلقة لا نهائية)", node.Line);

            foreach (Node stmt in node.Children[0].Children)
                ExecStatement(stmt);
        } while (!ToBool(Eval(node.Children[1]), node.Line));
    }

    void ExecFor(Node node)
    {
        // الأبناء: [0] البداية، [1] النهاية، [2] الخطوة (اختياري)، [الأخير] الجسم
        string varName = node.Label;
        if (IsConstant(varName))
            throw new RuntimeException("لا يمكن استخدام الثابت '" + varName + "' عداداً لحلقة", node.Line);

        int start = ToInt(Eval(node.Children[0]));
        int end = ToInt(Eval(node.Children[1]));
        bool hasStep = node.Children.Count > 3; // بداية + نهاية + خطوة + جسم
        int step = hasStep ? ToInt(Eval(node.Children[2])) : 1;
        if (step == 0)
            throw new RuntimeException("خطوة حلقة 'كرر' لا يمكن أن تكون صفراً", node.Line);

        Node body = node.Children[node.Children.Count - 1];
        string declaredType = DeclaredType(varName);

        StoreValue(varName, start, declaredType, node.Line);
        while (true)
        {
            steps++;
            if (steps > MaxSteps)
                throw new RuntimeException("تجاوز البرنامج الحد الأقصى للخطوات (حماية من حلقة لا نهائية)", node.Line);

            int current = ToInt(ReadValue(varName, node.Line));
            if (step > 0 && current > end)
                break;
            if (step < 0 && current < end)
                break;

            foreach (Node stmt in body.Children)
                ExecStatement(stmt);

            int next = ToInt(ReadValue(varName, node.Line)) + step;
            StoreValue(varName, next, declaredType, node.Line);
        }
    }

    void ExecRead(Node node)
    {
        foreach (Node varRef in node.Children)
        {
            string name = varRef.Label;
            string line = Console.ReadLine();
            if (line == null)
                throw new RuntimeException("انتهت المدخلات ولم يصل ما يكفي لـ'اقرا(" + name + ")'", node.Line);

            string declaredType = DeclaredType(name);
            StoreValue(name, ParseInput(line.Trim(), declaredType, node.Line), declaredType, node.Line);
        }
    }

    object ParseInput(string text, string type, int line)
    {
        switch (type)
        {
            case "صحيح":
                int intValue;
                if (!int.TryParse(NormalizeDigits(text), NumberStyles.Integer, CultureInfo.InvariantCulture, out intValue))
                    throw new RuntimeException("قيمة غير صالحة لعدد صحيح: '" + text + "'", line);
                return intValue;
            case "حقيقي":
                double doubleValue;
                if (!double.TryParse(NormalizeDigits(text), NumberStyles.Float, CultureInfo.InvariantCulture, out doubleValue))
                    throw new RuntimeException("قيمة غير صالحة لعدد حقيقي: '" + text + "'", line);
                return doubleValue;
            case "منطقي":
                if (text == "صح" || text == "true") return true;
                if (text == "خطا" || text == "false") return false;
                throw new RuntimeException("قيمة غير صالحة لقيمة منطقية: '" + text + "' (المتوقع صح/خطا)", line);
            case "حرفي":
                if (text.Length == 0)
                    throw new RuntimeException("حرف مفرد فارغ", line);
                return text[0];
            default:
                return text; // خيط_رمزي أو نوع مجهول
        }
    }

    static string NormalizeDigits(string text)
    {
        var sb = new System.Text.StringBuilder(text);
        for (int i = 0; i < sb.Length; i++)
        {
            if (sb[i] >= '\u0660' && sb[i] <= '\u0669')
                sb[i] = (char)('0' + (sb[i] - '\u0660'));
        }
        return sb.ToString();
    }

    void ExecWrite(Node node)
    {
        var parts = new List<string>();
        foreach (Node expr in node.Children)
            parts.Add(FormatValue(Eval(expr)));
        Console.WriteLine(string.Join(" ", parts.ToArray()));
    }

    // ===== الإجراءات =====

    void CallProcedure(string name, List<Node> args, int line)
    {
        Node proc;
        if (!procedures.TryGetValue(name, out proc))
            throw new RuntimeException("الإجراء '" + name + "' غير معرّف", line);

        // جمع المعاملات الشكلية
        var paramNodes = new List<Node>();
        Node localDefs = null;
        Node body = null;
        foreach (Node child in proc.Children)
        {
            if (child.Type == NodeType.Parameter)
                paramNodes.Add(child);
            else if (child.Type == NodeType.Block && child.Label == "تعريفات_محلية")
                localDefs = child;
            else if (child.Type == NodeType.Body)
                body = child;
        }

        if (paramNodes.Count != args.Count)
            throw new RuntimeException("الإجراء '" + name + "' يتوقع " + paramNodes.Count +
                " معلمة ووصل " + args.Count, line);

        // تقييم المعاملات في نطاق المستدعي أولاً
        var evaluated = new List<object>();
        foreach (Node arg in args)
            evaluated.Add(Eval(arg));

        var frame = new Frame();
        for (int i = 0; i < paramNodes.Count; i++)
        {
            Node param = paramNodes[i];
            string paramType = param.Children.Count > 0 ? param.Children[0].Label : "مجهول";
            string mode = param.Children.Count > 1 ? param.Children[1].Label : "بالقيمة";

            if (mode == "بالمرجع")
            {
                Node arg = args[i];
                if (arg.Type != NodeType.IdentifierRef)
                    throw new RuntimeException("التمرير بالمرجع يتطلب متغيراً بسيطاً", line);
                Dictionary<string, object> host;
                string key;
                if (!TryGetCell(arg.Label, out host, out key))
                    throw new RuntimeException("المتغير '" + arg.Label + "' غير معرّف", line);
                frame.Aliases[param.Label] = new KeyValuePair<Dictionary<string, object>, string>(host, key);
                frame.Types[param.Label] = paramType;
            }
            else
            {
                frame.Values[param.Label] = Coerce(evaluated[i], paramType, line);
                frame.Types[param.Label] = paramType;
            }
        }

        frames.Add(frame);
        try
        {
            // التعريفات المحلية للإجراء
            if (localDefs != null)
            {
                foreach (Node defsBlock in localDefs.Children)
                    RegisterBlock(defsBlock);
            }
            // جسم الإجراء
            if (body != null)
            {
                foreach (Node stmt in body.Children)
                    ExecStatement(stmt);
            }
        }
        finally
        {
            frames.RemoveAt(frames.Count - 1);
        }
    }

    // ===== التعابير =====

    object Eval(Node node)
    {
        if (node == null)
            throw new RuntimeException("تعبير فارغ", 0);

        switch (node.Type)
        {
            case NodeType.Literal:
                return ParseLiteral(node.Label);

            case NodeType.IdentifierRef:
                return ReadValue(node.Label, node.Line);

            case NodeType.ArrayAccess:
            {
                object listObj = ReadValue(node.Label, node.Line);
                var list = listObj as ArabicList;
                if (list == null)
                    throw new RuntimeException("'" + node.Label + "' ليست قائمة", node.Line);
                int index = ToInt(Eval(node.Children[0]));
                if (index < list.Lower || index >= list.Lower + list.Items.Length)
                    throw new RuntimeException("فهرس القائمة خارج الحدود: " + index +
                        " (المجال " + list.Lower + " إلى " + (list.Lower + list.Items.Length - 1) + ")", node.Line);
                return list.Items[index - list.Lower];
            }

            case NodeType.RecordAccess:
            {
                int dot = node.Label.IndexOf('.');
                object recObj = ReadValue(node.Label.Substring(0, dot), node.Line);
                var record = recObj as ArabicRecord;
                if (record == null)
                    throw new RuntimeException("'" + node.Label.Substring(0, dot) + "' ليس سجلاً", node.Line);
                string field = node.Label.Substring(dot + 1);
                object value;
                if (!record.Fields.TryGetValue(field, out value))
                    throw new RuntimeException("السجل لا يحتوي حقلاً باسم '" + field + "'", node.Line);
                return value;
            }

            case NodeType.UnaryOp:
            {
                if (node.Label == "سالب")
                    return Negate(Eval(node.Children[0]), node.Line);
                return !ToBool(Eval(node.Children[0]), node.Line); // ! أو ليس
            }

            case NodeType.BinaryOp:
                return EvalBinary(node);

            case NodeType.ProcedureCall:
                throw new RuntimeException("الإجراءات لا ترجع قيماً في هذه اللغة، لذا لا يمكن استدعاء '" +
                    node.Label + "' داخل تعبير", node.Line);

            default:
                throw new RuntimeException("تعبير غير مدعوم: '" + node.Label + "'", node.Line);
        }
    }

    object EvalBinary(Node node)
    {
        string op = node.Label;

        // العمليات المنطقية: تقييم قصير الدائرة
        if (op == "&&" || op == "||")
        {
            bool left = ToBool(Eval(node.Children[0]), node.Line);
            if (op == "&&" && !left)
                return false;
            if (op == "||" && left)
                return true;
            return ToBool(Eval(node.Children[1]), node.Line);
        }

        object leftValue = Eval(node.Children[0]);
        object rightValue = Eval(node.Children[1]);

        // المقارنات
        if (op == "==" || op == "!=" || op == "<" || op == ">" ||
            op == "<=" || op == ">=" || op == "<>" ||
            op == "=>" || op == "=<" || op == "=!")
        {
            bool equal = EqualsValue(leftValue, rightValue);
            switch (op)
            {
                case "==": return equal;
                case "!=": case "<>": case "=!": return !equal;
            }

            // ترتيب رقمي أو نصي
            int cmp;
            if (IsNumeric(leftValue) && IsNumeric(rightValue))
                cmp = ToDouble(leftValue).CompareTo(ToDouble(rightValue));
            else
                cmp = string.CompareOrdinal(FormatValue(leftValue), FormatValue(rightValue));

            // ملاحظة: الصيغة العربية RTL معكوسة بصرياً:
            // => تعني أصغر من أو يساوي، و=< تعني اكبر من أو يساوي (حسب جدول المواصفة)
            switch (op)
            {
                case "<": return cmp < 0;
                case ">": return cmp > 0;
                case "<=": return cmp <= 0;
                case ">=": return cmp >= 0;
                case "=>": return cmp <= 0;
                case "=<": return cmp >= 0;
            }
        }

        // العمليات الحسابية
        if (IsNumeric(leftValue) && IsNumeric(rightValue))
        {
            // القسمة الحقيقية / تعطي حقيقية دائماً حسب المواصفة (مثال: 5 / 2 = 2.5)
            if (op == "/")
                return ToDouble(leftValue) / ToDouble(rightValue);

            // القسمة الصحيحة \ وباقيها %
            if (op == "\\")
                return ToInt(leftValue) / ToInt(rightValue);
            if (op == "%")
                return ToInt(leftValue) % ToInt(rightValue);

            // الرفع لأس
            if (op == "^")
            {
                double baseValue = ToDouble(leftValue);
                double exponent = ToDouble(rightValue);
                double result = Math.Pow(baseValue, exponent);
                if (IsInt(leftValue) && IsInt(rightValue) && exponent >= 0 && result <= int.MaxValue)
                    return (int)result;
                return result;
            }

            // باقي العمليات تحافظ على النوع (صحيح±صحيح = صحيح)
            if (IsInt(leftValue) && IsInt(rightValue))
            {
                long a = Convert.ToInt64(leftValue);
                long b = Convert.ToInt64(rightValue);
                checked
                {
                    switch (op)
                    {
                        case "+": return (int)(a + b);
                        case "-": return (int)(a - b);
                        case "*": return (int)(a * b);
                    }
                }
            }
            double da = ToDouble(leftValue);
            double db = ToDouble(rightValue);
            switch (op)
            {
                case "+": return da + db;
                case "-": return da - db;
                case "*": return da * db;
            }
        }

        // جمع النصوص (يتيحه التحليل الدلالي: طرف واحد خيط_رمزي يكفي)
        if (op == "+" && (leftValue is string || rightValue is string))
            return FormatValue(leftValue) + FormatValue(rightValue);

        throw new RuntimeException("العملية '" + op + "' غير معرفة بين '" +
            ValueTypeName(leftValue) + "' و '" + ValueTypeName(rightValue) + "'", node.Line);
    }

    static object ParseLiteral(string label)
    {
        if (label.Length >= 2 && label.StartsWith("\"") && label.EndsWith("\""))
            return label.Substring(1, label.Length - 2);
        if (label.Length >= 3 && label.StartsWith("'") && label.EndsWith("'"))
            return label[1];
        if (label == "صح")
            return true;
        if (label == "خطا")
            return false;

        int intValue;
        if (int.TryParse(label, NumberStyles.Integer, CultureInfo.InvariantCulture, out intValue))
            return intValue;
        double doubleValue;
        if (double.TryParse(label, NumberStyles.Float, CultureInfo.InvariantCulture, out doubleValue))
            return doubleValue;

        return label;
    }

    // ===== الوصول للقيم =====

    bool TryGetCell(string name, out Dictionary<string, object> host, out string key)
    {
        for (int i = frames.Count - 1; i >= 0; i--)
        {
            Frame frame = frames[i];
            KeyValuePair<Dictionary<string, object>, string> alias;
            if (frame.Aliases.TryGetValue(name, out alias))
            {
                host = alias.Key;
                key = alias.Value;
                return true;
            }
            if (frame.Values.ContainsKey(name))
            {
                host = frame.Values;
                key = name;
                return true;
            }
        }
        host = null;
        key = null;
        return false;
    }

    object ReadValue(string name, int line)
    {
        Dictionary<string, object> host;
        string key;
        if (!TryGetCell(name, out host, out key))
            throw new RuntimeException("المتغير '" + name + "' غير معرّف", line);
        return host[key];
    }

    void StoreValue(string name, object value, string declaredType, int line)
    {
        Dictionary<string, object> host;
        string key;
        if (!TryGetCell(name, out host, out key))
            throw new RuntimeException("المتغير '" + name + "' غير معرّف", line);
        host[key] = Coerce(value, declaredType, line);
    }

    string DeclaredType(string name)
    {
        for (int i = frames.Count - 1; i >= 0; i--)
        {
            string type;
            if (frames[i].Types.TryGetValue(name, out type))
                return type;
        }
        return "مجهول";
    }

    bool IsConstant(string name)
    {
        for (int i = frames.Count - 1; i >= 0; i--)
        {
            if (frames[i].Constants.Contains(name))
                return true;
        }
        return false;
    }

    // ===== تحويلات الأنواع =====

    object Coerce(object value, string declaredType, int line)
    {
        if (value == null)
            throw new RuntimeException("قيمة فارغة", line);

        switch (declaredType)
        {
            case "صحيح":
                if (IsNumeric(value)) return ToInt(value);
                break;
            case "حقيقي":
                if (IsNumeric(value)) return ToDouble(value);
                break;
            case "منطقي":
                if (value is bool) return value;
                break;
            case "خيط_رمزي":
                if (!(value is ArabicList) && !(value is ArabicRecord)) return FormatValue(value);
                break;
            case "حرفي":
                if (value is char) return value;
                if (value is string && ((string)value).Length == 1) return ((string)value)[0];
                break;
            default:
                return value; // نوع مركب أو مجهول
        }

        throw new RuntimeException("لا يمكن إسناد '" + ValueTypeName(value) +
            "' إلى متغير من نوع '" + declaredType + "'", line);
    }

    static bool IsNumeric(object value)
    {
        return value is int || value is double;
    }

    static bool IsInt(object value)
    {
        return value is int;
    }

    static int ToInt(object value)
    {
        if (value is int)
            return (int)value;
        return Convert.ToInt32(value, CultureInfo.InvariantCulture);
    }

    static double ToDouble(object value)
    {
        if (value is double)
            return (double)value;
        return Convert.ToDouble(value, CultureInfo.InvariantCulture);
    }

    bool ToBool(object value, int line)
    {
        if (value is bool)
            return (bool)value;
        throw new RuntimeException("المتوقع قيمة منطقية ووُجد '" + ValueTypeName(value) + "'", line);
    }

    static bool EqualsValue(object a, object b)
    {
        if (IsNumeric(a) && IsNumeric(b))
            return ToDouble(a).Equals(ToDouble(b));
        return Equals(a, b);
    }

    static object Negate(object value, int line)
    {
        if (value is int)
        {
            int intValue = (int)value;
            if (intValue == int.MinValue)
                throw new RuntimeException("تجاوز مدى العدد الصحيح", line);
            return -intValue;
        }
        if (value is double)
            return -((double)value);
        throw new RuntimeException("العملية السالب تتطلب قيمة رقمية", line);
    }

    static string ValueTypeName(object value)
    {
        if (value is int) return "صحيح";
        if (value is double) return "حقيقي";
        if (value is bool) return "منطقي";
        if (value is string) return "خيط_رمزي";
        if (value is char) return "حرفي";
        if (value is ArabicList) return "قائمة";
        if (value is ArabicRecord) return "سجل";
        return "مجهول";
    }

    /// <summary>تنسيق القيمة للطباعة بالعربية (منطقي => صح/خطا، حقيقي كامل بلا أصفار زائدة)</summary>
    static string FormatValue(object value)
    {
        if (value is bool)
            return (bool)value ? "صح" : "خطا";
        if (value is double)
        {
            double d = (double)value;
            if (double.IsNaN(d) || double.IsInfinity(d))
                return d.ToString(CultureInfo.InvariantCulture);
            if (d == Math.Floor(d) && Math.Abs(d) < 1e15)
                return ((long)d).ToString(CultureInfo.InvariantCulture);
            return d.ToString("0.###############", CultureInfo.InvariantCulture);
        }
        if (value is char)
        {
            char c = (char)value;
            return c == '\0' ? "" : c.ToString();
        }
        return value != null ? value.ToString() : "";
    }
}
