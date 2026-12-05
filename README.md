# madar-template

The single template behind every app [Madar](https://github.com/nciross/madar) builds, and behind Madar itself. Each version is a git tag; Madar embeds the tagged version it uses, and every generated app records the version it came from.

It generates two repositories per app:

| Folder | `dotnet new` template | Generates |
|---|---|---|
| `app/` | `madar-app` | A working solution: .NET 10 API with Clean Architecture, React and TypeScript web app, PostgreSQL schema, tests, and a CI pipeline |
| `gitops/` | `madar-gitops` | Bicep for the app's Azure resources and the pipeline that deploys the version it declares |

```powershell
git clone --branch v0.6.0 https://github.com/nciross/madar-template.git
dotnet new install ./madar-template
dotnet new madar-app    -n LeavePlanner -o leave-planner --appDescription "Plan and approve team leave."
dotnet new madar-gitops -n LeavePlanner -o leave-planner-gitops
```

## What every generated app gets

- **No password.** The app reaches PostgreSQL, Key Vault and the registry with its managed identity, and refuses to start outside development without Key Vault.
- **Sign-in by default.** Microsoft Entra ID single sign-on on every endpoint, with a public client and no client secret.
- **A pipeline that guards itself.** A job that runs the app's code holds no credentials, and a job that holds credentials never runs it. The pipeline also looks for secrets across the whole history, checks that each pull request links a work item, and adds a missing database migration.
- **A live preview.** Each version's pipeline packages the whole app for Madar's preview sandbox, where it runs with made-up sample data and a labelled preview person, never in production.
- **GitOps delivery.** A version reaches an environment only through a change to the GitOps repository.

`verify.ps1` generates apps with easy and awkward names, then builds and tests each one, and starts the first in the preview runner (`runner/`). The release pipeline runs it, and tags the version when it passes.

Designed and built by **Mohamed Ncir**.

## License

[MIT](LICENSE). Apps generated from the template belong to whoever generates them; the license does not travel into `app/` or `gitops/`.
