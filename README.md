# CSLang Compiler (Proof of Concept)

## 🚀 Overview: Bridging High-Level C# and Low-Level LLVM IR

This project is a Proof of Concept (PoC) compiler written in C# that parses a subset of C# code and translates it directly into **LLVM Intermediate Representation (IR)**.

The goal is to demonstrate a deep understanding of runtime architecture, compiler design, and low-level memory management—skills necessary for building performance-critical platform components.

### Addressing Managed DLL Limitations (The Problem)

This project was initiated to explore methods for overcoming performance and security limitations inherent in the C# Managed Runtime (CLR) and the current state of **Native AOT Dlls**.

The core idea is to generate **truly native DLLs** (like those from C/C++) to solve critical system integration issues:

1.  **Lifetime Management (Unloadability):** Unlike C/C++ DLLs which offer the `DllMain` entry point for complete control over their lifecycle, managed DLLs loaded via `LoadLibrary` cannot be reliably unloaded, even with functions like `FreeLibrary` or `FreeLibraryAndExitThread`.
    * `DllMain`: [https://learn.microsoft.com/en-us/windows/win32/dlls/dllmain](https://learn.microsoft.com/en-us/windows/win32/dlls/dllmain)
    * `LoadLibrary` [https://learn.microsoft.com/en-us/windows/win32/api/libloaderapi/nf-libloaderapi-LoadLibrary](https://learn.microsoft.com/en-us/windows/win32/api/libloaderapi/nf-libloaderapi-LoadLibrarya)
    * `FreeLibrary` [https://learn.microsoft.com/en-us/windows/win32/api/libloaderapi/nf-libloaderapi-freelibrary](https://learn.microsoft.com/en-us/windows/win32/api/libloaderapi/nf-libloaderapi-freelibrary)
    * `FreeLibraryAndExitThread` [https://learn.microsoft.com/en-us/windows/win32/api/libloaderapi/nf-libloaderapi-freelibraryandexitthread](https://learn.microsoft.com/en-us/windows/win32/api/libloaderapi/nf-libloaderapi-freelibraryandexitthread)

2.  **Platform Constraints:** Managed DLLs are often constrained by the runtime environment (e.g., tied to x64 processes), whereas fully native DLLs offer maximum portability and stability at the system level.

## 💻 Implementation Example

The following C# code snippet is successfully translated and compiled via LLVM, with the output validating correct memory access and control flow.

### C# Source Code Sample

```csharp
static class Program
{
    static int Test(string pa)
    {
        int[] nums = { 1, 2, 3 };
        for(int i = 0; i<3; i++)
        {
            Printf("%d\n", nums[i]); 
        }
        return;
    }
    static void Main(string[] args)
    {
        int num = 4;
        Printf("%d\n", num);
        Printf("Helloo, world!\n");
        Test();
        return;
    }              
}
```

### LLVM IR Code
![I](LLVM%20IR.png)

### Compiled output
![I](output.png)

## 🛠️ Technologies Used

This project leverages fundamental tools used in the development of the .NET compiler and runtime: 

* **Syntax Tree Parsing (Roslyn):** The initial C# code parsing and Abstract Syntax Tree (AST) generation was informed by the principles and design of the **Roslyn Compiler Platform**.
    * *Reference:* [https://github.com/dotnet/roslyn](https://github.com/dotnet/roslyn)
* **LLVM Bindings (LLVMSharp):** LLVM IR generation was implemented using the C# bindings provided by the **LLVMSharp** project, allowing the creation and manipulation of the Intermediate Representation directly within the C# environment.
    * *Reference:* [https://github.com/dotnet/LLVMSharp](https://github.com/dotnet/LLVMSharp)