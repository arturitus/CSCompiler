//using LLVMSharp.Interop;
//using Microsoft.CodeAnalysis;
//using Microsoft.CodeAnalysis.CSharp;
//using Microsoft.CodeAnalysis.CSharp.Syntax;
//using System.Diagnostics;
//using System.Runtime.InteropServices;

//namespace CSCompiler.Core
//{
//    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
//    public delegate void Print(string d);

//    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
//    public delegate string? Read();
//    internal class MySyntaxWalker : CSharpSyntaxWalker
//    {
//        private readonly LLVMExecutionEngineRef engine;
//        private readonly LLVMModuleRef module;
//        private readonly LLVMBuilderRef builder;
//        private readonly LLVMContextRef context;
//        private LLVMBasicBlockRef currentBlock;
//        private readonly List<FunctionDeclaration> functionDeclarations = new List<FunctionDeclaration>();
//        private readonly Dictionary<string, LLVMValueRef> variableAllocas = new Dictionary<string, LLVMValueRef>();

//        public MySyntaxWalker(LLVMContextRef context, LLVMExecutionEngineRef engine, LLVMModuleRef module, LLVMBuilderRef builder)
//        {
//            this.context = context;
//            this.engine = engine;
//            this.module = module;
//            this.builder = builder;
//            FunctionDeclaration printFunction = BuildConsoleWriteLineFunction(context.VoidType, "Print", "printf");
//            FunctionDeclaration printLnFunction = BuildConsoleWriteLineFunction(context.VoidType, "PrintLine", "puts");
//            FunctionDeclaration exitFunction = BuildConsoleWriteLineFunction(context.VoidType, "exit", "exit");
//            FunctionDeclaration getFunction = BuildConsoleWriteLineFunction(context.Int32Type, "GetCurrentProcess", "GetCurrentProcess");
//            functionDeclarations.Add(printFunction);
//            functionDeclarations.Add(printLnFunction);
//            functionDeclarations.Add(exitFunction);
//            functionDeclarations.Add(getFunction);
//        }

//        public override void VisitClassDeclaration(ClassDeclarationSyntax node)
//        {
//            base.VisitClassDeclaration(node);
//        }

//        private void GenerateLLVMIRForStatement(StatementSyntax statement)
//        {
//            if (statement is ExpressionStatementSyntax expressionStatement)
//            {
//                GenerateLLVMIRForExpressionStatement(expressionStatement);
//            }
//            else if (statement is ReturnStatementSyntax returnStatement)
//            {
//                GenerateLLVMIRForReturnStatement(returnStatement);
//            }
//            else if (statement is LocalDeclarationStatementSyntax localDeclaration)
//            {
//                VisitLocalDeclaration(localDeclaration);
//            }
//        }
//        public override void VisitVariableDeclaration(VariableDeclarationSyntax node)
//        {
//            string type = node.Type.ToString();
//            string identifier = node.Variables.First().Identifier.ToString();

//            // Allocate memory for the variable on the stack
//            LLVMTypeRef llvmType = context.Int32Type; // Assuming int32 type for simplicity
//            // var allocaInst = builder.BuildAlloca(llvmType, identifier);

//            // Visit the initializer, if present, and generate IR for it
//            // if (node.Variables.First().Initializer != null)
//            // {
//            //     var initializer = node.Variables.First().Initializer.Value;
//            //     var value = VisitExpression(initializer);
//            //     builder.BuildStore(value, allocaInst);
//            // }

//            base.VisitVariableDeclaration(node);
//        }

//        public override void VisitIdentifierName(IdentifierNameSyntax node)
//        {
//            base.VisitIdentifierName(node);
//        }
//        public override void VisitAssignmentExpression(AssignmentExpressionSyntax node)
//        {
//            string identifier = ((IdentifierNameSyntax)node.Left).Identifier.ToString();

//            // Find the global variable in the module
//            LLVMValueRef globalVar = module.GetNamedGlobal(identifier);

//            // Generate LLVM IR for the assignment
//            // var valueExpr = (LiteralExpressionSyntax)node.Right;
//            // var value = int.Parse(valueExpr.Token.ValueText);
//            // var llvmValue = LLVMValueRef.CreateConstInt(context.Int32Type, (ulong)value, false);
//            // var builder = context.CreateBuilder();
//            // var entryBlock = builder.InsertBlock;
//            // builder.PositionAtEnd(entryBlock);
//            // builder.CreateStore(llvmValue, globalVar);
//            base.VisitAssignmentExpression(node);
//        }


