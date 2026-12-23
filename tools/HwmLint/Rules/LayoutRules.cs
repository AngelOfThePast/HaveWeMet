namespace HwmLint;

public class BracesRule : Rule
{
    #region Constructors

    public BracesRule() : base("braces", true)
    {
    }

    #endregion

    #region Methods

    public static StatementSyntax? EmbeddedStatementOf(SyntaxNode node)
    {
        switch (node.Kind())
        {
            case SyntaxKind.IfStatement:
            {
                return ((IfStatementSyntax)node).Statement;
            }
            case SyntaxKind.ElseClause:
            {
                var statement = ((ElseClauseSyntax)node).Statement;
                if (statement.IsKind(SyntaxKind.IfStatement))
                {
                    return null;
                }
                return statement;
            }
            case SyntaxKind.ForEachStatement:
            case SyntaxKind.ForEachVariableStatement:
            {
                return ((CommonForEachStatementSyntax)node).Statement;
            }
            case SyntaxKind.ForStatement:
            {
                return ((ForStatementSyntax)node).Statement;
            }
            case SyntaxKind.WhileStatement:
            {
                return ((WhileStatementSyntax)node).Statement;
            }
            case SyntaxKind.DoStatement:
            {
                return ((DoStatementSyntax)node).Statement;
            }
            case SyntaxKind.LockStatement:
            {
                return ((LockStatementSyntax)node).Statement;
            }
            case SyntaxKind.FixedStatement:
            {
                return ((FixedStatementSyntax)node).Statement;
            }
            case SyntaxKind.UsingStatement:
            {
                var statement = ((UsingStatementSyntax)node).Statement;
                if (statement.IsKind(SyntaxKind.UsingStatement))
                {
                    return null;
                }
                return statement;
            }
        }
        return null;
    }

    public static List<StatementSyntax> FindBraceless(SyntaxNode root)
    {
        return root.DescendantNodes()
                   .Select(n => EmbeddedStatementOf(n))
                   .Where(s => s != null &&
                               !s.IsKind(SyntaxKind.Block))
                   .Select(s => s!)
                   .ToList();
    }

    public override IEnumerable<TextSpan> Find(FileContext file)
    {
        return FindBraceless(file.Root).Select(s => s.Span);
    }

    public override async Task<SourceText> Fix(FileContext file)
    {
        var bracedRoot = file.Root.ReplaceNodes(FindBraceless(file.Root), (original, rewritten) => SyntaxFactory.Block(rewritten).WithAdditionalAnnotations(Formatter.Annotation));
        var formatted = await Formatter.FormatAsync(file.Source.WithSyntaxRoot(bracedRoot), Formatter.Annotation);
        return await formatted.GetTextAsync();
    }

    #endregion
}

public class RegionsRule : Rule
{
    #region Fields

    public static readonly string[] MethodRegions = ["Start and Stop", "Up and Down", "Game Events", "Responses", "Drawing", "Layout", "Actions", "Loading", "Get", "Add", "Update", "Delete", "Answers", "Methods", "Helpers"];

    public static readonly string[] GroupNames = ["Fields", "Properties", "Events", "Constructors", .. MethodRegions, "Nested Classes"];

    #endregion

    #region Constructors

    public RegionsRule() : base("regions", true)
    {
    }

    #endregion

    #region Methods

    public static string GroupOf(MemberDeclarationSyntax member)
    {
        switch (member.Kind())
        {
            case SyntaxKind.FieldDeclaration:
            {
                return "Fields";
            }
            case SyntaxKind.EventFieldDeclaration:
            case SyntaxKind.EventDeclaration:
            {
                return "Events";
            }
            case SyntaxKind.PropertyDeclaration:
            case SyntaxKind.IndexerDeclaration:
            {
                return "Properties";
            }
            case SyntaxKind.ConstructorDeclaration:
            case SyntaxKind.DestructorDeclaration:
            {
                return "Constructors";
            }
            case SyntaxKind.ClassDeclaration:
            case SyntaxKind.StructDeclaration:
            case SyntaxKind.RecordDeclaration:
            case SyntaxKind.RecordStructDeclaration:
            case SyntaxKind.InterfaceDeclaration:
            case SyntaxKind.EnumDeclaration:
            case SyntaxKind.DelegateDeclaration:
            {
                return "Nested Classes";
            }
        }
        return MethodRegionOf(member);
    }

