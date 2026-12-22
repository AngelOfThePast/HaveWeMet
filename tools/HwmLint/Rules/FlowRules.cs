namespace HwmLint;

public class ArrowRule : Rule
{
    #region Constructors

    public ArrowRule() : base("arrow", true)
    {
    }

    #endregion

    #region Methods

    public static ArrowExpressionClauseSyntax? ArrowOf(SyntaxNode node)
    {
        if (node.IsKind(SyntaxKind.LocalFunctionStatement))
        {
            return ((LocalFunctionStatementSyntax)node).ExpressionBody;
        }
        if (typeof(BaseMethodDeclarationSyntax).IsInstanceOfType(node))
        {
            return ((BaseMethodDeclarationSyntax)node).ExpressionBody;
        }
        return null;
    }

    public static bool IsOwnPrivateMemberCall(ExpressionSyntax expression, SemanticModel model)
    {
        if (!expression.IsKind(SyntaxKind.InvocationExpression) ||
            !((InvocationExpressionSyntax)expression).Expression.IsKind(SyntaxKind.SimpleMemberAccessExpression))
        {
            return false;
        }
        var target = ((MemberAccessExpressionSyntax)((InvocationExpressionSyntax)expression).Expression).Expression;
        if (target.IsKind(SyntaxKind.SimpleMemberAccessExpression) &&
            ((MemberAccessExpressionSyntax)target).Expression.IsKind(SyntaxKind.ThisExpression))
        {
            target = ((MemberAccessExpressionSyntax)target).Name;
        }
        var symbol = model.GetSymbolInfo(target).Symbol;
        return target.IsKind(SyntaxKind.IdentifierName) &&
               symbol != null &&
               (symbol.Kind == SymbolKind.Field || symbol.Kind == SymbolKind.Property) &&
               symbol.DeclaredAccessibility == Accessibility.Private;
    }

    public override IEnumerable<TextSpan> Find(FileContext file)
    {
        return file.Root.DescendantNodes()
                        .Select(n => ArrowOf(n))
                        .Where(a => a != null &&
                                    !IsOwnPrivateMemberCall(a.Expression, file.Model))
                        .Select(a => a!.ArrowToken.Span);
    }

    public static bool BodyIsStatement(SyntaxNode original)
    {
        if (original.IsKind(SyntaxKind.ConstructorDeclaration) ||
            original.IsKind(SyntaxKind.DestructorDeclaration))
        {
            return true;
        }
        var returnType = "";
        var modifiers = new SyntaxTokenList();
        if (original.IsKind(SyntaxKind.LocalFunctionStatement))
        {
            returnType = ((LocalFunctionStatementSyntax)original).ReturnType.ToString();
            modifiers = ((LocalFunctionStatementSyntax)original).Modifiers;
        }
        else if (original.IsKind(SyntaxKind.MethodDeclaration))
        {
            returnType = ((MethodDeclarationSyntax)original).ReturnType.ToString();
            modifiers = ((MethodDeclarationSyntax)original).Modifiers;
        }
        return returnType == "void" ||
               (modifiers.Any(SyntaxKind.AsyncKeyword) && (returnType == "Task" || returnType == "ValueTask"));
    }

    public static SyntaxNode ToBlockBody(SyntaxNode original, SyntaxNode rewritten)
    {
        var arrow = ArrowOf(rewritten)!;
        var expression = arrow.Expression.WithoutLeadingTrivia().WithoutTrailingTrivia();
        StatementSyntax statement = SyntaxFactory.ReturnStatement(expression);
        if (expression.IsKind(SyntaxKind.ThrowExpression))
        {
            statement = SyntaxFactory.ThrowStatement(((ThrowExpressionSyntax)expression).Expression);
        }
        else if (BodyIsStatement(original))
        {
            statement = SyntaxFactory.ExpressionStatement(expression);
        }
        if (rewritten.IsKind(SyntaxKind.LocalFunctionStatement))
        {
            var function = (LocalFunctionStatementSyntax)rewritten;
            var functionBlock = SyntaxFactory.Block(statement).WithTrailingTrivia(function.SemicolonToken.TrailingTrivia);
            return function.WithExpressionBody(null).WithSemicolonToken(default).WithBody(functionBlock);
        }
        var method = (BaseMethodDeclarationSyntax)rewritten;
        var block = SyntaxFactory.Block(statement).WithTrailingTrivia(method.SemicolonToken.TrailingTrivia);
        return method.WithExpressionBody(null).WithSemicolonToken(default).WithBody(block);
    }