//        private void GenerateLLVMIRForExpressionStatement(ExpressionStatementSyntax expressionStatement)
//        {
//            // Extract the expression from the expression statement
//            ExpressionSyntax expression = expressionStatement.Expression;

//            // Generate LLVM IR for different types of expressions
//            if (expression is AssignmentExpressionSyntax assignment)
//            {
//                GenerateLLVMIRForAssignmentExpression(assignment);
//            }
//            else if (expression is BinaryExpressionSyntax binary)
//            {
//                GenerateLLVMIRForBinaryExpression(binary);
//            }
//            else if (expression is InvocationExpressionSyntax invocation)
//            {
//                GenerateLLVMIRForInvocationExpression(invocation);
//            }
//            else if (expression is AssignmentExpressionSyntax declaration)
//            {
//                GenerateLLVMIRForAssignmentExpression(declaration);
//            }
//            // Add more cases as needed
//        }

//        private void GenerateLLVMIRForDeclarationExpression(DeclarationExpressionSyntax declaration)
//        {
//            //string methodName = declaration.Expression.ToString(); // Get method name as string
//            //SeparatedSyntaxList<ArgumentSyntax> arguments = declaration.ArgumentList.Arguments; // Get list of argument expressions

//            //// Resolve the method being invoked (e.g., find its LLVM function declaration)
//            //// This step depends on how you represent methods and functions in LLVM IR

//            //// Generate LLVM IR to prepare arguments for the method call
//            //List<LLVMValueRef> llvmArguments = new List<LLVMValueRef>();
//            //foreach (ArgumentSyntax argument in arguments)
//            //{
//            //    LLVMValueRef llvmArgument = GenerateLLVMIRForExpression(argument.Expression);

//            //    // Add the LLVM value corresponding to the argument to the list
//            //    llvmArguments.Add(llvmArgument);

//            //    // Visit each argument expression and generate LLVM IR to get its value
//            //    // Append LLVM value corresponding to the argument to llvmArguments list
//            //}
//            //BuildConsoleWriteLineFunction(methodName, llvmArguments.ToArray());
//            // Generate LLVM IR to call the method with the provided argument
//            //builder.BuildCall2(LLVMTypeRef.Int32, function, [.. llvmArguments]);
//        }

//        private void GenerateLLVMIRForAssignmentExpression(AssignmentExpressionSyntax assignment)
//        {
//            string identifier = ((IdentifierNameSyntax)assignment.Left).Identifier.ToString();
//            LLVMValueRef allocaInst = variableAllocas.FirstOrDefault(v => v.Key == identifier).Value;
//            LLVMValueRef llvmValue = GenerateLLVMIRForExpression(assignment.Right);
//            builder.BuildStore(llvmValue, allocaInst);
//            // Find the alloca instruction corresponding to the variable
//            // Visit the right-hand side expression and generate IR for it
//            // var value = VisitExpression(assignmentExpression.Right);
//        }

//        private void GenerateLLVMIRForBinaryExpression(BinaryExpressionSyntax binary)
//        {
//            // Example: Generate LLVM IR for binary expression
//            // Visit the left-hand side of the binary expression and get its value
//            // Visit the right-hand side of the binary expression and get its value
//            // Generate LLVM IR to perform the binary operation (addition, subtraction, etc.)
//        }

//        private void GenerateLLVMIRForInvocationExpression(InvocationExpressionSyntax invocation)
//        {
//            string methodName = invocation.Expression.ToString(); // Get method name as string
//            SeparatedSyntaxList<ArgumentSyntax> arguments = invocation.ArgumentList.Arguments; // Get list of argument expressions

//            // Resolve the method being invoked (e.g., find its LLVM function declaration)
//            // This step depends on how you represent methods and functions in LLVM IR

//            // Generate LLVM IR to prepare arguments for the method call
//            List<LLVMValueRef> llvmArguments = new List<LLVMValueRef>();
//            foreach (ArgumentSyntax argument in arguments)
//            {
//                LLVMValueRef llvmArgument = GenerateLLVMIRForExpression(argument.Expression);

//                // Add the LLVM value corresponding to the argument to the list
//                llvmArguments.Add(llvmArgument);

