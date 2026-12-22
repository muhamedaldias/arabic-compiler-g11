using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


class Symbol
{
    public string Name;
    public string Type;          // صحيح، حقيقي، منطقي، حرفي، خيط_رمزي
    public string Value;
    public string Scope;         // "عام" أو اسم الإجراء
    public bool IsConstant;      // هل هو ثابت؟
    public int Offset;           // العنوان/الإزاحة في الذاكرة
    public int LineDeclared;
    public List<int> LineReferences;

    public Symbol(string name, string type, string value, int lineDeclared)
    {
        Name = name;
        Type = type;
        Value = value;
        LineDeclared = lineDeclared;
        LineReferences = new List<int>();
        Scope = "عام";
        IsConstant = false;
        Offset = -1;
    }

    public override string ToString()
    {
        string constStr = IsConstant ? "ثابت" : "متغير";
        return string.Format("{0}\t{1}\t{2}\t{3}\tسطر {4}", Name, Type, constStr, Scope, LineDeclared);
    }
}
