# Quick Start Guide - NuGet Publishing

## TL;DR

1. **Configure NuGet Trusted Publishing** for `tsgenge/cascade` using workflow file `publish-packages.yml`
2. **Open a PR** → PR Validation runs build + tests
3. **Push a `pre-release-yyyymmdd-n` tag targeting `develop`** → Pre-release packages (e.g., `1.0.151-alpha.20261225.1+abc1234`)
4. **Push to `master`** → Release packages (e.g., `1.0.42`)
5. **Tag on `master`** → Versioned release (e.g., `v1.2.3` → `1.2.3`)

## Local Development

### Build and Test
```bash
dotnet build --configuration Release
dotnet test --configuration Release
```

Or use the helper script (Windows, PowerShell):
```powershell
# Restore + build + test, skip packing
.\build-local.ps1 -SkipPack
```

### Create Local Packages
```powershell
# Windows (PowerShell)
.\build-local.ps1 -Version "1.0.0-local"
```

```bash
# Cross-platform: pack a single project
dotnet pack src/contracts/CascadeEsdm.Contracts/CascadeEsdm.Contracts.csproj \
  --configuration Release \
  --output ./artifacts \
  /p:Version=1.0.0-local \
  /p:UseProjectReferences=false \
  /p:CascadeVersion=1.0.0-local
```

## Publishing Workflow

### Pre-release (alpha)

Pre-releases are triggered by lightweight tags, so publishing does not add empty commits to `develop`.

Create a tag named `pre-release-yyyymmdd-n`, where `n` starts at 1 without leading zeroes. Increment `n` when publishing more than once on the same day. The tag must target a commit already contained in `origin/develop`:

```bash
git fetch origin
TAG=pre-release-$(date +%Y%m%d)-1
git tag "$TAG" origin/develop
git push origin "$TAG"
```

The older `[pub-alpha]` head-commit trigger remains supported for compatibility, but tags are the preferred trigger.

→ Publishes `1.0.{build}-alpha.{yyyymmdd}.{n}+{sha}` to NuGet

### Release
```bash
git checkout master
git merge develop
git push origin master
```
→ Publishes `1.0.{build}` to NuGet

### Tagged Release
```bash
git checkout master
git tag v1.2.3
git push origin v1.2.3
```
→ Publishes `1.2.3` to NuGet + creates a GitHub Release

## How It Works

### Local Development (Default)
- Uses **project references** (`<ProjectReference>`)
- Changes in SharedKernel immediately available in WriteModel
- No need to publish packages between changes

### CI/CD Builds
- Uses **NuGet package references** (`<PackageReference>`)
- Ensures published packages have correct dependencies
- Automatically switched via `/p:UseProjectReferences=false`

## Package Dependencies

```
Contracts (base)
    ↓
SharedKernel.Abstractions
    ↓
SharedKernel
    ↓
WriteModel.Abstractions → WriteModel

ReadModel.Abstractions → ReadModel

EventExtractor (dotnet tool)
AIContext
```

## Troubleshooting

| Issue | Solution |
|-------|----------|
| Packages not publishing | Check the NuGet trusted publishing policy matches `tsgenge/cascade` and `publish-packages.yml` |
| Pre-release not publishing | Ensure the pushed tag uses `pre-release-yyyymmdd-n` exactly and points at a commit already in `origin/develop` |
| Build fails | Verify tests pass locally first |
| Changes not reflected | Ensure not using `/p:UseProjectReferences=false` locally |
| Version conflict | Increment version or use a different tag |

## Files

- `Directory.Build.props` - NuGet metadata and conditional properties
- `*.csproj` - Conditional references (project vs NuGet)
- `.github/workflows/pr-validation.yml` - PR validation (build + test)
- `.github/workflows/ci-cd.yml` - Main pipeline (build/test + publish on `develop`/`master`)
- `.github/workflows/publish-packages.yml` - Reusable publish workflow

## Next Steps

1. Update package metadata in `Directory.Build.props`
2. Add `NUGET_API_KEY` to GitHub Secrets
3. Test by pushing a `pre-release-yyyymmdd-n` tag (prerelease) or pushing to `master` (release)
4. Monitor GitHub Actions for build status
