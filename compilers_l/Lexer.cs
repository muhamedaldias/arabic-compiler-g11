using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Globalization;

class Lexer
{
    string code;
    int index;
    int line;
    int column;
    List<string> errors;

    // الكلمات المحجوزة العربية
    static readonly Dictionary<string, TokenType> keywords = new Dictionary<string, TokenType>()
    {
        { "برنامج", TokenType.Keyword },
        { "ثابت", TokenType.Keyword },
        { "نوع", TokenType.Keyword },
        { "قائمة", TokenType.Keyword },
        { "سجل", TokenType.Keyword },
        { "من", TokenType.Keyword },
        { "متغير", TokenType.Keyword },
        { "اجراء", TokenType.Keyword },
        { "بالقيمة", TokenType.Keyword },
        { "بالمرجع", TokenType.Keyword },
        { "ابدا", TokenType.Keyword },
        { "نهاية", TokenType.Keyword },
        { "صحيح", TokenType.Keyword },
        { "حقيقي", TokenType.Keyword },
        { "منطقي", TokenType.Keyword },
        { "حرفي", TokenType.Keyword },
        { "خيط_رمزي", TokenType.Keyword },
        { "اقرا", TokenType.Keyword },
        { "اطبع", TokenType.Keyword },
        { "اذا", TokenType.Keyword },
        { "فان", TokenType.Keyword },
        { "والا", TokenType.Keyword },
        { "كرر", TokenType.Keyword },
        { "طالما", TokenType.Keyword },
        { "استمر", TokenType.Keyword },
        { "اعد", TokenType.Keyword },
        { "حتى", TokenType.Keyword },
        { "الى", TokenType.Keyword },
        { "اضف", TokenType.Keyword },
        { "او", TokenType.Keyword },
        { "و", TokenType.Keyword },
        { "ليس", TokenType.Keyword },
    };

    // القيم المنطقية
    static readonly HashSet<string> boolLiterals = new HashSet<string>() { "صح", "خطا" };

    public Lexer(string code)
    {
        // نحفظ الكود كما هو؛ التطبيع يُطبق على الكلمات فقط (ReadWord)
        // حتى لا تُتشوه محتويات السلاسل النصية (الهمزات والتشكيل داخل "...")
        this.code = code;
        index = 0;
        line = 1;
        column = 1;
        errors = new List<string>();
    }

    /// <summary>
    /// تسوية كلمة عربية: حذف التشكيل (الحركات) وتحويل الأرقام العربية-الهندية.
    /// ملاحظة دقيقة: نحافظ على علامات الهمزة المركبة (U+0653-U+0655) حتى يعيد
    /// FormC تركيب أ/إ/آ/ؤ/ئ — حذفها كان يدمر كلمات مثل "قائمة" ويحولها لـ"قايمة".
    /// </summary>
    static string NormalizeWord(string word)
    {
        string decomposed = word.Normalize(NormalizationForm.FormD);
        StringBuilder sb = new StringBuilder();

        foreach (char c in decomposed)
        {
            // التشكيل فقط: فتحة/ضمة/كسرة/سكون/شدّة/تنوين/ألف خنجرية
            bool isTashkeel = (c >= '\u064B' && c <= '\u0652') || c == '\u0670';
            if (isTashkeel)
                continue;

            // تحويل الأرقام العربية-المشرقية (٠-٩) إلى أرقام إنجليزية (0-9)
            if (c >= '\u0660' && c <= '\u0669')
            {
                sb.Append((char)('0' + (c - '\u0660')));
            }
            else
            {
                sb.Append(c);
            }
        }

        return sb.ToString().Normalize(NormalizationForm.FormC);
    }

    public List<string> GetErrors()
    {
        return errors;
    }

    bool AtEnd
    {
        get { return index >= code.Length; }
    }

    char GetChar
    {
        get { return code[index]; }
    }

    char Peek(int offset = 1)
    {
        int pos = index + offset;
        if (pos < code.Length)
            return code[pos];
        return '\0';
    }

