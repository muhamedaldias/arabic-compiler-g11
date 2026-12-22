<p align="center">
  <img src="docs/assets/banner-en.png" alt="Arabic Compiler G11 — a complete Arabic-first programming language" width="100%" />
</p>

<p align="center">
  <a href="https://github.com/muhamedaldias/arabic-compiler-g11/releases/latest"><img src="https://img.shields.io/github/v/release/muhamedaldias/arabic-compiler-g11?style=for-the-badge&color=89b4fa&label=Release" alt="Latest release" /></a>
  <img src="https://img.shields.io/badge/.NET-6.0-512BD4?style=for-the-badge" alt=".NET 6.0" />
  <img src="https://img.shields.io/badge/Platform-Windows%2010%20%7C%2011-0078D6?style=for-the-badge" alt="Windows 10 | 11" />
  <img src="https://img.shields.io/badge/Language-Arabic%20%28.arb%29-0ea5e9?style=for-the-badge" alt="Arabic (.arb)" />
  <img src="https://img.shields.io/badge/License-MIT-2ea44f?style=for-the-badge" alt="MIT License" />
</p>

<p align="center">
  <a href="README.ar.md" title="Read this README in Arabic"><img src="docs/assets/btn-ar.svg" alt="اقرأ بالعربية — Read in Arabic" height="46" /></a>
</p>

<p align="center">
  <a href="#quickstart"><b>⬇️ Download installer</b></a>
  &nbsp;·&nbsp;
  <a href="#language"><b>📖 Language guide</b></a>
  &nbsp;·&nbsp;
  <a href="#pipeline"><b>🧬 Compilation pipeline</b></a>
  &nbsp;·&nbsp;
  <a href="#build"><b>🛠️ Build from source</b></a>
</p>

> **"Write in the language of Dād — and watch it turn from text into execution."**

**Arabic Compiler G11** is a complete compilers-course project that delivers a **pure Arabic programming language** with the `.arb` extension: Arabic keywords, data types, procedures, lists and records, and error messages in Arabic. Behind the scenes runs a full **six-stage compilation pipeline** — lexer, parser, semantic analyzer, intermediate code (TAC) generator, x86 assembly generator, and .NET IL generator — followed by an **execution interpreter** that actually runs the program, a full-featured Arabic graphical editor, and a single-file Windows installer that works offline and without administrator privileges.

**At a glance:** `6 compile stages` · `7,178 lines of C#` · `12 test programs` · `32 keywords` · `0 external dependencies`

