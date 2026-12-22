namespace HwmLint;

public class MethodInliner
{
    #region Fields

    public const int LongestLine = 160;
    private readonly Linter Owner;
    private readonly int CallerLineLimit;
    private readonly HashSet<string> KeptNames;
    private readonly Dictionary<string, string> Refusals = [];

    #endregion

    #region Constructors

    public MethodInliner(Linter owner, int caller_line_limit, IEnumerable<string> kept_names)
    {
        this.Owner = owner;
        this.CallerLineLimit = caller_line_limit;
        this.KeptNames = kept_names.ToHashSet();
    }

    #endregion

    #region Methods

    public async Task InlineAll()
    {
        foreach (var file in this.Owner.Files)
        {
            this.Refusals.Clear();
            var document = file.Source;
            var inlinedNames = new List<string>();
            while (true)
            {
                var root = (CompilationUnitSyntax)(await document.GetSyntaxRootAsync())!;
                var model = (await document.GetSemanticModelAsync())!;
                var inlinedText = this.InlineNext(root, model, await document.GetTextAsync(), out var inlinedName);
                if (inlinedText == null)
                {
                    break;
                }
                inlinedNames.Add(inlinedName);
                document = document.WithText(inlinedText);
            }

            if (inlinedNames.Count > 0)
            {
                var hasMark = File.ReadAllBytes(file.Source.FilePath!).Take(3).SequenceEqual(new byte[] { 0xEF, 0xBB, 0xBF });
                var output = (await document.GetTextAsync()).ToString().Replace("\r\n", "\n");
                if (file.NewLine() == "\r\n")
                {
                    output = output.Replace("\n", "\r\n");
                }
                File.WriteAllText(file.Source.FilePath!, output, new UTF8Encoding(hasMark));
            }
            if (inlinedNames.Count + this.Refusals.Count > 0)
            {
                Console.WriteLine($"{file.RelativePath}: inlined {inlinedNames.Count} ({string.Join(", ", inlinedNames)})");
                foreach (var refusal in this.Refusals)
                {
                    Console.WriteLine($"    kept {refusal.Key}: {refusal.Value}");
                }
            }
        }
    }

    public static int LineCount(SyntaxNode node)
    {
        var span = node.GetLocation().GetLineSpan();
        return span.EndLinePosition.Line - span.StartLinePosition.Line + 1;
    }

    public static IEnumerable<SyntaxNode> OwnNodes(SyntaxNode node)
    {
        return node.DescendantNodes(n => n == node || !IsFunction(n));
    }

    public static bool IsFunction(SyntaxNode node)
    {
        return node.IsKind(SyntaxKind.LocalFunctionStatement) ||
               node.IsKind(SyntaxKind.SimpleLambdaExpression) ||
               node.IsKind(SyntaxKind.ParenthesizedLambdaExpression) ||
               node.IsKind(SyntaxKind.AnonymousMethodExpression);
    }

    private static HashSet<string> DeclaredNames(SyntaxNode node)
    {
        return node.DescendantNodes().SelectMany(n => n switch
        {
            VariableDeclaratorSyntax v => [v.Identifier.Text],
            SingleVariableDesignationSyntax d => [d.Identifier.Text],
            ForEachStatementSyntax f => [f.Identifier.Text],
            ParameterSyntax p => [p.Identifier.Text],
            LocalFunctionStatementSyntax l => [l.Identifier.Text],
            _ => Array.Empty<string>(),
        }).ToHashSet();
    }