//                // Visit each argument expression and generate LLVM IR to get its value
//                // Append LLVM value corresponding to the argument to llvmArguments list
//            }
//            FunctionDeclaration? functionDeclaration = functionDeclarations.FirstOrDefault(f => f.Name == methodName);
//            if (functionDeclaration is not null)
//            {
//                builder.BuildCall2(functionDeclaration.FunctionType, functionDeclaration.Function, llvmArguments.ToArray());
//                return;
//            }
//            throw new Exception("Function is not declared");
//            //else if(methodName == "puts")
//            //{
//            //    BuildConsoleWriteLineFunction(methodName, llvmArguments.ToArray());
//            //}
//            //BuildConsoleWriteLineFunction(methodName, llvmArguments.ToArray());
//            // Generate LLVM IR to call the method with the provided argument
//            //builder.BuildCall2(LLVMTypeRef.Int32, function, [.. llvmArguments]);

//        }

//        private FunctionDeclaration BuildConsoleWriteLineFunction(LLVMTypeRef typeFunc, string methodName, string llvmName)
//        {
//            // Define the function signature: void Console.WriteLine(string)
//            LLVMTypeRef[] parameterTypes = new LLVMTypeRef[] { LLVMTypeRef.CreatePointer(context.Int8Type, 0) }; // Pointer to string
//            LLVMTypeRef functionType = LLVMTypeRef.CreateFunction(typeFunc, parameterTypes);

//            // Add the function to the module
//            //Delegate printDelegate = new Print(Console.WriteLine);
//            LLVMValueRef function = module.AddFunction(llvmName, functionType);
//            //nint pointerToCSharpPrintFunction = Marshal.GetFunctionPointerForDelegate(printDelegate);
//            //function.Linkage = LLVMLinkage.LLVMExternalLinkage;
//            //engine.AddGlobalMapping(function, pointerToCSharpPrintFunction);

//            //builder.BuildCall2(functionType, function, arguments);
//            //var putsRetTy = context.VoidType;
//            //var putsParamTys = new LLVMTypeRef[] {
//            //    LLVMTypeRef.CreatePointer(context.Int8Type, 0)
//            //};
//            //var putsFnTy = LLVMTypeRef.CreateFunction(putsRetTy, putsParamTys);
//            //var putsFn = module.AddFunction("puts", putsFnTy);
//            //var message = builder.BuildGlobalStringPtr("Hello, World!");
//            // Return the LLVM function declaration

//            return new FunctionDeclaration
//            {
//                Name = methodName,
//                Function = function,
//                FunctionType = functionType,
//            };
//        }

//        private LLVMValueRef GenerateLLVMIRForExpression(ExpressionSyntax expression)
//        {
//            if (expression is LiteralExpressionSyntax literalExpression)
//            {
//                if (literalExpression.IsKind(SyntaxKind.StringLiteralExpression))
//                {
//                    string value = literalExpression.Token.ValueText;

//                    // Generate LLVM IR to create a global string pointer
//                    return builder.BuildGlobalStringPtr(value);
//                }
//                else if (literalExpression.IsKind(SyntaxKind.NumericLiteralExpression))
//                {
//                    string valueText = literalExpression.Token.ValueText;
//                    long value = long.Parse(valueText); // Parse as long to handle larger values

//                    // Determine the appropriate LLVM integer type based on the size of the value
//                    LLVMTypeRef llvmType;
//                    if (value >= byte.MinValue && value <= byte.MaxValue)
//                    {
//                        llvmType = context.Int8Type;
//                    }
//                    else if (value >= short.MinValue && value <= short.MaxValue)
//                    {
//                        llvmType = context.Int16Type;
//                    }
//                    else if (value >= int.MinValue && value <= int.MaxValue)
//                    {
//                        llvmType = context.Int32Type;
//                    }
//                    else
//                    {
//                        llvmType = context.Int64Type;
//                    }

//                    // Generate LLVM IR to create a constant integer value
//                    return LLVMValueRef.CreateConstInt(llvmType, (ulong)value, false);
//                }
//            }
//            else if (expression is IdentifierNameSyntax identifierName)
//            {
//                if (identifierName.IsKind(SyntaxKind.IdentifierName))
//                {
//                    return variableAllocas[identifierName.Identifier.ValueText];
//                }
//            }
//            // else if(expression is AssignmentExpressionSyntax assignmentExpression)
//            // {                
//            //     if (assignmentExpression.IsKind(SyntaxKind.IdentifierName))
//            //     {
//            //         return variableAllocas[assignmentExpression.Identifier.ValueText];
//            //     }
//            // }

//            return new LLVMValueRef();
//        }