    public static string MethodRegionOf(MemberDeclarationSyntax method)
    {
        var openRegions = new Stack<string>();
        foreach (var directive in method.Parent!.DescendantTrivia()
                                                .Where(t => t.SpanStart < method.SpanStart))
        {
            if (directive.IsKind(SyntaxKind.RegionDirectiveTrivia))
            {
                openRegions.Push(directive.ToString()["#region".Length..].Trim());
            }
            else if (directive.IsKind(SyntaxKind.EndRegionDirectiveTrivia) &&
                     openRegions.Count > 0)
            {
                openRegions.Pop();
            }
        }
        return openRegions.TryPeek(out var region) && MethodRegions.Contains(region) ? region : "Methods";
    }

    public static bool IsPrivateAutoProperty(MemberDeclarationSyntax member)
    {
        return member.IsKind(SyntaxKind.PropertyDeclaration) &&
               member.Modifiers.Any(SyntaxKind.PrivateKeyword) &&
               ((PropertyDeclarationSyntax)member).AccessorList != null &&
               !member.ToString().Contains('\n');
    }

    public static bool CanRebuild(TypeDeclarationSyntax type)
    {
        return !type.IsKind(SyntaxKind.InterfaceDeclaration) &&
               !type.OpenBraceToken.IsMissing &&
               !type.OpenBraceToken.IsKind(SyntaxKind.None) &&
               type.Members.Count > 0 &&
               !type.DescendantTrivia().Any(t => t.IsKind(SyntaxKind.IfDirectiveTrivia));
    }

    public static string Rebuild(TypeDeclarationSyntax type, string indent, string newline, bool rebuild_nested, Func<string, List<MemberDeclarationSyntax>>? choose_members = null)
    {
        var memberIndent = indent + "    ";
        var builder = new StringBuilder();
        builder.Append(type.SyntaxTree.GetText().ToString(TextSpan.FromBounds(type.SpanStart, type.OpenBraceToken.Span.End)));
        builder.Append(newline);
        var groups = GroupNames.Select(g => (Name: g, Members: choose_members?.Invoke(g) ?? type.Members.Where(m => GroupOf(m) == g).ToList()))
                               .Where(g => g.Members.Count > 0)
                               .ToList();
        foreach (var group in groups)
        {
            if (group.Name != groups[0].Name)
            {
                builder.Append(newline);
            }
            builder.Append(memberIndent + "#region " + group.Name + newline + newline);
            var memberTexts = new List<string>();
            foreach (var member in group.Members)
            {
                var memberText = new StringBuilder();
                foreach (var trivia in member.GetLeadingTrivia().Where(t => !t.IsKind(SyntaxKind.WhitespaceTrivia) &&
                                                                            !t.IsKind(SyntaxKind.EndOfLineTrivia) &&
                                                                            !t.IsKind(SyntaxKind.RegionDirectiveTrivia) &&
                                                                            !t.IsKind(SyntaxKind.EndRegionDirectiveTrivia)))
                {
                    memberText.Append(memberIndent + trivia.ToFullString().TrimEnd() + newline);
                }
                var nested = member as TypeDeclarationSyntax;
                if (rebuild_nested &&
                    nested != null &&
                    CanRebuild(nested))
                {
                    memberText.Append(memberIndent + Rebuild(nested, memberIndent, newline, true));
                }
                else
                {
                    memberText.Append(memberIndent + member.ToString());
                }
                foreach (var trivia in member.GetTrailingTrivia().Where(t => t.IsKind(SyntaxKind.SingleLineCommentTrivia)))
                {
                    memberText.Append(" " + trivia.ToString());
                }
                memberTexts.Add(memberText.ToString());
            }
            for (var i = 0; i < memberTexts.Count; i++)
            {
                var staysTogether = i > 0 &&
                                    (group.Name is "Fields" or "Events" ||
                                     (IsPrivateAutoProperty(group.Members[i - 1]) && IsPrivateAutoProperty(group.Members[i])));
                builder.Append((i == 0 ? "" : staysTogether ? newline : newline + newline) + memberTexts[i]);
            }
            builder.Append(newline + newline);
            builder.Append(memberIndent + "#endregion" + newline);
        }
        builder.Append(indent + "}");
        if (!type.SemicolonToken.IsKind(SyntaxKind.None))
        {
            builder.Append(';');
        }
        return builder.ToString();
    }

