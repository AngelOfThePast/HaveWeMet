namespace HwmLint;

public enum NameKind
{
    Member,
    Parameter,
    Local,
    LambdaParameter,
}

public class DeclaredName
{
    #region Properties

    public SyntaxToken Identifier { get; }

    public NameKind Kind { get; }

    public SyntaxNode Declaration { get; }

    #endregion

    #region Constructors

    public DeclaredName(SyntaxToken identifier, NameKind name_kind, SyntaxNode declaration)
    {
        this.Identifier = identifier;
        this.Kind = name_kind;
        this.Declaration = declaration;
    }

    #endregion

    #region Methods

    public static IEnumerable<DeclaredName> FindAll(SyntaxNode root)
    {
        foreach (var node in root.DescendantNodes())
        {
            switch (node.Kind())
            {
                case SyntaxKind.VariableDeclarator:
                {
                    var holder = node.Parent?.Parent;
                    if (holder.IsKind(SyntaxKind.FieldDeclaration) ||
                        holder.IsKind(SyntaxKind.EventFieldDeclaration))
                    {
                        yield return new DeclaredName(((VariableDeclaratorSyntax)node).Identifier, NameKind.Member, node);
                    }
                    else
                    {
                        yield return new DeclaredName(((VariableDeclaratorSyntax)node).Identifier, NameKind.Local, node);
                    }
                    break;
                }
                case SyntaxKind.PropertyDeclaration:
                {
                    yield return new DeclaredName(((PropertyDeclarationSyntax)node).Identifier, NameKind.Member, node);
                    break;
                }
                case SyntaxKind.EventDeclaration:
                {
                    yield return new DeclaredName(((EventDeclarationSyntax)node).Identifier, NameKind.Member, node);
                    break;
                }
                case SyntaxKind.MethodDeclaration:
                {
                    yield return new DeclaredName(((MethodDeclarationSyntax)node).Identifier, NameKind.Member, node);
                    break;
                }
                case SyntaxKind.LocalFunctionStatement:
                {
                    yield return new DeclaredName(((LocalFunctionStatementSyntax)node).Identifier, NameKind.Member, node);
                    break;
                }
                case SyntaxKind.Parameter:
                {
                    var owner = node.Parent;
                    if (owner.IsKind(SyntaxKind.ParameterList))
                    {
                        owner = owner!.Parent;
                    }
                    if (owner.IsKind(SyntaxKind.SimpleLambdaExpression) ||
                        owner.IsKind(SyntaxKind.ParenthesizedLambdaExpression) ||
                        owner.IsKind(SyntaxKind.AnonymousMethodExpression))
                    {
                        yield return new DeclaredName(((ParameterSyntax)node).Identifier, NameKind.LambdaParameter, node);
                    }
                    else if (!owner.IsKind(SyntaxKind.RecordDeclaration) &&
                             !owner.IsKind(SyntaxKind.RecordStructDeclaration))
                    {
                        yield return new DeclaredName(((ParameterSyntax)node).Identifier, NameKind.Parameter, node);
                    }
                    break;
                }
                case SyntaxKind.ForEachStatement:
                {
                    yield return new DeclaredName(((ForEachStatementSyntax)node).Identifier, NameKind.Local, node);
                    break;
                }
                case SyntaxKind.SingleVariableDesignation:
                {
                    yield return new DeclaredName(((SingleVariableDesignationSyntax)node).Identifier, NameKind.Local, node);
                    break;
                }
                case SyntaxKind.CatchDeclaration:
                {
                    var identifier = ((CatchDeclarationSyntax)node).Identifier;
                    if (!identifier.IsKind(SyntaxKind.None))
                    {
                        yield return new DeclaredName(identifier, NameKind.Local, node);
                    }
                    break;
                }
            }
        }
    }

    public static bool IsDiscard(string declared_name)
    {
        return declared_name.Trim('_') == "";
    }

    public static IEnumerable<string> WordsOf(string declared_name)
    {
        return Regex.Matches(declared_name, "[A-Z]?[a-z]+|[A-Z]+(?![a-z])|[0-9]+").Select(m => m.Value.ToLowerInvariant());
    }

    #endregion
}
