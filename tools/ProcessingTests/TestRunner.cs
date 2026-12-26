using System.Reflection;

namespace ProcessingTests;

[AttributeUsage(AttributeTargets.Method)]
public sealed class RuleAttribute(string rule) : Attribute
{
    public string Rule { get; } = rule;
}

public static class TestRunner
{
    private const string FindCommand = "find";
    private const string PatchCommand = "patch";
    private const string RandomCommand = "random";
    private const string PictureCommand = "picture";

    private static TimeSpan LongestTest { get; } = TimeSpan.FromSeconds(20);

    #region Actions

    public static int Start(string[] words)
    {
        var firstWord = words.FirstOrDefault() ?? string.Empty;
        return firstWord switch
        {
            FindCommand => GameNumberFinder.Find(string.Join(' ', words.Skip(1))),
            PictureCommand => GamePictureSaver.Save(words.ElementAtOrDefault(1) ?? string.Empty),
            RandomCommand => RandomPlayTests.PlayMany(int.Parse(words.ElementAtOrDefault(1) ?? "20"), int.Parse(words.ElementAtOrDefault(2) ?? "1")),
            PatchCommand => Run(words.ElementAtOrDefault(1) ?? nameof(PretendPatchTests), true),
            _ => Run(firstWord, false),
        };
    }

    private static int Run(string search, bool is_patched)
    {
        var tests = typeof(TestRunner).Assembly.GetTypes()
                                               .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Static))
                                               .Select(m => (Method: m, m.GetCustomAttribute<RuleAttribute>()?.Rule))
                                               .Where(t => t.Rule != null && $"{t.Method.DeclaringType!.Name} {t.Rule}".Contains(search, StringComparison.OrdinalIgnoreCase))
                                               .Where(t => is_patched || t.Method.DeclaringType != typeof(PretendPatchTests))
                                               .ToList();
        FakeGame.Start(is_patched);
        var failures = 0;
        foreach (var group in tests.GroupBy(t => t.Method.DeclaringType!.Name))
        {
            Console.WriteLine($"\n{group.Key}");
            foreach (var (method, rule) in group)
            {
                var running = Task.Run(() => ProblemWith(method));
                if (!running.Wait(LongestTest))
                {
                    Console.WriteLine($"  STUCK {rule}\n        last log lines: {string.Join("\n        ", FakeGame.Log.TakeLast(5))}");
                    return 1;
                }

                var problem = running.Result;
                failures += problem == null ? 0 : 1;
                Console.WriteLine(problem == null ? $"  ok    {rule}" : $"  FAIL  {rule}\n        {problem}");
            }
        }

        FakeGame.DeleteFolder();
        Console.WriteLine($"\n{tests.Count - failures} of {tests.Count} passed");
        return failures == 0 ? 0 : 1;
    }

    private static string? ProblemWith(MethodInfo test)
    {
        try
        {
            using var play = new PretendPlay();
            test.Invoke(null, [play]);
            play.Finish();
            return FakeGame.Errors.Count == 0 ? null : $"HWM logged an error: {FakeGame.Errors[0]}";
        }
        catch (WrongResultException wrong)
        {
            return wrong.Message;
        }
        catch (Exception problem) when (problem is not TargetInvocationException)
        {
            return $"{problem}";
        }
        catch (TargetInvocationException failure)
        {
            return failure.InnerException is WrongResultException ? failure.InnerException.Message : $"{failure.InnerException}";
        }
    }

    #endregion
}

public sealed class WrongResultException(string message) : Exception(message);