    void Advance()
    {
        if (!AtEnd)
        {
            if (GetChar == '\n')
            {
                line++;
                column = 1;
            }
            else
            {
                column++;
            }
            index++;
        }
    }

    void SkipWhitespace()
    {
        while (!AtEnd && char.IsWhiteSpace(GetChar))
        {
            Advance();
        }
    }

    /// <summary>
    /// تخطي التعليقات: // سطر واحد، /* متعدد الأسطر */
    /// </summary>
    bool SkipComment()
    {
        if (!AtEnd && GetChar == '/' && Peek() == '/')
        {
            // تعليق سطر واحد
            while (!AtEnd && GetChar != '\n')
            {
                Advance();
            }
            return true;
        }

        if (!AtEnd && GetChar == '/' && Peek() == '*')
        {
            // تعليق متعدد الأسطر
            int startLine = line;
            Advance(); // /
            Advance(); // *
            while (!AtEnd)
            {
                if (GetChar == '*' && Peek() == '/')
                {
                    Advance(); // *
                    Advance(); // /
                    return true;
                }
                Advance();
            }
            errors.Add("[خطأ معجمي سطر " + startLine + "] تعليق غير مغلق (لم يتم العثور على */)");
            return true;
        }

        return false;
    }

    /// <summary>
    /// هل الحرف عربي؟ (مع استثناء علامات الترقيم العربية)
    /// </summary>
    bool IsArabicLetter(char c)
    {
        // استثناء علامات الترقيم العربية التي يجب أن تكون رموزاً مستقلة
        if (c == '\u061B' || // ؛ الفاصلة المنقوطة العربية
            c == '\u060C' || // ، الفاصلة العربية
            c == '\u061F' || // ؟ علامة الاستفهام العربية
            c == '\u06D4')   // ۔ النقطة العربية
        {
            return false;
        }

        return (c >= '\u0621' && c <= '\u064A') || // Arabic Letters (ء-ي)
               (c >= '\u0671' && c <= '\u06D3') || // Arabic Letters Extended
               (c >= '\uFE70' && c <= '\uFEFF');   // Arabic Presentation Forms-B
    }

    /// <summary>
    /// هل الحرف صالح لبداية معرّف (حرف عربي أو إنجليزي أو _)
    /// </summary>
    bool IsIdentifierStart(char c)
    {
        return IsArabicLetter(c) || char.IsLetter(c) || c == '_';
    }

    /// <summary>
    /// هل الحرف صالح داخل معرّف (حرف أو رقم أو _)
    /// </summary>
    bool IsIdentifierPart(char c)
    {
        return IsIdentifierStart(c) || char.IsDigit(c) || IsArabicDigit(c);
    }

    /// <summary>
    /// هل الحرف رقم عربي-هندي (٠-٩)
    /// </summary>
    bool IsArabicDigit(char c)
    {
        return c >= '\u0660' && c <= '\u0669';
    }

    /// <summary>
    /// تحويل رقم عربي-هندي إلى غربي
    /// </summary>
    char NormalizeDigit(char c)
    {
        if (IsArabicDigit(c))
        {
            return (char)('0' + (c - '\u0660'));
        }
        return c;
    }

    /// <summary>
    /// هل الحرف رقم (غربي أو عربي-هندي)
    /// </summary>
    bool IsDigit(char c)
    {
        return char.IsDigit(c) || IsArabicDigit(c);
    }

    /// <summary>
    /// قراءة كلمة (معرّف أو كلمة محجوزة) — تُخزَّن بصيغة مسوّاة (بدون تشكيل)
    /// </summary>
    string ReadWord()
    {
        StringBuilder word = new StringBuilder();
        while (!AtEnd && IsIdentifierPart(GetChar))
        {
            word.Append(NormalizeDigit(GetChar));
            Advance();
        }
        return NormalizeWord(word.ToString());
    }