    public override async Task<SourceText> Fix(FileContext file)
    {
        var targets = file.Root.DescendantNodes()
                               .Where(n => ArrowOf(n) != null &&
                                           !IsOwnPrivateMemberCall(ArrowOf(n)!.Expression, file.Model))
                               .ToList();
        var blockRoot = file.Root.ReplaceNodes(targets, (original, rewritten) => ToBlockBody(original, rewritten).WithAdditionalAnnotations(Formatter.Annotation));
        var formatted = await Formatter.FormatAsync(file.Source.WithSyntaxRoot(blockRoot), Formatter.Annotation);
        return await formatted.GetTextAsync();
    }

    #endregion
}

public class ThisRule : Rule
{
    #region Constructors

    public ThisRule() : base("this", true)
    {
    }

    #endregion

    #region Methods

    public static bool InheritsFrom(INamedTypeSymbol? type, INamedTypeSymbol owner)
    {
        while (type != null)
        {
            if (SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, owner.OriginalDefinition))
            {
                return true;
            }
            type = type.BaseType;
        }
        return false;
    }

    public static bool NeedsThis(SimpleNameSyntax name, SemanticModel model)
    {
        var parent = name.Parent;
        if ((parent.IsKind(SyntaxKind.SimpleMemberAccessExpression) && ((MemberAccessExpressionSyntax)parent!).Name == name) ||
            parent.IsKind(SyntaxKind.MemberBindingExpression) ||
            parent.IsKind(SyntaxKind.QualifiedName) ||
            parent.IsKind(SyntaxKind.AliasQualifiedName) ||
            parent.IsKind(SyntaxKind.NameColon) ||
            parent.IsKind(SyntaxKind.NameEquals) ||
            (parent.IsKind(SyntaxKind.SimpleAssignmentExpression) && ((AssignmentExpressionSyntax)parent!).Left == name && (parent!.Parent.IsKind(SyntaxKind.ObjectInitializerExpression) || parent.Parent.IsKind(SyntaxKind.WithInitializerExpression))) ||
            name.Ancestors().Any(a => a.IsKind(SyntaxKind.BaseConstructorInitializer) ||
                                      a.IsKind(SyntaxKind.ThisConstructorInitializer) ||
                                      a.IsKind(SyntaxKind.Attribute) ||
                                      (a.IsKind(SyntaxKind.InvocationExpression) && ((InvocationExpressionSyntax)a).Expression.ToString() == "nameof")))
        {
            return false;
        }

        var symbol = model.GetSymbolInfo(name).Symbol;
        if (symbol == null ||
            symbol.IsStatic ||
            (symbol.Kind != SymbolKind.Field && symbol.Kind != SymbolKind.Property && symbol.Kind != SymbolKind.Method && symbol.Kind != SymbolKind.Event) ||
            (symbol.Kind == SymbolKind.Method && ((IMethodSymbol)symbol).MethodKind != MethodKind.Ordinary))
        {
            return false;
        }

        var enclosing = model.GetEnclosingSymbol(name.SpanStart);
        while (enclosing != null &&
               enclosing.Kind == SymbolKind.Method &&
               (((IMethodSymbol)enclosing).MethodKind == MethodKind.AnonymousFunction || ((IMethodSymbol)enclosing).MethodKind == MethodKind.LocalFunction))
        {
            enclosing = enclosing.ContainingSymbol;
        }
        return enclosing != null &&
               enclosing.Kind == SymbolKind.Method &&
               !enclosing.IsStatic &&
               InheritsFrom(enclosing.ContainingType, symbol.ContainingType);
    }

    public override IEnumerable<TextSpan> Find(FileContext file)
    {
        return file.Root.DescendantNodes()
                        .OfType<SimpleNameSyntax>()
                        .Where(n => NeedsThis(n, file.Model))
                        .Select(n => n.Span);
    }

    public override Task<SourceText> Fix(FileContext file)
    {
        return Task.FromResult(file.Text.WithChanges(this.Find(file).Select(s => new TextChange(new TextSpan(s.Start, 0), "this."))));
    }

    #endregion
}

