# BR-A28 on the untested list

Fix, branch `fix/untested-br-a28`. Test-only.

## What changed

- **`tests/SatisfactoryLedger.ArchitectureTests/untested-rules.txt`** lists `BR-A28 #379`. The architecture test *Every live business rule is carried by a test or listed as untested* has failed on main since PR #390. That PR added BR-A28 (what a truck station's vehicles burn) as a decided rule with no code yet, and so failed every PR after it. #379 is the trucks' wayfinder map, whose spec will build and test the rule. The entry comes off the list when that spec's test carries it, which the list's second test enforces.

## Shortcuts

None.