    public static string IndentOf(TypeDeclarationSyntax type)
    {
        var text = type.SyntaxTree.GetText();
        var line = text.Lines.GetLineFromPosition(type.SpanStart);
        return text.ToString(TextSpan.FromBounds(line.Start, type.SpanStart));
    }

    public static string Squash(string code)
    {
        return Regex.Replace(code, "\\s+", "");
    }

    public static bool NeedsRebuild(TypeDeclarationSyntax type, string newline, bool rebuild_nested)
    {
        return CanRebuild(type) &&
               Squash(Rebuild(type, IndentOf(type), newline, rebuild_nested)) != Squash(type.ToString());
    }

    public override IEnumerable<TextSpan> Find(FileContext file)
    {
        return file.Root.DescendantNodes()
                        .OfType<TypeDeclarationSyntax>()
                        .Where(t => NeedsRebuild(t, file.NewLine(), false))
                        .Select(t => t.Identifier.Span);
    }

    public override Task<SourceText> Fix(FileContext file)
    {
        var changes = file.Root.DescendantNodes()
                               .OfType<TypeDeclarationSyntax>()
                               .Where(t => !t.Parent.IsKind(SyntaxKind.ClassDeclaration) &&
                                           !t.Parent.IsKind(SyntaxKind.StructDeclaration) &&
                                           !t.Parent.IsKind(SyntaxKind.RecordDeclaration) &&
                                           NeedsRebuild(t, file.NewLine(), true))
                               .Select(t => new TextChange(t.Span, Rebuild(t, IndentOf(t), file.NewLine(), true)));
        return Task.FromResult(file.Text.WithChanges(changes));
    }

    #endregion
}

public class DeclarationRule : Rule
{
    #region Constructors

    public DeclarationRule() : base("declaration", true)
    {
    }

    #endregion

    #region Methods

    public static SyntaxToken FirstTokenAfterAttributes(SyntaxNode node, SyntaxList<AttributeListSyntax> attribute_lists)
    {
        if (attribute_lists.Count > 0)
        {
            return attribute_lists.Last().GetLastToken().GetNextToken();
        }
        return node.GetFirstToken();
    }

    public static SyntaxToken LastHeaderToken(SyntaxNode node)
    {
        switch (node.Kind())
        {
            case SyntaxKind.LocalFunctionStatement:
            {
                var function = (LocalFunctionStatementSyntax)node;
                return (function.Body?.OpenBraceToken ?? function.ExpressionBody?.ArrowToken ?? function.SemicolonToken).GetPreviousToken();
            }
            case SyntaxKind.DelegateDeclaration:
            {
                return ((DelegateDeclarationSyntax)node).SemicolonToken.GetPreviousToken();
            }
        }
        var type = node as BaseTypeDeclarationSyntax;
        if (type != null)
        {
            if (type.OpenBraceToken.IsKind(SyntaxKind.None))
            {
                return type.SemicolonToken.GetPreviousToken();
            }
            return type.OpenBraceToken.GetPreviousToken();
        }
        var method = (BaseMethodDeclarationSyntax)node;
        return (method.Body?.OpenBraceToken ?? method.ExpressionBody?.ArrowToken ?? method.SemicolonToken).GetPreviousToken();
    }

