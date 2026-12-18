namespace HwmLint;

public class NamingRule : Rule
{
    #region Fields

    public static readonly Regex ThisCase = new("^[A-Z][A-Za-z0-9]*$");

    public static readonly Regex SnakeCase = new("^[a-z][a-z0-9]*(_[a-z0-9]+)*$");

    public static readonly Regex CamelCase = new("^[a-z][A-Za-z0-9]*$");

    public Dictionary<ISymbol, string>? Renames;

    #endregion

    #region Constructors

    public NamingRule() : base("naming", true)
    {
    }

    #endregion

    #region Methods

    public static bool FitsCase(DeclaredName declared)
    {
        var text = declared.Identifier.Text;
        switch (declared.Kind)
        {
            case NameKind.Member:
            {
                return ThisCase.IsMatch(text);
            }
            case NameKind.Parameter:
            {
                return SnakeCase.IsMatch(text);
            }
            case NameKind.Local:
            {
                return CamelCase.IsMatch(text);
            }
        }
        return true;
    }

    public static string KeptName(SimpleNameSyntax name, string new_name)
    {
        if (name.Parent.IsKind(SyntaxKind.AnonymousObjectMemberDeclarator) &&
            ((AnonymousObjectMemberDeclaratorSyntax)name.Parent!).NameEquals == null)
        {
            return name.Identifier.Text + " = " + new_name;
        }
        if (name.Parent.IsKind(SyntaxKind.Argument) &&
            ((ArgumentSyntax)name.Parent!).NameColon == null &&
            name.Parent.Parent.IsKind(SyntaxKind.TupleExpression))
        {
            return name.Identifier.Text + ": " + new_name;
        }
        return new_name;
    }

    public static bool IsDatabaseColumn(DeclaredName declared)
    {
        var type = declared.Declaration.Ancestors().OfType<BaseTypeDeclarationSyntax>().FirstOrDefault();
        return declared.Kind == NameKind.Member &&
               ((type != null && type.Identifier.Text.EndsWith("DTO")) ||
                declared.Declaration.SyntaxTree.FilePath.Contains("\\DTOs\\"));
    }

    public static IEnumerable<DeclaredName> FindMisnamed(SyntaxNode root)
    {
        return DeclaredName.FindAll(root)
                           .Where(d => d.Kind != NameKind.LambdaParameter &&
                                       !DeclaredName.IsDiscard(d.Identifier.Text) &&
                                       !FitsCase(d) &&
                                       !IsDatabaseColumn(d));
    }

    public static string Capitalized(string word)
    {
        if (word.Length > 1 &&
            word.ToUpperInvariant() == word)
        {
            return word[..1] + word[1..].ToLowerInvariant();
        }
        return char.ToUpperInvariant(word[0]) + word[1..];
    }

    public static string RenameFor(string declared_name, NameKind name_kind)
    {
        var words = Regex.Matches(declared_name, "[A-Z]?[a-z]+|[A-Z]+(?![a-z])|[0-9]+").Select(m => m.Value).ToList();
        if (name_kind == NameKind.Parameter)
        {
            return string.Join("_", words.Select(w => w.ToLowerInvariant()));
        }
        if (name_kind == NameKind.Local)
        {
            return words[0].ToLowerInvariant() + string.Concat(words.Skip(1).Select(w => Capitalized(w)));
        }
        return string.Concat(words.Select(w => Capitalized(w)));
    }

    public static bool CanRename(ISymbol symbol, string new_name, DeclaredName declared, SemanticModel model)
    {
        if (SyntaxFacts.GetKeywordKind(new_name) != SyntaxKind.None ||
            symbol.IsOverride ||
            symbol.IsVirtual ||
            symbol.IsAbstract ||
            symbol.ContainingType == null)
        {
            return false;
        }
        if (declared.Kind == NameKind.Member)
        {
            return !symbol.ContainingType.GetMembers(new_name).Any() &&
                   !symbol.ContainingType.AllInterfaces.SelectMany(i => i.GetMembers()).Any(i => SymbolEqualityComparer.Default.Equals(symbol.ContainingType.FindImplementationForInterfaceMember(i), symbol));
        }
        var scope = declared.Declaration.Ancestors().FirstOrDefault(a => typeof(MemberDeclarationSyntax).IsInstanceOfType(a));
        return scope != null &&
               !DeclaredName.FindAll(scope).Any(d => d.Identifier.Text == new_name) &&
               !symbol.ContainingType.GetMembers(new_name).Any();
    }

    public Dictionary<ISymbol, string> FindRenames(Project loaded)
    {
        if (this.Renames != null)
        {
            return this.Renames;
        }
        this.Renames = new Dictionary<ISymbol, string>(SymbolEqualityComparer.Default);
        foreach (var document in loaded.Documents.Where(d => d.FilePath != null && !d.FilePath.Contains("\\obj\\")))
        {
            var root = document.GetSyntaxRootAsync().Result!;
            var model = document.GetSemanticModelAsync().Result!;
            foreach (var declared in FindMisnamed(root))
            {
                var symbol = model.GetDeclaredSymbol(declared.Declaration);
                var newName = RenameFor(declared.Identifier.Text, declared.Kind);
                if (symbol != null &&
                    newName != "" &&
                    CanRename(symbol, newName, declared, model))
                {
                    this.Renames[symbol.OriginalDefinition] = newName;
                }
            }
        }
        return this.Renames;
    }

