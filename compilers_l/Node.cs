using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

// أنواع العقد في شجرة البناء المجردة (AST)
enum NodeType
{
    Program,           // البرنامج الرئيسي
    ConstDef,          // تعريف ثابت
    VarDecl,           // تعريف متغير
    TypeDef,           // تعريف نوع
    Procedure,         // إجراء
    Parameter,         // معامل إجراء
    Assign,            // جملة إسناد
    If,                // جملة شرطية (اذا)
    While,             // حلقة طالما
    Repeat,            // حلقة اعد...حتى
    ForLoop,           // حلقة كرر (For Loop)
    Read,              // جملة اقرا
    Write,             // جملة اطبع
    BinaryOp,          // عملية ثنائية (جمع، طرح، ...)
    UnaryOp,           // عملية أحادية (سالب، ليس)
    Literal,           // قيمة حرفية (رقم، نص، ...)
    IdentifierRef,     // مرجع لمعرّف (اسم متغير)
    ArrayAccess,       // وصول لعنصر قائمة
    RecordAccess,      // وصول لحقل سجل
    ProcedureCall,     // استدعاء إجراء
    Block,             // كتلة من الجمل
    ThenBranch,        // فرع "فان"
    ElseBranch,        // فرع "والا"
    Body,              // جسم الحلقة
    Condition,         // شرط
    ExprList,          // قائمة تعبيرات
    Root               // جذر الشجرة
}

class Node
{
    public string Label;
    public NodeType Type;
    public List<Node> Children;
    public int Line;
    public int Column;

    public Node(string label, NodeType type)
    {
        Label = label;
        Type = type;
        Children = new List<Node>();
        Line = 0;
        Column = 0;
    }

    // للتوافق مع الاستخدام القديم
    public Node(string label) : this(label, NodeType.Root)
    {
    }

    // طباعة الشجرة بشكل مرئي
    public string TreeString(string indent = "", bool isLast = true)
    {
        StringBuilder sb = new StringBuilder();
        sb.Append(indent);
        sb.Append(isLast ? "└── " : "├── ");
        sb.AppendLine(Label);

        string childIndent = indent + (isLast ? "    " : "│   ");
        for (int i = 0; i < Children.Count; i++)
        {
            sb.Append(Children[i].TreeString(childIndent, i == Children.Count - 1));
        }

        return sb.ToString();
    }
}