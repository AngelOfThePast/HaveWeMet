using System;
using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public static class PlayerSearchService
{
    #region Fields

    private static readonly Dictionary<string, (Func<Player, string, bool> match, Func<Player, bool> hasValue)> Handlers =
        new()
        {
            ["fc"] = (
                (p, v) => MatchPrefix(p.FreeCompany.Value, v),
                p => !string.IsNullOrEmpty(p.FreeCompany.Value)
            ),
            ["tags"] = (
                (p, v) => p.AssignedTags.Any(t => MatchPrefix(t.Name, v)),
                p => p.AssignedTags.Count > 0
            ),
            ["notes"] = (
                (p, v) => MatchPrefix(p.Notes, v),
                p => !string.IsNullOrEmpty(p.Notes)
            ),
            ["race"] = (
                (p, v) => MatchPrefix(p.RaceName(), v),
                p => !string.IsNullOrEmpty(p.RaceName().ToString())
            ),
            ["gender"] = (
                (p, v) => MatchPrefix(p.GenderName(), v),
                p => !string.IsNullOrEmpty(p.GenderName().ToString())
            ),
            ["world"] = (
                (p, v) => MatchPrefix(p.WorldName(), v),
                p => !string.IsNullOrEmpty(p.WorldName().ToString())
            ),
            ["dc"] = (
                (p, v) => MatchPrefix(p.DataCenterName(), v),
                p => !string.IsNullOrEmpty(p.DataCenterName().ToString())
            ),
        };

    #endregion

    #region Methods

    public static Func<Player, bool> GetSearchFilter(string search_string, SearchType search_type)
    {
        if (string.IsNullOrWhiteSpace(search_string))
        {
            return _ => true;
        }

        var tokens = search_string.Split([' '], StringSplitOptions.RemoveEmptyEntries);
        var filters = tokens.Select(t => CreateSingleFilter(t, search_type))
                            .ToList();
        return player => filters.All(f => f(player));
    }

    private static Func<Player, bool> CreateSingleFilter(string token, SearchType search_type)
    {
        var (isNegated, key, searchedValue) = ParseSearchString(token);
        if (Handlers.TryGetValue(key, out var h))
        {
            return player =>
            {
                var isMatch = searchedValue == "!" ? !h.hasValue(player) : h.match(player, searchedValue);
                return isNegated ? !isMatch : isMatch;
            };
        }

        return player =>
        {
            var isMatch = Match(player.Name, searchedValue, search_type);
            return isNegated ? !isMatch : isMatch;
        };
    }

    private static (bool isNegated, string key, string value) ParseSearchString(string search_string)
    {
        var isGloballyNegated = search_string.StartsWith('!');
        var normalized = isGloballyNegated ? search_string[1..] : search_string;
        var parts = normalized.Split([':'], 2, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 2)
        {
            return (isGloballyNegated, "default", normalized);
        }

        var key = parts[0].ToLowerInvariant();
        var searchedValue = parts[1];
        var isValueNegated = searchedValue.StartsWith('!');
        if (isValueNegated)
        {
            searchedValue = searchedValue[1..];
        }

        return (isGloballyNegated ||
                isValueNegated, key, searchedValue);
    }

    private static bool MatchPrefix(string field, string pattern)
    {
        if (string.IsNullOrEmpty(field))
        {
            return false;
        }

        return pattern switch
        {
            "*" => true,
            not null when pattern.StartsWith('*') &&
                          pattern.EndsWith('*') => field.Contains(pattern.Trim('*'), StringComparison.OrdinalIgnoreCase),
            not null when pattern.StartsWith('*') => field.EndsWith(pattern.TrimStart('*'), StringComparison.OrdinalIgnoreCase),
            not null when pattern.EndsWith('*') => field.StartsWith(pattern.TrimEnd('*'), StringComparison.OrdinalIgnoreCase),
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

    public static bool IsValidSearch(string search_string)
    {
        if (string.IsNullOrWhiteSpace(search_string))
        {
            return true;
        }

        var tokens = search_string.Split([' '], StringSplitOptions.RemoveEmptyEntries);
        return tokens.All(IsValidToken);
    }

    private static bool IsValidToken(string token)
    {
        var colonIndex = token.IndexOf(':');
        if (colonIndex == -1)
        {
            return !token.Contains('!') &&
                   !token.Contains('*');
        }

        if (colonIndex == token.Length - 1)
        {
            return false;
        }

        for (var i = 0; i < colonIndex; i++)
        {
            if (token[i] == '!' || token[i] == '*')
            {
                return false;
            }
        }

        return true;
    }

    #endregion
}
