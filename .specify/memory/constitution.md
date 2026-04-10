<!--
Sync Impact Report
- Version change: TEMPLATE -> 1.0.0
- Modified principles: Added Training-First (was placeholder) -> Security (strengthened), Test-First (clarified), Observability & Simplicity, Versioning & Breaking Changes
- Added sections: Constraints & Compliance, Development Workflow
- Removed sections: none (placeholders replaced)
- Templates reviewed: .specify/templates/plan-template.md ✅ reviewed / no changes required
										.specify/templates/spec-template.md ✅ reviewed / no changes required
										.specify/templates/tasks-template.md ✅ reviewed / no changes required
- Commands folder: .specify/templates/commands/ ⚠ pending (no command docs found; consider adding `plan.md`/`tasks.md` command docs)
- Follow-up TODOs: none
-->

# ContosoDashboard Constitution

## Core Principles

### Training-First (NON-PRODUCTION)
All design and implementation decisions MUST prioritize safety, reproducibility, and offline training use. Implementations MUST avoid external service dependencies unless a clear migration path is documented. Rationale: this repository is explicitly for training; code must be safe to run locally and simple to inspect.

### Security (NON-NEGOTIABLE)
Security controls are required even in training code. All code touching authentication, authorization, or data access MUST implement defense-in-depth: service-level authorization checks, least-privilege roles, secure cookie settings, and Content Security Policy headers where applicable. Rationale: training code should model secure patterns to teach correct practices.

### Test-First (STRONG RECOMMENDATION)
New features MUST include tests. Unit tests are REQUIRED for service/business logic; integration tests are REQUIRED for cross-component changes (e.g., DB migrations, auth flows). Tests SHOULD be added before implementation where feasible (TDD encouraged). Rationale: tests make training examples reproducible and verifiable.

### Observability & Simplicity
Implementations MUST favor simple, debuggable designs. Structured logging at key service boundaries is REQUIRED; avoid noisy telemetry in training artifacts. Keep APIs and modules small and well-documented to help learners reason about behavior.
### Feature Planning & Completion
Feature plans MUST clearly distinguish completed work from outstanding work. A feature is not considered complete until all acceptance criteria are met, security gates are satisfied, and any partial implementation is documented in the plan, task list, and constitution check.
### Infrastructure Separation
Service layer implementation MUST not depend directly on infrastructure or persistence implementations. Infrastructure dependencies must be injected through abstraction interfaces, with concrete persistence logic confined to the Data/Infrastructure layer.

### Versioning & Breaking Changes
All public APIs, data schemas, and storage formats MUST follow semantic versioning. Breaking changes require a documented migration plan, a deprecation cycle, and a major version bump. Rationale: clear versioning prevents surprise breakage for learners and instructors.

## Constraints & Compliance
Technology constraints for this project:
- Framework: .NET 10 / ASP.NET Core (Blazor Server). Maintain compatibility with the project runtime.
- Offline-first: No external service dependencies in primary scenarios; any optional integrations MUST be behind clear feature flags and documented migration steps.
- Data handling: Seed data and local DB (LocalDB) are acceptable for training. Do NOT ship production credentials or third-party secrets.

Compliance notes:
- This repository is FOR TRAINING PURPOSES ONLY. Do not assume production readiness.
- Accessibility and secure defaults SHOULD be followed where practical and taught explicitly in documentation.

## Development Workflow
## Unit Test Structure & Conventions

### Test Project: ContosoDashboard.Tests
- All unit tests for service/business logic are located in the `ContosoDashboard.Tests` project.
- Test framework: xUnit (see ContosoDashboard.Tests.csproj for dependencies).
- Mocking: Moq is used for mocking dependencies (e.g., DbContext, services).
- Test files are organized by feature/service, e.g., `DocumentServiceTests/UploadAsyncTests.cs`.
- Each test class targets a specific method or scenario (e.g., `UploadAsyncTests`).
- Example test class:

	namespace ContosoDashboard.Tests.DocumentServiceTests
	{
			public class UploadAsyncTests
			{
					[Fact]
					public async Task UploadAsync_ThrowsIfExtensionNotAllowed() { /* ... */ }
					[Fact]
					public async Task UploadAsync_ThrowsIfFileTooLarge() { /* ... */ }
			}
	}

- Test project references the main project for access to internal types.
- All new service/business logic must include or update unit tests in this structure.
- Branch naming: `feature/###-short-name` or `fix/###-short-name`.
- Pull requests MUST include:
	- A link to the feature spec/plan (if applicable).
	- A constitution compliance checklist (Constitution Check from `.specify/templates/plan-template.md`).
	- Passing tests for changed areas and CI green.
	- At least one approving reviewer from the maintainer team for non-trivial changes.
- CI gates: unit tests, linting/formatting, and the Constitution Check must pass before merge.
- Releases: tag semantic versions and include migration notes for any breaking changes.

## Governance
Amendment procedure:
- Propose amendments via a pull request that updates `.specify/memory/constitution.md` and includes: rationale, impact analysis, and migration steps for affected areas.
- Minor textual clarifications → `PATCH` (x.y.z). Add a short justification in the PR title.
- New principles or material changes → `MINOR` bump (x.y+1.0). Provide examples and required updates to templates or plans.
- Removing or redefining a principle in a way that breaks established processes → `MAJOR` bump (x+1.0.0). Require two maintainers' approval and an implementation/migration plan.

Compliance enforcement:
- Every PR that modifies behavior or public interfaces MUST reference the Constitution Check in its plan and show how the change complies.
- The team lead or an assigned reviewer is responsible for verifying constitutional compliance during review.

**Version**: 1.0.0 | **Ratified**: 2026-04-02 | **Last Amended**: 2026-04-02
