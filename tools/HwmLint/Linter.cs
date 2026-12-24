namespace HwmLint;

public class Linter : IDisposable
{
    #region Fields

    public const string ProjectFileName = "HaveWeMet.Plugin.csproj";

    public static readonly List<Rule> AllRules = [new BracesRule(), new RegionsRule(), new DeclarationRule(), new ConditionsRule(), new SummaryCommentRule(), new LinqChainRule(), new NamingRule(), new LambdaRule(), new RowRule(), new NameTypeRule(), new GenericNameRule(), new NamespaceRule(), new ArrowRule(), new ThisRule(), new IsAsRule(), new PrimaryConstructorRule(), new ContinueRule(), new SingleUseRule(), new OneCallerRule(), new UnusedRule(), new WrapperRule(), new LabelVariableRule(), new PropertiesRule()];

    #endregion

    #region Properties

    public string ProjectFolder { get; }

    public MSBuildWorkspace BuildWorkspace { get; }

    public List<FileContext> Files { get; } = [];

    public Dictionary<ISymbol, int> MethodReferences { get; } = new(SymbolEqualityComparer.Default);

    public Dictionary<ISymbol, List<SimpleNameSyntax>> MethodUses { get; } = new(SymbolEqualityComparer.Default);

    public bool MethodReferencesCounted { get; set; }

    public Project LoadedProject { get; set; } = null!;

    #endregion

    #region Constructors

    public Linter(string project_folder)
    {
        this.ProjectFolder = project_folder;
        this.BuildWorkspace = MSBuildWorkspace.Create(new Dictionary<string, string> { ["Platform"] = "x64", ["Configuration"] = "Debug" });
    }

    #endregion

    #region Methods

    public static async Task<int> Run(string[] args)
    {
        var command = args.FirstOrDefault() ?? "";
        if (command == "guide")
        {
            return CheckGuide();
        }

        if (command != "check" &&
            command != "list" &&
            command != "fix" &&
            command != "inline" &&
            command != "variables" &&
            command != "rename" &&
            command != "classes" &&
            command != "layout")
        {
            Console.WriteLine("usage: check [path] | guide | list <rule> [path] | fix <rule> [path] | inline <path,path> <longest caller> [names to keep] | variables <type, or = for names that repeat their type> [path] | rename <list file> | classes <list file> | layout <list file>");
            Console.WriteLine("rules (* can fix): " + string.Join(", ", AllRules.Select(r => r.Name + (r.CanFix ? "*" : ""))));
            return 1;
        }

        if (command == "layout")
        {
            return MethodLayout.ApplyAll(FindProjectFolder(), args[1]);
        }

        var ruleName = "";
        var pathPrefix = args.ElementAtOrDefault(1) ?? "";
        if (command == "variables" ||
            command == "rename" ||
            command == "classes")
        {
            pathPrefix = command != "variables" ? "" : args.ElementAtOrDefault(2) ?? "";
        }
        else if (command == "list" ||
                 command == "fix")
        {
            ruleName = args.ElementAtOrDefault(1) ?? "";
            pathPrefix = args.ElementAtOrDefault(2) ?? "";
        }

        var rule = AllRules.FirstOrDefault(r => r.Name == ruleName);
        if (rule == null &&
            (command == "list" || command == "fix"))
        {
            Console.WriteLine($"No rule named '{ruleName}'.");
            return 1;
        }

        using var linter = new Linter(FindProjectFolder());
        await linter.Load(pathPrefix.Replace('\\', '/'));
        if (linter.Files.Count == 0)
        {
            Console.WriteLine($"No files start with '{pathPrefix}'. Paths start inside HaveWeMet.Plugin.");
            return 1;
        }

        if (command == "check")
        {
            linter.Check(pathPrefix != "");
            return CheckGuide();
        }
        else if (command == "inline")
        {
            await new MethodInliner(linter, int.Parse(args[2]), args.Skip(3)).InlineAll();
        }
        else if (command == "variables")
        {
            new NameChanger(linter).ListVariables(args[1]);
        }
        else if (command == "rename")
        {
            await new NameChanger(linter).RenameAll(args[1]);
        }
        else if (command == "classes")
        {
            await new ClassRenamer(linter).RenameAll(args[1]);
        }
        else if (command == "list")
        {
            linter.List(rule!);
        }
        else
        {
            await linter.Fix(rule!);
        }
        return 0;
    }

    private static int CheckGuide()
    {
        var problems = GuideChecker.Check(FindProjectFolder());
        problems.ForEach(Console.WriteLine);
        Console.WriteLine(problems.Count == 0 ? "The new content guide matches the code." : $"The new content guide is out of date in {problems.Count} places.");
        return problems.Count == 0 ? 0 : 1;
    }

    public static string FindProjectFolder()
    {
        var folder = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (folder != null)
        {
            var candidate = Path.Combine(folder.FullName, "HaveWeMet.Plugin");
            if (File.Exists(Path.Combine(candidate, ProjectFileName)))
            {
                return candidate;
            }
            folder = folder.Parent;
        }
        throw new InvalidOperationException("Run this inside the HaveWeMet repository.");
    }

