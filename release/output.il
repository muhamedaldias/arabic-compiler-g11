// ================================================
// كود .NET IL - مُولَّد تلقائياً من المترجم العربي
// ================================================
.assembly extern mscorlib {}
.assembly output {}
.module output.exe

.method static void Main() cil managed
{
    .entrypoint
    .maxstack 8
    .locals init (int32 'الرقم', int32 'النتيجة', int32 'العداد', int32 t1, int32 t2, int32 t3)

    ldc.i4 5
    stloc 'الرقم'
    ldc.i4 1
    stloc 'النتيجة'
    ldc.i4 1
    stloc 'العداد'
    L1:
    ldloc 'العداد'
    ldloc 'الرقم'
    cgt
    stloc t1
    ldloc t1
    brtrue L2
    ldloc 'النتيجة'
    ldloc 'العداد'
    mul
    stloc t2
    ldloc t2
    stloc 'النتيجة'
    ldloc 'العداد'
    ldc.i4 1
    add
    stloc t3
    ldloc t3
    stloc 'العداد'
    br L1
    L2:
    ldloc 'النتيجة'
    call void [mscorlib]System.Console::WriteLine(int32)

    ret
}