    private static HashSet<string> NamesVisibleAt(SyntaxNode call, SyntaxNode caller)
    {
        // A name clashes when its own scope holds the call, or when it sits inside the block the call is in.
        var block = (SyntaxNode?)call.Ancestors().TakeWhile(n => n != caller).OfType<BlockSyntax>().FirstOrDefault() ?? caller;
        var names = new HashSet<string>();
        foreach (var node in caller.DescendantNodes().Where(n => n is VariableDeclaratorSyntax or SingleVariableDesignationSyntax or ForEachStatementSyntax or ParameterSyntax or LocalFunctionStatementSyntax))
        {
            var scope = node.Ancestors().First(n => n == caller ||
                                                    n is BlockSyntax or ForStatementSyntax or ForEachStatementSyntax or UsingStatementSyntax or SwitchSectionSyntax ||
                                                    IsFunction(n));
            if (scope.Span.Contains(call.Span) ||
                block.Span.Contains(node.Span))
            {
                names.UnionWith(node is ForEachStatementSyntax each ? [each.Identifier.Text] : DeclaredNames(node.Parent!).Where(d => node.ToString().Contains(d)));
            }
        }
        foreach (var each in call.Ancestors().TakeWhile(n => n != caller).OfType<ForEachStatementSyntax>())
        {
            names.Add(each.Identifier.Text);
        }
        return names;
    }

    public static bool IsLastThingDone(StatementSyntax statement)
    {
        SyntaxNode current = statement;
        while (true)
        {
            var parent = current.Parent;
            if (parent == null)
            {
                return false;
            }
            if (parent is BlockSyntax block)
            {
                if (block.Statements.Last() != current)
                {
                    return false;
                }
                if (block.Parent is MethodDeclarationSyntax method)
                {
                    return method.ReturnType.ToString() == "void";
                }
            }
            else if (parent is not (IfStatementSyntax or ElseClauseSyntax))
            {
                return false;
            }
            current = parent;
        }
    }

    private static string Reindent(string code, int from, int to)
    {
        var lines = code.Replace("\r\n", "\n").Split('\n');
        return string.Join("\n", lines.Select(l => l.Trim().Length == 0 ? "" : new string(' ', Math.Max(0, l.Length - l.TrimStart().Length + to - from)) + l.TrimStart()));
    }

    private static string Deepen(string code, int depth, bool is_condition = false, Func<string, string>? change = null)
    {
        if (is_condition)
        {
            code = change!(code);
        }
        return string.Join("\n", code.Replace("\r\n", "\n").Split('\n').Select((l, i) => i == 0 || l.Trim().Length == 0 ? l : new string(' ', depth * 4) + l));
    }

    private static string Bracketed(string condition)
    {
        if (SyntaxFactory.ParseExpression(condition).IsKind(SyntaxKind.LogicalOrExpression))
        {
            return $"({condition})";
        }
        return condition;
    }

