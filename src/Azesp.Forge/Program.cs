using Azesp.Forge;

if (args is ["verify-product"])
{
    using var input = Console.OpenStandardInput();
    return Catalog.MatchesProduct(input) ? 0 : 1;
}

if (args is not ["catalog", var output])
{
    Console.Error.WriteLine("Usage: Azesp.Forge catalog <new-directory> | verify-product");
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
