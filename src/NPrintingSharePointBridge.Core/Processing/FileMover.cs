namespace NPrintingSharePointBridge.Core.Processing;

public static class FileMover
{
    public static string MoveToFolder(string sourcePath, string folder) =>
        MoveTo(sourcePath, Path.Combine(folder, Path.GetFileName(sourcePath)));

    /// <summary>
    /// Dosyayı taşır; hedefte aynı adda dosya varsa "ad (1).uzanti" biçiminde yeni ad seçer.
    /// (Eski cutPasteFile hedef varsa sessizce hiçbir şey yapmıyordu, dosya tekrar yükleniyordu.)
    /// </summary>
    public static string MoveTo(string sourcePath, string destinationPath)
    {
        var directory = Path.GetDirectoryName(destinationPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var target = GetAvailablePath(destinationPath);
        File.Move(sourcePath, target);
        return target;
    }

    private static string GetAvailablePath(string path)
    {
        if (!File.Exists(path))
        {
            return path;
        }

        var directory = Path.GetDirectoryName(path) ?? string.Empty;
        var name = Path.GetFileNameWithoutExtension(path);
        var extension = Path.GetExtension(path);
        for (var i = 1; ; i++)
        {
            var candidate = Path.Combine(directory, $"{name} ({i}){extension}");
            if (!File.Exists(candidate))
            {
                return candidate;
            }
        }
    }
}