    public override IEnumerable<TextSpan> Find(FileContext file)
    {
        return FindMisnamed(file.Root).Select(d => d.Identifier.Span);
    }

    public override Task<SourceText> Fix(FileContext file)
    {
        var renames = this.FindRenames(file.Owner.LoadedProject);
        var changes = new Dictionary<int, TextChange>();
        foreach (var declared in DeclaredName.FindAll(file.Root))
        {
            var symbol = file.Model.GetDeclaredSymbol(declared.Declaration);
            if (symbol != null &&
                renames.TryGetValue(symbol.OriginalDefinition, out var newName))
            {
                changes[declared.Identifier.SpanStart] = new TextChange(declared.Identifier.Span, newName);
            }
        }
        foreach (var name in file.Root.DescendantNodes().OfType<SimpleNameSyntax>())
        {
            var symbol = file.Model.GetSymbolInfo(name).Symbol;
            if (symbol != null &&
                renames.TryGetValue(symbol.OriginalDefinition, out var newName))
            {
                var newText = newName;
                newText = KeptName(name, newName);
                changes[name.Identifier.SpanStart] = new TextChange(name.Identifier.Span, newText);
            }
        }
        return Task.FromResult(file.Text.WithChanges(changes.Values));
    }

    #endregion
}

public class LambdaRule : Rule
{
    #region Constructors

    public LambdaRule() : base("lambda", true)
    {
    }

    #endregion

    #region Methods

    public static SyntaxNode ScopeOf(DeclaredName declared)
    {
        if (declared.Kind == NameKind.LambdaParameter)
        {
            return declared.Declaration.Ancestors().First(a => typeof(LambdaExpressionSyntax).IsInstanceOfType(a) || a.IsKind(SyntaxKind.AnonymousMethodExpression));
        }
        if (declared.Kind == NameKind.Local)
        {
            return declared.Declaration.Ancestors().FirstOrDefault(a => a.IsKind(SyntaxKind.Block) || a.IsKind(SyntaxKind.SwitchSection) || typeof(LambdaExpressionSyntax).IsInstanceOfType(a)) ?? declared.Declaration.SyntaxTree.GetRoot();
        }
        return declared.Declaration.Ancestors().FirstOrDefault(a => typeof(MemberDeclarationSyntax).IsInstanceOfType(a) || a.IsKind(SyntaxKind.LocalFunctionStatement)) ?? declared.Declaration.SyntaxTree.GetRoot();
    }

    public List<DeclaredName> FindLinqLambdaNames(FileContext file)
    {
        return DeclaredName.FindAll(file.Root)
                           .Where(d => d.Kind == NameKind.LambdaParameter &&
                                       d.Identifier.Text.Length > 1 &&
                                       !DeclaredName.IsDiscard(d.Identifier.Text) &&
                                       LinqChainRule.IsLinqCall(d.Declaration.Ancestors().FirstOrDefault(a => a.IsKind(SyntaxKind.InvocationExpression)), file.Model))
                           .ToList();
    }

    public override Task<SourceText> Fix(FileContext file)
    {
        var allNames = DeclaredName.FindAll(file.Root).ToList();
        var planned = new Dictionary<SyntaxToken, string>();
        foreach (var target in this.FindLinqLambdaNames(file))
        {
            var letter = target.Identifier.Text.TrimStart('_')[..1].ToLowerInvariant();
            var lambda = ScopeOf(target);
            var clashes = allNames.Any(o => o.Identifier != target.Identifier &&
                                            planned.GetValueOrDefault(o.Identifier, o.Identifier.Text) == letter &&
                                            (ScopeOf(o).Span.Contains(lambda.Span) || lambda.Span.Contains(o.Declaration.Span)));
            if (!clashes)
            {
                planned[target.Identifier] = letter;
            }
        }

        var changes = new List<TextChange>();
        foreach (var target in allNames.Where(d => planned.ContainsKey(d.Identifier)))
        {
            var parameter = file.Model.GetDeclaredSymbol(target.Declaration);
            changes.Add(new TextChange(target.Identifier.Span, planned[target.Identifier]));
            changes.AddRange(ScopeOf(target).DescendantNodes()
                                            .OfType<IdentifierNameSyntax>()
                                            .Where(n => n.Identifier.Text == target.Identifier.Text &&
                                                        SymbolEqualityComparer.Default.Equals(file.Model.GetSymbolInfo(n).Symbol, parameter))
                                            .Select(n => new TextChange(n.Identifier.Span, NamingRule.KeptName(n, planned[target.Identifier]))));
        }
        return Task.FromResult(file.Text.WithChanges(changes));
    }

