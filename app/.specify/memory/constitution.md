# MadarApp Constitution

## Core Principles

### I. Security by Design
Azure services are reached with the managed identity, never a password. A secret that cannot be avoided is stored only in Azure Key Vault. Every endpoint requires sign-in unless it is on the tested allowlist. Every query is limited to what the signed-in user may see. Identities get the least privilege that works.

### II. One Stack
.NET, React with TypeScript, Bun, EF Core, PostgreSQL and Aspire, hosted on Azure. A feature does not add another language, framework or database.

### III. Clean Architecture and CQRS
Dependencies point inward and tests enforce it. Each use case is one command or one query with its own handler. SOLID applies; abstractions without a second need do not.

### IV. Schema Isolation
The app uses only its own PostgreSQL schema. Every schema change is a migration.

### V. Mobile First
Interfaces are designed for a phone and then enhanced. Every screen handles loading, empty and error states and works from the keyboard.

### VI. Tested Changes
Business rules, authorization and validation have tests that fail without the change.

## Workflow

Every feature has a spec. Every task is an Azure Boards work item, implemented one at a time, each through its own pull request that links the work item and closes it. Work merges to `main` through a short-lived branch with a passing pipeline. Every merge is versioned and tagged. Deployment happens only through the GitOps repository. Each migration stays compatible with the previous version.

## Governance

This constitution overrides other guidance in the repository. Changing it takes a pull request with a stated reason and a version bump.

**Version**: 1.0.0 | **Ratified**: 2026-12-02 | **Last Amended**: 2026-12-02
