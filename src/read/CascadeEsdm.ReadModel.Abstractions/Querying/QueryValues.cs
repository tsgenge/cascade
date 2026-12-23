using System.Text.RegularExpressions;

namespace CascadeEsdm.ReadModel.Querying;

public sealed record QueryPattern
{
    public QueryPattern(string value, bool caseSensitive = true)
    {
        if (string.IsNullOrEmpty(value))
            throw new ArgumentException("A pattern value is required.", nameof(value));
        if (System.Text.Encoding.UTF8.GetByteCount(value) > 8000)
            throw new ArgumentException("A pattern cannot exceed 8,000 UTF-8 bytes.", nameof(value));

        try {
            _ = new Regex(value, RegexOptions.None, TimeSpan.FromSeconds(1));
        }
        catch (ArgumentException ex) {
            throw new ArgumentException("The pattern is invalid.", nameof(value), ex);
        }

        ValidateCommonSubset(value);

        Value = value;
        CaseSensitive = caseSensitive;
    }

    private static void ValidateCommonSubset(string value)
    {
        var inCharacterClass = false;
        for (var index = 0; index < value.Length; index++) {
            var current = value[index];
            if (current == '\\' && index + 1 < value.Length) {
                var escaped = value[++index];
                if (char.IsDigit(escaped) && escaped != '0' || escaped is 'k' or 'K' or 'G' or 'Z' or 'C')
                    throw new ArgumentException("The pattern uses syntax outside the supported common subset.", nameof(value));
                continue;
            }

            if (current == '[' && !inCharacterClass) {
                inCharacterClass = true;
                continue;
            }

            if (current == ']' && inCharacterClass) {
                inCharacterClass = false;
                continue;
            }

            if (!inCharacterClass && current == '(' && index + 2 < value.Length && value[index + 1] == '?' &&
                value[index + 2] != ':')
                throw new ArgumentException("The pattern uses syntax outside the supported common subset.", nameof(value));
        }
    }

    public string Value { get; }
    public bool CaseSensitive { get; }

    public static QueryPattern CaseSensitiveMatch(string value) => new(value, true);
    public static QueryPattern CaseInsensitiveMatch(string value) => new(value, false);
}

public sealed record QueryRange<T> : IEmptyQueryRange
{
    private QueryRange(T? lower, T? upper, bool includeLower, bool includeUpper)
    {
        HasLower = includeLower && lower is not null;
        HasUpper = includeUpper && upper is not null;
        if (HasLower && HasUpper && Comparer<T>.Default.Compare(lower!, upper!) > 0)
            throw new ArgumentException("The lower range boundary cannot be greater than the upper boundary.");

        Lower = lower;
        Upper = upper;
    }

    public QueryRange(T? lower, T? upper)
        : this(lower, upper, true, true)
    {
    }

    public T? Lower { get; }
    public T? Upper { get; }
    public bool HasLower { get; }
    public bool HasUpper { get; }
    public bool IsEmpty => !HasLower && !HasUpper;

    public static QueryRange<T> Open()
    {
        return new QueryRange<T>(default, default, false, false);
    }

    public static QueryRange<T> From(T? lower)
    {
        return new QueryRange<T>(lower, default, true, false);
    }

    public static QueryRange<T> UpTo(T? upper)
    {
        return new QueryRange<T>(default, upper, false, true);
    }

    public static QueryRange<T> Between(T? lower, T? upper)
    {
        return new QueryRange<T>(lower, upper);
    }
}