    public override IEnumerable<TextSpan> Find(FileContext file)
    {
        foreach (var node in file.Root.DescendantNodes().Where(n => n.IsKind(SyntaxKind.LocalFunctionStatement) ||
                                                                    n.IsKind(SyntaxKind.DelegateDeclaration) ||
                                                                    typeof(BaseTypeDeclarationSyntax).IsInstanceOfType(n) ||
                                                                    typeof(BaseMethodDeclarationSyntax).IsInstanceOfType(n)))
        {
            var attributeLists = new SyntaxList<AttributeListSyntax>();
            var member = node as MemberDeclarationSyntax;
            if (member != null)
            {
                attributeLists = member.AttributeLists;
            }
            else
            {
                attributeLists = ((LocalFunctionStatementSyntax)node).AttributeLists;
            }
            var first = FirstTokenAfterAttributes(node, attributeLists);
            var last = LastHeaderToken(node);
            if (file.LineOf(first.SpanStart) != file.LineOf(last.SpanStart))
            {
                yield return TextSpan.FromBounds(first.SpanStart, last.Span.End);
            }
        }
    }

    public override Task<SourceText> Fix(FileContext file)
    {
        var changes = this.Find(file)
                          .Where(s => !file.Root.DescendantTrivia(s).Any(t => t.IsKind(SyntaxKind.SingleLineCommentTrivia)))
                          .Select(s => new TextChange(s, Regex.Replace(file.Text.ToString(s), "\\s*\\r?\\n\\s*", " ").Replace("( ", "(").Replace(" )", ")")));
        return Task.FromResult(file.Text.WithChanges(changes));
    }

    #endregion
}

public class SummaryCommentRule : Rule
{
    #region Constructors

    public SummaryCommentRule() : base("summary", false)
    {
    }

    #endregion

    #region Methods

    public override IEnumerable<TextSpan> Find(FileContext file)
    {
        return file.Text.Lines.Where(l => l.ToString().TrimStart().StartsWith("/// <summary>") && !file.RelativePath.EndsWith(".Designer.cs"))
                              .Select(l => l.Span);
    }

    #endregion
}

public class ConditionsRule : Rule
{
    #region Constructors

    public ConditionsRule() : base("conditions", true)
    {
    }

    #endregion

    #region Methods

    public static bool IsLogical(SyntaxNode? node)
    {
        return node.IsKind(SyntaxKind.LogicalAndExpression) ||
               node.IsKind(SyntaxKind.LogicalOrExpression);
    }

    public override IEnumerable<TextSpan> Find(FileContext file)
    {
        foreach (var top in file.Root.DescendantNodes().Where(n => IsLogical(n) &&
                                                                   !IsLogical(n.Parent) &&
                                                                   !(n.Parent.IsKind(SyntaxKind.ParenthesizedExpression) && IsLogical(n.Parent!.Parent))))
        {
            // Whether a condition gets broken up is judged by eye (too long? one thought?), so one line is always fine.
            if (file.LineOf(top.SpanStart) == file.LineOf(top.Span.End))
            {
                continue;
            }

            var broken = top.DescendantNodesAndSelf()
                            .Where(n => IsLogical(n))
                            .Select(n => (BinaryExpressionSyntax)n)
                            .Any(b => file.LineOf(b.OperatorToken.SpanStart) == file.LineOf(b.Right.SpanStart) ||
                                      file.LineOf(b.OperatorToken.SpanStart) != file.LineOf(b.Left.Span.End));
            if (broken)
            {
                yield return top.Span;
            }
        }
    }

    public static List<(ExpressionSyntax Operand, string Operator)> Flatten(ExpressionSyntax expression)
    {
        if (IsLogical(expression))
        {
            var binary = (BinaryExpressionSyntax)expression;
            var parts = Flatten(binary.Left);
            parts[^1] = (parts[^1].Operand, binary.OperatorToken.Text);
            parts.AddRange(Flatten(binary.Right));
            return parts;
        }
        return [(expression, "")];
    }

