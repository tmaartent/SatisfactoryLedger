# 2026-12-18: What a truck station's trucks burn (docs)

Resolved the wayfinder ticket [What a truck station's trucks burn](https://github.com/tmaartent/SatisfactoryLedger/issues/386) on the truck map (#379) with the owner, and wrote the answer down:

- **BR-A28** in `docs/domain/business-rules.md`: a truck station burns, per minute, the sum over its counted vehicles of the saved fuel per dock ÷ time between docks. The records say where a vehicle refuels; stale records are ignored; a station where no vehicle refuels burns nothing; findings mirror the drone ports'. BR-A8 and BR-A16 now point at it.
- **ADR-0038** (`docs/adr/0038-truck-fuel-from-the-stations-records.md`): why the station's records and not a rate worked out from the paths. ADR-0022 notes it.
- **GLOSSARY.md**: *burn rate* covers truck stations, a new term *no vehicle refuels here*, and *spare* reworded.

Docs only: no code, no checks. The test world (#383, F1) confirms the unit before a spec builds on it.
