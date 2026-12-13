using Azesp.Forge;

if (args is not ["catalog", var output])
{
    Console.Error.WriteLine("Usage: Azesp.Forge catalog <new-directory>");
    return 2;
}
try
{
    Catalog.Create(output);
    Console.WriteLine("Created catalog.xml, migrations/0001-products.json and checks.json");
    return 0;
}
catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
{
    Console.Error.WriteLine("Cannot create workspace. Use a new directory under an existing trusted parent.");
    return 1;
}
