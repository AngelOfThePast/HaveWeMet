namespace HwmLint;

public class NameChanger
{
    #region Fields

    private readonly Linter Owner;

    #endregion

    #region Constructors

    public NameChanger(Linter owner)
    {
        this.Owner = owner;
    }

    #endregion

    #region Methods

    public void ListVariables(string type_name)
    {
        // Every variable of one type, with "=" every name that only repeats its type, with "generic" every generic name, or with "name:row" every variable with that name, with the method it lives in.
        foreach (var file in this.Owner.Files)
        {
            var flagged = (type_name == "generic" ? new GenericNameRule().Find(file) : new NameTypeRule().Find(file)).ToHashSet();
            var wantedName = type_name.StartsWith("name:") ? type_name["name:".Length..] : null;
            foreach (var declared in DeclaredName.FindAll(file.Root))
            {
                var symbol = file.Model.GetDeclaredSymbol(declared.Declaration);
                var type = NameTypeRule.TypeOf(symbol);
                if (type == null ||
                    (wantedName != null && declared.Identifier.Text != wantedName) ||
                    (type_name is "=" or "generic" && !flagged.Contains(declared.Identifier.Span)) ||
                    (wantedName == null && type_name is not ("=" or "generic") && NameTypeRule.BareTypeName(type) != type_name))
                {
                    continue;
                }

                var line = file.Text.Lines.GetLineFromPosition(declared.Identifier.SpanStart);
                var lineText = file.Text.ToString(line.Span).Trim();
                if (lineText.Length > 170)
                {
                    lineText = lineText[..170];
                }
                Console.WriteLine($"{file.RelativePath}:{line.LineNumber + 1} {declared.Identifier.Text} [{symbol!.ContainingSymbol?.Name}] {lineText}");
            }
        }
    }

    public async Task RenameAll(string list_path)
    {
        // Each line of the list: path:line old_name NewName
        var wanted = File.ReadAllLines(list_path)
                         .Select(l => l.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                         .Where(p => p.Length == 3)
                         .ToDictionary(p => p[0] + " " + p[1], p => p[2]);
        var found = new HashSet<string>();
        var renames = new Dictionary<ISymbol, string>(SymbolEqualityComparer.Default);
        foreach (var file in this.Owner.Files)
        {
            foreach (var declared in DeclaredName.FindAll(file.Root))
            {
                var key = $"{file.RelativePath}:{file.LineOf(declared.Identifier.SpanStart)} {declared.Identifier.Text}";
                if (!wanted.TryGetValue(key, out var newName))
                {
                    continue;
                }

                found.Add(key);
                var symbol = file.Model.GetDeclaredSymbol(declared.Declaration);
                newName = newName.Length == 1 ? newName : NamingRule.RenameFor(newName, declared.Kind);
                if (symbol == null ||
                    !NamingRule.CanRename(symbol, newName, declared, file.Model))
                {
                    Console.WriteLine($"cannot rename {key} to {newName}");
                    continue;
                }
                renames[symbol.OriginalDefinition] = newName;
            }
        }

        foreach (var missing in wanted.Keys.Except(found))
        {
            Console.WriteLine($"not found: {missing}");
        }
        Console.WriteLine($"{renames.Count} names");
        await this.Owner.Fix(new NamingRule { Renames = renames });
    }

    #endregion
}
