using System.Globalization;

namespace NPrintingSharePointBridge.Core.Rules;

/// <summary>
/// Bir dosya adından şablonlarda kullanılabilecek değerleri üretir.
/// <list type="bullet">
/// <item>{fileName}: tam dosya adı (20241210_0700_BolgeRaporu.pdf)</item>
/// <item>{baseName}: uzantısız ad, {ext}: uzantı (.pdf)</item>
/// <item>{p0}, {p1}, ...: dosya adının "_" ile bölünmüş parçaları (eski fNameSplitted[i])</item>
/// <item>{date}: p0'ın ilk 8 karakteri yyyyMMdd ise tarih; {date:yyyy-MM-dd} gibi biçimlenebilir</item>
/// <item>{now}: işlem anı (yerel saat)</item>
/// <item>Regex ile eşleşen raporlarda adlandırılmış gruplar</item>
/// </list>
/// </summary>
public static class FileNameTokens
{
    public static IReadOnlyDictionary<string, object?> Create(
        string fileName,
        IReadOnlyDictionary<string, string> regexGroups,
        DateTime now)
    {
        var tokens = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["fileName"] = fileName,
            ["baseName"] = Path.GetFileNameWithoutExtension(fileName),
            ["ext"] = Path.GetExtension(fileName),
            ["now"] = now,
        };

        var parts = fileName.Split('_');
        for (var i = 0; i < parts.Length; i++)
        {
            tokens[$"p{i}"] = parts[i];
        }

        if (TryParseLeadingDate(fileName, out var date))
        {
            tokens["date"] = date;
        }

        foreach (var (name, value) in regexGroups)
        {
            tokens[name] = value;
        }

        return tokens;
    }

    /// <summary>Dosya adının ilk 8 karakterini yyyyMMdd olarak okur (eski clearBackups mantığı).</summary>
    public static bool TryParseLeadingDate(string fileName, out DateTime date)
    {
        date = default;
        return fileName.Length >= 8
            && DateTime.TryParseExact(fileName[..8], "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    }
}
