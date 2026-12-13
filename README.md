# Azesp forge
External scaffolding and code generation orchestration.

## Scaffold deterministic catalog deployment and API tests

Build with `dotnet build Azesp.Forge.sln -c Release`. Run
`dotnet src/Azesp.Forge/bin/Release/net10.0/Azesp.Forge.dll catalog NEW_PATH`
under a trusted existing parent. Existing files and directories are rejected.
The staged workspace contains catalog.xml, a disconnected snapshot for
Data Access #19, migrations/0001-products.json with a PostgreSQL SQL draft
matching DbOps #13 MigrationScript, and checks.json matching the TestOps
#13 ApiAssertion array. The SQL is for review only. Nothing executes it.
These provisional inputs do not imply provider or CLI acceptance.
Use the Data Access catalog sample for the matching loopback API. Remove only
your generated disposable workspace after use. No external templates, shell
commands or package installation are needed.

Until TestOps supports exact response values, check the saved 200 response
separately with `dotnet src/Azesp.Forge/bin/Release/net10.0/Azesp.Forge.dll verify-product < response.json`.
Exit zero requires exactly the seeded public ID and name in a JSON object
of at most 4096 bytes. This offline check does not contact the API.
