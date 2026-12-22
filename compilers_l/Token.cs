using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


class Token
{
    public string Value;
    public TokenType Type;
    public int Line;
    public int Column;

    public Token(string value, TokenType type, int line, int column)
    {
        Value = value;
        Type = type;
        Line = line;
        Column = column;
    }

    public override string ToString()
    {
        return string.Format("[{0}] \"{1}\" (سطر {2}, عمود {3})", Type, Value, Line, Column);
    }
}
