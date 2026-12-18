using System;
using System.Text.RegularExpressions;
using System.Threading;

namespace PrintCostCalculator3d.Utilities
{
    public static class TextSearchFilter
    {
        static readonly TimeSpan RegexMatchTimeout = TimeSpan.FromMilliseconds(100);

        public static Predicate<object> CreateTokenFilter<T>(
            string? searchText,
            Func<T, string?> primaryText,
            Func<T, string?>? secondaryText = null,
            bool includeSecondaryForSingleTerm = false)
            where T : class
        {
            string query = searchText ?? string.Empty;
            string[] tokens = query.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            string[] terms = tokens.Length > 1 ? tokens : [query];
            bool includeSecondary = secondaryText is not null &&
                (tokens.Length > 1 || includeSecondaryForSingleTerm);

            return item =>
            {
                if (item is not T value)
                    return false;

                string? primary = primaryText(value);
                string? secondary = includeSecondary ? secondaryText?.Invoke(value) : null;
                return Array.Exists(terms, term =>
                    Contains(primary, term) || Contains(secondary, term));
            };
        }

        public static Predicate<object> CreateFileFilter<T>(
            string? searchText,
            Func<T, string?> fileName,
            Func<T, string?> filePath)
            where T : class
        {
            string query = searchText ?? string.Empty;
            Regex? regex = null;
            if (query.Length > 0)
            {
                try
                {
                    regex = new Regex(
                        query,
                        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
                        RegexMatchTimeout);
                }
                catch (ArgumentException)
                {
                    // Invalid regex input still works as a literal search.
                }
            }

            int regexTimedOut = 0;
            return item =>
            {
                if (item is not T value)
                    return false;

                string? name = fileName(value);
                if (Contains(name, query) || Contains(filePath(value), query))
                    return true;

                if (regex is null || name is null || Volatile.Read(ref regexTimedOut) != 0)
                    return false;

                try
                {
                    return regex.IsMatch(name);
                }
                catch (RegexMatchTimeoutException)
                {
                    Interlocked.Exchange(ref regexTimedOut, 1);
                    return false;
                }
            };
        }

        static bool Contains(string? text, string value) =>
            text?.Contains(value, StringComparison.OrdinalIgnoreCase) == true;
    }
}