    public async Task Load(string path_prefix)
    {
        this.LoadedProject = await this.BuildWorkspace.OpenProjectAsync(Path.Combine(this.ProjectFolder, ProjectFileName));
        foreach (var document in this.LoadedProject.Documents.Where(d => d.FilePath != null &&
                                                             !d.FilePath.Contains("\\obj\\") &&
                                                             !d.FilePath.Contains("\\bin\\")))
        {
            var relativePath = Path.GetRelativePath(this.ProjectFolder, document.FilePath!).Replace('\\', '/');
            if (path_prefix.Split(',').Any(p => relativePath.StartsWith(p, StringComparison.OrdinalIgnoreCase)))
            {
                var root = (CompilationUnitSyntax)(await document.GetSyntaxRootAsync())!;
                var model = (await document.GetSemanticModelAsync())!;
                this.Files.Add(new FileContext(document, root, model, await document.GetTextAsync(), relativePath, this));
            }
        }
    }

    public void CountMethodReferences()
    {
        if (this.MethodReferencesCounted)
        {
            return;
        }
        foreach (var document in this.LoadedProject.Documents.Where(d => d.FilePath != null && !d.FilePath.Contains("\\obj\\")))
        {
            var root = document.GetSyntaxRootAsync().Result!;
            var model = document.GetSemanticModelAsync().Result!;
            foreach (var name in root.DescendantNodes().OfType<SimpleNameSyntax>())
            {
                var symbolInfo = model.GetSymbolInfo(name);
                var symbol = symbolInfo.Symbol ?? symbolInfo.CandidateSymbols.FirstOrDefault();
                if (symbol != null &&
                    symbol.Kind == SymbolKind.Method)
                {
                    var method = (IMethodSymbol)symbol;
                    var key = (method.ReducedFrom ?? method).OriginalDefinition;
                    this.MethodReferences[key] = this.MethodReferences.GetValueOrDefault(key) + 1;
                    if (!this.MethodUses.TryGetValue(key, out var uses))
                    {
                        uses = [];
                        this.MethodUses[key] = uses;
                    }
                    uses.Add(name);
                }
            }
        }
        this.MethodReferencesCounted = true;
    }

    public void Check(bool per_file)
    {
        var totals = AllRules.ToDictionary(r => r.Name, r => 0);
        var fileTotals = AllRules.ToDictionary(r => r.Name, r => 0);
        foreach (var file in this.Files)
        {
            var counts = AllRules.Select(r => (r.Name, Count: r.Find(file).Count()))
                                 .Where(c => c.Count > 0)
                                 .ToList();
            foreach (var count in counts)
            {
                totals[count.Name] += count.Count;
                fileTotals[count.Name] += 1;
            }
            if (per_file &&
                counts.Count > 0)
            {
                Console.WriteLine(file.RelativePath + ": " + string.Join(", ", counts.Select(c => $"{c.Name} {c.Count}")));
            }
        }

        if (!per_file)
        {
            Console.WriteLine($"{this.Files.Count} files");
            foreach (var rule in AllRules)
            {
                Console.WriteLine($"{rule.Name + (rule.CanFix ? "*" : ""),-12} {totals[rule.Name],6} in {fileTotals[rule.Name]} files");
            }
        }
    }

    public void List(Rule rule)
    {
        foreach (var file in this.Files)
        {
            foreach (var span in rule.Find(file))
            {
                var line = file.Text.Lines.GetLineFromPosition(span.Start);
                var lineText = file.Text.ToString(line.Span).Trim();
                if (lineText.Length > 120)
                {
                    lineText = lineText[..120];
                }
                Console.WriteLine($"{file.RelativePath}:{line.LineNumber + 1}  {lineText}");
            }
        }
    }

    public async Task Fix(Rule rule)
    {
        if (!rule.CanFix)
        {
            Console.WriteLine($"{rule.Name} has no fixer; list it and fix by hand.");
            return;
        }

        var fixedFiles = 0;
        foreach (var file in this.Files)
        {
            var fixedText = await rule.Fix(file);
            if (fixedText.ContentEquals(file.Text))
            {
                continue;
            }
            var path = file.Source.FilePath!;
            var hasMark = File.ReadAllBytes(path).Take(3).SequenceEqual(new byte[] { 0xEF, 0xBB, 0xBF });
            var output = fixedText.ToString();
            if (file.NewLine() == "\n")
            {
                output = output.Replace("\r\n", "\n");
            }
            File.WriteAllText(path, output, new UTF8Encoding(hasMark));
            fixedFiles++;
        }
        Console.WriteLine($"{rule.Name}: fixed {fixedFiles} files");
    }

    public void Dispose()
    {
        this.BuildWorkspace.Dispose();
    }

    #endregion
}