    public static string Render(ExpressionSyntax expression, int column, string newline)
    {
        var builder = new StringBuilder();
        foreach (var part in Flatten(expression))
        {
            var operand = part.Operand;
            var prefix = "";
            if (operand.IsKind(SyntaxKind.LogicalNotExpression) &&
                ((PrefixUnaryExpressionSyntax)operand).Operand.IsKind(SyntaxKind.ParenthesizedExpression))
            {
                prefix = "!";
                operand = ((PrefixUnaryExpressionSyntax)operand).Operand;
            }
            if (operand.IsKind(SyntaxKind.ParenthesizedExpression) &&
                IsLogical(((ParenthesizedExpressionSyntax)operand).Expression))
            {
                builder.Append(prefix + "(" + Render(((ParenthesizedExpressionSyntax)operand).Expression, column + prefix.Length + 1, newline) + ")");
            }
            else
            {
                builder.Append(part.Operand.ToString());
            }
            if (part.Operator != "")
            {
                builder.Append(" " + part.Operator + newline + new string(' ', column));
            }
        }
        return builder.ToString();
    }

    public override Task<SourceText> Fix(FileContext file)
    {
        var changes = new List<TextChange>();
        var tops = file.Root.DescendantNodes()
                            .Where(n => IsLogical(n) &&
                                        file.LineOf(n.SpanStart) != file.LineOf(n.Span.End) &&
                                        !IsLogical(n.Parent) &&
                                        !(n.Parent.IsKind(SyntaxKind.ParenthesizedExpression) && IsLogical(n.Parent!.Parent)) &&
                                        !n.Ancestors().Any(a => a.IsKind(SyntaxKind.InterpolatedStringExpression)) &&
                                        !n.DescendantTrivia().Any(t => t.IsKind(SyntaxKind.SingleLineCommentTrivia) || t.IsKind(SyntaxKind.MultiLineCommentTrivia)))
                            .Select(n => (ExpressionSyntax)n)
                            .ToList();
        var pending = tops.Select(t => (Top: t, Rendered: Render(t, t.SpanStart - file.Text.Lines.GetLineFromPosition(t.SpanStart).Start, file.NewLine())))
                          .Where(p => p.Rendered != p.Top.ToString())
                          .ToList();
        foreach (var change in pending.Where(p => !pending.Any(o => o.Top != p.Top &&
                                                                    o.Top.Span.Contains(p.Top.Span))))
        {
            changes.Add(new TextChange(change.Top.Span, change.Rendered));
        }
        return Task.FromResult(file.Text.WithChanges(changes));
    }

    #endregion
}

public class LinqChainRule : Rule
{
    #region Constructors

    public LinqChainRule() : base("linqchain", true)
    {
    }

    #endregion

    #region Methods

    public static bool IsLinqCall(SyntaxNode? node, SemanticModel model)
    {
        if (!node.IsKind(SyntaxKind.InvocationExpression))
        {
            return false;
        }
        var symbolInfo = model.GetSymbolInfo(node!);
        var symbol = symbolInfo.Symbol ?? symbolInfo.CandidateSymbols.FirstOrDefault();
        if (symbol == null ||
            symbol.Kind != SymbolKind.Method)
        {
            return false;
        }
        var method = (IMethodSymbol)symbol;
        var owner = (method.ReducedFrom ?? method).ContainingType.ToDisplayString();
        return owner == "System.Linq.Enumerable" ||
               owner == "System.Linq.Queryable";
    }

    public override IEnumerable<TextSpan> Find(FileContext file)
    {
        foreach (var invocation in file.Root.DescendantNodes()
                                            .OfType<InvocationExpressionSyntax>()
                                            .Where(i => i.Expression.IsKind(SyntaxKind.SimpleMemberAccessExpression)))
        {
            var access = (MemberAccessExpressionSyntax)invocation.Expression;
            var top = invocation.AncestorsAndSelf().First(a => IsChainTop(a));
            if (file.LineOf(top.SpanStart) != file.LineOf(top.Span.End) &&
                IsLinqCall(invocation, file.Model) &&
                IsLinqCall(access.Expression, file.Model) &&
                file.LineOf(access.OperatorToken.SpanStart) == file.LineOf(access.Expression.Span.End))
            {
                yield return access.OperatorToken.Span;
            }
        }
    }

