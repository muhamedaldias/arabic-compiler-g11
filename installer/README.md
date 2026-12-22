# مثبت المترجم العربي G11 — ملف واحد

## للمستخدم: التثبيت

1. انسخ `ArabicCompilerG11-Setup.exe` إلى أي جهاز ويندوز 10/11.
2. انقر مرتين عليه → `نعم/Yes` → يتم التثبيت تلقائيًا للمستخدم الحالي
   **بدون صلاحيات المدير** في:
   `%LocalAppData%\Programs\ArabicCompilerG11`
3. ما يفعله المثبت:
   - نسخ `PREXE-G11.exe` (المحرر) + `compilers_l.exe` (المترجم) + 12 برنامج اختبار
   - اختصار في قائمة ابدأ + اختصار على سطح المكتب
   - ربط ملفات `.arb` بالمحرر + إدخال في "إضافة/إزالة البرامج"
4. لا يحتاج إنترنت ولا تثبيت .NET (البرنامجان مدمجان ذاتيًا).
5. للإزالة: "Apps & features" ← Arabic Compiler G11 ← Uninstall،
   أو شغّل `%LocalAppData%\Programs\ArabicCompilerG11\Uninstall.bat`.

## للمطور: إعادة البناء (بدون إنترنت)

```powershell
powershell -ExecutionPolicy Bypass -File installer\Build-Setup.ps1
```

السكريبت ينشر المشروعين single-file self-contained، يضغط الحزمة،
يترجم `SetupStub.cs` عبر `csc.exe` المدمج مع ويندوز، ويلحق الـ ZIP
بنهاية الـ stub مع 8 بايت إزاحة → `installer\ArabicCompilerG11-Setup.exe`.

| ملف | دوره |
|---|---|
| `Build-Setup.ps1` | بناء المثبت كاملًا من المصادر |
| `SetupStub.cs` | برنامج التثبيت (يؤكد → يفك الضغط في المؤقت → يشغّل Install.bat) |
| `package\Install.bat` | منطق التثبيت (ASCII فقط ليعمل على أي Codepage) |
| `package\Uninstall.bat` | منطق الإزالة الكاملة |
| `package\` | يُجمَّع آليًا (exe + arb + README + bats) — لا تشغّل Install.bat من هنا يدويًا! |

ملاحظة: حاولنا IExpress أولًا لكن `wexpress.exe` غير موجود في هذا الويندوز،
وInno Setup يتطلب تحميلًا من الإنترنت (غير متوفر) — لذا بُني هذا المثبت
المخصص بأدوات ويندوز المدمجة فقط، وتم اختبار دورة كاملة:
تثبيت → تشغيل المترجم (المضروب=120) → تشغيل المحرر → إزالة نظيفة.
