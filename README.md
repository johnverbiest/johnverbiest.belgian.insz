# johnverbiest.belgian.insz

A representation of a Belgian INSZ identifier. This module provides validation and formatting
functions for the INSZ number, which is used as a national identification number in Belgium.

An INSZ number is also known as:
- RN (Rijksregisternummer) for persons registered in the National Register.
- BIS number for persons not registered in the National Register.
- NISS (Numéro d'Identification de la Sécurité Sociale) in the context of social security and eHealth.
- NISS INSZ as referred to by the eHealth platform.
- Rijksregisternummer (RRN) in Dutch.
- Numéro de registre national (NRN) in French.
- Numéro di registro nazionale (NRN) in Italian.
- Nummer des Nationalregisters (NRN) in German.

## Rules for the INSZ identifier

See [BelgiumRegistryRules.md](docs/BelgiumRegistryRules.md) for a summary of the authoritative rules.

## Packages

| Package | Source | Docs |
|---------|--------|------|
| [NuGet `johnverbiest.belgian.insz`](https://www.nuget.org/packages/johnverbiest.belgian.insz/) (.NET Standard 2.0) | [`src/dotnet`](src/dotnet) | [README](src/dotnet/johnverbiest.belgian.insz/README.md), [changelog](src/dotnet/johnverbiest.belgian.insz/CHANGELOG.md) |
| [npm `johnverbiest.belgian.insz`](https://www.npmjs.com/package/johnverbiest.belgian.insz) (TypeScript) | [`src/typescript`](src/typescript) | [README](src/typescript/README.md) |

Both packages behave identically: they follow [BelgiumRegistryRules.md](docs/BelgiumRegistryRules.md) and pass the shared
[test vectors](test-vectors/README.md).

## CI/CD and deployment

GitHub Actions ([`build.yml`](.github/workflows/build.yml)) builds and tests both packages on every pull request. A push to `master`
publishes both packages (NuGet and npm, via trusted publishing) and creates a GitHub release. Versions are calculated by GitVersion
from the git history; put `+semver:major`, `+semver:minor` or `+semver:fix` in a merge commit message to choose the bump (the default
is a patch bump). See [GITVERSION.md](GITVERSION.md), [.github/TRUSTED_PUBLISHING.md](.github/TRUSTED_PUBLISHING.md) and
[.github/PIPELINE_SETUP.md](.github/PIPELINE_SETUP.md).
