using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

/// <summary>
/// جدول الرموز مع دعم النطاقات (Scopes) للإجراءات
/// </summary>
class SymbolTable
{
    // النطاقات: كل نطاق هو قاموس من الرموز
    List<Dictionary<string, Symbol>> scopes;
    List<string> scopeNames;
    int nextOffset;

    // أنواع البيانات العربية المدعومة
    public static readonly HashSet<string> DataTypes = new HashSet<string>()
    {
        "صحيح", "حقيقي", "منطقي", "حرفي", "خيط_رمزي"
    };

    public SymbolTable()
    {
        scopes = new List<Dictionary<string, Symbol>>();
        scopeNames = new List<string>();
        nextOffset = 0;

        // إنشاء النطاق العام
        EnterScope("عام");
    }

    /// <summary>
    /// الدخول إلى نطاق جديد (مثل إجراء)
    /// </summary>
    public void EnterScope(string name)
    {
        scopes.Add(new Dictionary<string, Symbol>());
        scopeNames.Add(name);
    }

    /// <summary>
    /// الخروج من النطاق الحالي
    /// </summary>
    public void ExitScope()
    {
        if (scopes.Count > 1)
        {
            scopes.RemoveAt(scopes.Count - 1);
            scopeNames.RemoveAt(scopeNames.Count - 1);
        }
    }

    /// <summary>
    /// الحصول على اسم النطاق الحالي
    /// </summary>
    public string CurrentScope
    {
        get { return scopeNames[scopeNames.Count - 1]; }
    }

    /// <summary>
    /// إضافة رمز جديد في النطاق الحالي
    /// </summary>
    public bool Add(string name, string type, string value, int line, bool isConstant = false)
    {
        var currentScope = scopes[scopes.Count - 1];

        if (currentScope.ContainsKey(name))
        {
            return false; // الاسم موجود مسبقاً في هذا النطاق
        }

        Symbol symbol = new Symbol(name, type, value, line);
        symbol.Scope = CurrentScope;
        symbol.IsConstant = isConstant;
        symbol.Offset = nextOffset;
        nextOffset++;

        currentScope[name] = symbol;
        return true;
    }

    /// <summary>
    /// إضافة مرجع لرمز (تتبع أسطر الاستخدام)
    /// </summary>
    public void AddReference(string name, int line)
    {
        Symbol sym = Lookup(name);
        if (sym != null)
        {
            if (!sym.LineReferences.Contains(line))
            {
                sym.LineReferences.Add(line);
            }
        }
    }

    /// <summary>
    /// البحث عن رمز في جميع النطاقات (من الأقرب للأبعد)
    /// </summary>
    public Symbol Lookup(string name)
    {
        // بحث من النطاق الحالي إلى النطاق العام
        for (int i = scopes.Count - 1; i >= 0; i--)
        {
            if (scopes[i].ContainsKey(name))
            {
                return scopes[i][name];
            }
        }
        return null;
    }

    /// <summary>
    /// البحث في النطاق الحالي فقط
    /// </summary>
    public Symbol LookupLocal(string name)
    {
        var currentScope = scopes[scopes.Count - 1];
        if (currentScope.ContainsKey(name))
            return currentScope[name];
        return null;
    }

    /// <summary>
    /// الحصول على جميع الرموز في جميع النطاقات
    /// </summary>
    public List<Symbol> GetAllSymbols()
    {
        List<Symbol> all = new List<Symbol>();
        foreach (var scope in scopes)
        {
            foreach (var entry in scope)
            {
                all.Add(entry.Value);
            }
        }
        return all;
    }

    /// <summary>
    /// طباعة جدول الرموز بشكل منظم
    /// </summary>
    public string Print()
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("╔══════════════════════════════════════════════════════════════════════════╗");
        sb.AppendLine("║                          جدول الرموز (Symbol Table)                    ║");
        sb.AppendLine("╠══════════╦═══════════╦═══════╦════════╦══════╦═══════════╦══════════════╣");
        sb.AppendLine("║ الاسم    ║ النوع     ║ الصنف ║ النطاق ║ سطر  ║ الإزاحة   ║ الاستخدامات ║");
        sb.AppendLine("╠══════════╬═══════════╬═══════╬════════╬══════╬═══════════╬══════════════╣");

        List<Symbol> allSymbols = GetAllSymbols();
        foreach (Symbol s in allSymbols)
        {
            string constStr = s.IsConstant ? "ثابت " : "متغير";
            string used;
            if (s.LineReferences.Count == 0)
            {
                used = "لا يوجد";
            }
            else
            {
                List<string> lines = new List<string>();
                foreach (int l in s.LineReferences)
                {
                    lines.Add(l.ToString());
                }
                used = string.Join("،", lines);
            }

            sb.AppendLine(string.Format("║ {0,-8} ║ {1,-9} ║ {2,-5} ║ {3,-6} ║ {4,-4} ║ {5,-9} ║ {6,-12} ║",
                s.Name, s.Type, constStr, s.Scope, s.LineDeclared, s.Offset, used));
        }

        sb.AppendLine("╚══════════╩═══════════╩═══════╩════════╩══════╩═══════════╩══════════════╝");
        return sb.ToString();
    }

    /// <summary>
    /// طباعة جدول الرموز للـ Console بتنسيق Tab
    /// </summary>
    public void PrintConsole()
    {
        Console.WriteLine("===== جدول الرموز (Symbol Table) =====");
        Console.WriteLine("الاسم\tالنوع\tالصنف\tالنطاق\tسطر التعريف\tالإزاحة\tأسطر الاستخدام\tالحالة");
        Console.WriteLine("----\t----\t-----\t------\t-----------\t------\t--------------\t------");

        List<Symbol> allSymbols = GetAllSymbols();
        foreach (Symbol s in allSymbols)
        {
            string constStr = s.IsConstant ? "ثابت" : "متغير";
            string used;
            string status;

            if (s.LineReferences.Count == 0)
            {
                used = "لا يوجد";
                status = "[تحذير: غير مستخدم]";
            }
            else
            {
                List<string> lines = new List<string>();
                foreach (int l in s.LineReferences)
                {
                    lines.Add("سطر " + l);
                }
                used = string.Join("، ", lines);
                status = "نشط";
            }

            Console.WriteLine(s.Name + "\t" + s.Type + "\t" + constStr + "\t" + s.Scope +
                "\tسطر " + s.LineDeclared + "\t" + s.Offset + "\t" + used + "\t" + status);
        }
    }
}
