using LLVMSharp.Interop;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CSCompiler.Core
{
    public class IRGenerator : CSharpSyntaxWalker
    {
        private readonly LLVMModuleRef _module;
        private readonly LLVMContextRef _context;
        private readonly LLVMExecutionEngineRef _engine;
        private readonly LLVMBuilderRef _builder;
        private LLVMBasicBlockRef _currentBlock;
        private readonly Dictionary<string, LLVMValueRef> _variableAllocas = new();
        private readonly List<FunctionDeclaration> _functionDeclarations = new();

        public IRGenerator()
        {
            _context = LLVMContextRef.Create();
            _module = LLVMModuleRef.CreateWithName("module");
            _engine = _module.CreateExecutionEngine();
            _builder = _context.CreateBuilder();

            // Initialize built-in functions like Print, PrintLine, etc.
            InitializeBuiltInFunctions();
        }

        public LLVMModuleRef GenerateIR(CompilationUnitSyntax? root)
        {
            // Walk the syntax tree and generate LLVM IR
            Visit(root);
            _module.Dump(); // Optional: Dump generated LLVM IR
            return _module;
        }

        private void InitializeBuiltInFunctions()
        {
            _functionDeclarations.Add(BuildFunction("Printf", _context.VoidType, "printf"));
            //_functionDeclarations.Add(BuildFunction("PrintLine", _context.VoidType, "puts"));
            _functionDeclarations.Add(BuildFunction("exit", _context.VoidType, "exit"));
        }

        private FunctionDeclaration BuildFunction(string name, LLVMTypeRef returnType, string llvmName)
        {
            LLVMTypeRef[] parameterTypes = { LLVMTypeRef.CreatePointer(_context.Int8Type, 0), LLVMTypeRef.CreatePointer(_context.Int8Type, 0) }; // String argument
            LLVMTypeRef functionType = LLVMTypeRef.CreateFunction(returnType, parameterTypes);
            LLVMValueRef function = _module.AddFunction(llvmName, functionType);

            return new FunctionDeclaration
            {
                Name = name,
                Function = function,
                FunctionType = functionType,
            };
        }

        public string EmitObjectFile(LLVMModuleRef module)
        {
            string triple = LLVMTargetRef.DefaultTriple;
            LLVMTargetRef target = LLVMTargetRef.GetTargetFromTriple(triple);

            LLVMTargetMachineRef targetMachine = target.CreateTargetMachine(
                triple, "generic", "",
                LLVMCodeGenOptLevel.LLVMCodeGenLevelNone,
                LLVMRelocMode.LLVMRelocDefault,
                LLVMCodeModel.LLVMCodeModelDefault
            );

            // Emit object file
            string objectFilePath = "main.obj";
            targetMachine.EmitToFile(module, objectFilePath, LLVMCodeGenFileType.LLVMObjectFile);
            return objectFilePath;
        }

        public override void VisitMethodDeclaration(MethodDeclarationSyntax node)
        {
            string methodName = node.Identifier.ValueText;
            LLVMTypeRef returnType = LLVMTypeRef.Void; // Defaulting to void, can be modified for other types
            LLVMTypeRef[] paramTypes = [];
            LLVMTypeRef functionType = LLVMTypeRef.CreateFunction(returnType, paramTypes);
            LLVMValueRef function = _module.AddFunction(methodName.ToLower(), functionType);

            LLVMBasicBlockRef basicBlock = function.AppendBasicBlock("entry");
            _currentBlock = basicBlock;
            _builder.PositionAtEnd(basicBlock);

            // Register the function in the function list
            _functionDeclarations.Add(new FunctionDeclaration
            {
                Name = methodName,
                Function = function,
                FunctionType = functionType,
            });

            // Generate IR for each statement in the method body
            foreach (StatementSyntax statement in node.Body.Statements)
            {
                GenerateIRForStatement(statement, function);
            }

            // Finalize the function with a return
            //_builder.BuildRetVoid();
            base.VisitMethodDeclaration(node);
        }

        private void GenerateIRForStatement(StatementSyntax statement, LLVMValueRef fn)
        {
            if (statement is ExpressionStatementSyntax expressionStatement)
            {
                GenerateIRForExpressionStatement(expressionStatement);
            }
            else if (statement is ReturnStatementSyntax returnStatement)
            {
                GenerateIRForReturnStatement(returnStatement);
            }
            else if (statement is LocalDeclarationStatementSyntax localDeclaration)
            {
                VisitLocalDeclaration(localDeclaration);
            }
            else if (statement is IfStatementSyntax ifStatementSyntax)
            {
                GenerateIrForIfStatement(ifStatementSyntax, fn);
            }
            else if (statement is WhileStatementSyntax whileStatementSyntax)
            {
                GenerateIrForWhileStatement(whileStatementSyntax, fn);
            }
            else if (statement is ForStatementSyntax forStatementSyntax)
            {
                GenerateIrForForStatement(forStatementSyntax, fn);
            }
            else if (statement is ForEachStatementSyntax foreachStatementSyntax)
            {
                GenerateIrForForeachStatement(foreachStatementSyntax, fn);
            }
            else if (statement is BlockSyntax blockSytnax)
            {
                GenerateIRForBlock(blockSytnax, fn);
            }
        }

        private void GenerateIrForForeachStatement(ForEachStatementSyntax foreachStatementSyntax, LLVMValueRef fn)
        {
            throw new NotImplementedException();
        }

        private void GenerateIrForForStatement(ForStatementSyntax forStatementSyntax, LLVMValueRef fn)
        {
            // Create basic blocks
            LLVMBasicBlockRef initBlock = LLVMBasicBlockRef.AppendInContext(_context, fn, "for_init");
            LLVMBasicBlockRef conditionBlock = LLVMBasicBlockRef.AppendInContext(_context, fn, "for_condition");
            LLVMBasicBlockRef bodyBlock = LLVMBasicBlockRef.AppendInContext(_context, fn, "for_body");
            LLVMBasicBlockRef iterationBlock = LLVMBasicBlockRef.AppendInContext(_context, fn, "for_iteration");
            LLVMBasicBlockRef mergeBlock = LLVMBasicBlockRef.AppendInContext(_context, fn, "for_merge");

            // Start with the initialization block
            _builder.BuildBr(initBlock);
            _builder.PositionAtEnd(initBlock);

            // Generate the initialization statement(s)
            if (forStatementSyntax.Declaration is not null)
            {
                foreach (VariableDeclaratorSyntax declaration in forStatementSyntax.Declaration.Variables)
                {
                    GenerateIRForLocalDeclaration(declaration);
                }
            }

            // Jump to the condition block
            _builder.BuildBr(conditionBlock);

            // Start the condition block
            _builder.PositionAtEnd(conditionBlock);

            // Generate IR for the condition expression (if any)
            if (forStatementSyntax.Condition is not null)
            {
                LLVMValueRef conditionValue = GenerateIRForExpression(forStatementSyntax.Condition);
                // Generate the conditional branch based on the condition
                _builder.BuildCondBr(conditionValue, bodyBlock, mergeBlock);
            }
            else
            {
                // No condition means an infinite loop, always branch to the body
                _builder.BuildBr(bodyBlock);
            }

            // Start the body block
            _builder.PositionAtEnd(bodyBlock);

            // Generate IR for the statements in the body of the for loop
            GenerateIRForStatement(forStatementSyntax.Statement, fn);

            // Jump to the iteration block after the body
            _builder.BuildBr(iterationBlock);

            // Start the iteration block
            _builder.PositionAtEnd(iterationBlock);

            // Generate IR for the iteration expression(s)
            foreach (ExpressionSyntax incrementor in forStatementSyntax.Incrementors)
            {
                GenerateIRForExpression(incrementor);
            }

            // Jump back to the condition block
            _builder.BuildBr(conditionBlock);

            // Finalize the merge block
            _builder.PositionAtEnd(mergeBlock);
        }

        private void GenerateIRForLocalDeclaration(VariableDeclaratorSyntax declaration)
        {
            // Extract the variable name
            string variableName = declaration.Identifier.ValueText;

            // Determine the variable type from the enclosing context (typically from the parent local declaration statement)
            LLVMTypeRef variableType = GetLLVMType(declaration.Parent as VariableDeclarationSyntax);

            // Allocate space for the variable in the function's stack frame
            LLVMValueRef alloca = _builder.BuildAlloca(variableType, variableName);

            // Store the allocated variable in a map for later access (if you're using a global map)
            _variableAllocas[variableName] = alloca;

            // If there's an initializer, generate IR for it
            if (declaration.Initializer is not null)
            {
                // Generate the initial value IR
                LLVMValueRef initValue = GenerateIRForExpression(declaration.Initializer.Value);
                // Store the initial value in the allocated space
                _builder.BuildStore(initValue, alloca);
            }
        }


        private LLVMTypeRef GetLLVMType(VariableDeclarationSyntax localDeclaration)
        {
            // Assuming that we have only simple types for now
            if (localDeclaration.Type is PredefinedTypeSyntax predefinedType)
            {
                return predefinedType.Keyword.Kind() switch
                {
                    SyntaxKind.IntKeyword => _context.Int32Type,    // Assuming 32-bit integers
                    SyntaxKind.LongKeyword => _context.Int64Type,    // Assuming 32-bit integers
                    SyntaxKind.StringKeyword => LLVMTypeRef.CreatePointer(_context.Int8Type, 0), // Strings as pointers
                                                                                                 // Add other types as necessary
                    _ => throw new NotSupportedException($"Type {predefinedType.Keyword.ValueText} is not supported."),
                };
            }
            else if (localDeclaration.Type is ArrayTypeSyntax arrayTypeSyntax)
            {
                switch (arrayTypeSyntax.Kind())
                {
                    case SyntaxKind.ArrayType:
                        // Get the element type of the array
                        TypeSyntax elementType = arrayTypeSyntax.ElementType;

                        // Get the LLVM type for the element type
                        LLVMTypeRef llvmElementType = GetLLVMType(elementType);

                        // Optionally: Handle array size if specified (for now, we'll just use 0 for an unknown size)

                        return llvmElementType;
                        uint rank = (uint)arrayTypeSyntax.RankSpecifiers.Count;
                        // Return the LLVM array type
                        return LLVMTypeRef.CreateArray(llvmElementType, rank);
                    default:
                        throw new NotSupportedException($"Type {arrayTypeSyntax.Kind()} is not supported.");
                }
            }
            throw new NotSupportedException("Unsupported type declaration.");
        }

        private LLVMTypeRef GetLLVMType(TypeSyntax elementType)
        {
            if (elementType is PredefinedTypeSyntax predefinedTypeSyntax)
            {
                return predefinedTypeSyntax.Keyword.Kind() switch
                {
                    SyntaxKind.IntKeyword => _context.Int32Type,
                    _ => throw new NotSupportedException($"Type {predefinedTypeSyntax.Kind()} is not supported."),
                };
            }
            throw new NotSupportedException($"Type {elementType.Kind()} is not supported.");
        }

        private void GenerateIrForWhileStatement(WhileStatementSyntax whileStatementSyntax, LLVMValueRef fn)
        {
            // Create basic blocks
            LLVMBasicBlockRef conditionBlock = LLVMBasicBlockRef.AppendInContext(_context, fn, "while_condition");
            LLVMBasicBlockRef bodyBlock = LLVMBasicBlockRef.AppendInContext(_context, fn, "while_body");
            LLVMBasicBlockRef mergeBlock = LLVMBasicBlockRef.AppendInContext(_context, fn, "while_merge");

            // Jump to the condition block from the function entry or previous code
            _builder.BuildBr(conditionBlock);

            // Start the condition block
            _builder.PositionAtEnd(conditionBlock);

            // Generate IR for the condition expression
            LLVMValueRef conditionValue = GenerateIRForExpression(whileStatementSyntax.Condition);

            // Generate the conditional branch
            _builder.BuildCondBr(conditionValue, bodyBlock, mergeBlock);

            // Start the body block
            _builder.PositionAtEnd(bodyBlock);

            // Generate IR for the statements in the body of the while loop
            GenerateIRForStatement(whileStatementSyntax.Statement, fn);

            // After the body, we need to jump back to the condition block
            _builder.BuildBr(conditionBlock);

            // Finalize the merge block
            _builder.PositionAtEnd(mergeBlock);
        }


        private void GenerateIRForBlock(BlockSyntax blockSyntax, LLVMValueRef fn)
        {
            foreach (StatementSyntax statement in blockSyntax.Statements)
            {
                GenerateIRForStatement(statement, fn); // Recursively generate IR for each statement in the block
            }
        }

        private void GenerateIrForIfStatement(IfStatementSyntax ifStatementSyntax, LLVMValueRef fn)
        {
            // Generate IR for the condition expression
            LLVMValueRef conditionValue = GenerateIRForExpression(ifStatementSyntax.Condition);

            // Create the basic blocks for the if statement
            LLVMBasicBlockRef thenBlock = LLVMBasicBlockRef.AppendInContext(_context, fn, "then");
            LLVMBasicBlockRef elseBlock = LLVMBasicBlockRef.AppendInContext(_context, fn, "else");
            LLVMBasicBlockRef mergeBlock = LLVMBasicBlockRef.AppendInContext(_context, fn, "if_merge");
            // Position the builder at the end of the current block before branching
            //_builder.PositionAtEnd(_currentBlock);

            //// Generate the conditional branch
            _builder.BuildCondBr(conditionValue, thenBlock, elseBlock);

            // Generate the "then" block
            _builder.PositionAtEnd(thenBlock);
            GenerateIRForStatement(ifStatementSyntax.Statement, fn); // Generate the statements in the "then" block
            _builder.BuildBr(mergeBlock); // Jump to the merge block after the "then" block

            // Generate the "else" block if it exists
            if (ifStatementSyntax.Else != null)
            {
                _builder.PositionAtEnd(elseBlock);
                GenerateIRForStatement(ifStatementSyntax.Else.Statement, fn); // Generate the statements in the "else" block
                _builder.BuildBr(mergeBlock); // Jump to the merge block after the "else" block
            }
            else
            {
                _builder.PositionAtEnd(elseBlock);
                _builder.BuildBr(mergeBlock); // If no "else", jump to the merge block
            }

            // Finalize the merge block
            _builder.PositionAtEnd(mergeBlock);
        }

        private void GenerateIRForExpressionStatement(ExpressionStatementSyntax expressionStatement)
        {
            ExpressionSyntax expression = expressionStatement.Expression;

            if (expression is AssignmentExpressionSyntax assignment)
            {
                GenerateIRForAssignmentExpression(assignment);
            }
            else if (expression is InvocationExpressionSyntax invocation)
            {
                GenerateIRForInvocationExpression(invocation);
            }
            else if (expression is PostfixUnaryExpressionSyntax postfixUnaryExpressionSyntax)
            {
                GenerateIRForPostfixUnaryExpression(postfixUnaryExpressionSyntax);
            }
        }

        private void GenerateIRForPostfixUnaryExpression(PostfixUnaryExpressionSyntax postfixUnaryExpressionSyntax)
        {
            // Retrieve the operand (the variable being incremented or decremented)
            IdentifierNameSyntax? operand = postfixUnaryExpressionSyntax.Operand as IdentifierNameSyntax;
            if (operand == null)
            {
                throw new NotSupportedException("Only identifier operands are supported in postfix unary expressions.");
            }

            // Get the variable name
            string identifier = operand.Identifier.ValueText;

            // Load the pointer value for the variable
            LLVMValueRef pointerValue = _variableAllocas[identifier];

            // Load the current value from memory
            LLVMValueRef loadedValue = _builder.BuildLoad2(pointerValue.TypeOf, pointerValue, "load");

            // Determine the operation type (++ or --)
            LLVMValueRef resultValue;
            if (postfixUnaryExpressionSyntax.OperatorToken.IsKind(SyntaxKind.PlusPlusToken))
            {
                // Increment operation (++)
                LLVMValueRef increment = LLVMValueRef.CreateConstInt(_context.Int32Type, 1, false);
                resultValue = _builder.BuildAdd(loadedValue, increment, "increment");
            }
            else if (postfixUnaryExpressionSyntax.OperatorToken.IsKind(SyntaxKind.MinusMinusToken))
            {
                // Decrement operation (--)
                LLVMValueRef decrement = LLVMValueRef.CreateConstInt(_context.Int32Type, 1, false);
                resultValue = _builder.BuildSub(loadedValue, decrement, "decrement");
            }
            else
            {
                throw new NotSupportedException($"Unsupported postfix operation: {postfixUnaryExpressionSyntax.OperatorToken}");
            }

            // Store the result back into memory (since it's a postfix operation, we must update the variable)
            _builder.BuildStore(resultValue, pointerValue);

            // Optionally, you can return the original value (postfix returns the value before the operation)
            // In this case, you might want to store this in a temporary variable if needed for further use.
        }

        private void GenerateIRForAssignmentExpression(AssignmentExpressionSyntax assignment)
        {
            string identifier = ((IdentifierNameSyntax)assignment.Left).Identifier.ValueText;
            LLVMValueRef allocaInst = _variableAllocas[identifier];
            LLVMValueRef llvmValue = GenerateIRForExpression(assignment.Right);
            _builder.BuildStore(llvmValue, allocaInst);
        }

        private void GenerateIRForInvocationExpression(InvocationExpressionSyntax invocation)
        {
            string methodName = invocation.Expression.ToString(); // Get method name as string
            SeparatedSyntaxList<ArgumentSyntax> arguments = invocation.ArgumentList.Arguments; // Get list of argument expressions

            // Resolve the method being invoked (e.g., find its LLVM function declaration)
            List<LLVMValueRef> llvmArguments = new List<LLVMValueRef>();

            // Check if we're calling printf or puts
            bool isPrintfCall = (methodName == "Print" || methodName == "PrintLine") && arguments.Count > 0;
            //bool isPutsCall = methodName == "PrintLine" && arguments.Count == 1; // Assuming PrintLine corresponds to puts

            foreach (ArgumentSyntax argument in arguments)
            {
                LLVMValueRef llvmArgument = GenerateIRForExpression(argument.Expression);

                //if (methodName == "Print")
                //{
                //    LLVMValueRef formatString = CreateIntegerFormatStringNewLine(); // Generate the format string
                //    llvmArguments.Add(formatString); // Add format string as the first argument
                //}
                //else if(methodName == "PrintLine")
                //{
                //    LLVMValueRef formatString = CreateIntegerFormatStringNewLine(); // Generate the format string
                //    llvmArguments.Add(formatString); // Add format string as the first argument
                //}
                llvmArguments.Add(llvmArgument);
                //else if (isPutsCall)
                //{
                //    // For puts, just add the string pointer directly
                //    llvmArguments.Add(llvmArgument); // llvmArgument should be a pointer to a string
                //}
            }

            // Resolve the LLVM function declaration based on methodName
            FunctionDeclaration? functionDeclaration = _functionDeclarations.FirstOrDefault(f => f.Name == methodName);
            if (functionDeclaration is not null)
            {
                // Call the LLVM function with the generated arguments
                _builder.BuildCall2(functionDeclaration.FunctionType, functionDeclaration.Function, llvmArguments.ToArray());
                return;
            }
            throw new Exception("Function is not declared");

        }

        private LLVMValueRef GenerateIRForExpression(ExpressionSyntax expression, bool indexAccesing = false)
        {
            if (expression is LiteralExpressionSyntax literalExpression)
            {
                if (literalExpression.IsKind(SyntaxKind.StringLiteralExpression))
                {
                    // Return a pointer to the global string
                    string value = literalExpression.Token.ValueText;
                    return _builder.BuildGlobalStringPtr(value);  // Returns a ptr type
                }
                else if (literalExpression.IsKind(SyntaxKind.NumericLiteralExpression))
                {
                    long value = long.Parse(literalExpression.Token.ValueText);
                    // Generate a constant integer value (i32)
                    return LLVMValueRef.CreateConstInt(_context.Int32Type, (ulong)value, false);
                }

                if (literalExpression.IsKind(SyntaxKind.TrueLiteralExpression))
                {
                    return LLVMValueRef.CreateConstInt(_context.Int1Type, 1, false); // True
                }
                else if (literalExpression.IsKind(SyntaxKind.FalseLiteralExpression))
                {
                    return LLVMValueRef.CreateConstInt(_context.Int1Type, 0, false); // False
                }
            }
            else if (expression is PostfixUnaryExpressionSyntax postfixUnaryExpressionSyntax)
            {
                // Retrieve the operand (the variable being incremented or decremented)
                ExpressionSyntax operand = postfixUnaryExpressionSyntax.Operand;

                // Generate IR for the operand to get its pointer in memory
                LLVMValueRef pointerValue = _variableAllocas[(operand as IdentifierNameSyntax).Identifier.ValueText];

                // Load the current value from memory
                LLVMValueRef loadedValue = _builder.BuildLoad2(pointerValue.TypeOf, pointerValue, "load");

                // Determine the operation type (++ or --)
                LLVMValueRef resultValue;
                if (postfixUnaryExpressionSyntax.OperatorToken.IsKind(SyntaxKind.PlusPlusToken))
                {
                    // Increment operation (++)
                    LLVMValueRef increment = LLVMValueRef.CreateConstInt(_context.Int32Type, 1, false);
                    resultValue = _builder.BuildAdd(loadedValue, increment, "increment");
                }
                else if (postfixUnaryExpressionSyntax.OperatorToken.IsKind(SyntaxKind.MinusMinusToken))
                {
                    // Decrement operation (--)
                    LLVMValueRef decrement = LLVMValueRef.CreateConstInt(_context.Int32Type, 1, false);
                    resultValue = _builder.BuildSub(loadedValue, decrement, "decrement");
                }
                else
                {
                    throw new NotSupportedException($"Unsupported postfix operation: {postfixUnaryExpressionSyntax.OperatorToken}");
                }

                // Store the result back into memory (since it's a postfix operation, we must update the variable)
                _builder.BuildStore(resultValue, pointerValue);

                // Return the original value (postfix returns the value before the operation)
                return loadedValue;

            }
            else if (expression is BinaryExpressionSyntax binaryExpression)
            {
                // Handle binary expressions like "i < 10"
                LLVMValueRef leftValue = GenerateIRForExpression(binaryExpression.Left);
                LLVMValueRef rightValue = GenerateIRForExpression(binaryExpression.Right);

                // Handle "less than" operator (can extend for other operators)
                if (binaryExpression.IsKind(SyntaxKind.LessThanExpression))
                {
                    // Perform an integer comparison, signed less than (LLVMIntSLT)
                    return _builder.BuildICmp(LLVMIntPredicate.LLVMIntSLT, leftValue, rightValue, "cmp_less_than");
                }
            }
            else if (expression is IdentifierNameSyntax identifierName)
            {
                // Load the pointer value for the variable
                LLVMValueRef pointerValue = _variableAllocas[identifierName.Identifier.ValueText];
                // Load the value at that pointer
                //return pointerValue;
                if (indexAccesing)
                {
                    return pointerValue;
                }
                return _builder.BuildLoad2(_context.Int32Type, pointerValue, identifierName.Identifier.ValueText); // Ensure correct loading
            }
            else if (expression is ElementAccessExpressionSyntax elementAccessExpressionSyntax)
            {
                // The expression being indexed (e.g., `nums` in `nums[0]`).
                ExpressionSyntax arrayExpression = elementAccessExpressionSyntax.Expression;
                // The index expression (e.g., `0` in `nums[0]`).
                ExpressionSyntax? indexExpression = elementAccessExpressionSyntax.ArgumentList.Arguments.FirstOrDefault()?.Expression;

                // Generate the LLVM IR for the array or collection being accessed.
                // You will need to get the reference to the array variable here.
                LLVMValueRef arrayPointer = GenerateIRForExpression(arrayExpression, true); // This would visit the array variable like `nums`.

                // Generate the LLVM IR for the index.
                LLVMValueRef indexValue = GenerateIRForExpression(indexExpression); // This would visit the index expression (like `0`).

                // Now you can generate the GEP (GetElementPtr) for accessing the array element at the specified index.
                // In LLVM IR, you'd use a GEP instruction to calculate the address of `nums[0]`.
                LLVMValueRef elementPointer = _builder.BuildInBoundsGEP2(indexValue.TypeOf, arrayPointer, new[] { indexValue }, "elementPtr");

                // After you have the element pointer, you can load it if you're reading, or store to it if writing.

                return _builder.BuildLoad2(arrayPointer.TypeOf, elementPointer, "loadElement"); // Ensure correct loading
            }
            return new LLVMValueRef(); // Return an empty value if no valid expression is found
        }

        private LLVMTypeRef GetLLVMTypeFromElement(CollectionElementSyntax element)
        {
            switch (element.Kind())
            {
                case SyntaxKind.StringLiteralExpression:
                    return LLVMTypeRef.CreatePointer(_context.Int8Type, 0); // Pointer type for strings

                case SyntaxKind.NumericLiteralExpression:
                    // If the identifier has a predefined type, return that type.
                    return _context.Int32Type; // Default, you might want to handle it differently.

                // Handle other cases as needed
                default:
                    throw new NotSupportedException($"Element type {element.GetType().Name} is not supported in collection.");
            }
        }


        private LLVMValueRef CreateIntegerFormatString()
        {
            // Create a constant format string for integers
            string format = "%d"; // Format specifier for integers
            return _builder.BuildGlobalStringPtr(format);
        }
        private LLVMValueRef CreateIntegerFormatStringNewLine()
        {
            // Create a constant format string for integers
            string format = "%d\n"; // Format specifier for integers
            return _builder.BuildGlobalStringPtr(format);
        }

        private void VisitLocalDeclaration(LocalDeclarationStatementSyntax node)
        {
            LLVMTypeRef llvmType = GetLLVMType(node.Declaration); // Default to int32
            if (node.Declaration.Type is ArrayTypeSyntax)
            {
                foreach (VariableDeclaratorSyntax variable in node.Declaration.Variables)
                {
                    string identifier = variable.Identifier.ValueText;
                    if (variable.Initializer is not null)
                    {
                        LLVMValueRef llvmValue = GenerateIRForCollectionExpression(variable.Initializer.Value, llvmType);
                        _variableAllocas.Add(identifier, llvmValue);
                        //_builder.BuildStore(llvmValue, allocaInst);
                    }
                    //LLVMValueRef allocaInst = _builder.BuildAlloca(llvmType, identifier);
                }
                return;
            }
            foreach (VariableDeclaratorSyntax variable in node.Declaration.Variables)
            {
                string identifier = variable.Identifier.ValueText;
                LLVMValueRef allocaInst = _builder.BuildAlloca(llvmType, identifier);
                _variableAllocas.Add(identifier, allocaInst);

                if (variable.Initializer is not null)
                {
                    LLVMValueRef llvmValue = GenerateIRForExpression(variable.Initializer.Value);
                    _builder.BuildStore(llvmValue, allocaInst);
                }
            }
        }

        private LLVMValueRef GenerateIRForCollectionExpression(ExpressionSyntax expression, LLVMTypeRef llvmArrayType)
        {
            LLVMValueRef arrayPointer = _builder.BuildAlloca(llvmArrayType);
            if (expression is InitializerExpressionSyntax initializerExpressionSyntax)
            {
                // Create a new LLVM array or a collection type based on the collection syntax.
                // Assuming we're dealing with a simple collection for demonstration purposes.
                // Create an array type if it's an array collection

                uint collectionSize = (uint)initializerExpressionSyntax.Expressions.Count; // Assuming you can count the elements

                // Allocate memory for the collection

                //Loop through the elements of the collection to store them in the allocated memory
                for (int i = 0; i < collectionSize; i++)
                {
                    // Assuming the collectionExpressionSyntax.Elements[i] gives you the expression for each element
                    ExpressionSyntax elementExpression = initializerExpressionSyntax.Expressions[i];

                    // Generate IR for each element
                    LLVMValueRef elementValue = GenerateIRForExpression(elementExpression);

                    // Store each element in the collection
                    LLVMValueRef index = LLVMValueRef.CreateConstInt(_context.Int32Type, (ulong)i, false);
                    LLVMValueRef elementPtr = _builder.BuildGEP2(llvmArrayType, arrayPointer, [index]);

                    // Store the element value in the collection's position
                    _builder.BuildStore(elementValue, elementPtr);
                }

                // Return the pointer to the collection
                return arrayPointer;
            }
            else if (expression is CollectionExpressionSyntax collectionExpressionSyntax)
            {
                // Create a new LLVM array or a collection type based on the collection syntax.
                // Assuming we're dealing with a simple collection for demonstration purposes.

                // First, check the type of the collection

                // Create an array type if it's an array collection
                uint collectionSize = (uint)collectionExpressionSyntax.Elements.Count; // Assuming you can count the elements

                // Create an LLVM array type for the collection

                // Allocate memory for the collection

                //TODO

                // Loop through the elements of the collection to store them in the allocated memory
                //for (int i = 0; i < collectionSize; i++)
                //{
                //    // Assuming the collectionExpressionSyntax.Elements[i] gives you the expression for each element
                //    CollectionElementSyntax elementExpression = collectionExpressionSyntax.Elements[i];

                //    // Generate IR for each element
                //    LLVMValueRef elementValue = new LLVMValueRef();

                //    // Store each element in the collection
                //    LLVMValueRef index = LLVMValueRef.CreateConstInt(_context.Int32Type, (ulong)i, false);
                //    LLVMValueRef elementPtr = _builder.BuildGEP2(llvmArrayType, collectionPtr, [index]);

                //    // Store the element value in the collection's position
                //    _builder.BuildStore(elementValue, elementPtr);
                //}

                // Return the pointer to the collection
                return arrayPointer;
            }
            return new LLVMValueRef(); // Return an empty value if no valid expression is found
        }

        private void GenerateIRForReturnStatement(ReturnStatementSyntax returnStatement)
        {
            // Add logic to handle return values if needed
            _builder.BuildRetVoid();
        }
    }
}
