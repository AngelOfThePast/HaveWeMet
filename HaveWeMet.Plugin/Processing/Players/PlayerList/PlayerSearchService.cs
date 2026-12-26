using System;
using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public static class PlayerSearchService
{
    #region Properties

    private static Dictionary<string, Func<Player, IEnumerable<string>>> SearchedTexts { get; } = new()
    {
        ["fc"] = p => [p.FreeCompany.Value],
        ["tags"] = p => p.AssignedTags.Select(t => t.Name),
        ["notes"] = p => [p.Notes],
        ["race"] = p => [p.RaceName()],
        ["gender"] = p => [p.GenderName()],
        ["world"] = p => [p.WorldName()],
        ["dc"] = p => [p.DataCenterName()],
    };

    #endregion

    #region Answers

    public static Func<Player, bool> GetSearchFilter(string search_string, SearchType search_type)
    {
        if (string.IsNullOrWhiteSpace(search_string))
        {
            return _ => true;
        }

        var filters = search_string.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                                   .Select(t => CreateSingleFilter(t, search_type))
                                   .ToList();
        return player => filters.All(f => f(player));
    }

    private static Func<Player, bool> CreateSingleFilter(string token, SearchType search_type)
    {
        var (isNegated, key, searchedValue) = ParseSearchString(token);
        if (!SearchedTexts.TryGetValue(key, out var textsOf))
        {
            return player => Match(player.Name, searchedValue, search_type) != isNegated;
        }

        return player => textsOf(player).Any(t => searchedValue.Length == 0 ? !string.IsNullOrEmpty(t) : MatchesPattern(t, searchedValue)) != isNegated;
    }

    private static (bool IsNegated, string Key, string Value) ParseSearchString(string search_string)
    {
        var isGloballyNegated = search_string.StartsWith('!');
        var normalized = isGloballyNegated ? search_string[1..] : search_string;
        var parts = normalized.Split(':', 2, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 2)
        {
            return (isGloballyNegated, "default", normalized);
        }

        var isValueNegated = parts[1].StartsWith('!');
        return (isGloballyNegated || isValueNegated, parts[0].ToLowerInvariant(), isValueNegated ? parts[1][1..] : parts[1]);
    }

    private static bool MatchesPattern(string field, string pattern)
    {
        if (string.IsNullOrEmpty(field))
        {
            return false;
        }

        return pattern switch
        {
            "*" => true,
            _ when pattern.StartsWith('*') && pattern.EndsWith('*') => field.Contains(pattern.Trim('*'), StringComparison.OrdinalIgnoreCase),
            _ when pattern.StartsWith('*') => field.EndsWith(pattern.TrimStart('*'), StringComparison.OrdinalIgnoreCase),
            _ when pattern.EndsWith('*') => field.StartsWith(pattern.TrimEnd('*'), StringComparison.OrdinalIgnoreCase),
            _ => field.Equals(pattern, StringComparison.OrdinalIgnoreCase),
        };
    }

    public static bool Match(string? field, string search_value, SearchType search_type)
    {
        if (string.IsNullOrEmpty(field))
        {
            return false;
        }

        return search_type switch
        {
            SearchType.Contains => field.Contains(search_value, StringComparison.OrdinalIgnoreCase),
            SearchType.StartsWith => field.StartsWith(search_value, StringComparison.OrdinalIgnoreCase),
            SearchType.Exact => field.Equals(search_value, StringComparison.OrdinalIgnoreCase),
            _ => false,
        };
    }

    public static bool IsValidSearch(string search_string) => search_string.Split(' ', StringSplitOptions.RemoveEmptyEntries).All(IsValidToken);

    private static bool IsValidToken(string token)
    {
        var colonIndex = token.IndexOf(':');
        if (colonIndex == -1)
        {
            return !token.Contains('!') && !token.Contains('*');
        }

        return colonIndex != token.Length - 1 && token[..colonIndex].IndexOfAny(['!', '*']) == -1;
    }

    #endregion
}
