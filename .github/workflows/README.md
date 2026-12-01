# Workflows

There is one workflow, [`build.yml`](build.yml). GitVersion calculates the version in every job (full git history is fetched).

| Job | Runs on | What it does |
|-----|---------|--------------|
| `build-dotnet` | PRs and pushes to `main`/`master`/`develop` | Restores, builds and tests the .NET library and test project, packs the NuGet package (pushes only), and comments the result on PRs from this repository. |
| `build-typescript` | same | Installs, builds and tests the npm package (also under `TZ=Etc/GMT+12` and `TZ=Pacific/Apia`), and packs it (pushes only). |
| `code-quality-dotnet` | same | `dotnet format` check; its outcome is reported on the PR. |
| `package-validation` | pushes | Validates the NuGet package with `dotnet-validate`. |
| `lint` | PRs and pushes | Informational super-linter run; never blocks a deployment. |
| `deploy-nuget`, `deploy-npm` | pushes to `master` | Publish to NuGet.org and npm with trusted publishing (OIDC; see [`../TRUSTED_PUBLISHING.md`](../TRUSTED_PUBLISHING.md)). Both need approval of the `production` environment. |
| `create-release` | after both deploys succeed | Creates the `v<version>` tag and GitHub release with the `.nupkg`, `.snupkg` and `.tgz` attached. |

## Versioning

The version comes from [`GitVersion.yml`](../../GitVersion.yml) ([guide](../../GITVERSION.md)). On `master` the next version is the last `v*` tag plus a patch bump. Put
`+semver:major`, `+semver:minor` or `+semver:fix` in a commit or merge commit message to choose another bump. The workflow uses
`semVer`/`nuGetVersion` (for example `2.0.0`), never `fullSemVer` (`2.0.0+3`).

## Local checks

```bash
dotnet test src/dotnet/johnverbiest.belgian.insz.tests
cd src/typescript && npm ci && npm test
```
