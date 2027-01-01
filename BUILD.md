# Build Smart Stacks

Requirements: Windows, .NET SDK 10.0.405 (tested), local legitimate SPT 5.0.1 installation. Python 3.13 is optional for validating item IDs/generating lists or using the read-only profile checker.

From this source directory:
- Set SptRoot to your SPT root, e.g. C:\SPT.
- Run dotnet build server/SmartStacks.csproj -c Release -p:SptRoot=C:\SPT --configfile NuGet.Config
- Output: server/bin/Release/net10.0/SmartStacks.dll.
- The project references local SPT Runtime assemblies directly (SPTarkov.Server.Core, SPTarkov.Common, SPTarkov.DI, SemanticVersioning, 0Harmony); no third-party packages are downloaded and none of these DLLs is shipped.
- Use .NET SDK 10.0.405 for the tested build.
- For source verification use dotnet format whitespace server/SmartStacks.csproj --verify-no-changes --no-restore.
- Package only the own DLL, config.json, README and license in SPT_Runtime/user/mods/SmartStacks. No test-only assemblies or profiles belong in the release ZIP.
- The test harness project under tests/Native is a separate server mod for a freshly isolated test server only. Do not install it on a user's live profile.
- Set the environment variable SPT_ROOT to the SPT root if invoking Python whitelist verification from a different installation. Test-only tooling uses local files and does not auto-install or publish.

The tested SPT assembly hashes are listed in BUILD-REFERENCES.sha256. The exact test download is committed under release/ with its SHA-256.