    public override IEnumerable<TextSpan> Find(FileContext file)
    {
        return DeclaredName.FindAll(file.Root)
                           .Where(d => d.Kind == NameKind.LambdaParameter &&
                                       d.Identifier.Text.Length > 1 &&
                                       !DeclaredName.IsDiscard(d.Identifier.Text) &&
                                       LinqChainRule.IsLinqCall(d.Declaration.Ancestors().FirstOrDefault(a => a.IsKind(SyntaxKind.InvocationExpression)), file.Model))
                           .Select(d => d.Identifier.Span);
    }

    #endregion
}

public class RowRule : Rule
{
    #region Constructors

    public RowRule() : base("row", false)
    {
    }

    #endregion

    #region Methods

    public override IEnumerable<TextSpan> Find(FileContext file)
    {
        return DeclaredName.FindAll(file.Root)
                           .Where(d => DeclaredName.WordsOf(d.Identifier.Text).Any(w => w == "row" ||
                                                                                       w == "rows"))
                           .Select(d => d.Identifier.Span);
    }

    #endregion
}

public class NameTypeRule : Rule
{
    #region Constructors

    public NameTypeRule() : base("nametype", false)
    {
    }

    #endregion

    #region Methods

    public static ITypeSymbol? TypeOf(ISymbol? symbol)
    {
        switch (symbol?.Kind)
        {
            case SymbolKind.Field:
            {
                return ((IFieldSymbol)symbol).Type;
            }
            case SymbolKind.Property:
            {
                return ((IPropertySymbol)symbol).Type;
            }
            case SymbolKind.Parameter:
            {
                return ((IParameterSymbol)symbol).Type;
            }
            case SymbolKind.Local:
            {
                return ((ILocalSymbol)symbol).Type;
            }
        }
        return null;
    }

    public static string BareTypeName(ITypeSymbol type)
    {
        var named = type as INamedTypeSymbol;
        if (named != null &&
            named.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)
        {
            return named.TypeArguments[0].Name;
        }
        return type.Name;
    }

    public override IEnumerable<TextSpan> Find(FileContext file)
    {
        foreach (var declared in DeclaredName.FindAll(file.Root).Where(d => d.Kind != NameKind.LambdaParameter))
        {
            var type = TypeOf(file.Model.GetDeclaredSymbol(declared.Declaration));
            if (type != null &&
                type.Name != "" &&
                string.Equals(declared.Identifier.Text.TrimStart('_'), BareTypeName(type), StringComparison.OrdinalIgnoreCase))
            {
                yield return declared.Identifier.Span;
            }
        }
    }

    #endregion
}

public class GenericNameRule : Rule
{
    #region Fields

    public static readonly HashSet<string> GenericNames = ["number", "id", "name", "text", "width", "size", "other", "item", "data", "result", "value", "entry"];

    #endregion

    #region Constructors

    public GenericNameRule() : base("generic", false)
    {
    }

    #endregion

    #region Methods

    public override IEnumerable<TextSpan> Find(FileContext file)
    {
        return DeclaredName.FindAll(file.Root)
                           .Where(d => (d.Kind == NameKind.Local || d.Kind == NameKind.Parameter) &&
                                       GenericNames.Contains(d.Identifier.Text))
                           .Select(d => d.Identifier.Span);
    }

    #endregion
}

public class NamespaceRule : Rule
{
    #region Fields

    public const string ProjectNamespace = "HaveWeMet";

    #endregion

    #region Constructors

    public NamespaceRule() : base("namespace", true)
    {
    }

    #endregion

    #region Methods

    public override IEnumerable<TextSpan> Find(FileContext file)
    {
        var namespaces = file.Root.DescendantNodes()
                                  .OfType<BaseNamespaceDeclarationSyntax>()
                                  .Where(n => n.Name.ToString() != ProjectNamespace)
                                  .Select(n => n.Name.Span);
        var ownUsings = file.Root.Usings
                                 .Where(u => u.Name != null &&
                                             u.Alias == null &&
                                             u.Name.ToString().StartsWith(ProjectNamespace + ".") &&
                                             (u.StaticKeyword.IsKind(SyntaxKind.None) || u.Name.ToString().Count(c => c == '.') > 1))
                                 .Select(u => u.Span);
        return namespaces.Concat(ownUsings);
    }

    public override Task<SourceText> Fix(FileContext file)
    {
        var changes = file.Root.DescendantNodes()
                               .OfType<BaseNamespaceDeclarationSyntax>()
                               .Where(n => n.Name.ToString() != ProjectNamespace)
                               .Select(n => new TextChange(n.Name.Span, ProjectNamespace))
                               .ToList();
        foreach (var ownUsing in file.Root.Usings.Where(u => u.Name != null &&
                                                             u.Alias == null &&
                                                             u.Name.ToString().StartsWith(ProjectNamespace + ".")))
        {
            if (ownUsing.StaticKeyword.IsKind(SyntaxKind.None))
            {
                changes.Add(new TextChange(file.Text.Lines.GetLineFromPosition(ownUsing.SpanStart).SpanIncludingLineBreak, ""));
            }
            else
            {
                changes.Add(new TextChange(ownUsing.Name!.Span, ProjectNamespace + "." + ownUsing.Name.ToString().Split('.').Last()));
            }
        }
        return Task.FromResult(file.Text.WithChanges(changes));
    }

    #endregion
}
