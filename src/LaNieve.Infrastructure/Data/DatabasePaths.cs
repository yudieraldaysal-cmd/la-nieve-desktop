namespace LaNieve.Infrastructure.Data;

public static class DatabasePaths
{
    public static string GetDatabasePath()
    {
        var folder = Environment.GetFolderPath(Environment.SpecialFolder.Personal);
        Directory.CreateDirectory(folder);
        return Path.Combine(folder, "lanieve.data");
    }

    public static string GetConnectionString() =>
        $"Data Source={GetDatabasePath()};Pooling=False";
}
