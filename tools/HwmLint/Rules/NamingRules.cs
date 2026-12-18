namespace HwmLint;

public class NamingRule : Rule
{
    #region Fields

    public static readonly Regex ThisCase = new("^[A-Z][A-Za-z0-9]*$");

    public static readonly Regex SnakeCase = new("^[a-z][a-z0-9]*(_[a-z0-9]+)*$");

    public static readonly Regex CamelCase = new("^[a-z][A-Za-z0-9]*$");

    #endregion

    #region Constructors

    public NamingRule() : base("naming", false)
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

    public override IEnumerable<TextSpan> Find(FileContext file)
    {
        return DeclaredName.FindAll(file.Root)
                           .Where(d => !DeclaredName.IsDiscard(d.Identifier.Text) &&
                                       !FitsCase(d))
                           .Select(d => d.Identifier.Span);
    }

    #endregion
}

public class LambdaRule : Rule
{
    #region Constructors

    public LambdaRule() : base("lambda", false)
    {
    }

    #endregion

    #region Methods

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