public class IsAsRule : Rule
{
    #region Constructors

    public IsAsRule() : base("isas", false)
    {
    }

    #endregion

    #region Methods

    public override IEnumerable<TextSpan> Find(FileContext file)
    {
        return file.Root.DescendantTokens()
                        .Where(t => (t.IsKind(SyntaxKind.IsKeyword) || t.IsKind(SyntaxKind.AsKeyword)) &&
                                    !t.Parent.IsKind(SyntaxKind.Parameter))
                        .Select(t => t.Span);
    }

    #endregion
}

public class PrimaryConstructorRule : Rule
{
    #region Constructors

    public PrimaryConstructorRule() : base("primary", true)
    {
    }

    #endregion

    #region Methods

    public override IEnumerable<TextSpan> Find(FileContext file)
    {
        return file.Root.DescendantNodes()
                        .OfType<TypeDeclarationSyntax>()
                        .Where(t => (t.IsKind(SyntaxKind.ClassDeclaration) || t.IsKind(SyntaxKind.StructDeclaration)) &&
                                    t.ParameterList != null)
                        .Select(t => t.Identifier.Span);
    }

    public static string? Rebuild(TypeDeclarationSyntax type, FileContext file)
    {
        var newline = file.NewLine();
        var indent = RegionsRule.IndentOf(type) + "    ";
        var changes = new List<TextChange>();
        var fields = new StringBuilder();
        var assignments = new StringBuilder();
        var handled = new HashSet<EqualsValueClauseSyntax>();
        foreach (var parameter in type.ParameterList!.Parameters)
        {
            var symbol = file.Model.GetDeclaredSymbol(parameter)!;
            var memberName = NamingRule.RenameFor(parameter.Identifier.Text, NameKind.Member);
            var uses = type.DescendantNodes()
                           .OfType<IdentifierNameSyntax>()
                           .Where(n => n.Identifier.Text == parameter.Identifier.Text &&
                                       SymbolEqualityComparer.Default.Equals(file.Model.GetSymbolInfo(n).Symbol, symbol))
                           .ToList();
            var initializers = uses.Select(u => u.Ancestors().OfType<EqualsValueClauseSyntax>().FirstOrDefault(e => e.Parent.IsKind(SyntaxKind.PropertyDeclaration) || (e.Parent.IsKind(SyntaxKind.VariableDeclarator) && e.Parent!.Parent!.Parent.IsKind(SyntaxKind.FieldDeclaration))))
                                   .Where(e => e != null)
                                   .Select(e => e!)
                                   .Distinct()
                                   .ToList();
            var existing = type.Members.Where(m => (m.IsKind(SyntaxKind.PropertyDeclaration) && ((PropertyDeclarationSyntax)m).Identifier.Text == memberName) ||
                                                   (m.IsKind(SyntaxKind.FieldDeclaration) && ((FieldDeclarationSyntax)m).Declaration.Variables.Any(v => v.Identifier.Text == memberName)))
                                       .ToList();
            var reused = initializers.FirstOrDefault(e => e.Value.ToString() == parameter.Identifier.Text &&
                                                          ((e.Parent.IsKind(SyntaxKind.PropertyDeclaration) && ((PropertyDeclarationSyntax)e.Parent!).Identifier.Text == memberName) ||
                                                           (e.Parent.IsKind(SyntaxKind.VariableDeclarator) && ((VariableDeclaratorSyntax)e.Parent!).Identifier.Text == memberName)));
            if (existing.Count > 0 &&
                reused == null)
            {
                return null;
            }
            foreach (var initializer in initializers.Where(i => handled.Add(i)))
            {
                var target = "";
                if (initializer.Parent.IsKind(SyntaxKind.PropertyDeclaration))
                {
                    target = ((PropertyDeclarationSyntax)initializer.Parent!).Identifier.Text;
                    var property = (PropertyDeclarationSyntax)initializer.Parent!;
                    changes.Add(new TextChange(TextSpan.FromBounds(property.AccessorList!.Span.End, property.SemicolonToken.Span.End), ""));
                }
                else
                {
                    target = ((VariableDeclaratorSyntax)initializer.Parent!).Identifier.Text;
                    changes.Add(new TextChange(TextSpan.FromBounds(initializer.Parent!.Span.Start + target.Length, initializer.Span.End), ""));
                }
                assignments.Append(indent + "    this." + target + " = " + initializer.Value.ToString() + ";" + newline);
            }
            var bodyUses = uses.Where(u => !initializers.Any(e => e.Span.Contains(u.Span))).ToList();
            if (bodyUses.Count > 0)
            {
                if (reused == null)
                {
                    fields.Append(indent + "private readonly " + parameter.Type + " " + memberName + ";" + newline + newline);
                    assignments.Insert(0, indent + "    this." + memberName + " = " + parameter.Identifier.Text + ";" + newline);
                }
                changes.AddRange(bodyUses.Select(u => new TextChange(u.Span, "this." + memberName)));
            }
        }

        var baseCall = "";
        var baseType = type.BaseList?.Types.FirstOrDefault(b => b.IsKind(SyntaxKind.PrimaryConstructorBaseType));
        if (baseType != null)
        {
            var primaryBase = (PrimaryConstructorBaseTypeSyntax)baseType;
            baseCall = " : base" + primaryBase.ArgumentList;
            changes.Add(new TextChange(primaryBase.ArgumentList.Span, ""));
        }
        changes.Add(new TextChange(type.ParameterList.Span, ""));
        var constructor = indent + "public " + type.Identifier.Text + type.ParameterList + baseCall + newline + indent + "{" + newline + assignments + indent + "}" + newline + newline;
        changes.Add(new TextChange(new TextSpan(type.OpenBraceToken.Span.End, 0), newline + fields + constructor));
        return file.Text.GetSubText(type.Span).WithChanges(changes.Select(c => new TextChange(new TextSpan(c.Span.Start - type.SpanStart, c.Span.Length), c.NewText!))).ToString();
    }

