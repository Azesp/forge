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
    using var migration = JsonDocument.Parse(File.ReadAllText(Path.Combine(a, "migrations/0001-products.json")));
    using var checks = JsonDocument.Parse(File.ReadAllText(Path.Combine(a, "checks.json")));
    if (!migration.RootElement.GetProperty("Sql").GetString()!.Contains(id) ||
        checks.RootElement[0].GetProperty("RelativePath").GetString() != "/products/" + id ||
        checks.RootElement[1].GetProperty("ExpectedStatus").GetInt32() != 404 ||
        File.ReadAllText(Path.Combine(a, "catalog.xml")) != File.ReadAllText(Path.Combine(b, "catalog.xml")))
        throw new Exception("Catalog identity or test contract drift");
    string existing = Path.Combine(a, "checks.json");
    File.WriteAllText(existing, "keep");
    foreach (string output in new[] { a, existing, Path.Combine(root, "missing", "child") })
    {
        try { Catalog.Create(output); throw new Exception("Unsafe destination accepted"); }
        catch (IOException) { }
    }
    if (File.ReadAllText(existing) != "keep") throw new Exception("File was replaced");
}
finally { Directory.Delete(root, true); }