    /// <summary>
    /// قراءة رقم (صحيح أو حقيقي) مع دعم الأرقام العربية-الهندية
    /// </summary>
    Token ReadNumber()
    {
        int startCol = column;
        StringBuilder number = new StringBuilder();
        bool isReal = false;

        while (!AtEnd && IsDigit(GetChar))
        {
            number.Append(NormalizeDigit(GetChar));
            Advance();
        }

        // التحقق من وجود نقطة عشرية
        if (!AtEnd && GetChar == '.' && Peek() != '.')
        {
            isReal = true;
            number.Append('.');
            Advance();

            if (!AtEnd && IsDigit(GetChar))
            {
                while (!AtEnd && IsDigit(GetChar))
                {
                    number.Append(NormalizeDigit(GetChar));
                    Advance();
                }
            }
            else
            {
                errors.Add("[خطأ معجمي سطر " + line + ", عمود " + column + "] متوقع أرقام بعد النقطة العشرية");
            }
        }

        TokenType type = isReal ? TokenType.RealLiteral : TokenType.IntegerLiteral;
        return new Token(number.ToString(), type, line, startCol);
    }

    /// <summary>
    /// قراءة سلسلة نصية بين علامتي تنصيص مزدوجتين
    /// </summary>
    Token ReadString()
    {
        int startLine = line;
        int startCol = column;
        StringBuilder str = new StringBuilder();

        Advance(); // تخطي علامة التنصيص الافتتاحية "

        while (!AtEnd && GetChar != '"')
        {
            if (GetChar == '\n')
            {
                errors.Add("[خطأ معجمي سطر " + startLine + "] سلسلة نصية غير مغلقة");
                break;
            }
            // دعم أحرف الهروب
            if (GetChar == '\\' && !AtEnd)
            {
                Advance();
                switch (GetChar)
                {
                    case 'n': str.Append('\n'); break;
                    case 't': str.Append('\t'); break;
                    case '\\': str.Append('\\'); break;
                    case '"': str.Append('"'); break;
                    default: str.Append('\\'); str.Append(GetChar); break;
                }
            }
            else
            {
                str.Append(GetChar);
            }
            Advance();
        }

        if (!AtEnd && GetChar == '"')
        {
            Advance(); // تخطي علامة التنصيص الختامية "
        }
        else
        {
            errors.Add("[خطأ معجمي سطر " + startLine + "] سلسلة نصية غير مغلقة (لم يتم العثور على \")");
        }

        return new Token(str.ToString(), TokenType.StringLiteral, startLine, startCol);
    }

    /// <summary>
    /// قراءة حرف مفرد بين علامتي تنصيص مفردتين (' أو ’ ‘ حسب المواصفة)
    /// </summary>
    Token ReadChar()
    {
        int startLine = line;
        int startCol = column;

        Advance(); // تخطي علامة الافتتاح

        string ch = "";
        if (!AtEnd && GetChar != '\'' && GetChar != '\u2019' && GetChar != '\u2018')
        {
            if (GetChar == '\\')
            {
                Advance();
                switch (GetChar)
                {
                    case 'n': ch = "\n"; break;
                    case 't': ch = "\t"; break;
                    case '\\': ch = "\\"; break;
                    case '\'': ch = "'"; break;
                    default: ch = "\\" + GetChar; break;
                }
            }
            else
            {
                ch = GetChar.ToString();
            }
            Advance();
        }

        if (!AtEnd && (GetChar == '\'' || GetChar == '\u2019' || GetChar == '\u2018'))
        {
            Advance(); // تخطي علامة الختام
        }
        else
        {
            errors.Add("[خطأ معجمي سطر " + startLine + "] حرف مفرد غير مغلق (لم يتم العثور على ')");
        }

        return new Token(ch, TokenType.CharLiteral, startLine, startCol);
    }

