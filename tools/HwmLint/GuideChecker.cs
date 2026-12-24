using System.Text.RegularExpressions;

namespace HwmLint;

// Checks that docs/NEW-CONTENT.md still matches the code: every file it names, every list or method in brackets after a file, every link inside it, and every line a step says to find.
public static class GuideChecker
{
    #region Fields

    private const string GuidePath = "docs/NEW-CONTENT.md";
    private const string FindStep = "find:";
    private const string CodeFence = "```";

    #endregion

    #region Methods

    // One line for each part of the guide that is out of date.
    public static List<string> Check(string project_folder)
    {
        var repoFolder = Path.GetDirectoryName(project_folder)!;
        var guideLines = File.ReadAllLines(Path.Combine(repoFolder, GuidePath));
        var problems = new List<string>();
        var openedPath = "";
        for (var index = 0; index < guideLines.Length; index++)
        {
            var line = guideLines[index];
            foreach (Match link in Regex.Matches(line, @"\]\(#([^)]+)\)"))
            {
                if (!guideLines.Any(l => l.StartsWith('#') && AnchorOf(l) == link.Groups[1].Value))
                {
                    problems.Add(Problem(index, $"links to #{link.Groups[1].Value}, which isn't a heading"));
                }
            }

            foreach (Match path in Regex.Matches(line, @"`((?:[\w. -]+/)+[\w.-]+\.(?:cs|csproj|resx|md|ps1)|[\w.]+\.csproj)`(?: \((\w+)\))?"))
            {
                var file = FindFile(repoFolder, path.Groups[1].Value);
                if (file == null)
                {
                    problems.Add(Problem(index, $"{path.Groups[1].Value} doesn't exist"));
                }
                else if (path.Groups[2].Success &&
                         !File.ReadAllText(file).Contains(path.Groups[2].Value))
                {
                    problems.Add(Problem(index, $"{path.Groups[1].Value} has no {path.Groups[2].Value}"));
                }
                openedPath = path.Groups[1].Value;
            }

            if (line.EndsWith(FindStep, StringComparison.OrdinalIgnoreCase))
            {
                var wantedLines = CodeAfter(guideLines, index);
                var times = TimesIn(FindFile(repoFolder, openedPath), wantedLines);
                if (times != 1)
                {
                    problems.Add(Problem(index, $"says to find this in {openedPath}, where it is {times} times instead of once: {wantedLines.Trim()}"));
                }
            }
        }
        return problems;
    }

    private static string Problem(int line_index, string problem)
    {
        return $"{GuidePath}:{line_index + 1}  {problem}";
    }

    private static string? FindFile(string repo_folder, string path)
    {
        return new[] { Path.Combine(repo_folder, "HaveWeMet.Plugin", path), Path.Combine(repo_folder, path) }.FirstOrDefault(File.Exists);
    }

    private static string CodeAfter(string[] guide_lines, int find_index)
    {
        var codeLines = guide_lines.Skip(find_index)
                                   .SkipWhile(l => !l.StartsWith(CodeFence))
                                   .Skip(1)
                                   .TakeWhile(l => !l.StartsWith(CodeFence));
        return string.Join("\n", codeLines);
    }

    private static int TimesIn(string? file, string wanted_lines)
    {
        if (file == null ||
            wanted_lines == "")
        {
            return 0;
        }
        return File.ReadAllText(file).Replace("\r\n", "\n").Split(wanted_lines).Length - 1;
    }

    private static string AnchorOf(string heading)
    {
        var words = heading.TrimStart('#').Trim().ToLowerInvariant();
        return Regex.Replace(words, @"[^\w\- ]", "").Replace(' ', '-');
    }

    #endregion
}