    public override Task<SourceText> Fix(FileContext file)
    {
        var changes = file.Root.DescendantNodes()
                               .OfType<TypeDeclarationSyntax>()
                               .Where(t => (t.IsKind(SyntaxKind.ClassDeclaration) || t.IsKind(SyntaxKind.StructDeclaration)) &&
                                           t.ParameterList != null)
                               .Select(t => (Type: t, Rebuilt: Rebuild(t, file)))
                               .Where(r => r.Rebuilt != null)
                               .Select(r => new TextChange(r.Type.Span, r.Rebuilt!));
        return Task.FromResult(file.Text.WithChanges(changes));
    }

    #endregion
}

public class ContinueRule : Rule
{
    #region Constructors

    public ContinueRule() : base("continue", false)
    {
    }

    #endregion

    #region Methods

    public override IEnumerable<TextSpan> Find(FileContext file)
    {
        return file.Root.DescendantNodes()
                        .OfType<ContinueStatementSyntax>()
                        .Where(c => typeof(CommonForEachStatementSyntax).IsInstanceOfType(c.Ancestors().FirstOrDefault(a => a.IsKind(SyntaxKind.ForEachStatement) ||
                                                                                                                            a.IsKind(SyntaxKind.ForEachVariableStatement) ||
                                                                                                                            a.IsKind(SyntaxKind.ForStatement) ||
                                                                                                                            a.IsKind(SyntaxKind.WhileStatement) ||
                                                                                                                            a.IsKind(SyntaxKind.DoStatement))))
                        .Select(c => c.Span);
    }

