# CS Fundamentals: Compilation, CPU & Machine Code

---

## 1. What the CPU Actually Understands

The CPU only understands **machine code** — binary instructions specific to its architecture.
On Intel/AMD laptops (including yours), that architecture is **x86-64**.

Every programming language, regardless of syntax, must eventually become x86-64 machine code to run.

---

## 2. The Compilation Pipeline

Different languages take different paths to machine code:

### Go — Ahead-of-Time (AOT)
```
Go source (.go)
    → Go compiler (gc)
    → native x86-64 binary (.exe)    ← machine code, ready to run
```
- Compiles at **build time** — output is already machine code
- Go runtime (goroutine scheduler, GC) is **embedded inside the .exe**
- No external runtime needed to run the binary

### C# — Just-in-Time (JIT) via IL
```
C# source (.cs)
    → Roslyn compiler
    → IL bytecode (.dll/.exe)        ← NOT machine code yet
        → CLR + JIT compiler (at runtime)
        → native x86-64 machine code ← runs on CPU
```
- Compiles to **IL (Intermediate Language)** at build time — a platform-independent bytecode
- At runtime, the **CLR (Common Language Runtime)** JIT-compiles IL → machine code on first execution
- First-run has JIT warm-up cost; subsequent calls use cached machine code

### Side by Side

| | Go | C# |
|--|----|----|
| Compilation | Build time (AOT) | Runtime (JIT) |
| Output | Native .exe | IL bytecode → JIT → native |
| Runtime needed | Embedded in binary | CLR must be installed |
| First-run cost | None | JIT warm-up |
| End result on CPU | x86-64 machine code | x86-64 machine code |

**Both end up as the same x86-64 instructions.** The language syntax is a human abstraction — the CPU has never heard of C# or Go.

---

## 3. IL & Platform Portability

IL is intentionally platform-independent. The CLR handles the translation per-platform, which is why .NET apps can run on Windows, Linux, macOS, and ARM without recompiling C# source.

```
Same IL file (.dll)
    ├── Windows x86-64  → CLR JITs to x86-64 + Win32 calls
    ├── Linux x86-64    → CLR JITs to x86-64 + POSIX calls
    ├── Linux ARM64     → CLR JITs to ARM64  + POSIX calls
    └── macOS ARM64     → CLR JITs to ARM64  + macOS calls
```

**Why platform still matters even on the same CPU:**

Even on identical x86-64 hardware, Windows and Linux differ at the OS layer:

| | Windows | Linux |
|--|---------|-------|
| System calls | `CreateFile()`, `WriteFile()` (Win32) | `open()`, `write()` (POSIX) |
| Executable format | PE (.exe) | ELF (no extension) |
| Shared libraries | .dll | .so |

Machine code that calls `CreateFile` won't work on Linux — that function doesn't exist.
The CLR ships a separate build per OS to generate code with the correct system calls.

**ARM adds a second dimension** — both CPU instructions AND OS interface differ. That's where IL portability really shines.

### Why IL exists: the N×M compiler problem

Without IL, each language team must produce native code for every platform separately. With 3 languages and 3 platforms:

```
Without IL — language teams must know every platform:

  C# team builds:  C#→Win, C#→Linux, C#→ARM   (3 compilers)
  F# team builds:  F#→Win, F#→Linux, F#→ARM   (3 compilers)
  VB team builds:  VB→Win, VB→Linux, VB→ARM   (3 compilers)
  Total: 9 compiler implementations  (N × M)

With IL — each team only learns one target:

  C# team builds:  C# → IL            (1 compiler)
  F# team builds:  F# → IL            (1 compiler)
  VB team builds:  VB → IL            (1 compiler)
  CLR team builds: IL→Win, IL→Linux, IL→ARM  (3 JIT backends)
  Total: 6 things  (N + M)
```

The savings compound fast:

| Languages | Platforms | Without IL | With IL |
|-----------|-----------|------------|---------|
| 3 | 3 | 9 | 6 |
| 10 | 10 | 100 | 20 |

IL is a **shared contract** — language teams only need to know IL (not any CPU), platform teams only need to know IL (not any language). This is the same pattern behind LLVM IR (used by Rust, C, Swift) and JVM bytecode (used by Java, Kotlin, Scala).

