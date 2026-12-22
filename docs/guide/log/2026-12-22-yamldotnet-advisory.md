# YamlDotNet pinned past its advisory

Branch `chore/yamldotnet-advisory`, from the Backend (.NET) job failing on PR #413 and on `main`.

## What changed

- **`Directory.Packages.props`**: `YamlDotNet` pinned to 18.1.2.

## Why

`dotnet restore` failed on the AppHost with `NU1903`: YamlDotNet 18.1.0 has a high-severity advisory (GHSA-r5w3-c3gf-w53h, recursive node hashing can exhaust the stack), fixed in 18.1.2. The ledger never references YamlDotNet itself. It arrives through `Aspire.Hosting` and `KubernetesClient`, and 13.6.5 is the newest Aspire. The repo treats NuGet audit warnings as errors, so a new advisory breaks the build without any change of ours.

With `CentralPackageTransitivePinningEnabled`, a version in `Directory.Packages.props` also wins for a package that only arrives indirectly. In Maven terms, it's a `<dependencyManagement>` entry that overrides the version a dependency brings. `dotnet nuget why <project> YamlDotNet` shows the path a package takes, like `mvn dependency:tree -Dincludes=…`.

## Technical choices to overrule

- **A pin, not an Aspire upgrade:** no newer Aspire exists yet. The comment says to drop the pin once Aspire brings 18.1.2 or later.

## Shortcuts

None.