    private static string Opposite(string condition)
    {
        var expression = SyntaxFactory.ParseExpression(condition);
        if (expression is PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.LogicalNotExpression } not)
        {
            return not.Operand.ToString();
        }
        if (expression is IsPatternExpressionSyntax { Pattern: UnaryPatternSyntax pattern } match)
        {
            return $"{match.Expression} is {pattern.Pattern}";
        }
        if (expression is BinaryExpressionSyntax binary)
        {
            var swapped = binary.Kind() switch
            {
                SyntaxKind.EqualsExpression => "!=",
                SyntaxKind.NotEqualsExpression => "==",
                SyntaxKind.LessThanExpression => ">=",
                SyntaxKind.LessThanOrEqualExpression => ">",
                SyntaxKind.GreaterThanExpression => "<=",
                SyntaxKind.GreaterThanOrEqualExpression => "<",
                _ => "",
            };
            if (swapped != "")
            {
                return $"{binary.Left.ToString().Trim()} {swapped} {binary.Right}";
            }
            if (binary.IsKind(SyntaxKind.LogicalOrExpression))
            {
                return $"{Bracketed(Opposite(binary.Left.ToString()))} && {Bracketed(Opposite(binary.Right.ToString()))}";
            }
            if (binary.IsKind(SyntaxKind.LogicalAndExpression))
            {
                return $"{Opposite(binary.Left.ToString())} || {Opposite(binary.Right.ToString())}";
            }
            return $"!({condition})";
        }
        return "!" + condition;
    }

    private static int ColumnOf(SyntaxNode node)
    {
        return node.GetLocation().GetLineSpan().StartLinePosition.Character;
    }

    private SourceText? InlineNext(CompilationUnitSyntax root, SemanticModel model, SourceText text, out string inlined_name)
    {
        // Innermost first, so a chain of single-use methods collapses upward and the line limit sees real sizes.
        inlined_name = "";
        var methods = root.DescendantNodes().OfType<MethodDeclarationSyntax>().OrderBy(LineCount).ToList();
        foreach (var method in methods.Where(m => !this.Refusals.ContainsKey(m.Identifier.Text)))
        {
            var symbol = model.GetDeclaredSymbol(method)!;
            if (symbol.DeclaredAccessibility != Accessibility.Private ||
                symbol.ExplicitInterfaceImplementations.Length > 0)
            {
                continue;
            }
            var uses = root.DescendantNodes().OfType<SimpleNameSyntax>()
                           .Where(n => n.Identifier.Text == method.Identifier.Text &&
                                       SymbolEqualityComparer.Default.Equals((model.GetSymbolInfo(n).Symbol ?? model.GetSymbolInfo(n).CandidateSymbols.FirstOrDefault())?.OriginalDefinition, symbol))
                           .ToList();
            if (uses.Count != 1)
            {
                continue;
            }

            var reason = this.TryInline(root, model, text, method, symbol, uses[0], out var inlinedText);
            if (reason == "")
            {
                inlined_name = method.Identifier.Text;
                return inlinedText;
            }
            this.Refusals[method.Identifier.Text] = reason;
        }
        return null;
    }

    private string TryInline(CompilationUnitSyntax root, SemanticModel model, SourceText text, MethodDeclarationSyntax method, IMethodSymbol symbol, SimpleNameSyntax use, out SourceText? inlined_text)
    {
        inlined_text = null;
        if (this.KeptNames.Contains(method.Identifier.Text))
        {
            return "a real process";
        }
        SyntaxNode target = use;
        if (use.Parent is MemberAccessExpressionSyntax access)
        {
            if (access.Expression is not ThisExpressionSyntax)
            {
                return "called on another object";
            }
            target = access;
        }
        if (target.Parent is not InvocationExpressionSyntax call)
        {
            return "passed as a callback";
        }
        var caller = call.Ancestors().OfType<MemberDeclarationSyntax>().First();
        if (caller == method)
        {
            return "calls itself";
        }
        if (caller.Parent != method.Parent)
        {
            return "called from another class";
        }
        if (method.TypeParameterList != null ||
            method.AttributeLists.Count > 0 ||
            method.Modifiers.Any(m => m.IsKind(SyntaxKind.AsyncKeyword)) ||
            method.DescendantNodes().OfType<YieldStatementSyntax>().Any())
        {
            return "generic, async, yield or attributes";
        }
        if (method.Modifiers.Any(SyntaxKind.UnsafeKeyword) &&
            !caller.Modifiers.Any(SyntaxKind.UnsafeKeyword) &&
            !method.Ancestors().OfType<ClassDeclarationSyntax>().Any(c => c.Modifiers.Any(SyntaxKind.UnsafeKeyword)))
        {
            return "unsafe";
        }
        if (method.GetLeadingTrivia().Any(t => t.IsKind(SyntaxKind.SingleLineCommentTrivia)) ||
            method.DescendantTokens().Any(t => t.Text.Contains('\n')))
        {
            return "has a comment or a multi-line string";
        }
        var keepReason = SingleUseRule.ReasonToKeep(method, use, []);
        if (keepReason != "")
        {
            return keepReason;
        }
        if (LineCount(caller) + LineCount(method) > this.CallerLineLimit &&
            LineCount(method) > 8)
        {
            return $"{LineCount(method)} lines into {LineCount(caller)}";
        }

        SyntaxNode body = (SyntaxNode?)method.Body ?? method.ExpressionBody!.Expression;
        var onlyExpression = method.ExpressionBody?.Expression;
        if (method.Body != null &&
            method.Body.Statements.Count == 1 &&
            method.Body.Statements[0] is ReturnStatementSyntax onlyReturn)
        {
            onlyExpression = onlyReturn.Expression;
        }

        if (symbol.ContainingType.DeclaringSyntaxReferences.Any(r => r.SyntaxTree != root.SyntaxTree &&
                                                                     Regex.IsMatch(r.SyntaxTree.ToString(), $@"\b{method.Identifier.Text}\b")))
        {
            return "used in another part of the class";
        }
        if (onlyExpression is ImplicitObjectCreationExpressionSyntax or CollectionExpressionSyntax &&
            call.Parent is not (ReturnStatementSyntax or ArgumentSyntax))
        {
            return "needs its type written";
        }

        var clash = DeclaredNames(body).Intersect(NamesVisibleAt(call, caller)).ToList();
        if (clash.Count > 0 &&
            (onlyExpression == null || !clash.All(c => c.Length == 1)))
        {
            return "both use " + string.Join(", ", clash);
        }

        var swaps = new List<(TextSpan Span, string Code)>();
        var setup = new List<string>();
        foreach (var parameter in symbol.Parameters)
        {
            var argument = call.ArgumentList.Arguments.FirstOrDefault(a => a.NameColon?.Name.Identifier.Text == parameter.Name);
            if (argument == null &&
                call.ArgumentList.Arguments.All(a => a.NameColon == null))
            {
                argument = call.ArgumentList.Arguments.ElementAtOrDefault(parameter.Ordinal);
            }
            if (argument == null ||
                parameter.IsParams)
            {
                return "optional or params argument";
            }
            var references = body.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>()
                                 .Where(i => SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(i).Symbol, parameter))
                                 .ToList();
            var isChanged = references.Any(r => (r.Parent is AssignmentExpressionSyntax a && a.Left == r) ||
                                                r.Parent is PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.PostIncrementExpression or (int)SyntaxKind.PostDecrementExpression } ||
                                                (r.Parent is ArgumentSyntax p && !p.RefKindKeyword.IsKind(SyntaxKind.None)));
            var argumentSymbol = model.GetSymbolInfo(argument.Expression).Symbol;
            var isLocal = argument.Expression is IdentifierNameSyntax &&
                          argumentSymbol != null &&
                          (argumentSymbol.Kind == SymbolKind.Local || argumentSymbol.Kind == SymbolKind.Parameter);
            var isPlain = isLocal ||
                          argument.Expression is LiteralExpressionSyntax ||
                          argumentSymbol is IFieldSymbol { IsConst: true } ||
                          argumentSymbol is IFieldSymbol { ContainingType.TypeKind: TypeKind.Enum };
            var isInFunction = references.Any(r => r.Ancestors().TakeWhile(n => n != method).Any(n => IsFunction(n) || n is ForEachStatementSyntax or ForStatementSyntax or WhileStatementSyntax));
            if (parameter.RefKind != RefKind.None &&
                !isLocal)
            {
                return "ref or out argument";
            }
            if (parameter.RefKind == RefKind.None &&
                isChanged)
            {
                return $"changes its parameter {parameter.Name}";
            }

            if (isPlain ||
                (onlyExpression != null && references.Count == 1 && !isInFunction) ||
                (argumentSymbol is IPropertySymbol or IFieldSymbol && references.Count == 1 && !isInFunction))
            {
                var code = argument.Expression.ToString();
                if (argument.Expression is not (IdentifierNameSyntax or LiteralExpressionSyntax or MemberAccessExpressionSyntax or InvocationExpressionSyntax or ElementAccessExpressionSyntax))
                {
                    code = $"({code})";
                }
                if (code.Contains('\n'))
                {
                    return "multi-line argument";
                }
                if (argument.Expression.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>().Any(i => DeclaredNames(body).Contains(i.Identifier.Text)))
                {
                    return $"{code} means something else inside";
                }
                foreach (var reference in references)
                {
                    if (reference.Parent is NameColonSyntax)
                    {
                        continue;
                    }
                    swaps.Add((reference.Span, code));
                }
            }
            else if (onlyExpression != null)
            {
                return $"uses {parameter.Name} more than once";
            }
            else
            {
                var variable = Regex.Replace(parameter.Name, "_([a-z0-9])", m => m.Groups[1].Value.ToUpperInvariant());
                if (NamesVisibleAt(call, caller).Contains(variable) ||
                    DeclaredNames(body).Contains(variable))
                {
                    return $"both use {variable}";
                }
                var argumentType = model.GetTypeInfo(argument.Expression).Type;
                var declaredType = "var";
                if (!SymbolEqualityComparer.Default.Equals(argumentType, parameter.Type))
                {
                    declaredType = method.ParameterList.Parameters[parameter.Ordinal].Type!.ToString();
                }
                setup.Add($"{declaredType} {variable} = {argument.Expression};");
                swaps.AddRange(references.Select(r => (r.Span, variable)));
            }
        }

        string Swapped(TextSpan span)
        {
            var code = new StringBuilder(text.ToString(span));
            foreach (var swap in swaps.Where(s => span.Contains(s.Span)).OrderByDescending(s => s.Span.Start))
            {
                code.Remove(swap.Span.Start - span.Start, swap.Span.Length).Insert(swap.Span.Start - span.Start, swap.Code);
            }
            return code.ToString();
        }

        TextSpan replacedSpan;
        string replacement;
        if (onlyExpression != null)
        {
            var needsBrackets = onlyExpression is BinaryExpressionSyntax or ConditionalExpressionSyntax or CastExpressionSyntax or AssignmentExpressionSyntax or IsPatternExpressionSyntax or LambdaExpressionSyntax or SwitchExpressionSyntax &&
                                call.Parent is not (ArgumentSyntax or ReturnStatementSyntax or EqualsValueClauseSyntax or IfStatementSyntax or ParenthesizedExpressionSyntax or ArrowExpressionClauseSyntax or ExpressionStatementSyntax or InterpolationSyntax) &&
                                !(call.Parent is LambdaExpressionSyntax) &&
                                !(call.Parent is BinaryExpressionSyntax outer && outer.IsKind(onlyExpression.Kind()) && outer.IsKind(SyntaxKind.LogicalAndExpression)) &&
                                !(call.Parent is AssignmentExpressionSyntax);
            if (call.Parent is InterpolationSyntax)
            {
                return "inside a text";
            }
            replacedSpan = call.Span;
            if (LineCount(onlyExpression) > 1 &&
                !SingleUseRule.FitsLongExpression(call, onlyExpression))
            {
                return "several lines inside a line";
            }
            var expressionColumn = ColumnOf(onlyExpression);
            replacement = Reindent(new string(' ', expressionColumn) + Swapped(onlyExpression.Span), expressionColumn, ColumnOf(call)).TrimStart();
            if (!replacement.Contains('\n') &&
                text.Lines.GetLineFromPosition(call.SpanStart).Span.Length - call.Span.Length + replacement.Length > LongestLine)
            {
                return "makes the line too long";
            }
            if (needsBrackets)
            {
                replacement = $"({replacement})";
            }
        }
        else
        {
            var statement = call.Parent as StatementSyntax;
            var assigned = "";
            var rest = "";
            var guards = new List<IfStatementSyntax>();
            var returns = OwnNodes(method.Body!).OfType<ReturnStatementSyntax>().ToList();
            if (call.Parent is ReturnStatementSyntax)
            {
                if (IsInsideFunction(call, caller))
                {
                    return "returned from a lambda";
                }
            }
            else if (call.Parent is ExpressionStatementSyntax)
            {
                if (!symbol.ReturnsVoid)
                {
                    return "its answer is ignored";
                }
                if (!IsLastThingDone(statement!))
                {
                    if (method.Body!.Statements.Any(s => s is LocalDeclarationStatementSyntax d && !d.UsingKeyword.IsKind(SyntaxKind.None)))
                    {
                        return "holds a using until it ends";
                    }
                    guards = method.Body!.Statements.OfType<IfStatementSyntax>().Where(i => i.Else == null &&
                                                                                            i.Statement is BlockSyntax { Statements: [ReturnStatementSyntax] }).ToList();
                    if (guards.Count != returns.Count ||
                        guards.Count > 2)
                    {
                        return "returns early";
                    }
                }
            }
            else if (call.Parent is EqualsValueClauseSyntax { Parent: VariableDeclaratorSyntax { Parent: VariableDeclarationSyntax { Parent: LocalDeclarationStatementSyntax local } } } &&
                     returns.Count == 1 &&
                     method.Body!.Statements.Last() == returns[0])
            {
                if (method.Body!.Statements.Any(s => s is LocalDeclarationStatementSyntax d && !d.UsingKeyword.IsKind(SyntaxKind.None)))
                {
                    return "holds a using until it ends";
                }
                statement = local;
                assigned = text.ToString(TextSpan.FromBounds(local.SpanStart, call.SpanStart));
                if (returns[0].Expression is ImplicitObjectCreationExpressionSyntax or CollectionExpressionSyntax)
                {
                    assigned = Regex.Replace(assigned, "^var ", method.ReturnType + " ");
                }
            }
            else
            {
                statement = call.Ancestors().OfType<StatementSyntax>().First();
                var answer = returns.Count == 1 && method.Body!.Statements.Last() == returns[0] ? returns[0].Expression : null;
                if (answer == null ||
                    LineCount(answer) > 1 ||
                    answer is ImplicitObjectCreationExpressionSyntax or CollectionExpressionSyntax ||
                    statement is not (LocalDeclarationStatementSyntax or ExpressionStatementSyntax or ReturnStatementSyntax or IfStatementSyntax) ||
                    IsInsideFunction(call, caller))
                {
                    return "its answer is used inside a line";
                }
                if (method.Body!.Statements.Any(s => s is LocalDeclarationStatementSyntax d && !d.UsingKeyword.IsKind(SyntaxKind.None)))
                {
                    return "holds a using until it ends";
                }

                // The steps now run before the whole statement, so nothing in it may have run before the call.
                if (statement.DescendantNodes().Any(n => n is InvocationExpressionSyntax or AssignmentExpressionSyntax or ObjectCreationExpressionSyntax &&
                                                         n.Span.End <= call.SpanStart))
                {
                    return "something else in the line runs first";
                }
                assigned = text.ToString(TextSpan.FromBounds(statement.SpanStart, call.SpanStart));
                rest = text.ToString(TextSpan.FromBounds(call.Span.End, statement.Span.End));
            }
            if (statement!.Parent is not BlockSyntax parentBlock)
            {
                return "not in a block";
            }

            var statements = method.Body!.Statements;
            if (statements.Count == 0)
            {
                return "empty";
            }
            var bodyColumn = ColumnOf(statements[0]);
            var callColumn = ColumnOf(statement);
            var bodySpan = TextSpan.FromBounds(statements[0].SpanStart, statements.Last().Span.End);
            var code = Swapped(bodySpan);
            if (guards.Count > 0)
            {
                code = "";
                if (guards.Count == 2 &&
                    statements.IndexOf(guards[1]) == statements.IndexOf(guards[0]) + 1)
                {
                    var before = Swapped(TextSpan.FromBounds(bodySpan.Start, guards[0].SpanStart));
                    var after = Deepen(Swapped(TextSpan.FromBounds(statements[statements.IndexOf(guards[1]) + 1].SpanStart, bodySpan.End)), 1);
                    var margin = new string(' ', bodyColumn);
                    code = $"{before}if ({Bracketed(Opposite(Swapped(guards[0].Condition.Span)))} &&\n{margin}    {Bracketed(Opposite(Swapped(guards[1].Condition.Span)))})\n{margin}{{\n{margin}    {after}\n{margin}}}";
                    guards.Clear();
                }
                var start = bodySpan.Start;
                var depth = 0;
                foreach (var guard in guards)
                {
                    code += Deepen(Swapped(TextSpan.FromBounds(start, guard.SpanStart)), depth);
                    if (code.TrimEnd(' ').EndsWith('\n'))
                    {
                        code = code.TrimEnd(' ') + new string(' ', bodyColumn + (depth * 4));
                    }
                    code += "if (" + Deepen(Swapped(guard.Condition.Span), depth, true, Opposite) + ")\n" + new string(' ', bodyColumn + (depth * 4)) + "{\n" + new string(' ', bodyColumn + (depth * 4) + 4);
                    depth++;
                    start = statements[statements.IndexOf(guard) + 1].SpanStart;
                }
                if (depth > 0)
                {
                    code += Deepen(Swapped(TextSpan.FromBounds(start, bodySpan.End)), depth);
                }
                while (depth > 0)
                {
                    depth--;
                    code += "\n" + new string(' ', bodyColumn + (depth * 4)) + "}";
                }
            }
            if (assigned != "")
            {
                var lastReturn = returns[0];
                var lead = Swapped(TextSpan.FromBounds(bodySpan.Start, lastReturn.SpanStart));
                code = lead + assigned + Swapped(TextSpan.FromBounds(lastReturn.Expression!.SpanStart, lastReturn.Span.End));
                if (rest != "")
                {
                    code = lead;
                    var answer = Swapped(lastReturn.Expression.Span);
                    if (lastReturn.Expression is BinaryExpressionSyntax or ConditionalExpressionSyntax or CastExpressionSyntax or IsPatternExpressionSyntax or SwitchExpressionSyntax &&
                        call.Parent is not (ArgumentSyntax or IfStatementSyntax or EqualsValueClauseSyntax))
                    {
                        answer = $"({answer})";
                    }
                    rest = assigned + answer + rest;
                }
            }
            replacement = Reindent(new string(' ', bodyColumn) + code, bodyColumn, callColumn).TrimStart();
            if (rest != "")
            {
                replacement = replacement.TrimEnd() + "\n" + (Regex.IsMatch(code, "\n\\s*\n\\s*$") ? "\n" : "") + new string(' ', callColumn) + rest.Replace("\r\n", "\n");
            }
            if (setup.Count > 0)
            {
                replacement = string.Join("\n" + new string(' ', callColumn), setup) + "\n" + new string(' ', callColumn) + replacement;
            }
            replacedSpan = statement.Span;

            var index = parentBlock.Statements.IndexOf(statement);
            var hasBlankBefore = index > 0 && text.Lines[text.Lines.GetLineFromPosition(statement.SpanStart).LineNumber - 1].ToString().Trim() == "";
            var hasBlankAfter = text.Lines[text.Lines.GetLineFromPosition(statement.Span.End).LineNumber + 1].ToString().Trim() == "";
            if (LineCount(method.Body) > 4)
            {
                if (index > 0 && !hasBlankBefore)
                {
                    replacement = "\n" + new string(' ', callColumn) + replacement;
                }
                if (index < parentBlock.Statements.Count - 1 && !hasBlankAfter)
                {
                    replacement += "\n";
                }
            }
        }

        var firstLine = text.Lines.GetLineFromPosition(method.SpanStart).LineNumber;
        while (text.Lines[firstLine - 1].ToString().TrimStart().StartsWith("///"))
        {
            firstLine--;
        }
        var lastLine = text.Lines.GetLineFromPosition(method.Span.End).LineNumber;
        if (text.Lines[lastLine + 1].ToString().Trim() == "")
        {
            lastLine++;
        }
        else if (text.Lines[firstLine - 1].ToString().Trim() == "")
        {
            firstLine--;
        }
        var removedSpan = TextSpan.FromBounds(text.Lines[firstLine].Start, text.Lines[lastLine].EndIncludingLineBreak);
        inlined_text = text.WithChanges(new[] { new TextChange(replacedSpan, replacement), new TextChange(removedSpan, "") }.OrderBy(c => c.Span.Start));
        inlined_text = SourceText.From(Regex.Replace(inlined_text.ToString(), "[ ]+(?=\r?\n)", ""), text.Encoding);
        return "";
    }

    private static bool IsInsideFunction(SyntaxNode node, SyntaxNode caller)
    {
        return node.Ancestors().TakeWhile(n => n != caller).Any(IsFunction);
    }

    #endregion
}
