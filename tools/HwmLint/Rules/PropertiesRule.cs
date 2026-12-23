namespace HwmLint;

public class PropertiesRule : Rule
{
    #region Fields

    private HashSet<ISymbol>? FieldsThatMustStay;

    #endregion

    #region Constructors

    public PropertiesRule() : base("properties", true)
    {
    }

    #endregion

    #region Methods

    public override IEnumerable<TextSpan> Find(FileContext file) => this.FieldsToChange(file).Select(f => f.Declaration.Variables[0].Identifier.Span);

    public override Task<SourceText> Fix(FileContext file) => Task.FromResult(file.Text.WithChanges(this.FieldsToChange(file).Select(f => new TextChange(f.Span, AsProperty(f)))));

    private static string AsProperty(FieldDeclarationSyntax field)
    {
        var modifiers = string.Join(" ", field.Modifiers.Where(m => !m.IsKind(SyntaxKind.ReadOnlyKeyword)));
        var variable = field.Declaration.Variables[0];
        var accessors = field.Modifiers.Any(SyntaxKind.ReadOnlyKeyword) ? "{ get; }" : "{ get; set; }";
        var initializer = variable.Initializer == null ? "" : $" {variable.Initializer};";
        return $"{modifiers} {field.Declaration.Type} {variable.Identifier} {accessors}{initializer}";
    }

    private IEnumerable<FieldDeclarationSyntax> FieldsToChange(FileContext file)
    {
        this.FieldsThatMustStay ??= FindFieldsThatMustStay(file.Owner);
        return file.Root.DescendantNodes()
                        .OfType<FieldDeclarationSyntax>()
                        .Where(f => !f.Modifiers.Any(SyntaxKind.ConstKeyword) &&
                                    !f.Modifiers.Any(SyntaxKind.VolatileKeyword) &&
                                    !f.Modifiers.Any(SyntaxKind.FixedKeyword) &&
                                    f.AttributeLists.Count == 0 &&
                                    f.Declaration.Variables.Count == 1 &&
                                    !f.Declaration.Type.IsKind(SyntaxKind.PointerType) &&
                                    f.Parent.IsKind(SyntaxKind.ClassDeclaration) &&
                                    !this.FieldsThatMustStay.Contains(file.Model.GetDeclaredSymbol(f.Declaration.Variables[0])!));
    }

    private static HashSet<ISymbol> FindFieldsThatMustStay(Linter owner)
    {
        var fields = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        foreach (var document in owner.LoadedProject.Documents)
        {
            var root = document.GetSyntaxRootAsync().Result!;
            var model = document.GetSemanticModelAsync().Result!;
            foreach (var name in root.DescendantNodes().OfType<SimpleNameSyntax>())
            {
                var symbol = model.GetSymbolInfo(name).Symbol;
                if (symbol != null &&
                    symbol.Kind == SymbolKind.Field &&
                    NeedsField(name, (IFieldSymbol)symbol, model))
                {
                    fields.Add(symbol.OriginalDefinition);
                }
            }
        }
        return fields;
    }

    // A property hands out a copy of a struct, so writing to part of one, or handing the value itself over with ref, needs a field.
    private static bool NeedsField(SimpleNameSyntax name, IFieldSymbol field, SemanticModel model)
    {
        SyntaxNode use = name.Parent.IsKind(SyntaxKind.SimpleMemberAccessExpression) && ((MemberAccessExpressionSyntax)name.Parent!).Name == name ? name.Parent! : name;
        var partType = field.Type;
        var isPart = false;
        while (true)
        {
            var parent = use.Parent!;
            if (parent.IsKind(SyntaxKind.Argument))
            {
                return !((ArgumentSyntax)parent).RefKindKeyword.IsKind(SyntaxKind.None);
            }
            if (parent.IsKind(SyntaxKind.RefExpression) || parent.IsKind(SyntaxKind.AddressOfExpression))
            {
                return true;
            }
            if (parent is AssignmentExpressionSyntax assignment)
            {
                return isPart && assignment.Left == use;
            }
            if (parent is PrefixUnaryExpressionSyntax or PostfixUnaryExpressionSyntax)
            {
                return isPart && (parent.IsKind(SyntaxKind.PreIncrementExpression) || parent.IsKind(SyntaxKind.PreDecrementExpression) || parent.IsKind(SyntaxKind.PostIncrementExpression) || parent.IsKind(SyntaxKind.PostDecrementExpression));
            }
            if (!partType.IsValueType)
            {
                return false;
            }
            if (parent is MemberAccessExpressionSyntax access && access.Expression == use)
            {
                var member = model.GetSymbolInfo(access).Symbol;
                if (member is IMethodSymbol method)
                {
                    return method.IsExtensionMethod
                        ? (method.ReducedFrom ?? method).Parameters[0].RefKind != RefKind.None
                        : !method.IsReadOnly && !method.ContainingType.IsReadOnly && !partType.IsReadOnly && partType.TypeKind != TypeKind.Enum;
                }
                if (member is not (IFieldSymbol or IPropertySymbol))
                {
                    return false;
                }
                partType = member is IFieldSymbol innerField ? innerField.Type : ((IPropertySymbol)member).Type;
            }
            else if (parent is ElementAccessExpressionSyntax element && element.Expression == use)
            {
                partType = model.GetTypeInfo(element).Type!;
            }
            else if (!parent.IsKind(SyntaxKind.ParenthesizedExpression))
            {
                return false;
            }
            isPart = true;
            use = parent;
        }
    }

    #endregion
}
