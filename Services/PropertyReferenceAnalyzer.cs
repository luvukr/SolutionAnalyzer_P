using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.FindSymbols;
using SolutionAnalyzer.Models;
using SolutionAnalyzer.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SolutionAnalyzer.Services
{

    public class PropertyReferenceAnalyzer
    {
        private readonly Solution _solution;
        private readonly AnalysisPropertyContext _context;
        private readonly DocumentationGenerator _documentationGenerator;
        public static Dictionary<ProjectId, Compilation> _compilations = new Dictionary<ProjectId, Compilation>();

        public PropertyReferenceAnalyzer(Solution solution, AnalysisPropertyContext context, DocumentationGenerator documentationGenerator,Dictionary<ProjectId, Compilation> compilations)
        {
            _solution = solution;
            _context = context;
            _documentationGenerator = documentationGenerator;
            _compilations = compilations;
        }

        
        public async Task AnalyzeReferencesAsync(ISymbol code)
        {
            ArgumentNullException.ThrowIfNull(code);

            var projectId = _solution.ProjectIds.FirstOrDefault(id => _solution.GetProject(id)?.Name == code.ContainingAssembly.Name) ?? throw new InvalidOperationException("Project not found");

            await ProcessReferenceAsync(code, _compilations[projectId]);
        }


        private bool IsReference(ISymbol symbol)
        {
            //try
            //{
                var syntaxReferences = symbol.DeclaringSyntaxReferences;
            return true;

            //    // Check parent node for context

            //    // Extension method specific check
            //    if (symbol.DeclaringSyntaxReferences[0] is InvocationExpressionSyntax invocation)
            //    {
            //        var methodSymbol = semanticModel.GetSymbolInfo(invocation).Symbol as IMethodSymbol;
            //        if (methodSymbol?.IsExtensionMethod == true)
            //            return "Extension Method Call";
            //        if (methodSymbol?.IsAsync == true)
            //            return "Async Method Call";
            //        return "Method Call";
            //    }

            //    // Member access with additional context
            //    if (parent is MemberAccessExpressionSyntax memberAccess)
            //    {
            //        if (symbol is IPropertySymbol propertySymbol)
            //        {
            //            if (propertySymbol.IsIndexer)
            //                return "Indexer Property Access";
            //            if (propertySymbol.IsAbstract)
            //                return "Abstract Property Access";
            //            if (propertySymbol.IsVirtual)
            //                return "Virtual Property Access";
            //            return "Property Access";
            //        }
            //        if (symbol is IFieldSymbol fieldSymbol)
            //        {
            //            if (fieldSymbol.IsConst)
            //                return "Constant Field Access";
            //            if (fieldSymbol.IsReadOnly)
            //                return "ReadOnly Field Access";
            //            return "Field Access";
            //        }
            //    }

            //    // Enhanced variable declaration analysis
            //    if (symbho is VariableDeclaratorSyntax variableDeclarator)
            //    {
            //        var variableSymbol = semanticModel.GetDeclaredSymbol(variableDeclarator);

            //        if (parent.Parent?.Parent is ForStatementSyntax)
            //            return "Loop Variable Declaration";
            //        if (parent.Parent?.Parent is UsingStatementSyntax)
            //            return "Resource Variable Declaration";
            //        return "Variable Declaration";
            //    }

            //    // Type reference with additional context
            //    if (parent is TypeSyntax)
            //    {
            //        if (typeInfo.Type?.TypeKind == TypeKind.Interface)
            //            return "Interface Reference";
            //        if (typeInfo.Type?.TypeKind == TypeKind.Enum)
            //            return "Enum Reference";
            //        //if (typeInfo.Type?.IsGenericType == true)
            //        //    return "Generic Type Reference";
            //        if (typeInfo.Type?.IsAnonymousType == true)
            //            return "Anonymous Type Reference";
            //        return "Type Reference";
            //    }

            //    // Enhanced constructor analysis
            //    if (parent is ObjectCreationExpressionSyntax objectCreation)
            //    {
            //        var typeSymbol = semanticModel.GetTypeInfo(objectCreation).Type;
            //        //if (typeSymbol?.IsGenericType == true)
            //        //    return "Generic Constructor Call";
            //        if (typeSymbol?.IsValueType == true)
            //            return "Struct Constructor Call";
            //        return "Class Constructor Call";
            //    }

            //    // Event handling
            //    if (parent is EventFieldDeclarationSyntax)
            //    {
            //        if (symbol is IEventSymbol eventSymbol)
            //        {
            //            if (eventSymbol.IsWindowsRuntimeEvent)
            //                return "WinRT Event Subscription";
            //            if (eventSymbol.IsOverride)
            //                return "Override Event Subscription";
            //        }
            //        return "Event Subscription";
            //    }

            //    // Additional specific checks
            //    if (parent is AttributeSyntax)
            //        return "Attribute Usage";
            //    if (parent is NamespaceDeclarationSyntax)
            //        return "Namespace Reference";
            //    if (parent is ParameterSyntax parameter)
            //    {
            //        if (parameter.Parent is LambdaExpressionSyntax)
            //            return "Lambda Parameter Reference";
            //        if (parameter.Parent?.Parent is DelegateDeclarationSyntax)
            //            return "Delegate Parameter Reference";
            //        return "Method Parameter Reference";
            //    }
            //    if (parent is ElementAccessExpressionSyntax)
            //        return "Collection Indexer Access";

            //    // Check for LINQ usage
            //    if (parent is QueryExpressionSyntax)
            //        return "LINQ Query Reference";
            //    if (symbol?.ContainingNamespace?.Name == "System.Linq")
            //        return "LINQ Method Reference";

            //    // Default fallback with symbol information
            //    if (symbol != null)
            //        return $"{symbol.Kind} Reference";

            //    return "Unknown Reference";
            //}
            //catch (Exception ex)
            //{
            //    // Log the exception if needed
            //    Debug.WriteLine($"Error analyzing reference kind: {ex.Message}");
            //    return "Reference Analysis Failed";
            //}
        }

        private async Task ProcessReferenceAsync(ISymbol symbol, Compilation compilation)
        {
            var syntaxReferences = symbol.DeclaringSyntaxReferences;
            foreach (var syntax in syntaxReferences)
            {
                var symbolKey= GetSymbolKey(symbol);
                if (_context.ProcessedSymbols.Contains(symbolKey)) return;

                //Logger.Log($"Processing method: {methodKey}");

                try
                {
                   
                    if (ShouldSkipSymbol(symbol, symbolKey))
                    {
                        Logger.Log($"Skipping system/third-party properties: {symbolKey}");
                        _context.ProcessedSymbols.Add(symbolKey);
                        return;
                    }

                    var symbolInfo = await ExtractPropertyInformationInfoAsync(symbol);
                    if (symbolInfo is null)
                        return;
                    if (symbolInfo.IsAbstract || symbolInfo.IsVirtual || symbolInfo.IsInterface)
                    {
                        symbolInfo.PotentialImplementations = (await SymbolFinder.FindImplementationsAsync(symbol, _solution)).ToList();


                    }
                    //await _documentationGenerator.GenerateDocumentationAsync(symbolInfo);
                    _context.ProcessedSymbols.Add(symbolKey);
                    //Logger.Log($"Successfully documented method: {methodKey}");
                    Logger.Log($"{symbolKey}");

                    if (symbol.IsAbstract || symbol.IsVirtual || symbol.ContainingType.TypeKind == TypeKind.Interface)
                    {
                        //Parallel.ForEachAsync( methodInfo.PotentialImplementations.OfType<IMethodSymbol>(),
                        //{
                        //    { 
                        //    //foreach (var implementation in methodInfo.PotentialImplementations.OfType<IMethodSymbol>())
                        //    //{
                        //    var projectId = _solution.ProjectIds.FirstOrDefault(id => _solution.GetProject(id)?.Name == implementation.ContainingAssembly.Name) ?? throw new InvalidOperationException("Project not found");

                        //    await ProcessMethodAsync(implementation, _compilations[projectId], method);
                        //});
                        await Parallel.ForEachAsync(symbolInfo.PotentialImplementations.OfType<ISymbol>(), async (implementation, cancellationToken) =>
                        {
                            var projectId = _solution.ProjectIds.FirstOrDefault(id => _solution.GetProject(id)?.Name == implementation.ContainingAssembly.Name) ?? throw new InvalidOperationException("Project not found");

                            await ProcessReferenceAsync(implementation, _compilations[projectId]);
                        });
                    }
                    else
                    {
                        var projectId = _solution.ProjectIds.FirstOrDefault(id => _solution.GetProject(id)?.Name == symbol.ContainingAssembly.Name) ?? throw new InvalidOperationException("Project not found");

                        //await ProcessNonAbstractMethod(symbol, _compilations[projectId]);
                    }
                }
                catch (Exception ex)
                {
                    Logger.Log($"Error processing symbol {symbolKey}: {ex.Message}", LogLevel.Error);
                    //throw;
                }
            }
        }
        //private async Task ProcessMethodAsync(IMethodSymbol method, Compilation compilation, IMethodSymbol previousMethod = null)
        //{
        //    var methodKey = GetMethodKey(method);
        //    if (_context.ProcessedMethods.Contains(methodKey)) return;

        //    //Logger.Log($"Processing method: {methodKey}");

        //    try
        //    {
        //        if (methodKey == "ISDN.RST.Engine.RoutingEngine.TopologicalNetwork..ctor")
        //        {

        //        }
        //        if (ShouldSkipMethod(method, methodKey))
        //        {
        //            Logger.Log($"Skipping system/third-party method: {methodKey}");
        //            _context.ProcessedMethods.Add(methodKey);
        //            return;
        //        }

        //        var methodInfo = await ExtractMethodInfoAsync(method, previousMethod);
        //        if (methodInfo is null)
        //            return;
        //        if (method.IsAbstract || method.IsVirtual || method.ContainingType.TypeKind == TypeKind.Interface)
        //        {
        //            methodInfo.PotentialImplementations = (await SymbolFinder.FindImplementationsAsync(method, _solution)).ToList();


        //        }
        //        await _documentationGenerator.GenerateDocumentationAsync(methodInfo);
        //        _context.ProcessedMethods.Add(methodKey);
        //        //Logger.Log($"Successfully documented method: {methodKey}");
        //        Logger.Log($"{methodKey}");

        //        if (method.IsAbstract || method.IsVirtual || method.ContainingType.TypeKind == TypeKind.Interface)
        //        {
        //            //Parallel.ForEachAsync( methodInfo.PotentialImplementations.OfType<IMethodSymbol>(),
        //            //{
        //            //    { 
        //            //    //foreach (var implementation in methodInfo.PotentialImplementations.OfType<IMethodSymbol>())
        //            //    //{
        //            //    var projectId = _solution.ProjectIds.FirstOrDefault(id => _solution.GetProject(id)?.Name == implementation.ContainingAssembly.Name) ?? throw new InvalidOperationException("Project not found");

        //            //    await ProcessMethodAsync(implementation, _compilations[projectId], method);
        //            //});
        //            await Parallel.ForEachAsync(methodInfo.PotentialImplementations.OfType<IMethodSymbol>(), async (implementation, cancellationToken) =>
        //            {
        //                var projectId = _solution.ProjectIds.FirstOrDefault(id => _solution.GetProject(id)?.Name == implementation.ContainingAssembly.Name) ?? throw new InvalidOperationException("Project not found");

        //                await ProcessMethodAsync(implementation, _compilations[projectId], method);
        //            });
        //        }
        //        else
        //        {
        //            var projectId = _solution.ProjectIds.FirstOrDefault(id => _solution.GetProject(id)?.Name == method.ContainingAssembly.Name) ?? throw new InvalidOperationException("Project not found");

        //            await ProcessNonAbstractMethod(method, _compilations[projectId]);
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        Logger.Log($"Error processing method {methodKey}: {ex.Message}", LogLevel.Error);
        //        //throw;
        //    }
        //}

        public static bool IsConstructorWithBody(ISymbol symbol)
        {
            if (symbol is IMethodSymbol methodSymbol && methodSymbol.MethodKind == MethodKind.Constructor)
            {
                // Get the syntax for the method
                foreach (var syntaxReference in methodSymbol.DeclaringSyntaxReferences)
                {
                    var syntaxNode = syntaxReference.GetSyntax();
                    if (syntaxNode is MethodDeclarationSyntax methodDeclaration)
                    {
                        // Check if the method has a body or expression body
                        if (methodDeclaration.Body != null || methodDeclaration.ExpressionBody != null)
                        {
                            return true;
                        }
                    }
                }
                return false;
            }
            return false;
        }

        public static bool HasBody(ISymbol symbol)
        {

            // Get the syntax for the method
            foreach (var syntaxReference in symbol.DeclaringSyntaxReferences)
            {
                var syntaxNode = syntaxReference.GetSyntax();
                if (syntaxNode is MethodDeclarationSyntax methodDeclaration)
                {
                    // Check if the method has a body or expression body
                    if (methodDeclaration.Body != null || methodDeclaration.ExpressionBody != null)
                    {
                        return true;
                    }
                }
                if (syntaxNode is ConstructorDeclarationSyntax ctorDeclaration)
                {
                    // Check if the method has a body or expression body
                    if (ctorDeclaration.Body != null || ctorDeclaration.ExpressionBody != null)
                    {
                        return true;
                    }
                }
            }
            return false;

        }
        //private async Task ProcessNonAbstractMethod(IMethodSymbol method, Compilation compilation, IMethodSymbol previousMethod = null)
        //{
        //    // Find methods that this method calls
        //    var syntaxTree = await method.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntaxAsync();
        //    if (syntaxTree is MethodDeclarationSyntax methodDeclaration && HasBody(method))
        //    {
        //        var semanticModel = compilation.GetSemanticModel(syntaxTree.SyntaxTree);
        //        var invocations = methodDeclaration.DescendantNodes()
        //            .OfType<InvocationExpressionSyntax>();

        //        foreach (var invocation in invocations)
        //        {
        //            if (semanticModel.GetSymbolInfo(invocation).Symbol is IMethodSymbol calledMethod)
        //            {
        //                var projectId = _solution.ProjectIds.FirstOrDefault(id => _solution.GetProject(id)?.Name == method.ContainingAssembly.Name) ?? throw new InvalidOperationException("Project not found");

        //                await ProcessMethodAsync(calledMethod, _compilations[projectId], method);
        //            }
        //        }

        //        var objectCreations = methodDeclaration.DescendantNodes()
        //            .OfType<ObjectCreationExpressionSyntax>();

        //        foreach (var objectCreation in objectCreations)
        //        {
        //            if (semanticModel.GetSymbolInfo(objectCreation).Symbol is IMethodSymbol calledMethod)
        //            {
        //                var projectId = _solution.ProjectIds.FirstOrDefault(id => _solution.GetProject(id)?.Name == method.ContainingAssembly.Name) ?? throw new InvalidOperationException("Project not found");

        //                await ProcessMethodAsync(calledMethod, _compilations[projectId], method);
        //            }
        //        }
        //    }

        //    if (syntaxTree is ConstructorDeclarationSyntax ctorDeclaration && HasBody(method))
        //    {
        //        if(method.Name.Contains("TopologicalNetwork"))
        //        {
        //        }
        //        var semanticModel = compilation.GetSemanticModel(syntaxTree.SyntaxTree);
        //        var invocations = ctorDeclaration.DescendantNodes()
        //            .OfType<InvocationExpressionSyntax>();

        //        foreach (var invocation in invocations)
        //        {
        //            if (semanticModel.GetSymbolInfo(invocation).Symbol is IMethodSymbol calledMethod)
        //            {
        //                var projectId = _solution.ProjectIds.FirstOrDefault(id => _solution.GetProject(id)?.Name == method.ContainingAssembly.Name) ?? throw new InvalidOperationException("Project not found");

        //                await ProcessMethodAsync(calledMethod, _compilations[projectId], method);
        //            }
        //        }

        //        var objectCreations = ctorDeclaration.DescendantNodes()
        //            .OfType<ObjectCreationExpressionSyntax>();

        //        foreach (var objectCreation in objectCreations)
        //        {
        //            if (semanticModel.GetSymbolInfo(objectCreation).Symbol is IMethodSymbol calledMethod)
        //            {
        //                var projectId = _solution.ProjectIds.FirstOrDefault(id => _solution.GetProject(id)?.Name == method.ContainingAssembly.Name) ?? throw new InvalidOperationException("Project not found");

        //                await ProcessMethodAsync(calledMethod, _compilations[projectId], method);
        //            }
        //        }
        //    }
        //}




        //private async Task ProcessNonAbstractMethod(IMethodSymbol method, Compilation compilation, IMethodSymbol previousMethod = null)
        //{
        //    // Find methods that this method calls
        //    var syntaxTree = await method.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntaxAsync();
        //    IEnumerable<SyntaxNode> nodes = null;
        //    SemanticModel semanticModel = null;

        //    if (syntaxTree is BaseMethodDeclarationSyntax methodDeclaration && HasBody(method))
        //    {
        //        semanticModel = compilation.GetSemanticModel(syntaxTree.SyntaxTree);
        //        nodes = methodDeclaration.DescendantNodes();


        //    }

        //    if (method.Name.Contains("TopologicalNetwork"))
        //    {
        //    }
        //    //if (syntaxTree is ConstructorDeclarationSyntax ctorDeclaration && HasBody(method))
        //    //{
        //    //    if (method.Name.Contains("TopologicalNetwork"))
        //    //    {
        //    //    }
        //    //    semanticModel = compilation.GetSemanticModel(syntaxTree.SyntaxTree);
        //    //    var invocations = ctorDeclaration.DescendantNodes()
        //    //        .OfType<InvocationExpressionSyntax>();


        //    //}
        //    foreach (var node in nodes)
        //    {
        //        if (node is InvocationExpressionSyntax invocation)
        //        {
        //            if (semanticModel.GetSymbolInfo(invocation).Symbol is IMethodSymbol calledMethod)
        //            {
        //                var projectId = _solution.ProjectIds.FirstOrDefault(id => _solution.GetProject(id)?.Name == method.ContainingAssembly.Name) ?? throw new InvalidOperationException("Project not found");
        //                await ProcessMethodAsync(calledMethod, _compilations[projectId], method);
        //            }
        //        }
        //        else if (node is ObjectCreationExpressionSyntax objectCreation)
        //        {
        //            if (semanticModel.GetSymbolInfo(objectCreation).Symbol is IMethodSymbol calledMethod)
        //            {
        //                var projectId = _solution.ProjectIds.FirstOrDefault(id => _solution.GetProject(id)?.Name == method.ContainingAssembly.Name) ?? throw new InvalidOperationException("Project not found");
        //                await ProcessMethodAsync(calledMethod, _compilations[projectId], method);
        //            }
        //        }

        //        else if (node is BlockSyntax blockSyntax)
        //        {
        //            if (semanticModel.GetSymbolInfo(blockSyntax).Symbol is IMethodSymbol calledMethod)
        //            {
        //                var projectId = _solution.ProjectIds.FirstOrDefault(id => _solution.GetProject(id)?.Name == method.ContainingAssembly.Name) ?? throw new InvalidOperationException("Project not found");
        //                await ProcessMethodAsync(calledMethod, _compilations[projectId], method);
        //            }
        //        }
        //        else
        //        {
        //            try
        //            {


        //                //if (semanticModel.GetSymbolInfo(node).Symbol is IMethodSymbol calledMethod)
        //                //{
        //                //    var projectId = _solution.ProjectIds.FirstOrDefault(id => _solution.GetProject(id)?.Name == method.ContainingAssembly.Name) ?? throw new InvalidOperationException("Project not found");
        //                //    await ProcessMethodAsync(calledMethod, _compilations[projectId], method);
        //                //}
        //                //Console.WriteLine($"-------------------------***************************------------------");

        //                //Console.WriteLine($"----Skipping {node.GetText()}");
        //                //Console.WriteLine($"----Skipping {node.GetType().Name}");
        //                //Console.WriteLine($"-------------------------***************************------------------");


        //            }
        //            catch (Exception e)
        //            {
        //                Console.WriteLine($"-------------------------***************************------------------");

        //                Console.WriteLine($"----Skipping {e}"); ;
        //                Console.WriteLine($"-------------------------***************************------------------");

        //            }

        //        }
        //    }
        //}








        private bool ShouldSkipSymbol(ISymbol symbol, string symbolKey)
        {
            var ns = symbol.ContainingNamespace.ToDisplayString();
            return ns.StartsWith("System.") ||
                   ns.StartsWith("Microsoft.") ||
                    symbolKey.StartsWith("ISDN.RST.Engine.RSTEngine.Log") ||

                   symbolKey.StartsWith("Optym.RMX.Engine.DataContext") ||
                   symbolKey.StartsWith("ISDN.RST.Engine.EngineStatistics") ||
                   symbolKey.StartsWith("ISDN.RST.Application.Common") ||
                   ns.StartsWith("ISDN.RST.Common.Utilities") ||
                   symbolKey.StartsWith("ISDN.RST.Engine.Utilities") ||
                    symbolKey.StartsWith("ISDN.RST.Engine.CLR.Functions.TrainAttribute") ||
                   symbolKey.StartsWith("ISDN.RST.Engine.RoutingEngine.MeetAndPassModule.NetoLite") ||
                   symbolKey.StartsWith("ISDN.RST.Engine.RoutingEngine.MeetAndPassModule.NetoLite") ||
                   symbolKey.StartsWith("ISDN.RST.Engine.Managers.WritingEngineManager.Save") ||
                    symbolKey.ToLower().Contains("Save", StringComparison.InvariantCultureIgnoreCase) ||

                   symbol.Locations.All(l => !l.IsInSource);
        }

        private string GetSymbolKey(ISymbol symbol)
        {
            return $"{symbol.ContainingNamespace}.{symbol.ContainingType.Name}.{symbol.Name}";
        }
        private async Task<PropertyInformationInfo> ExtractPropertyInformationInfoAsync(ISymbol symbol)
        {
            if (symbol.DeclaringSyntaxReferences.Length == 0)
            {
                Logger.Log($"No syntax reference found for method {symbol.Name}", LogLevel.Warning);
                return null;
            }

            var syntaxReference = symbol.DeclaringSyntaxReferences.FirstOrDefault() ?? throw new Exception($"No syntax reference found for symbol {symbol.Name}");
            var syntax = await syntaxReference.GetSyntaxAsync();

            ObjectCreationExpressionSyntax objectCreation = null;
            VariableDeclaratorSyntax variableSyntax = null;
            MemberAccessExpressionSyntax memberAccessSyntax = null;

            if (syntax is ObjectCreationExpressionSyntax obcs)
            {
                objectCreation = obcs;
            }
            else if (syntax is VariableDeclaratorSyntax vds)
            {
                variableSyntax = vds;
            }
            else if (syntax is MemberAccessExpressionSyntax maes)
            {
                memberAccessSyntax = maes;
            }
            else
            {
                throw new Exception($"Invalid syntax for symbol {symbol.Name}");
            }

            return new PropertyInformationInfo
            {
                ClassName = symbol.ContainingType.Name,
                PropertyName = symbol.Name,
                Namespace = symbol.ContainingNamespace.ToDisplayString(),
                SourceCode = objectCreation?.ToString() ?? objectCreation?.ToString()??memberAccessSyntax?.ToString(),
                FilePath = objectCreation?.SyntaxTree.FilePath ?? objectCreation?.SyntaxTree.FilePath?? memberAccessSyntax?.SyntaxTree.FilePath,
                
                ReturnType = symbol.GetType().ToString(),
                IsAbstract = symbol.IsAbstract,
                IsVirtual = symbol.IsVirtual,
                OriginalDefinition = symbol.OriginalDefinition,
                PotentialImplementations = [],
                IsOverride = symbol.IsOverride,
                IsInterface = symbol.ContainingType.TypeKind == TypeKind.Interface,
            };
        }
    }
}

