namespace HwmLint;

public static class MethodLayout
{
    #region Methods

    public static int ApplyAll(string project_folder, string list_path)
    {
        // Each file in the list starts with "@ path", or "@ path ClassName" for another class in it. Below it, one line per region: "Drawing: Draw, DrawRow".
        var failures = 0;
        var changedFiles = 0;
        foreach (var block in File.ReadAllText(list_path).Replace("\r", "").Split("@ ").Where(b => b.Contains(':')))
        {
            var lines = block.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            var target = lines[0].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var regions = lines.Skip(1)
                               .Select(l => l.Split(':', 2))
                               .ToDictionary(p => p[0].Trim(), p => p[1].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList());
            var problem = Apply(Path.Combine(project_folder, target[0]), target.ElementAtOrDefault(1), regions);
            if (problem == "")
            {
                changedFiles++;
            }
            else
            {
                failures++;
                Console.WriteLine($"{target[0]}: {problem}");
            }
        }
        Console.WriteLine($"{changedFiles} files laid out, {failures} refused");
        return failures;
    }

    private static string Apply(string path, string? class_name, Dictionary<string, List<string>> regions)
    {
        if (!File.Exists(path))
        {
            return "no such file";
        }

        var hasMark = File.ReadAllBytes(path).Take(3).SequenceEqual(new byte[] { 0xEF, 0xBB, 0xBF });
        var text = File.ReadAllText(path);
        var newline = text.Contains("\r\n") ? "\r\n" : "\n";
        var wantedName = class_name ?? Path.GetFileNameWithoutExtension(path);
        var type = CSharpSyntaxTree.ParseText(text, new CSharpParseOptions(LanguageVersion.Preview))
                                   .GetRoot()
                                   .DescendantNodes()
                                   .OfType<TypeDeclarationSyntax>()
                                   .FirstOrDefault(t => t.Identifier.Text == wantedName);
        if (type == null || !RegionsRule.CanRebuild(type))
        {
            return $"cannot lay out {wantedName}";
        }

        var methods = type.Members.Where(m => RegionsRule.MethodRegions.Contains(RegionsRule.GroupOf(m)))
                                  .ToList();
        var listed = regions.Values.SelectMany(n => n).ToList();
        var problems = methods.Select(NameOf).Except(listed).Select(n => $"not listed {n}")
                              .Concat(listed.Except(methods.Select(NameOf)).Select(n => $"no method {n}"))
                              .Concat(listed.GroupBy(n => n).Where(g => g.Count() > 1).Select(g => $"listed twice {g.Key}"))
                              .Concat(regions.Keys.Except(RegionsRule.MethodRegions).Select(r => $"no region {r}"))
                              .ToList();
        if (problems.Count > 0)
        {
            return string.Join(", ", problems);
        }

        List<MemberDeclarationSyntax> MembersIn(string group)
        {
            if (RegionsRule.MethodRegions.Contains(group))
            {
                return regions.GetValueOrDefault(group, []).SelectMany(n => methods.Where(m => NameOf(m) == n)).ToList();
            }
            return type.Members.Where(m => RegionsRule.GroupOf(m) == group)
                               .OrderBy(m => group != "Fields" || m.Modifiers.Any(SyntaxKind.ConstKeyword) ? 0 : 1)
                               .ToList();
        }

        var output = text[..type.SpanStart] + RegionsRule.Rebuild(type, RegionsRule.IndentOf(type), newline, false, MembersIn) + text[type.Span.End..];
        if (!SortedLines(text).SequenceEqual(SortedLines(output)))
        {
            return "the lines would not all survive";
        }
        File.WriteAllText(path, output, new UTF8Encoding(hasMark));
        return "";
    }

    private static string NameOf(MemberDeclarationSyntax member)
    {
        return member.IsKind(SyntaxKind.MethodDeclaration) ? ((MethodDeclarationSyntax)member).Identifier.Text : member.Kind().ToString();
    }

    private static IEnumerable<string> SortedLines(string text)
    {
        return text.Split('\n')
                   .Select(l => l.Trim())
                   .Where(l => l != "" && !l.StartsWith("#region") && !l.StartsWith("#endregion"))
                   .Order(StringComparer.Ordinal);
    }

    #endregion
}
