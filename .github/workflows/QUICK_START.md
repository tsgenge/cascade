# Quick Start Guide - NuGet Publishing

## TL;DR

1. **Add NuGet API Key** to GitHub Secrets as `NUGET_API_KEY`
2. **Open a PR** → PR Validation runs build + tests
3. **Push to `develop` with `[pub-alpha]` in the head commit message** → Pre-release packages (e.g., `1.0.151-alpha+abc1234`)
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

A push to `develop` only publishes a pre-release when the **head commit message contains `[pub-alpha]`**.

To trigger a pre-release without changing code:

```bash
git checkout develop
git pull origin develop
git commit --allow-empty -m "chore: trigger prerelease [pub-alpha]"
git push origin develop
```

For a feature commit, include `[pub-alpha]` in that commit message instead. Publishing is skipped when the token is absent.

→ Publishes `1.0.{build}-alpha+{sha}` to NuGet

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
| Packages not publishing | Check `NUGET_API_KEY` secret is set and has not expired |
| Pre-release not publishing | Ensure the `develop` head commit message contains `[pub-alpha]` |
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
3. Test by pushing to `develop` with `[pub-alpha]` in the head commit message (prerelease) or `master` (release)
4. Monitor GitHub Actions for build status
