using TestDatabase;

// Makes a database of made-up players for the test build of HWM, and the checklist that says what each one should show.
// It copies the settings from the real database, which is only ever read.
if (args.Length != 2)
{
    Console.WriteLine("Usage: TestDatabase <real data.db> <folder of the test build>");
    return 1;
}

var folder = Path.Combine(args[1], "TestDatabase");
Directory.CreateDirectory(folder);
var databasePath = Path.Combine(folder, "data.db");
using var database = TestData.CreateFrom(args[0], databasePath);
var scenarios = new Scenarios(database);
scenarios.AddAll();
var brokenLinks = database.CountBrokenLinks();
File.WriteAllLines(Path.Combine(folder, "CHECKLIST.md"), scenarios.Checklist);
Console.WriteLine($"{scenarios.Count} scenarios in {databasePath}, {brokenLinks} broken links");
return brokenLinks == 0 ? 0 : 1;
