# ADR-0007: PostgreSQL with EF Core, schema per module

- **Status:** Proposed
- **Date:** 2026-10-26

## Context
We need durable storage that runs locally (via Aspire/Docker), supports per-module isolation, and is what employers expect to see. SQLite would be simpler for a pure offline app.

## Decision
PostgreSQL, started by Aspire in a container, with **one schema and one DbContext per module**, each with its own migrations. Value objects are mapped as complex types or owned types. Aggregates are loaded and saved whole.

## Alternatives considered
- **SQLite:** zero setup, a single file. But it lacks schemas and is less representative for a showcase. It remains an option for a future "portable" build.
- **Event sourcing:** attractive for a ledger (history of the world), but a big extra learning curve. Consider it later, for one aggregate only.

## Consequences
- Docker Desktop is required for local development and integration tests (Testcontainers).
- Modules can't join across schemas, by design.

## Amendment (2026-12-07, step 153): value objects inside an entity
Written down from the comments in the Catalog's domain classes and their configurations, before the comments go (ADR-0036). "Complex types or owned types" above became three ways, by what the value is:
- **A list of value objects that only exists inside its entity is one `jsonb` column,** mapped through a private `List<T>` field: a generator's and a drone port's fuels, a footprint's volumes, a recipe's inputs and outputs. EF Core needs a mutable list, so the configuration maps the field (`ComplexCollection<List<T>, T>(field, … .ToJson(column))`) and ignores the read-only `IReadOnlyList<T>` property the domain hands out.
- **A single value object is a complex property,** its fields columns of the entity's table: a resource node's position, an import's counts.
- **A list of large values is an owned type in a table of its own:** the icons and the map art's tiles, their images as `bytea`.
- **EF Core binds only scalars to a constructor.** Each such entity has a private constructor that takes its scalar properties; EF Core sets the lists and complex values after it, and the entity's factory method sets them in an object initializer (`new Generator(…) { _fuels = [.. fuels] }`).
