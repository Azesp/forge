using Azesp.Forge;
using System.Text.Json;

string root = Directory.CreateTempSubdirectory().FullName;
try
{
    string a = Path.Combine(root, "a");
    string b = Path.Combine(root, "b");
    Catalog.Create(a);
    Catalog.Create(b);
    foreach (string path in new[] { "checks.json", "migrations/0001-products.json" })
    {
        byte[] bytes = File.ReadAllBytes(Path.Combine(a, path));
        using var doc = JsonDocument.Parse(bytes);
        if (!bytes.SequenceEqual(File.ReadAllBytes(Path.Combine(b, path))))
            throw new Exception("Output is not deterministic");
    }
    var xml = System.Xml.Linq.XElement.Load(Path.Combine(a, "catalog.xml"));
    string id = xml.Element("Products")!.Element("PublicId")!.Value;
    static bool Matches(string json)
    {
        using var input = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(json));
        return Catalog.MatchesProduct(input);
    }
    string correct = JsonSerializer.Serialize(new { name = "Tea", id });
    if (!Matches(correct) || Matches(correct.Replace("Tea", "Coffee")) ||
        Matches(correct.Replace(id, "01900000-0000-7000-8000-000000000002")) ||
        Matches(JsonSerializer.Serialize(new { id, name = "Tea", key = 1 })) ||
        Matches(correct[..^1]) || Matches(new string(' ', 4096) + correct))
        throw new Exception("Exact response validation failed");
    using var migration = JsonDocument.Parse(File.ReadAllText(Path.Combine(a, "migrations/0001-products.json")));
    using var checks = JsonDocument.Parse(File.ReadAllText(Path.Combine(a, "checks.json")));
    if (!migration.RootElement.GetProperty("Sql").GetString()!.Contains(id) ||
        checks.RootElement[0].GetProperty("RelativePath").GetString() != "/products/" + id ||
        checks.RootElement[1].GetProperty("ExpectedStatus").GetInt32() != 404 ||
        !File.ReadAllBytes(Path.Combine(a, "catalog.xml")).SequenceEqual(File.ReadAllBytes(Path.Combine(b, "catalog.xml"))))
        throw new Exception("Catalog identity or test contract drift");
    string existing = Path.Combine(a, "checks.json");
    File.WriteAllText(existing, "keep");
    var originals = Directory.GetFiles(a, "*", SearchOption.AllDirectories).ToDictionary(x => x, File.ReadAllBytes);
    string empty = Directory.CreateDirectory(Path.Combine(root, "empty")).FullName;
    foreach (string output in new[] { a, empty, existing, Path.Combine(root, "missing", "child") })
    {
        try { Catalog.Create(output); throw new Exception("Unsafe destination accepted"); }
        catch (IOException) { }
    }
    if (originals.Any(x => !File.ReadAllBytes(x.Key).SequenceEqual(x.Value)) ||
        Directory.EnumerateFileSystemEntries(empty).Any() ||
        Directory.EnumerateFileSystemEntries(root, ".azesp-*").Any())
        throw new Exception("Collision changed existing output or leaked staging files");
}
finally { Directory.Delete(root, true); }
