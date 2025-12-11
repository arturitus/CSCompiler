using LLVMSharp.Interop;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CSCompiler.Core
{
    public class Compiler
    {
        private readonly IRGenerator _irGenerator;
        private readonly Linker _linker;
        private readonly string _outputName;
        private readonly string _sourceCode;

        public Compiler(string outputName, string sourceCode)
        {
            _irGenerator = new IRGenerator();
            _linker = new Linker();
            _outputName = outputName;
            _sourceCode = sourceCode;
        }

        public void Compile()
        {
            // Initialize LLVM targets
            LLVM.InitializeAllTargetInfos();
            LLVM.InitializeAllTargets();
            LLVM.InitializeAllTargetMCs();
            LLVM.InitializeAllAsmParsers();
            LLVM.InitializeAllAsmPrinters();

            // Parse the C# code into a syntax tree
            SyntaxTree tree = CSharpSyntaxTree.ParseText(_sourceCode);
            CompilationUnitSyntax? root = tree.GetRoot() as CompilationUnitSyntax;

            // Generate LLVM IR and create a module
            LLVMModuleRef module = _irGenerator.GenerateIR(root);
            //Console.WriteLine($"LLVM IR\n=========\n{module}");
            // Emit the object file
            string objectFilePath = _irGenerator.EmitObjectFile(module);

            // Link the object file into an executable
            _linker.LinkObjectFile(objectFilePath, $"{_outputName}.exe");
        }
    }

    public class FunctionDeclaration
    {
        public required string Name { get; set; }
        public LLVMTypeRef FunctionType { get; set; }
        public LLVMValueRef Function { get; set; }
    }
}
