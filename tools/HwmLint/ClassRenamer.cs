using Microsoft.CodeAnalysis.Rename;

namespace HwmLint;

public class ClassRenamer
{
    #region Fields

    private readonly Linter Owner;

    #endregion

    #region Constructors

    public ClassRenamer(Linter owner)
    {
        this.Owner = owner;
    }

    #endregion

    #region Methods

    public async Task RenameAll(string list_path)
    {
        // Each line of the list: OldName NewName for a class, or Holder.OldName NewName for a class, method, field or property inside another.
        var projectId = this.Owner.LoadedProject.Id;
        var original = this.Owner.LoadedProject.Solution;
        var solution = original;
        var renamedCount = 0;
        foreach (var line in File.ReadAllLines(list_path)
                                 .Select(l => l.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                                 .Where(p => p.Length == 2))
        {
            var compilation = (await solution.GetProject(projectId)!.GetCompilationAsync())!;
            var shortName = line[0].Split('.').Last();
            var matches = compilation.GetSymbolsWithName(shortName, SymbolFilter.TypeAndMember)
                                     .Where(s => s.ContainingType?.Name == (line[0].Contains('.') ? line[0].Split('.')[0] : null))
                                     .ToList();
            if (matches.Count == 0 ||
                matches.Any(m => m.Kind != SymbolKind.Method) && matches.Count != 1 ||
                compilation.GetSymbolsWithName(line[1], SymbolFilter.TypeAndMember).Any(s => s.ContainingType?.Name == matches[0].ContainingType?.Name))
            {
                Console.WriteLine($"cannot rename {line[0]} to {line[1]}: {matches.Count} have that name, or the new name is taken");
                continue;
            }

            solution = await Renamer.RenameSymbolAsync(solution, matches[0], new SymbolRenameOptions(RenameOverloads: true), line[1]);
            renamedCount++;
        }

        var changedIds = solution.GetChanges(original)
                                 .GetProjectChanges()
                                 .SelectMany(p => p.GetChangedDocuments())
                                 .ToList();
        foreach (var documentId in changedIds)
        {
            var document = original.GetDocument(documentId)!;
            var hasMark = File.ReadAllBytes(document.FilePath!).Take(3).SequenceEqual(new byte[] { 0xEF, 0xBB, 0xBF });
            File.WriteAllText(document.FilePath!, (await solution.GetDocument(documentId)!.GetTextAsync()).ToString(), new UTF8Encoding(hasMark));
        }
        Console.WriteLine($"{renamedCount} names, {changedIds.Count} files");
    }

    #endregion
}