---

## 4. What x86-64 Instructions Look Like

### Assembly (human-readable form)

```csharp
// C#
int Add(int a, int b) { return a + b; }
```

After JIT compilation → x86-64 assembly:
```asm
add     ecx, edx    ; ecx = a, edx = b → add them
mov     eax, ecx    ; move result into return value register
ret                 ; return to caller
```

### Machine code (what CPU actually reads)

Assembly maps 1-to-1 to machine code bytes:
```
add ecx, edx  →  03 CA
mov eax, ecx  →  8B C1
ret           →  C3
```

### Binary (what the CPU circuit actually processes)

```
03  = 00000011
CA  = 11001010
```

The CPU decoder reads `00000011` → routes electricity to the ALU for ADD operation.
`11001010` encodes which registers (ecx, edx).

---

## 5. Hex Notation

**Binary is hard to read at scale:**
```
00000011 11001010 10001011 11000001 11000011   ← just 5 bytes
```

**Hex (hexadecimal) is a shorthand** — every 4 bits maps to one hex digit:

```
0000=0  0001=1  0010=2  0011=3  0100=4  0101=5  0110=6  0111=7
1000=8  1001=9  1010=A  1011=B  1100=C  1101=D  1110=E  1111=F
```

Converting `00000011`:
```
0000 | 0011  →  0 | 3  →  03
```

Converting `11001010`:
```
1100 | 1010  →  C | A  →  CA
```

`03 CA` and `00000011 11001010` are **identical** — hex is just compression for human eyes.
The CPU only ever sees the bits.

---

## 6. The Full Stack

```
You write:        int z = x + y;          (C# — for humans)
Compiler makes:   add ecx, edx            (assembly — still human-readable)
In memory:        03 CA                   (hex — compact notation)
In the CPU:       00000011 11001010       (binary — actual bit patterns)
In transistors:   on/off/on/on...         (physics — electricity)
```

Each layer is a different representation of the same instruction.
The CPU only ever sees the bottom two rows — everything above is for human convenience.

---

## 7. Key Registers (x86-64)

| Register | Typical use |
|----------|------------|
| `rax/eax` | Return value, general purpose |
| `rcx/ecx` | First function argument |
| `rdx/edx` | Second function argument |
| `rsp` | Stack pointer (top of current stack frame) |
| `rip` | Instruction pointer (program counter — next instruction to execute) |

`r` prefix = 64-bit version. `e` prefix = 32-bit lower half of the same register.

---

## 8. Readability Spectrum

```
Most human                                         Most machine
     │                                                   │
     ▼                                                   ▼
  C#/Go     →    Assembly    →    Hex    →    Binary
int z=x+y    add ecx,edx      03 CA       00000011 11001010
```

- **C#/Go** — reads like English, written for humans
- **Assembly** — still has words (`add`, `mov`, `ret`), very low level
- **Hex** — no meaningful words, but compact enough to scan
- **Binary** — pure machine, humans use this only when forced

Hex exists purely because writing binary by hand is error-prone and exhausting. Programmers rarely touch hex; systems programmers and reverse engineers occasionally read assembly and hex; the CPU only ever sees binary.

---

## Key Takeaways

1. All languages eventually become the same machine code for the CPU — the syntax is just a human abstraction.
2. Go compiles AOT (native binary at build time). C# compiles to IL, JIT-compiled by the CLR at runtime.
3. IL is platform-independent — CLR handles OS-specific system calls and binary formats per platform. IL also solves the N×M compiler problem: each language compiles to one target (IL), each platform runs one source (IL), so teams never need to know each other.
4. Same CPU architecture does NOT mean same platform — OS differences (system calls, binary format) still require separate CLR builds.
5. Assembly is a 1-to-1 human-readable representation of machine code — no logic difference, just named mnemonics instead of raw bytes.
6. Hex is shorthand for binary — every 4 bits = 1 hex digit. The CPU never sees hex; it only sees binary.
7. The full stack: C# source → IL → JIT → assembly → hex → binary → transistors (on/off).
