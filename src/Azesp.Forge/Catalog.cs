using System.Text.Json;
using System.Xml.Linq;

namespace Azesp.Forge;

public static class Catalog
{
    private const string ProductId = "01900000-0000-7000-8000-000000000001";
    private const string ProductName = "Tea";

    // Separate offline check until TestOps supports exact response values.
    public static bool MatchesProduct(Stream input)
    {
        Span<byte> bytes = stackalloc byte[4097];
        int size = input.ReadAtLeast(bytes, bytes.Length, throwOnEndOfStream: false);
        if (size == bytes.Length) return false;
        try
        {
            var actual = JsonElement.Parse(bytes[..size]);
            return actual.ValueKind == JsonValueKind.Object &&
                actual.EnumerateObject().Count() == 2 &&
                actual.TryGetProperty("id", out var id) && id.ValueKind == JsonValueKind.String &&
                actual.TryGetProperty("name", out var name) && name.ValueKind == JsonValueKind.String &&
                id.ValueEquals(ProductId) && name.ValueEquals(ProductName);
        }
        catch (JsonException) { return false; }
    }

    public static void Create(string directory)
    {
        string target = Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));
        string parent = Path.GetDirectoryName(target) ?? throw new ArgumentException("Root destination");
        if (!Directory.Exists(parent) || Directory.Exists(target) || File.Exists(target) ||
            new DirectoryInfo(target).LinkTarget is not null)
            throw new IOException("Destination unavailable");

        var product = new { id = ProductId, name = ProductName };
        // These values are fixed synthetic input, never SQL from CLI arguments.
        var migration = new
        {
            Id = "0001-products",
            Order = 1,
            Phase = "migration",
            Sql = $"""
                CREATE TABLE products (
                    key bigint PRIMARY KEY,
                    public_id uuid UNIQUE NOT NULL,
                    name varchar(128) NOT NULL
                );
                INSERT INTO products (key, public_id, name) VALUES (1, '{product.id}', '{product.name}');
                """
        };
        var snapshot = new XElement("Catalog", new XElement("Products",
            new XElement("Key", 1), new XElement("PublicId", product.id), new XElement("Name", product.name)));
        object[] checks = [
            new { Name = "Fetch product", Method = "GET", RelativePath = "/products/" + product.id,
                  ExpectedStatus = 200, RequiredFields = new[] { "id", "name" }, ForbiddenPaths = new[] { "$.key" } },
            new { Name = "Missing product", Method = "GET",
                  RelativePath = "/products/01900000-0000-7000-8000-000000000002",
                  ExpectedStatus = 404 }
        ];
        string stage = Path.Combine(parent, ".azesp-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(stage);
        try
        {
            string migrations = Directory.CreateDirectory(Path.Combine(stage, "migrations")).FullName;
            File.WriteAllBytes(Path.Combine(migrations, "0001-products.json"),
                JsonSerializer.SerializeToUtf8Bytes(migration));
            snapshot.Save(Path.Combine(stage, "catalog.xml"), SaveOptions.DisableFormatting);
            File.WriteAllBytes(Path.Combine(stage, "checks.json"), JsonSerializer.SerializeToUtf8Bytes(checks));
            Directory.Move(stage, target);
        }
        finally
        {
            if (Directory.Exists(stage)) Directory.Delete(stage, recursive: true);
        }
    }
}
