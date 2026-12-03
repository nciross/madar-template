# AGENTS.md

Deployment state and infrastructure of `madar-app-resource`. Application code lives in its own repository.

- `environments/madar-target-env.bicepparam` declares what runs. Changing `imageTag` on `main` runs `pipelines/deploy.yml`. If the file is `prod`, the application's CI changes it after every merge; if it is `test`, the owner changes it in a pull request. Roll back by restoring the previous `imageTag`. Database migrations are not rolled back, so keep each one compatible with the previous version.
- `main.bicep` is the migration job and the container app. The managed identity, Key Vault, Entra app registration, database role and permissions are created by the Madar platform (`madar-gitops/platform`), which publishes their addresses as tags on the identity.
- `pipelines/deploy.sh` migrates the database before it starts the new version. If the migration fails, the running version stays.
- Never put a secret in this repository, in a Bicep parameter or in a variable group. The app uses its managed identity for the database, the registry and Key Vault, so it needs no password. A secret for an outside service goes in Key Vault.
- Every pipeline runs gitleaks over the whole history and fails on a secret. Revoke the secret first; only then add the fingerprint gitleaks printed to `.gitleaksignore`, with the reason in the pull request. `gitleaks:allow` comments are ignored.
- Never change Azure resources by hand. Change this repository.
- Every pull request links an Azure Boards work item.

Check a change: `az bicep build --file main.bicep --stdout`