    #endregion
}

public class SingleUseRule : Rule
{
    #region Fields

    public const int LongestCaller = 150;
    public const int ShortBody = 8;
    public const int DeepestNesting = 5;
    public const string MigrationsFolder = "Infrastructure/Migrations/";

    public static readonly HashSet<SyntaxKind> OnlySometimesRun = [SyntaxKind.SwitchExpressionArm, SyntaxKind.ConditionalExpression, SyntaxKind.LogicalAndExpression, SyntaxKind.LogicalOrExpression, SyntaxKind.CoalesceExpression];

    public readonly int UseCount;

    #endregion

    #region Constructors

    public SingleUseRule() : this("singleuse", 1)
    {
    }

    protected SingleUseRule(string rule_name, int use_count) : base(rule_name, false)
    {
        this.UseCount = use_count;
    }

    #endregion

    #region Methods

    public static string ReasonToKeep(SyntaxNode method, SimpleNameSyntax use, Dictionary<SyntaxNode, int> caller_lines, bool can_move_call = false)
    {
        SyntaxNode target = use;
        if (use.Parent != null &&
            use.Parent.IsKind(SyntaxKind.SimpleMemberAccessExpression))
        {
            target = use.Parent;
        }
        if (target.Parent == null ||
            !target.Parent.IsKind(SyntaxKind.InvocationExpression))
        {
            return "passed as a callback";
        }

        var call = target.Parent;
        if (method.Span.Contains(call.Span))
        {
            return "calls itself";
        }
        var ownNodes = MethodInliner.OwnNodes(method).ToList();
        if (ownNodes.OfType<YieldStatementSyntax>().Any())
        {
            return "yields";
        }

        var body = ownNodes.OfType<BlockSyntax>().FirstOrDefault(b => b.Parent == method);
        var statementCount = body?.Statements.Count ?? 1;
        var statement = call.Ancestors().OfType<StatementSyntax>().FirstOrDefault();
        var isInsideExpression = statement == null ||
                                 statement.IsKind(SyntaxKind.WhileStatement) ||
                                 (statement.IsKind(SyntaxKind.IfStatement) && statement.Parent.IsKind(SyntaxKind.ElseClause)) ||
                                 call.Ancestors().TakeWhile(a => a != statement).Any(a => OnlySometimesRun.Contains(a.Kind()) || MethodInliner.IsFunction(a));
        var onlyExpression = ownNodes.OfType<ArrowExpressionClauseSyntax>().FirstOrDefault(a => a.Parent == method)?.Expression ??
                             ownNodes.OfType<ReturnStatementSyntax>().FirstOrDefault(r => r.Parent == body)?.Expression;
        var isLongExpression = onlyExpression != null &&
                               MethodInliner.LineCount(onlyExpression) > 1 &&
                               !FitsLongExpression(call, onlyExpression);
        var isLineTooLong = onlyExpression != null &&
                            statementCount == 1 &&
                            MethodInliner.LineCount(onlyExpression) == 1 &&
                            call.SyntaxTree.GetText().Lines.GetLineFromPosition(call.SpanStart).Span.Length - call.Span.Length + onlyExpression.Span.Length > MethodInliner.LongestLine;
        if (!can_move_call &&
            ((isInsideExpression && statementCount > 1) || (statementCount == 1 && isLongExpression) || isLineTooLong))
        {
            return "too much to fit inside an expression";
        }

        // A guard at the top of a void method folds into a plain if, so only deeper returns count there.
        var earlyReturns = ownNodes.OfType<ReturnStatementSyntax>().Where(r => r.Parent != body &&
                                                                              (r.Expression != null || NestingOf(r, method) > 1 || r.Ancestors().TakeWhile(a => a != method).Any(a => a.IsKind(SyntaxKind.ForEachStatement) || a.IsKind(SyntaxKind.ForStatement) || a.IsKind(SyntaxKind.WhileStatement))));
        if (!call.Parent.IsKind(SyntaxKind.ReturnStatement) &&
            !(statement != null && MethodInliner.IsLastThingDone(statement)) &&
            earlyReturns.Any())
        {
            return "answers from the middle";
        }

        var caller = call.Ancestors().OfType<MemberDeclarationSyntax>().First();
        var methodLines = MethodInliner.LineCount(method);
        if (methodLines > ShortBody &&
            IsNamedOutcome(call))
        {
            return "names one outcome of a choice";
        }
        var callerLines = caller_lines.GetValueOrDefault(caller, MethodInliner.LineCount(caller));
        if (methodLines > ShortBody &&
            callerLines + methodLines > LongestCaller)
        {
            return "caller would be too long";
        }
        if (NestingOf(call, caller) + ownNodes.OfType<BlockSyntax>().Select(b => NestingOf(b, method)).DefaultIfEmpty(0).Max() > DeepestNesting)
        {
            return "nested too deep";
        }
        caller_lines[caller] = callerLines + methodLines;
        return "";
    }

