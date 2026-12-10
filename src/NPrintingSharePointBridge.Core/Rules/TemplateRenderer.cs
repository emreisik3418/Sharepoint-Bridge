using System.Globalization;
using System.Text.RegularExpressions;

namespace NPrintingSharePointBridge.Core.Rules;

public sealed class TemplateException(string message) : Exception(message);

/// <summary>
/// "{p0}_Stratejik Ürün Primleri.pdf" veya "{date:yyyy}/{date:MM}" gibi şablonları çözer.
/// Desteklenen biçim: {ad} veya {ad:format}. Format yalnızca tarih/sayı değerlerine uygulanır.
/// </summary>
public static partial class TemplateRenderer
{
    [GeneratedRegex(@"\{(?<name>[A-Za-z_][A-Za-z0-9_]*)(?::(?<format>[^{}]+))?\}", RegexOptions.CultureInvariant)]
    private static partial Regex PlaceholderRegex();

    public static string Render(string template, IReadOnlyDictionary<string, object?> tokens)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(tokens);

        return PlaceholderRegex().Replace(template, match =>
        {
            var name = match.Groups["name"].Value;
            if (!tokens.TryGetValue(name, out var value) || value is null)
            {
                throw new TemplateException(
                    $"'{template}' şablonundaki '{{{name}}}' değeri bu dosya adı için üretilemedi.");
            }

            var format = match.Groups["format"].Success ? match.Groups["format"].Value : null;
            return value is IFormattable formattable
                ? formattable.ToString(format, CultureInfo.InvariantCulture)
                : value.ToString() ?? string.Empty;
        });
    }

    /// <summary>Şablonda kapanmamış/fazla süslü parantez var mı kontrol eder.</summary>
    public static bool HasBalancedBraces(string template)
    {
        var stripped = PlaceholderRegex().Replace(template, string.Empty);
        return !stripped.Contains('{') && !stripped.Contains('}');
    }
}