//        // Method to generate LLVM IR for a return statement
//        private void GenerateLLVMIRForReturnStatement(ReturnStatementSyntax returnStatement)
//        {
//            // Add logic to generate LLVM IR for the return statement
//            // Example:
//            // Visit return expression and generate LLVM IR for the return value
//            // Visit(returnStatement.Expression);
//            // Generate return instruction
//            // LLVM.BuildRet(_builder, returnValue);
//        }
//        public override void VisitDeclarationExpression(DeclarationExpressionSyntax node)
//        {
//            base.VisitDeclarationExpression(node);
//        }

//        public override void VisitMethodDeclaration(MethodDeclarationSyntax node)
//        {
//            // Generate LLVM IR for method declarations
//            // Example: Generate a function in LLVM IR for each method
//            string methodName = node.Identifier.ValueText;
//            LLVMTypeRef returnType = LLVMTypeRef.Void; // Example return type
//            LLVMTypeRef[] paramTypes = new LLVMTypeRef[] { };
//            LLVMTypeRef functionType = LLVMTypeRef.CreateFunction(returnType, paramTypes);
//            LLVMValueRef function = module.AddFunction(methodName.ToLower(), functionType);


//            bool returneType = node.ReturnType is PredefinedTypeSyntax predefinedType &&
//                                predefinedType.Keyword.IsKind(SyntaxKind.VoidKeyword);
//            // Generate code for method body here


//            LLVMBasicBlockRef basicBlockRef = function.AppendBasicBlock("entry");
//            builder.PositionAtEnd(basicBlockRef);
//            currentBlock = basicBlockRef;
//            //FunctionDeclaration functionDeclaration = BuildConsoleWriteLineFunction(methodName);
//            FunctionDeclaration functionDeclaration = new FunctionDeclaration()
//            {
//                Name = methodName,
//                Function = function,
//                FunctionType = functionType,
//            };
//            functionDeclarations.Add(functionDeclaration);
//            foreach (StatementSyntax statement in node.Body.Statements)
//            {
//                GenerateLLVMIRForStatement(statement);
//            }
//            if (returneType)
//            {
//                builder.BuildRetVoid();
//            }
//            base.VisitMethodDeclaration(node);
//        }
//        private void VisitLocalDeclaration(LocalDeclarationStatementSyntax node)
//        {
//            LLVMTypeRef llvmType = context.Int32Type; // Assuming int32 type for simplicity
//            if (node.Declaration.Type is PredefinedTypeSyntax p && p.Keyword.IsKind(SyntaxKind.IntKeyword))
//            {
//                llvmType = context.Int32Type;
//            }
//            else if (node.Declaration.Type is PredefinedTypeSyntax s && s.Keyword.IsKind(SyntaxKind.StringKeyword))
//            {
//                llvmType = LLVMTypeRef.CreatePointer(context.Int8Type, 0);
//            }
//            foreach (VariableDeclaratorSyntax variable in node.Declaration.Variables)
//            {
//                string identifier = variable.Identifier.ValueText;

//                // Allocate memory for the variable on the stack
//                LLVMValueRef allocaInst = builder.BuildAlloca(llvmType, identifier);
//                variableAllocas.Add(identifier, allocaInst);
//                // Visit the initializer, if present, and generate IR for it
//                if (variable.Initializer != null)
//                {

//                    LLVMValueRef llvmValue = GenerateLLVMIRForExpression(variable.Initializer.Value);
//                    builder.BuildStore(llvmValue, allocaInst);
//                    // if(((LiteralExpressionSyntax)variable.Right).IsKind(SyntaxKind.NumericLiteralExpression))
//                    // {

//                    // }
//                    // var value = VisitExpression(variable.Initializer.Value);
//                    // builder.BuildStore(value, allocaInst);
//                }
//            }
//        }
//    }


//    public class CsCompiler
//    {
//        private static void Print(string s)
//        {
//            Console.WriteLine(s);
//        }

//        private static string? Read()
//        {
//            return Console.ReadLine();
//        }

//        public CsCompiler(string code)
//        {
//            LLVM.InitializeAllTargetInfos();
//            LLVM.InitializeAllTargets();
//            LLVM.InitializeAllTargetMCs();
//            LLVM.InitializeAllAsmParsers();
//            LLVM.InitializeAllAsmPrinters();
//            SyntaxTree tree = CSharpSyntaxTree.ParseText(code);
//            CompilationUnitSyntax? root = tree.GetRoot() as CompilationUnitSyntax;