    public List<Token> Tokenize()
    {
        List<Token> tokens = new List<Token>();

        while (!AtEnd)
        {
            SkipWhitespace();

            if (AtEnd)
                break;

            // تخطي التعليقات
            if (SkipComment())
                continue;

            if (AtEnd)
                break;

            int tokenLine = line;
            int tokenCol = column;
            char ch = GetChar;

            // الكلمات والمعرّفات
            if (IsIdentifierStart(ch))
            {
                string word = ReadWord();

                if (boolLiterals.Contains(word))
                {
                    tokens.Add(new Token(word, TokenType.BooleanLiteral, tokenLine, tokenCol));
                }
                else if (keywords.ContainsKey(word))
                {
                    tokens.Add(new Token(word, TokenType.Keyword, tokenLine, tokenCol));
                }
                else
                {
                    tokens.Add(new Token(word, TokenType.Identifier, tokenLine, tokenCol));
                }
            }
            // الأرقام
            else if (IsDigit(ch))
            {
                Token numToken = ReadNumber();
                tokens.Add(numToken);
            }
            // السلاسل النصية
            else if (ch == '"')
            {
                Token strToken = ReadString();
                tokens.Add(strToken);
            }
            // الأحرف المفردة (اقتباس مستقيم ' أو منحنيان ’ ‘ حسب المواصفة)
            else if (ch == '\'' || ch == '\u2019' || ch == '\u2018')
            {
                Token chrToken = ReadChar();
                tokens.Add(chrToken);
            }
            // العمليات والرموز
            else
            {
                switch (ch)
                {
                    // عمليات الإسناد والمقارنة
                    case '=':
                        Advance();
                        if (!AtEnd && GetChar == '=')
                        {
                            tokens.Add(new Token("==", TokenType.Operator, tokenLine, tokenCol));
                            Advance();
                        }
                        else if (!AtEnd && GetChar == '>')
                        {
                            // => اصغر من او يساوي (RTL)
                            tokens.Add(new Token("=>", TokenType.Operator, tokenLine, tokenCol));
                            Advance();
                        }
                        else if (!AtEnd && GetChar == '<')
                        {
                            // =< اكبر من او يساوي (RTL)
                            tokens.Add(new Token("=<", TokenType.Operator, tokenLine, tokenCol));
                            Advance();
                        }
                        else if (!AtEnd && GetChar == '!')
                        {
                            // =! لا يساوي (RTL)
                            tokens.Add(new Token("=!", TokenType.Operator, tokenLine, tokenCol));
                            Advance();
                        }
                        else
                        {
                            tokens.Add(new Token("=", TokenType.Operator, tokenLine, tokenCol));
                        }
                        break;

                    case '!':
                        Advance();
                        if (!AtEnd && GetChar == '=')
                        {
                            tokens.Add(new Token("!=", TokenType.Operator, tokenLine, tokenCol));
                            Advance();
                        }
                        else
                        {
                            tokens.Add(new Token("!", TokenType.Operator, tokenLine, tokenCol));
                        }
                        break;

                    case '>':
                        Advance();
                        if (!AtEnd && GetChar == '=')
                        {
                            tokens.Add(new Token(">=", TokenType.Operator, tokenLine, tokenCol));
                            Advance();
                        }
                        else
                        {
                            tokens.Add(new Token(">", TokenType.Operator, tokenLine, tokenCol));
                        }
                        break;

                    case '<':
                        Advance();
                        if (!AtEnd && GetChar == '=')
                        {
                            tokens.Add(new Token("<=", TokenType.Operator, tokenLine, tokenCol));
                            Advance();
                        }
                        else if (!AtEnd && GetChar == '>')
                        {
                            tokens.Add(new Token("<>", TokenType.Operator, tokenLine, tokenCol));
                            Advance();
                        }
                        else
                        {
                            tokens.Add(new Token("<", TokenType.Operator, tokenLine, tokenCol));
                        }
                        break;

                    // العمليات الحسابية
                    case '+':
                        tokens.Add(new Token("+", TokenType.Operator, tokenLine, tokenCol));
                        Advance();
                        break;
                    case '-':
                        tokens.Add(new Token("-", TokenType.Operator, tokenLine, tokenCol));
                        Advance();
                        break;
                    case '*':
                        tokens.Add(new Token("*", TokenType.Operator, tokenLine, tokenCol));
                        Advance();
                        break;
                    case '/':
                        tokens.Add(new Token("/", TokenType.Operator, tokenLine, tokenCol));
                        Advance();
                        break;
                    case '%':
                        tokens.Add(new Token("%", TokenType.Operator, tokenLine, tokenCol));
                        Advance();
                        break;
                    case '\\':
                        tokens.Add(new Token("\\", TokenType.Operator, tokenLine, tokenCol));
                        Advance();
                        break;
                    case '^':
                        tokens.Add(new Token("^", TokenType.Operator, tokenLine, tokenCol));
                        Advance();
                        break;

                    // المعاملات المنطقية الرمزية
                    case '|':
                        Advance();
                        if (!AtEnd && GetChar == '|')
                        {
                            tokens.Add(new Token("||", TokenType.Operator, tokenLine, tokenCol));
                            Advance();
                        }
                        else
                        {
                            tokens.Add(new Token("|", TokenType.Operator, tokenLine, tokenCol));
                        }
                        break;
                    case '&':
                        Advance();
                        if (!AtEnd && GetChar == '&')
                        {
                            tokens.Add(new Token("&&", TokenType.Operator, tokenLine, tokenCol));
                            Advance();
                        }
                        else
                        {
                            tokens.Add(new Token("&", TokenType.Operator, tokenLine, tokenCol));
                        }
                        break;

                    // الفاصلة المنقوطة العربية والإنجليزية
                    case '\u061B': // ؛ عربية
                        tokens.Add(new Token("؛", TokenType.Symbol, tokenLine, tokenCol));
                        Advance();
                        break;
                    case ';': // ; إنجليزية (نقبلها أيضاً للمرونة)
                        tokens.Add(new Token("؛", TokenType.Symbol, tokenLine, tokenCol));
                        Advance();
                        break;

                    // الأقواس والرموز
                    case '(':
                        tokens.Add(new Token("(", TokenType.Symbol, tokenLine, tokenCol));
                        Advance();
                        break;
                    case ')':
                        tokens.Add(new Token(")", TokenType.Symbol, tokenLine, tokenCol));
                        Advance();
                        break;
                    case '[':
                        tokens.Add(new Token("[", TokenType.Symbol, tokenLine, tokenCol));
                        Advance();
                        break;
                    case ']':
                        tokens.Add(new Token("]", TokenType.Symbol, tokenLine, tokenCol));
                        Advance();
                        break;
                    case '{':
                        tokens.Add(new Token("{", TokenType.Symbol, tokenLine, tokenCol));
                        Advance();
                        break;
                    case '}':
                        tokens.Add(new Token("}", TokenType.Symbol, tokenLine, tokenCol));
                        Advance();
                        break;

                    // الفاصلة
                    case ',':
                    case '\u060C': // ، فاصلة عربية
                        tokens.Add(new Token("،", TokenType.Symbol, tokenLine, tokenCol));
                        Advance();
                        break;

                    // النقطة
                    case '.':
                        if (!AtEnd && Peek() == '.')
                        {
                            tokens.Add(new Token("..", TokenType.Symbol, tokenLine, tokenCol));
                            Advance();
                            Advance();
                        }
                        else
                        {
                            tokens.Add(new Token(".", TokenType.Symbol, tokenLine, tokenCol));
                            Advance();
                        }
                        break;

                    // النقطتان
                    case ':':
                        tokens.Add(new Token(":", TokenType.Symbol, tokenLine, tokenCol));
                        Advance();
                        break;

                    default:
                        errors.Add("[خطأ معجمي سطر " + tokenLine + ", عمود " + tokenCol + "] حرف غير معروف: '" + ch + "'");
                        Advance();
                        break;
                }
            }
        }

        // إضافة رمز نهاية الملف
        tokens.Add(new Token("EOF", TokenType.EOF, line, column));

        return tokens;
    }
}
