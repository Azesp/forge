# Azesp forge
External scaffolding and code generation orchestration.

## Scaffold deterministic catalog deployment and API tests

Build with `dotnet build Azesp.Forge.sln -c Release`. Run
`dotnet src/Azesp.Forge/bin/Release/net10.0/Azesp.Forge.dll catalog NEW_PATH`
under a trusted existing parent. Existing files and directories are rejected.
The staged workspace contains one DbOps migration and two TestOps checks.
Use the Data Access catalog sample for the matching loopback API. Remove only
your generated disposable workspace after use. No external templates, shell
commands or package installation are needed.
