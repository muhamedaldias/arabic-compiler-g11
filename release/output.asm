; ================================================
; كود Assembly x86 - مُولَّد تلقائياً من المترجم العربي
; ================================================
section .data
    ; متغيرات البيانات يتم تعريفها هنا

section .text
    global _start

_start:
    MOV EAX, 5
    MOV [الرقم], EAX
    MOV EAX, 1
    MOV [النتيجة], EAX
    MOV EAX, 1
    MOV [العداد], EAX
L1:
    MOV EAX, [العداد]
    CMP EAX, [الرقم]
    SETG AL
    MOVZX EAX, AL
    MOV [t1], EAX
    MOV EAX, [t1]
    CMP EAX, 0
    JNE L2
    MOV EAX, [النتيجة]
    IMUL EAX, [العداد]
    MOV [النتيجة], EAX
    MOV EAX, [العداد]
    ADD EAX, 1
    MOV [العداد], EAX
    JMP L1
L2:
    ; اطبع النتيجة
    PUSH [النتيجة]
    CALL _print_int
    ADD ESP, 4

    ; إنهاء البرنامج
    MOV EAX, 1       ; sys_exit
    XOR EBX, EBX     ; return 0
    INT 0x80
