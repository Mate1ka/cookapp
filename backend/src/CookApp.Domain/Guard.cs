using System.Runtime.CompilerServices;

namespace CookApp.Domain;

internal static class Guard
{
    internal static string Required(string value, int maxLength = int.MaxValue,
        [CallerArgumentExpression(nameof(value))] string? paramName = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, paramName);
        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new ArgumentException($"Maximum length is {maxLength}.", paramName);
        }

        return trimmed;
    }

    internal static Guid Id(Guid value, [CallerArgumentExpression(nameof(value))] string? paramName = null)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("ID must not be empty.", paramName);
        }

        return value;
    }
}
