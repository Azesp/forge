using System.Text.Json;

namespace Azesp.Forge;

public static class Catalog
{
    public static void Create(string directory)
    {
        string target = Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));
        string parent = Path.GetDirectoryName(target) ?? throw new ArgumentException("Root destination");
        if (!Directory.Exists(parent) || Directory.Exists(target) || File.Exists(target) ||
            new DirectoryInfo(target).LinkTarget is not null)
            throw new IOException("Destination unavailable");

        var product = new { id = "01900000-0000-7000-8000-000000000001", name = "Tea" };
        var migration = new { table = "Products", rows = new[] { product } };
        object[] checks = [
            new { path = "/products/" + product.id, status = 200, fields = product },
            new { path = "/products/01900000-0000-7000-8000-000000000002", status = 404 }
        ];
        string stage = Path.Combine(parent, ".azesp-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(stage);
        try
        {
            string migrations = Directory.CreateDirectory(Path.Combine(stage, "migrations")).FullName;
            File.WriteAllBytes(Path.Combine(migrations, "0001-products.json"),
                JsonSerializer.SerializeToUtf8Bytes(migration));
            File.WriteAllBytes(Path.Combine(stage, "checks.json"), JsonSerializer.SerializeToUtf8Bytes(checks));
            Directory.Move(stage, target);
        }
        finally
        {
            if (Directory.Exists(stage)) Directory.Delete(stage, recursive: true);
        }
    }
}
