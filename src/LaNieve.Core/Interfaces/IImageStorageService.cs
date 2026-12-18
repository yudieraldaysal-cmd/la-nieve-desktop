namespace LaNieve.Core.Interfaces;

public interface IImageStorageService
{
    string ImagesFolder { get; }
    Task<string?> SaveProductImageAsync(int productId, string sourceFilePath, CancellationToken ct = default);
    string? GetFullPath(string? relativePath);
    void DeleteImageIfExists(string? relativePath);
}
