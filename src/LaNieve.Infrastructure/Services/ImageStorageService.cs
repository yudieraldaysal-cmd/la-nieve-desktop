using LaNieve.Core.Interfaces;

namespace LaNieve.Infrastructure.Services;

public class ImageStorageService : IImageStorageService
{
    public string ImagesFolder { get; }

    public ImageStorageService()
    {
        ImagesFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "LaNieve", "Images");
        Directory.CreateDirectory(ImagesFolder);
    }

    public async Task<string?> SaveProductImageAsync(int productId, string sourceFilePath, CancellationToken ct = default)
    {
        if (!File.Exists(sourceFilePath))
            return null;

        var ext = Path.GetExtension(sourceFilePath).ToLowerInvariant();
        if (ext is not (".jpg" or ".jpeg" or ".png" or ".webp" or ".bmp"))
            ext = ".jpg";

        var fileName = $"{productId}{ext}";
        var destPath = Path.Combine(ImagesFolder, fileName);

        await using var source = File.OpenRead(sourceFilePath);
        await using var dest = File.Create(destPath);
        await source.CopyToAsync(dest, ct);

        return fileName;
    }

    public string? GetFullPath(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
            return null;
        var full = Path.Combine(ImagesFolder, relativePath);
        return File.Exists(full) ? full : null;
    }

    public void DeleteImageIfExists(string? relativePath)
    {
        var full = GetFullPath(relativePath);
        if (full is not null)
            File.Delete(full);
    }
}
