using System;
using System.Collections.Generic;
using System.Linq;

enum TokenType
{
    Keyword,          // الكلمات المحجوزة (برنامج، اذا، طالما، ...)
    Identifier,       // المعرّفات (أسماء المتغيرات والإجراءات)
    IntegerLiteral,   // الأعداد الصحيحة (42, ١٢٣)
    RealLiteral,      // الأعداد الحقيقية (3.14)
    StringLiteral,    // السلاسل النصية ("مرحبا")
    CharLiteral,      // الأحرف المفردة ('أ')
    BooleanLiteral,   // القيم المنطقية (صح، خطا)
    Operator,         // العمليات (+, -, *, /, =, <, >, ...)
    Symbol,           // الرموز (؛ ، . : ( ) [ ])
    Comment,          // التعليقات
    EOF               // نهاية الملف
}