    public static bool IsNamedOutcome(SyntaxNode call)
    {
        // The call is all one branch does, so the choice reads as a list of what can happen.
        return call.Parent.IsKind(SyntaxKind.ExpressionStatement) &&
               call.Parent!.Parent.IsKind(SyntaxKind.Block) &&
               (call.Parent.Parent!.Parent.IsKind(SyntaxKind.IfStatement) || call.Parent.Parent.Parent.IsKind(SyntaxKind.ElseClause)) &&
               ((BlockSyntax)call.Parent.Parent).Statements.Where(s => !s.IsKind(SyntaxKind.ReturnStatement)).Count() == 1;
    }

    public static bool FitsLongExpression(SyntaxNode call, ExpressionSyntax expression)
    {
        // Joined conditions fit into an if that asks them on their own or joins them the same way.
        var isCondition = expression.IsKind(SyntaxKind.LogicalAndExpression) || expression.IsKind(SyntaxKind.LogicalOrExpression);
        return call.Parent.IsKind(SyntaxKind.ReturnStatement) ||
               call.Parent.IsKind(SyntaxKind.EqualsValueClause) ||
               call.Parent.IsKind(SyntaxKind.ExpressionStatement) ||
               (isCondition && (call.Parent.IsKind(SyntaxKind.IfStatement) || call.Parent.IsKind(expression.Kind())));
    }

    public static int NestingOf(SyntaxNode node, SyntaxNode owner)
    {
        return node.Ancestors().TakeWhile(a => a != owner).Count(a => a.IsKind(SyntaxKind.Block) && a.Parent != owner);
    }

    public override IEnumerable<TextSpan> Find(FileContext file)
    {
        if (this.UseCount == 1 &&
            file.RelativePath.StartsWith(MigrationsFolder))
        {
            yield break;
        }

        file.Owner.CountMethodReferences();
        var callerLines = new Dictionary<SyntaxNode, int>();
        foreach (var declared in DeclaredName.FindAll(file.Root).Where(d => d.Kind == NameKind.Member &&
                                                                            (d.Declaration.IsKind(SyntaxKind.MethodDeclaration) || d.Declaration.IsKind(SyntaxKind.LocalFunctionStatement)))
                                             .OrderBy(d => MethodInliner.LineCount(d.Declaration)))
        {
            var method = (IMethodSymbol?)file.Model.GetDeclaredSymbol(declared.Declaration);
            if (method != null &&
                (method.DeclaredAccessibility == Accessibility.Private || method.MethodKind == MethodKind.LocalFunction) &&
                !method.IsOverride &&
                method.GetAttributes().Length == 0 &&
                file.Owner.MethodReferences.GetValueOrDefault(method.OriginalDefinition) == this.UseCount)
            {
                var reason = this.UseCount == 0 ? "" : ReasonToKeep(declared.Declaration, file.Owner.MethodUses[method.OriginalDefinition][0], callerLines);
                if (reason == "")
                {
                    yield return declared.Identifier.Span;
                }
            }
        }
    }

