# AGENTS.md

The single template for every Madar application, and for Madar itself. It generates two repositories per application:

| Folder | Template | Generates |
|---|---|---|
| `app/` | `madar-app` | Application code (.NET, React, PostgreSQL) and its CI pipeline |
| `gitops/` | `madar-gitops` | Infrastructure and what is deployed |

`runner/` is not a template: it is Madar's preview session runner image (the ASP.NET runtime, PostgreSQL, and an agent that starts an app's server package on a fresh database). It is released with the template because it runs what `app/` builds; `verify.ps1` builds it and starts a generated app in it.

```powershell
git clone --branch v0.6.0 <template repository> madar-template
dotnet new install ./madar-template
dotnet new madar-app    -n LeavePlanner -o leave-planner --appDescription "Plan and approve team leave."
dotnet new madar-gitops -n LeavePlanner -o leave-planner-gitops
```

Use the same `-n` for both, because the resource names are derived from it. `--environment prod` on both makes every merge go to production; the default, `test`, leaves deployment to the owner.

## Rules

- Verify with `./verify.ps1` (PowerShell 7, .NET 10 SDK, Bun, Azure CLI, Docker or Podman). One name only: `./verify.ps1 -Names 3d-tools`.
- `app/` is a working solution. Its commands are in [app/AGENTS.md](app/AGENTS.md).
- Placeholders, derived from the app name: `MadarApp` (code), `madar_app_schema` (PostgreSQL schema), `madar-app-resource` (Azure resources and image). `MADAR_APP_DESCRIPTION` is the description.
- The description is employee-typed text. It belongs only in `PRODUCT.md`, never in source code, pipelines or agent instructions.
- Different names can produce the same schema or resource name, and resource names are cut to 23 characters. Madar must check that both are unique, and that the schema is at most 63 bytes, before creating an app.
- The resource form is duplicated in both `template.json` files. Keep them identical.
- Every pipeline runs gitleaks over the whole history and fails on a secret. Revoke the secret first; only then add the fingerprint gitleaks printed to `.gitleaksignore`, with the reason in the pull request. `gitleaks:allow` comments are ignored. `.gitleaks.toml` accepts only what is public by nature, such as Azure built-in role IDs; change it only with a reason in the pull request.

## Versioning

Semantic versioning in `VERSION`, repeated in `app/.madar/template.json` and `gitops/.madar/template.json`. Change all three in the pull request that changes the template. Merging to `main` creates the tag. Never move a tag. Generated apps record the version they came from.
