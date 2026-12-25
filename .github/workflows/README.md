# GitHub Actions CI/CD Workflows

This directory contains GitHub Actions workflows for validating pull requests and publishing the Cascade Event Sourcing framework to NuGet.

Branch model:
- **`pre-release-yyyymmdd-n` tag targeting `develop`** → pre-release (alpha) packages
- **`master`** → release packages
- **Pull requests** → validated by the PR Validation workflow (build + test)

## Workflows

### `pr-validation.yml` (PR Validation)
Validates pull requests. Intended to be a required status check.

**Triggers:**
- Pull requests (any base branch)
- Manual workflow dispatch

**Jobs:**
1. **build-and-test**: Restores, builds the solution, and runs all tests

### `ci-cd.yml` (Main Pipeline)
Builds, tests, and publishes packages on pushes to the long-lived branches. It does **not** run on pull requests — that is handled by PR Validation.

**Triggers:**
- Push to `master` or `develop`
- Push of a `pre-release-*` tag
- Manual workflow dispatch

**Jobs:**
1. **build-and-test**: Builds the solution and runs all tests
2. **publish-prerelease**: Publishes pre-release packages when a `pre-release-*` tag is pushed; the legacy `[pub-alpha]` head-commit trigger on `develop` remains supported
3. **publish-release**: Publishes release packages on push to `master`

### `publish-packages.yml` (Reusable Workflow)
A reusable workflow (called via `workflow_call`) that handles packaging and publishing.

**Inputs:**
- `is-prerelease`: Boolean flag to determine if this is a pre-release build

**Version Strategy:**
- **Pre-release** (`develop`): `1.0.{build-number}-alpha.{yyyymmdd}.{n}+{short-sha}` for tag-triggered builds; legacy `[pub-alpha]` branch-triggered builds use `1.0.{build-number}-alpha+{short-sha}`
- **Release** (`master`):
  - If tagged: uses the git tag version (e.g., `v1.2.3` → `1.2.3`)
  - If not tagged: `1.0.{build-number}`

## Package Publishing Order

Packages are built and published in dependency order:

1. `CascadeEsdm.Contracts` (no dependencies)
2. `CascadeEsdm.SharedKernel.Abstractions` (depends on Contracts)
3. `CascadeEsdm.SharedKernel` (depends on SharedKernel.Abstractions)
4. `CascadeEsdm.WriteModel.Abstractions` (depends on Contracts + SharedKernel.Abstractions)
5. `CascadeEsdm.WriteModel` (depends on SharedKernel + WriteModel.Abstractions)
6. `CascadeEsdm.ReadModel.Abstractions` (depends on SharedKernel.Abstractions → Contracts)
7. `CascadeEsdm.ReadModel` (depends on ReadModel.Abstractions)
8. `CascadeEsdm.EventExtractor` (dotnet tool, `net10.0` only)
9. `CascadeEsdm.AIContext`

## Setup Instructions

### 1. Configure NuGet Trusted Publishing

Publishing uses GitHub OIDC trusted publishing. The workflow exchanges the GitHub OIDC token for a short-lived NuGet API key immediately before pushing, so no long-lived NuGet API key secret is required.

Create a trusted publishing policy on nuget.org with:

- Repository Owner: `tsgenge`
- Repository: `cascade`
- Workflow File: `publish-packages.yml`

The workflow authenticates as the NuGet user `TimGenge`.

### 2. Update Package Metadata

Edit `Directory.Build.props` in the repository root to update:
- `<Authors>` - Your name or organization
- `<Company>` - Your company name
- `<PackageProjectUrl>` - Your GitHub repository URL
- `<RepositoryUrl>` - Your GitHub repository URL

### 3. Branches

- `develop` - For pre-release/alpha versions
- `master` - For stable releases

## Local Development vs CI/CD

The solution uses conditional MSBuild properties to handle dependencies differently in local development vs CI/CD:

### Local Development (Default)
- Uses **project references** (`<ProjectReference>`)
- Allows immediate changes across projects without publishing
- Set automatically when building locally

### CI/CD Builds
- Uses **NuGet package references** (`<PackageReference>`)
- Ensures published packages have correct NuGet dependencies
- Enabled by setting `/p:UseProjectReferences=false`

This is controlled by the `UseProjectReferences` property in `Directory.Build.props`.

## Testing the Workflow

### Pre-release Publishing

Pre-releases are triggered by lightweight tags, so publishing does not add empty commits to `develop`. Create a tag named `pre-release-yyyymmdd-n`, where `n` starts at 1 without leading zeroes. Increment `n` when publishing more than once on the same day. The tag must target a commit already contained in `origin/develop`:

```bash
git fetch origin
TAG=pre-release-$(date +%Y%m%d)-1
git tag "$TAG" origin/develop
git push origin "$TAG"
```

The older `[pub-alpha]` head-commit trigger remains supported for compatibility, but tags are the preferred trigger. This publishes packages like `1.0.151-alpha.20261225.1+abc1234` to NuGet.

### Release Publishing
```bash
git checkout master
git merge develop
git push origin master
```

This publishes packages like `1.0.42` to NuGet.

### Tagged Release
```bash
git checkout master
git tag v1.2.3
git push origin v1.2.3
```

This publishes packages with version `1.2.3` and creates a GitHub release.

## Troubleshooting

### Packages not publishing
- Verify the NuGet trusted publishing policy matches repository owner `tsgenge`, repository `cascade`, and workflow file `publish-packages.yml`
- For pre-releases, verify the pushed tag uses `pre-release-yyyymmdd-n` exactly and points at a commit already in `origin/develop`
- Check the Actions tab for error messages
- Ensure the trusted publishing policy covers the packages being pushed

### Version conflicts
- The workflow uses `--skip-duplicate` to avoid errors when re-pushing the same version
- If you need to republish, increment the version or use a different tag

### Build failures
- Check that all tests pass locally first
- Verify .NET 10.0 SDK is available (update `DOTNET_VERSION` if needed)
- Review the build logs in the Actions tab

## Manual Package Creation

To manually create packages locally (for testing):

```bash
dotnet pack src/contracts/CascadeEsdm.Contracts/CascadeEsdm.Contracts.csproj \
  --configuration Release \
  --output ./artifacts \
  /p:Version=1.0.0-local \
  /p:UseProjectReferences=false \
  /p:CascadeVersion=1.0.0-local
```

Note: When building locally for development, omit the `/p:UseProjectReferences=false` parameter to use project references.