    #endregion
}

public class OneCallerRule : Rule
{
    #region Fields

    public const int MostChoices = 4;

    #endregion

    #region Constructors

    public OneCallerRule() : base("onecaller", false)
    {
    }

    #endregion

    #region Methods

    public static bool AreOneChoice(SyntaxNode first, SyntaxNode second)
    {
        // Only one of the two can run: they sit in different branches, or the first branch returns before the second.
        var shared = first.Ancestors().First(a => a.Span.Contains(second.Span));
        if (IsRepeatedOrPassedOn(first, shared) ||
            IsRepeatedOrPassedOn(second, shared))
        {
            return false;
        }

        var firstBranch = first.AncestorsAndSelf().First(a => a.Parent == shared);
        var secondBranch = second.AncestorsAndSelf().First(a => a.Parent == shared);
        if (shared.IsKind(SyntaxKind.IfStatement))
        {
            return firstBranch != ((IfStatementSyntax)shared).Condition &&
                   secondBranch != ((IfStatementSyntax)shared).Condition;
        }
        if (shared.IsKind(SyntaxKind.ConditionalExpression))
        {
            return firstBranch != ((ConditionalExpressionSyntax)shared).Condition &&
                   secondBranch != ((ConditionalExpressionSyntax)shared).Condition;
        }
        if (shared.IsKind(SyntaxKind.SwitchStatement) ||
            shared.IsKind(SyntaxKind.SwitchExpression))
        {
            return true;
        }
        if (shared.IsKind(SyntaxKind.Block) &&
            firstBranch.IsKind(SyntaxKind.IfStatement))
        {
            var branch = ((IfStatementSyntax)firstBranch).Statement;
            return branch.Span.Contains(first.Span) &&
                   branch.DescendantNodesAndSelf().OfType<StatementSyntax>().Last().IsKind(SyntaxKind.ReturnStatement);
        }
        return false;
    }

    public static bool IsRepeatedOrPassedOn(SyntaxNode node, SyntaxNode shared)
    {
        return node.Ancestors().TakeWhile(a => a != shared).Any(a => a.IsKind(SyntaxKind.ForEachStatement) ||
                                                                     a.IsKind(SyntaxKind.ForStatement) ||
                                                                     a.IsKind(SyntaxKind.WhileStatement) ||
                                                                     MethodInliner.IsFunction(a));
    }