    public static List<(SyntaxToken Dot, ExpressionSyntax Node)> SegmentsOf(ExpressionSyntax top)
    {
        var segments = new List<(SyntaxToken Dot, ExpressionSyntax Node)>();
        var current = top;
        while (true)
        {
            if (current.IsKind(SyntaxKind.InvocationExpression) &&
                ((InvocationExpressionSyntax)current).Expression.IsKind(SyntaxKind.SimpleMemberAccessExpression))
            {
                var access = (MemberAccessExpressionSyntax)((InvocationExpressionSyntax)current).Expression;
                segments.Insert(0, (access.OperatorToken, current));
                current = access.Expression;
            }
            else if (current.IsKind(SyntaxKind.SimpleMemberAccessExpression) &&
                     !current.Parent.IsKind(SyntaxKind.InvocationExpression))
            {
                var access = (MemberAccessExpressionSyntax)current;
                segments.Insert(0, (access.OperatorToken, current));
                current = access.Expression;
            }
            else
            {
                return segments;
            }
        }
    }

    public static bool IsChainTop(SyntaxNode node)
    {
        var parent = node.Parent;
        if (parent.IsKind(SyntaxKind.InvocationExpression))
        {
            parent = parent!.Parent;
        }
        return (node.IsKind(SyntaxKind.InvocationExpression) || node.IsKind(SyntaxKind.SimpleMemberAccessExpression)) &&
               !(node.Parent.IsKind(SyntaxKind.SimpleMemberAccessExpression) && ((MemberAccessExpressionSyntax)node.Parent!).Expression == node);
    }

    public static string? Render(ExpressionSyntax top, FileContext file)
    {
        var segments = SegmentsOf(top);
        var firstLinq = segments.FindIndex(s => IsLinqCall(s.Node, file.Model));
        if (firstLinq < 0 ||
            firstLinq == segments.Count - 1)
        {
            return null;
        }
        var dot = segments[firstLinq].Dot;
        var column = dot.SpanStart - file.Text.Lines.GetLineFromPosition(dot.SpanStart).Start;
        var builder = new StringBuilder(file.Text.ToString(TextSpan.FromBounds(top.SpanStart, segments[firstLinq].Node.Span.End)));
        foreach (var segment in segments.Skip(firstLinq + 1))
        {
            builder.Append(file.NewLine() + new string(' ', column) + file.Text.ToString(TextSpan.FromBounds(segment.Dot.SpanStart, segment.Node.Span.End)));
        }
        return builder.ToString();
    }

    public override Task<SourceText> Fix(FileContext file)
    {
        var pending = file.Root.DescendantNodes()
                               .Where(n => IsChainTop(n) &&
                                           file.LineOf(n.SpanStart) != file.LineOf(n.Span.End) &&
                                           !n.Ancestors().Any(a => a.IsKind(SyntaxKind.InterpolatedStringExpression)) &&
                                           !n.DescendantTrivia().Any(t => t.IsKind(SyntaxKind.SingleLineCommentTrivia) || t.IsKind(SyntaxKind.MultiLineCommentTrivia)))
                               .Select(n => (Top: (ExpressionSyntax)n, Rendered: Render((ExpressionSyntax)n, file)))
                               .Where(p => p.Rendered != null &&
                                           p.Rendered != p.Top.ToString())
                               .ToList();
        var changes = pending.Where(p => !pending.Any(o => o.Top != p.Top &&
                                                           o.Top.Span.Contains(p.Top.Span)))
                             .Select(p => new TextChange(p.Top.Span, p.Rendered!));
        return Task.FromResult(file.Text.WithChanges(changes));
    }

    #endregion
}
