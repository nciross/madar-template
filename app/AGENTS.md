# AGENTS.md

Read [PRODUCT.md](PRODUCT.md) before changing behavior and [DESIGN.md](DESIGN.md) before changing the interface. [.specify/memory/constitution.md](.specify/memory/constitution.md) holds the rules that a change may not break.

## Commands

Run from the repository root unless a path is given. Requires the .NET 10 SDK, Bun, and a container runtime (Docker or Podman) for PostgreSQL.

| Task | Command |
|---|---|
| Run everything (database, API, web) | `dotnet run --project src/MadarApp.AppHost` |
| Build | `dotnet build` |
| Test | `dotnet test` |
| One test class | `dotnet test --project tests/MadarApp.Tests --filter-class "*SecurityTests"` |
| One test | `dotnet test --project tests/MadarApp.Tests --filter-method "*Notes_require_sign_in"` |
| Add a migration | `dotnet ef migrations add <Name> -p src/MadarApp.Infrastructure -s src/MadarApp.Api -o Persistence/Migrations` |
| Web install | `bun install` in `src/web` |
| Web lint, test, build | `bun run lint`, `bun test`, `bun run build` in `src/web` |
| One web test | `bun test -t "<name>"` in `src/web` |

Run `dotnet tool restore` once for `dotnet ef`. Migration commands need `ASPNETCORE_ENVIRONMENT=Development`.

Sign-in needs the Microsoft Entra tenant ID, client ID and scope. They are not secrets. Set `AzureAd__TenantId`, `AzureAd__ClientId` and `AzureAd__Scope` as environment variables for local runs.

## Architecture

Dependencies point inward: `Api` → `Infrastructure` → `Application` → `Domain`. `ArchitectureTests` enforces this.

| Project | Holds |
|---|---|
| `Domain` | Entities and their invariants. No framework references. |
| `Application` | One file per use case: command or query, validator, handler. Interfaces for anything external. |
| `Infrastructure` | EF Core, PostgreSQL, migrations |
| `Api` | Endpoints, authentication, security. No business rules. |
| `AppHost` | Aspire, local development only |
| `PreviewHost` | Madar's preview only: runs the API unchanged with a labelled preview person and sample data. Never in the production image. |
| `web` | React and TypeScript, one folder per feature |

In production the API serves the built web app from `wwwroot`, so both share one origin and CORS stays off.

Register each feature's endpoints in `Endpoints/Features.cs`, not in `Program.cs`. `Notes` is the reference slice. To add a feature, copy its shape: entity, EF configuration, `Application/<Feature>/<UseCase>.cs`, endpoint group, `web/src/<feature>`, tests, migration. Delete `Notes` once the app has its own feature.

## Rules

- **Secrets live in Azure Key Vault, with no exceptions in Azure.** The API refuses to start outside Development without `KeyVault:Uri`. Name secrets with `--` for `:`, for example `Partner--ApiKey`. **Prefer no secret at all**: PostgreSQL, Key Vault and the registry use the managed identity, and the API refuses a database password outside Development. Never put a secret in `appsettings*.json`, pipeline variables, Bicep parameters, `VITE_*` variables or the `/api/config` response. Locally, Aspire generates the PostgreSQL container password.
- Infrastructure and deployment live in the GitOps repository, never here.
- Every endpoint requires sign-in by default. Making one anonymous means adding it to `SecurityTests.AnonymousRoutes`, which needs a reason in the pull request.
- Filter every query by the signed-in user or an explicit permission. Take the user from `ICurrentUser`, never from request input.
- Each command that takes input has a FluentValidation validator.
- Commands change state and queries do not. Queries use `AsNoTracking` and limit the number of rows.
- This app owns one PostgreSQL schema, `AppDbContext.Schema`, in a shared database. Never read or write another schema.
- Never edit a migration that has been merged. Add a new one. If a pull request changes the model without one, the pipeline adds it.
- Every pipeline runs gitleaks over the whole history and fails on a secret. Revoke the secret first; only then add the fingerprint gitleaks printed to `.gitleaksignore`, with the reason in the pull request. `gitleaks:allow` comments are ignored.
- In `pipelines/ci.yml`, a job that runs application code holds no credentials, and a job that holds credentials never runs it. Keep it that way.
- Keep `PreviewHost/SampleData/Samples.cs` in step with the domain: a few made-up rows per feature, owned by the preview person, created through the entities' factories. Sample data is never real data and never leaves the preview.
- Mobile first: base styles target phones and `min-width` queries enhance. Use the tokens in `src/web/src/styles/tokens.css`, not literal colors.
- Package versions are centralized in `Directory.Packages.props`. Warnings and known vulnerable packages fail the build.

## Workflow

1. Turn the idea into a spec: `/speckit-specify`, then `/speckit-plan`. Review the plan with `/egm:egm-review`.
2. `/speckit-tasks`, then create one Azure Boards work item per task, under the feature's work item.
3. Implement **one task at a time**, in order: a short-lived branch from `main` named `task/<work item id>-<short-name>`. Do not start the next task before the pull request is merged.
4. Open one pull request per task. Link its work item and put `Fixes #<id>` in the description, so completing the pull request closes the ticket. `pipelines/ci.yml` must pass; it fails if no work item is linked. Before review, run `/security-review`, and `/impeccable audit` for interface changes.
5. Merging to `main` publishes a versioned image and tags the commit. If `targetEnvironment` in `pipelines/ci.yml` is `prod`, it also delivers that version to production. If it is `test`, it does not deploy: the owner decides, through a pull request in the GitOps repository.

The Spec Kit commands come from `specify init --here` (specify-cli 1.4.7) with the AI coding agent you use. Their files stay on your machine: list them in `.git/info/exclude`, not in the repository.

`.madar/template.json` records the template version this app came from. Do not edit it by hand.

A change is done when the build, `dotnet test`, and the web lint, test and build all pass, and `dotnet ef migrations has-pending-model-changes` reports none.