    public override IEnumerable<TextSpan> Find(FileContext file)
    {
        if (file.RelativePath.StartsWith(SingleUseRule.MigrationsFolder))
        {
            yield break;
        }

        file.Owner.CountMethodReferences();
        var callerLines = new Dictionary<SyntaxNode, int>();
        foreach (var declared in DeclaredName.FindAll(file.Root).Where(d => d.Kind == NameKind.Member &&
                                                                            (d.Declaration.IsKind(SyntaxKind.MethodDeclaration) || d.Declaration.IsKind(SyntaxKind.LocalFunctionStatement)))
                                             .OrderBy(d => MethodInliner.LineCount(d.Declaration)))
        {
            var method = (IMethodSymbol?)file.Model.GetDeclaredSymbol(declared.Declaration);
            if (method != null &&
                (method.DeclaredAccessibility == Accessibility.Private || method.MethodKind == MethodKind.LocalFunction) &&
                method.GetAttributes().Length == 0 &&
                file.Owner.MethodUses.TryGetValue(method.OriginalDefinition, out var uses) &&
                uses.Count > 1 &&
                uses.Select(u => u.Ancestors().OfType<MemberDeclarationSyntax>().First()).Distinct().Count() == 1)
            {
                var isOneChoice = uses.Count <= MostChoices &&
                                  uses.SelectMany((u, i) => uses.Skip(i + 1).Select(v => AreOneChoice(u, v))).All(c => c);
                var isSameQuestion = !method.ReturnsVoid &&
                                     uses.Select(u => u.Ancestors().FirstOrDefault(a => a.IsKind(SyntaxKind.InvocationExpression))?.ToString()).Distinct().Count() == 1;
                if ((isOneChoice || isSameQuestion) &&
                    SingleUseRule.ReasonToKeep(declared.Declaration, uses[0], callerLines, true) == "")
                {
                    yield return declared.Identifier.Span;
                }
            }
        }
    }

    #endregion
}

public class UnusedRule : SingleUseRule
{
    #region Constructors

    public UnusedRule() : base("unused", 0)
    {
    }

    #endregion
}

public class WrapperRule : Rule
{
    #region Constructors

    public WrapperRule() : base("wrapper", false)
    {
    }

    #endregion

    #region Methods

    public static ExpressionSyntax? OnlyExpressionOf(MethodDeclarationSyntax method)
    {
        if (method.ExpressionBody != null)
        {
            return method.ExpressionBody.Expression;
        }
        if (method.Body == null ||
            method.Body.Statements.Count != 1)
        {
            return null;
        }
        var statement = method.Body.Statements[0];
        if (statement.IsKind(SyntaxKind.ExpressionStatement))
        {
            return ((ExpressionStatementSyntax)statement).Expression;
        }
        if (statement.IsKind(SyntaxKind.ReturnStatement))
        {
            return ((ReturnStatementSyntax)statement).Expression;
        }
        return null;
    }

    public override IEnumerable<TextSpan> Find(FileContext file)
    {
        return file.Root.DescendantNodes()
                        .OfType<MethodDeclarationSyntax>()
                        .Where(m => m.Modifiers.Any(SyntaxKind.PrivateKeyword) &&
                                    OnlyExpressionOf(m).IsKind(SyntaxKind.InvocationExpression))
                        .Select(m => m.Identifier.Span);
    }

    #endregion
}

public class LabelVariableRule : Rule
{
    #region Constructors

    public LabelVariableRule() : base("labelvar", false)
    {
    }

    #endregion

    #region Methods

    public override IEnumerable<TextSpan> Find(FileContext file)
    {
        foreach (var declaration in file.Root.DescendantNodes()
                                             .OfType<LocalDeclarationStatementSyntax>()
                                             .Where(d => !d.IsConst &&
                                                         d.UsingKeyword.IsKind(SyntaxKind.None) &&
                                                         d.Declaration.Variables.Count == 1 &&
                                                         d.Declaration.Variables[0].Initializer != null))
        {
            var declarator = declaration.Declaration.Variables[0];
            var local = file.Model.GetDeclaredSymbol(declarator);
            var uses = declaration.Parent!.DescendantNodes()
                                          .OfType<IdentifierNameSyntax>()
                                          .Where(n => n.Identifier.Text == declarator.Identifier.Text &&
                                                      SymbolEqualityComparer.Default.Equals(file.Model.GetSymbolInfo(n).Symbol, local))
                                          .ToList();
            if (uses.Count == 1 &&
                !(uses[0].Parent.IsKind(SyntaxKind.SimpleAssignmentExpression) && ((AssignmentExpressionSyntax)uses[0].Parent!).Left == uses[0]) &&
                !uses[0].Parent.IsKind(SyntaxKind.Argument))
            {
                yield return declarator.Identifier.Span;
            }
        }
    }

    #endregion
}