//            // Create LLVM module
//            LLVMModuleRef module = LLVMModuleRef.CreateWithName("module");
//            LLVMContextRef context = LLVMContextRef.Create();
//            LLVMExecutionEngineRef engine = module.CreateExecutionEngine();
//            LLVMBuilderRef builder = context.CreateBuilder();
//            // Generate LLVM IR for each method declaration
//            MySyntaxWalker walker = new MySyntaxWalker(context, engine, module, builder);
//            walker.Visit(root);

//            //LLVMTypeRef[] parameterTypes = new LLVMTypeRef[] { LLVMTypeRef.CreatePointer(LLVMTypeRef.Int8, 0) }; // Pointer to string
//            //LLVMTypeRef functionType = LLVMTypeRef.CreateFunction(LLVMTypeRef.Void, parameterTypes, false);

//            //// Add the function to the module
//            //Delegate printDelegate = new Print(Console.WriteLine);
//            //LLVMValueRef function = module.AddFunction(nameof(Print), functionType);
//            //nint pointerToCSharpPrintFunction = Marshal.GetFunctionPointerForDelegate(printDelegate);
//            //function.Linkage = LLVMLinkage.LLVMExternalLinkage;
//            //engine.AddGlobalMapping(function, pointerToCSharpPrintFunction);

//            //builder.BuildCall2(LLVMTypeRef.Void, function, [builder.BuildGlobalStringPtr("asdasd")]);



//            //var putsRetTy = context.VoidType;
//            //var putsParamTys = new LLVMTypeRef[] {
//            //    LLVMTypeRef.CreatePointer(context.Int8Type, 0)
//            //};

//            //var putsFnTy = LLVMTypeRef.CreateFunction(putsRetTy, putsParamTys);
//            //var putsFn = module.AddFunction("puts", putsFnTy);

//            //// Create the main function
//            //var mainRetTy = context.VoidType;
//            //var mainParamTys = new LLVMTypeRef[] { };
//            //var mainFnTy = LLVMTypeRef.CreateFunction(mainRetTy, mainParamTys);
//            //var mainFn = module.AddFunction("main", mainFnTy);
//            //var mainBlock = mainFn.AppendBasicBlock("entry");

//            //// Create the body of the main function
//            //builder.PositionAtEnd(mainBlock);
//            //var message = builder.BuildGlobalStringPtr("Hello, World!");
//            //builder.BuildCall2(putsFnTy, putsFn, new LLVMValueRef[] { message }, "");
//            //builder.BuildRetVoid();

//            //            Console.WriteLine($"LLVM IR\n=========\n{module}");

//            //            // Initialize LLVM
//            //            LLVM.InitializeAllTargetInfos();
//            //            LLVM.InitializeAllTargets();
//            //            LLVM.InitializeAllTargetMCs();
//            //            LLVM.InitializeAllAsmParsers();
//            //            LLVM.InitializeAllAsmPrinters();

//            string triple = LLVMTargetRef.DefaultTriple;

//            //            Console.WriteLine($"Targeting {triple}");

//            //            // Create the target machine
//            LLVMTargetRef target = LLVMTargetRef.GetTargetFromTriple(triple);
//            LLVMTargetMachineRef targetMachine = target.CreateTargetMachine(
//                triple, "generic", "",
//                LLVMCodeGenOptLevel.LLVMCodeGenLevelNone,
//                LLVMRelocMode.LLVMRelocDefault,
//                LLVMCodeModel.LLVMCodeModelDefault);

//            module.Dump();

//            string objectFilePath = "main.obj";
//            targetMachine.EmitToFile(module, objectFilePath, LLVMCodeGenFileType.LLVMObjectFile);
//            string executableFilePath = "output.exe";
//            string linkCommand = $"clang {objectFilePath} -o {executableFilePath}";

//            Process process = new Process();
//            process.StartInfo.FileName = "clang"; // Use "cmd" on Windows
//            process.StartInfo.ArgumentList.Add(objectFilePath); // Wrap command in quotes to handle arguments with spaces
//            process.StartInfo.ArgumentList.Add("-o"); // Wrap command in quotes to handle arguments with spaces
//            process.StartInfo.ArgumentList.Add(executableFilePath); // Wrap command in quotes to handle arguments with spaces

//            process.Start();

//            // Display standard output and standard error
//            //engine.Dispose();
//            //builder.Dispose();
//            //context.Dispose();
//            //module.Dispose();
//        }
//    }

//    public class FunctionDeclaration
//    {
//        public required string Name { get; set; }
//        public LLVMTypeRef FunctionType { get; set; }
//        public LLVMValueRef Function { get; set; }
//    }
//}