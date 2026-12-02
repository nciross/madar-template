# AGENTS.md

Deployment state and infrastructure of `madar-app-resource`. Application code lives in its own repository.

- `environments/test.bicepparam` declares what runs in test. **To deploy a version, change `imageTag` in a pull request**; merging runs `pipelines/deploy.yml`. Roll back by reverting that pull request. Database migrations are not rolled back.
- `main.bicep` is all the infrastructure of one environment: managed identity, Key Vault, migration job, container app.
- `pipelines/deploy.sh` migrates the database before it starts the new version. If the migration fails, the running version stays.
- Never put a secret in this repository, in a Bicep parameter or in a variable group. Secrets are written to Key Vault. The app needs `ConnectionStrings--appdb` there before its first migration.
- Never change Azure resources by hand. Change this repository.
- Every pull request links an Azure Boards work item.

Check a change: `az bicep build --file main.bicep --stdout`