**Reading map:** [Overview](#about) · [Compilation pipeline](#pipeline) · [Features](#features) · [Language at a glance](#language) · [Interface & screenshots](#screenshots) · [Quick start](#quickstart) · [Test programs](#tests) · [Project structure](#structure) · [Building from source](#build) · [Roadmap](#roadmap) · [Contributing](#contributing) · [License](#license)

---

<a id="about"></a>

## 🧩 Overview

Learning compilers usually starts from English examples far removed from the student's own language. **G11** flips that equation: the language itself is Arabic, the keywords are Arabic, errors are explained in Arabic, and every single compilation stage is **inspectable both visually and textually** — you watch your program travel from text to tokens, to a tree, to a symbol table, to intermediate code, to assembly and IL, and finally to real output.

| Item | Details |
|---|---|
| **Language** | An educational Arabic programming language with the `.arb` extension |
| **Platform** | Windows 10 / 11 (x64) |
| **Tech stack** | C# · .NET 6 · WinForms · zero external NuGet packages |
| **Components** | Command-line compiler `compilers_l` + graphical editor `PREXE-G11` + single-file installer |
| **Outputs** | Tokens, parse tree, symbol table, TAC, x86, .NET IL, and immediate execution |
| **License** | [MIT](LICENSE) |

The project rests on four pillars:

| Component | Role |
|---|---|
| **`compilers_l`** | Multi-stage compiler + interpreter + x86 and IL generators, with a command-line interface offering four run modes. |
| **`ArabicCompilerEditor`** | The `PREXE-G11` editor: syntax highlighting, autocomplete, line numbers, compile and run, and one tab per stage. |
| **`installer`** | A custom single-file installer built with built-in Windows tools only (`csc.exe`) that installs per-user without administrator privileges. |
| **`release`** | The portable edition directory + 12 `.arb` test programs + sample Assembly and IL output. |

---

<a id="pipeline"></a>

## 🧬 Compilation Pipeline

<p align="center">
  <img src="docs/assets/pipeline-en.png" alt="The compilation pipeline of Arabic Compiler G11" width="96%" />
</p>

Each stage is an independent file inside `compilers_l` with a single responsibility and a well-defined output. A program passes through the following stages in order:

| # | Stage | File | What it does | Output |
|---|---|---|---|---|
| 1 | Lexical analysis | `Lexer.cs` | Splits text into tokens, tracks line and column, normalizes Arabic-Indic digits (٠–٩), and skips `//` and `/* */` comments | `Tokens` |
| 2 | Syntax analysis | `Parser.cs` | Recursive descent builds the parse tree, recovering from errors to keep checking | `AST` (`Node.cs`) |
| 3 | Semantic analysis | `SemanticAnalyzer.cs` | Scoped symbol tables, type and declaration checks, and warnings | Symbol table + errors and warnings |
| 4 | Intermediate code | `IntermediateCodeGenerator.cs` | Lowers the AST into three-address instructions | `TAC` |
| 5 | x86 assembly | `AssemblyGenerator.cs` | Emits educational textual x86 assembly that shows what low-level code generation looks like | `output.asm` |
| 6 | .NET IL code | `AssemblyGenerator.cs` | Generates IL ready to be turned into an `.exe` via `ilasm.exe` (for a subset of programs) | `il_code.txt` |
| ▶ | **Execution** | `Interpreter.cs` | A tree-walking interpreter that actually runs the program once all checks pass, with a 100-million-step safety limit | Program output (`--run`) |

**Implementation notes:**

- **Interpreter** — supports procedures and parameters by value and by reference (through real aliasing in the execution frame), lists with an explicit lower bound or zero-based, records, `صحيح → حقيقي` promotion, short-circuit `&&` and `||`, and integer overflow checking.
- **Division** — `/` is always real division, while `\` is integer division. Arithmetic also supports `%` and `^` (exponentiation), and `+` concatenates strings.
- **Inspectability** — `--json-output DIR` mode writes each stage's output to a separate text file; this is the same protocol the editor uses to populate its tabs.

<div dir="ltr" align="left">

```text
.arb source ─▶ Lexer ─▶ Parser ─▶ SemanticAnalyzer ─▶ TAC ─▶ x86 + .NET IL
                                                      │
                                                      └─▶ Interpreter (--run)
```

</div>

---

<a id="features"></a>

## ✨ Highlights

| Feature | What it means |
|---|---|
| 🌍 **Arabic end to end** | Keywords, type names, input and output, error messages, and program output — all in Arabic. |
| 🧭 **Full stage transparency** | Every stage prints its output as text, and all of it can be exported in one go with `--json-output`. |
| ⚡ **Immediate execution** | `--run` actually executes the program through the interpreter, with `اقرا` for console input and `اطبع` for printing. |
| 🧱 **Composite types** | Fixed-size or ranged lists (<code dir="rtl">قائمة [5] من صحيح</code> / <code dir="rtl">قائمة <span dir="ltr">[1..10]</span> من صحيح</code>) and records with named fields. |
| 🔁 **By-value & by-reference parameters** | `بالقيمة` and `بالمرجع`, with real by-reference passing for procedures in the interpreter. |
| 🧮 **Precise language semantics** | `/` is real division and `\` is integer division, `^` is exponentiation, `%` is remainder, `+` concatenates strings, and `&&`/`\|\|` short-circuit. |
| 🗣️ **Authentic Arabic details** | The Arabic semicolon `؛` and comma `،` (Latin `;` and `,` are also accepted), `٠–٩` digits, and visually mirrored comparison operators: `=>` (≤), `=<` (≥), `=!` (≠). |
| 🖥️ **Integrated editor** | Syntax highlighting, autocomplete, line numbers, shortcuts, and tabs for: Output, Errors, Console, Tokens, Parse Tree, Symbol Table, Intermediate Code, Assembly & IL. |
| 🧬 **Multiple outputs** | TAC intermediate code + x86 assembly + .NET IL from a single compilation. |
| 📦 **Single-file installer** | One `Setup.exe` (a stub with an appended ZIP package), no internet and no admin rights, with shortcuts, `.arb` file association, and an entry in "Apps & features". |
| 🧪 **Ready-made test programs** | 12 programs covering the language from "Hello, world" to lists, records, by-reference passing, and error detection. |
| 🪶 **Zero external dependencies** | No NuGet packages and no third-party libraries: just .NET 6 BCL and WinForms. |

---

<a id="language"></a>

## 🗣️ Language at a Glance

A G11 program closely resembles the structure of languages like Pascal: a program header, type, variable and procedure declarations, then a program body enclosed in `{ ... }` or `ابدا ... نهاية`, ending with a dot `.`.

<div dir="ltr" align="left">

```arb
برنامج مرحبا ؛
{
    اطبع("مرحبا بالعالم!") ؛
} .
```

</div>

### Types

| Type | Description | Example |
|---|---|---|
| `صحيح` | Integer | <code dir="rtl">العداد : صحيح ؛</code> |
| `حقيقي` | Real (decimal) number | <code dir="rtl">المتوسط : حقيقي ؛</code> |
| `منطقي` | Boolean value: `صح` or `خطا` | <code dir="rtl">علم : منطقي ؛</code> |
| `حرفي` | Single character | <code dir="rtl">الحرف : حرفي ؛</code> |
| `خيط_رمزي` | String | <code dir="rtl">الاسم : خيط_رمزي ؛</code> |
| `قائمة` | Fixed-size or ranged array | <code dir="rtl">قائمة [5] من صحيح</code> or <code dir="rtl">قائمة <span dir="ltr">[1..10]</span> من صحيح</code> |
| `سجل` | Record with named fields | <code dir="rtl">سجل { الاسم : خيط_رمزي ؛ العمر : صحيح }</code> |

### Keywords

<details>
<summary><b>Show the 32 keywords and boolean literals</b></summary>

| Category | Words |
|---|---|
| Program structure | `برنامج` `متغير` `ثابت` `نوع` `ابدا` `نهاية` |
| Types | `صحيح` `حقيقي` `منطقي` `حرفي` `خيط_رمزي` |
| Composite types | `قائمة` `سجل` `من` |
| Procedures | `اجراء` `بالقيمة` `بالمرجع` |
| Control flow & loops | `اذا` `فان` `والا` `كرر` `طالما` `استمر` `اعد` `حتى` `الى` `اضف` |
| Input & output | `اقرا` `اطبع` |
| Logical operators | `و` `او` `ليس` |
| Boolean literals | `صح` `خطا` |

> `صح` and `خطا` are ready-made boolean values (not counted among the 32 keywords).

</details>

### Conditionals and Loops

| Form | Description |
|---|---|
| <code dir="rtl">اذا (شرط) فان { ... }</code> | Simple conditional, with support for `والا اذا` and `والا` (the clause may optionally be separated by `؛`). |
| <code dir="rtl">طالما (شرط) استمر { ... }</code> | Loop while the condition remains true. |
| <code dir="rtl">اعد { ... } حتى (شرط)</code> | Loop that runs until the exit condition becomes true. |
| <code dir="rtl">كرر (ع = 1 الى 5) { ... }</code> | Counting loop; a custom step can be added with `اضف 2`. |

<div dir="ltr" align="left">

```arb
اذا (الدرجة >= 90) فان {
    اطبع("ممتاز") ؛
} ؛ والا اذا (الدرجة >= 80) فان {
    اطبع("جيد جدًا") ؛
} ؛ والا {
    اطبع("مقبول") ؛
}

طالما (س <= 3) استمر {
    اطبع(س) ؛
    س = س + 1 ؛
}

كرر (العداد = 1 الى 3) {
    اطبع("تكرار") ؛
}
```

</div>

### Procedures, Lists and Records

<div dir="ltr" align="left">

```arb
نوع
    أعداد = قائمة [5] من صحيح ؛
    شخص = سجل { الاسم : خيط_رمزي ؛ العمر : صحيح } ؛

متغير
    د : أعداد ؛
    ن : شخص ؛

اجراء تبديل(بالمرجع أ : صحيح ؛ بالمرجع ب : صحيح) ؛
متغير
    مؤقت : صحيح ؛
{
    مؤقت = أ ؛
    أ = ب ؛
    ب = مؤقت ؛
} ؛
```

</div>

### Operators and Comments

- **Arithmetic:** `+` `-` `*` `/` `\` `%` `^` (`/` is real division, `\` is integer division).
- **Comparisons:** `==` `!=` `<` `>` `<=` `>=`, with Arabic / visually mirrored alternatives: `=>` (≤), `=<` (≥), `=!` (≠), and `<>` (≠).
- **Logic:** `و` or `&&`, `او` or `||`, `ليس` or `!`.
- **Input & output:** <code dir="rtl">اقرا(س)</code> reads from the console and <code dir="rtl">اطبع(س)</code> prints; several values can be printed with the Arabic comma: <code dir="rtl">اطبع(س، ص)</code>.
- **Comments:** line comments `// ...` and block comments `/* ... */`.
- **Punctuation:** the Arabic `؛`, `،`, and `.`, with the Latin semicolon `;` also accepted as an alternative.

---

<a id="screenshots"></a>

## 🖥️ Interface & Screenshots

**The `PREXE-G11` editor** after compiling a sample program: syntax-highlighted code, with the parse tree, tokens, symbol table, intermediate code, Assembly & IL, and console in separate tabs.

<p align="center">
  <img src="docs/assets/editor.png" alt="The PREXE-G11 editor compiling an Arabic program" width="100%" />
</p>

**`compilers_l.exe` command-line preview** — real commands with their actual output from the test programs via `--run` and `--json-output`, in a clean terminal layout:

<p align="center">
  <img src="docs/assets/terminal-en.png" alt="The command-line interface of the Arabic compiler" width="96%" />
</p>

---

<a id="quickstart"></a>

## 🚀 Quick Start

**Release `v1.0.0` assets** (from the [Releases page](https://github.com/muhamedaldias/arabic-compiler-g11/releases/latest)):

| File | Size (approx.) | Description |
|---|---|---|
| `ArabicCompilerG11-Setup.exe` | 87.8 MB | Full installer: editor + compiler + 12 test programs + shortcuts + clean uninstall |
| `PREXE-G11.exe` | 146.6 MB | The graphical editor (portable) |
| `compilers_l.exe` | 59.9 MB | The multi-stage compiler + interpreter (portable) |

> `SHA-256` checksums for all three files are published in the release notes.

### Option 1 — Installer (recommended)

1. Download **`ArabicCompilerG11-Setup.exe`** from the [Releases page](https://github.com/muhamedaldias/arabic-compiler-g11/releases/latest).
2. Run it and choose **Yes**. It installs for the current user only, **without administrator privileges**, into:
   `%LocalAppData%\Programs\ArabicCompilerG11`
3. After installation you get:
   - A Start menu shortcut and a desktop shortcut.
   - `.arb` files associated with the editor (double-click to open).
   - An "Arabic Compiler G11" entry in "Apps & features" for a clean uninstall.
   - 12 ready-to-run test programs in the `test_programs` folder.

To uninstall later: use "Apps & features" or run `Uninstall.bat` inside the installation folder.

### Option 2 — Portable edition

Download `PREXE-G11.exe` and `compilers_l.exe` from the [Releases page](https://github.com/muhamedaldias/arabic-compiler-g11/releases/latest) and put them in the same folder (they must stay next to each other, because the editor invokes the compiler as a separate process), then run `PREXE-G11.exe` directly. No .NET installation is required.

### Running from the editor

- **▶ Compile**: the editor invokes the compiler and shows the full output in the tabs.
- **⏯ Run**: compiles the program, executes it for real, and shows its output in the "Console" tab.

### Command-line interface (CLI)

| Command | Purpose |
|---|---|
| `compilers_l.exe` | Runs the built-in demo and displays every stage. |
| `compilers_l.exe program.arb` | Displays all compilation stages for the given file. |
| `compilers_l.exe program.arb --run` | Compiles the program and then actually executes it through the interpreter. |
| `compilers_l.exe program.arb --json-output DIR` | Writes the files of every stage into the `DIR` folder and prints a status line. |

Files produced by `--json-output`: `tokens.txt`, `parse_tree.txt`, `symbol_table.txt`, `tac.txt`, `assembly.txt`, `il_code.txt`, `errors.txt`, `summary.txt` — plus the status line `OK:<error count>;exe=<status>`.

<div dir="ltr" align="left">

```powershell
.\compilers_l.exe test_programs\10_المضروب.arb --run
```

</div>

The example above runs `10_المضروب.arb` (computes the factorial of 5) and prints its output under the "Program output" section — the result is `120`.

> **Producing an EXE from IL code:** on a successful compilation, IL code is written to `il_code.txt`. To turn it into an executable using the `ilasm.exe` bundled with Windows:
>
> <div dir="ltr" align="left">
>
> ```powershell
> C:\Windows\Microsoft.NET\Framework64\v4.0.30319\ilasm.exe il_code.txt /exe /output=برنامجي.exe
> ```
>
> </div>

---

<a id="tests"></a>

## 🧪 Test Programs

`release/test_programs/` (and the installer package) contains 12 programs covering the core paths of the language. The results below are **actually verified** by running the `compilers_l.exe` bundled in release `v1.0.0` on every program with `--run`:

| # | Program | What it tests | Actual output |
|---|---|---|---|
| 01 | `01_مرحبا_بالعالم.arb` | Printing and strings | `مرحبا بالعالم!` |
| 02 | `02_تعبيرات_حسابية.arb` | Arithmetic operator precedence | `20` |
| 03 | `03_الجمل_الشرطية.arb` | `اذا` / `والا اذا` / `والا` | `جيد جدا` |
| 04 | `04_الحلقات.arb` | All three loops: `طالما`, `كرر`, `اعد...حتى` | `1 2 3`, then `1 2 3 4 5` |
| 05 | `05_الاجراءات.arb` | Declaring and calling a procedure | `16` |
| 06 | `06_معاملات_منطقية.arb` | `&&` and `\|\|` | `صح`, then `صح` |
| 07 | `07_برنامج_شامل.arb` | A conditional inside a counting loop | `تكرار` × 5 |
| 08 | `08_اخطاء_نحوية.arb` | Syntax error detection | 8 errors (7 syntax + 1 semantic), then execution stops |
| 09 | `09_اخطاء_دلالية.arb` | Type mismatch | A semantic error, then execution stops |
| 10 | `10_المضروب.arb` | Counting loop and multiplication | `120` |
| 11 | `11_قوائم_وسجلات.arb` | List, record, index and field access | `6`, then `أحمد`, then `25` |
| 12 | `12_تمرير_بالمرجع.arb` | Swapping two values through by-reference parameters | `8`, then `3` |

**Full example — `10_المضروب.arb`:**

<div dir="ltr" align="left">

```arb
برنامج المضروب ؛
متغير
    الرقم، النتيجة، العداد : صحيح ؛
{
    الرقم = 5 ؛
    النتيجة = 1 ؛
    كرر(العداد = 1 الى الرقم) {
        النتيجة = النتيجة * العداد ؛
    }
    اطبع(النتيجة) ؛
} .
```

</div>

---

<a id="structure"></a>

## 🧱 Project Structure

<div dir="ltr" align="left">

```text
arabic-compiler-g11/
├── compilers_l/                 # Compiler + interpreter (Console, net6.0)
│   ├── Lexer.cs                 # Lexical analyzer
│   ├── Parser.cs                # Parser (recursive descent + error recovery)
│   ├── SemanticAnalyzer.cs      # Semantic analyzer and scoped symbol tables
│   ├── IntermediateCodeGenerator.cs  # TAC intermediate code generator
│   ├── AssemblyGenerator.cs     # x86 assembly and .NET IL generator
│   ├── Interpreter.cs           # Tree-walking interpreter (--run)
│   ├── SymbolTable.cs · Symbol.cs · Node.cs · Token.cs · TokenType.cs
│   ├── Program.cs               # CLI and --json-output protocol
│   └── compilers_l.csproj
├── ArabicCompilerEditor/        # PREXE-G11 graphical editor (WinForms, net6.0-windows)
│   ├── Form1.cs                 # Editor logic, highlighting, completion, compile and run
│   ├── Form1.Designer.cs        # UI layout
│   ├── Program.cs
│   └── ArabicCompilerEditor.csproj
├── installer/
│   ├── Build-Setup.ps1          # Builds the full installer offline
│   ├── SetupStub.cs             # Installer stub (extracts the appended ZIP)
│   ├── package/                 # Install.bat · Uninstall.bat · package files
│   └── README.md
├── release/
│   ├── test_programs/           # 12 .arb test programs
│   ├── output.asm · output.il   # Sample generated output
│   └── README.txt               # Portable edition guide
├── docs/assets/                 # Documentation images and diagrams (sources in src/)
├── README.md                    # English README (this file)
├── README.ar.md                 # Arabic README
└── LICENSE
```

</div>

> **Where are the executables?** `.exe` files are not stored in Git (some exceed GitHub's 100 MB per-file limit); they are ready to download from the [Releases page](https://github.com/muhamedaldias/arabic-compiler-g11/releases/latest): the installer, the editor, and the compiler.

---

<a id="build"></a>

## 🛠️ Building from Source

**Requirements:**

- Windows 10/11 (x64).
- .NET SDK (the project targets `net6.0`, and builds with SDK 6 or newer).
- To produce an EXE from IL: the `ilasm.exe` bundled with Windows.
- To build the installer: the `csc.exe` bundled with .NET Framework 4 (available on Windows).

**1) Build the compiler:**

<div dir="ltr" align="left">

```powershell
dotnet build compilers_l\compilers_l.csproj -c Release
```

</div>

**2) Publish the compiler as a single self-contained executable:**

<div dir="ltr" align="left">

```powershell
dotnet publish compilers_l\compilers_l.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

</div>

**3) Build the editor:**

<div dir="ltr" align="left">

```powershell
dotnet build ArabicCompilerEditor\ArabicCompilerEditor.csproj -c Release
```

</div>

> **Note:** A built version of the editor is available and ready on the Releases page. The current editor source still needs the two methods `HasDotnetSdk` and `RunViaCompiler` (called from `Form1.cs`) completed before it can be rebuilt from source.

**4) Build the full installer (offline):**

<div dir="ltr" align="left">

```powershell
powershell -ExecutionPolicy Bypass -File installer\Build-Setup.ps1
```

</div>

The script publishes both projects, compresses the package, compiles `SetupStub.cs` with `csc.exe`, and then appends the ZIP to the end of the stub with an 8-byte offset. See [`installer/README.md`](installer/README.md) for details.

> **Note:** `Build-Setup.ps1` copies the tests from the path `test_programs\*.arb` (which does not exist at the repository root); fix that line to `release\test_programs\*.arb` before running it.

---

<a id="roadmap"></a>

## 🗺️ Roadmap & Known Limitations

We prefer to be honest about what is complete and what is still a work in progress:

**Known limitations today:**

- **EXE generation via IL:** currently supports integer-based programs with simple operations; programs that use procedures, lists, records, real division, exponentiation, or strings are marked `skipped(reason)` and remain executable through `--run`. The final conversion to an EXE is also done manually via `ilasm.exe`.
- **x86 assembly output:** educational text output that illustrates the structure of code generation, not yet directly assemblable code.
- **Editor source:** needs the two methods above completed before it can be rebuilt from source; the ready-made build on the Releases page works.
- **Forward procedure calls:** the semantic analyzer checks each procedure body at its declaration, so calling a procedure defined later requires defining it first.
- **Opening `.arb` files from outside the editor:** double-clicking a file only launches the editor; because it does not read command-line arguments yet, files are opened from inside the editor.
- **Installer build script:** copies the tests from `test_programs\*.arb` (a path that does not exist at the repository root) instead of `release\test_programs\*.arb`, and needs a one-line fix before running.
- **End of program:** extra tokens after the final dot `.` are silently ignored.

**On the roadmap:**

- [ ] Extend the IL generator to cover procedures, lists, records, real division, and strings, then automate EXE generation through `ilasm`.
- [ ] Turn the x86 assembly into assemblable code (print/read routines, compatible identifiers, and real division).
- [ ] Improve the semantic analyzer: register procedures before checking their bodies, and keep local-scope symbols in the exported symbol table.
- [ ] Unify the editor's "Run" path onto `compilers_l.exe --run`, support opening an `.arb` file from the command line, and fix error-line highlighting.
- [ ] Add continuous integration (CI) that builds the compiler and runs the 12 test programs on every change.

---

<a id="contributing"></a>

## 🤝 Contributing

Contributions and ideas are welcome! Whether you are fixing a bug, adding a language feature, or improving the documentation:

1. Fork the repository.
2. Create a branch for your feature: `git checkout -b feature/my-feature`.
3. Make your change, and add or update an `.arb` test program if possible.
4. Open a pull request with a clear description of the change and the expected result.

Before submitting, make sure the build succeeds:

<div dir="ltr" align="left">

```powershell
dotnet build compilers_l\compilers_l.csproj -c Release
```

</div>

---

<a id="license"></a>

## 📄 License

This project is licensed under the [MIT License](LICENSE) — you may use, modify, and distribute it as long as you keep the copyright notice and the original license text.

---

<p align="center">
  <sub>Built with ❤️ for our Compilers course project — Team G11</sub><br/>
  <sub>If you like the project, don't forget to give it a ⭐ — it helps others discover it.</sub>
</p>
