# Step 150 · The review's fixes

Spec #109's code review, on its integration branch `feat/judge-proposals`. Branch `fix/judge-proposals-review`. Nothing the model reads changed: the tools' descriptions and the strings `ExplanationPrompt` writes are byte for byte as they were, so the prompt fingerprint is the committed run's and no eval run is needed. The eval guardrails in `dotnet test` pass against that run.

## What changed and why

- **`ExplanationPrompt.cs`:** the literals `"noRecipe"` and `"none set"` became two private constants, `NoRecipeCause` and `NoneSet`, with the same text. The review asked for `TraceCauses`'s cause-code constant first, but it isn't reachable: `TraceCauses` is `internal` to `SatisfactoryLedger.Mcp`, which the Assistant doesn't reference (the Assistant reads the MCP server over the wire), and it has no constant for the code anyway, only a dictionary key. So the code got one named constant in the one place that reads it.
- **`RunComparison.cs`:** the record's `Changed` parameter had no `<param>`; it has one now.
- **`docs/guide/primer.md`:** the row *A tool's description, read as a client reads it* pointed to `Describes_what_a_starved_consumer_lacks_by_name_alone` for the "no `'others'` field" assertion. That assertion is in `Describes_taken_by_others_as_enough_made_for_the_machines_asked_about_without_the_others_field`, and the row points there now.
- **`GLOSSARY.md`:** *taken by others* said "the starved machines" where `trace_upstream`'s description says "the machines asked about". The glossary takes the description's wording, since the description is what the eval measured. No test pins the definition: the eval's `PlainWords` reads only the **In plain words** phrases.
- `trace_downstream`'s *supplied by others* wording is left to the owner.

## Design

- **The module that owns it:** the Assistant's `Explaining/ExplanationPrompt` keeps the cause code it keys on, as before; its interface doesn't change (both constants are private).
- **The deletion test:** the two constants are names for one literal each, read once; deleting them puts the literals back and loses only the name. They earn their place as the name of an outside contract (the API's cause code) and of a phrase the eval measured, not as depth.
- **Not shared with `TraceCauses`:** sharing would need the Assistant to reference the MCP server's project, a coupling across a process boundary for one string. The API's code is the contract both sides read.

## .NET points

| .NET / C# | Java / Spring |
|---|---|
| **`private const string`**: a compile-time constant, inlined at every use; `internal` on `TraceCauses` keeps it inside its assembly unless `InternalsVisibleTo` names another. | `private static final String`; `internal` is roughly Java's package-private, but per assembly (JAR-like) rather than per package. |
| **`<param>` on a positional record:** a record's primary-constructor parameters are documented on the record's own `<summary>`, one `<param>` each, and the generated properties take that doc. | A Java `record`'s components are documented with `@param` in the record's Javadoc, the same way. |
