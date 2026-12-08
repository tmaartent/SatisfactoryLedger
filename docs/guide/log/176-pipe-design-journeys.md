# Step 176 · The Pipe design page tests as journeys

Test-only. The `page-evidence` skill now asks for one journey test per page and one screenshot per view that looks different, and `pr-evidence.sh` refuses near-duplicate shots (PRs #213–#215). The Pipe design page tests from #210 predate that, so they are tidied up here.

- **11 tests → 5.** The tab's list, the unconnected switch, a kind folding open and the focus on its piece are one journey. Unticking a kind joins the markers journey; the two popups share one. "Reads on a phone" is now a `noSidewaysScroll` step in the first journey, on phones only.
- **11 shots → 8.** `unconnected-switch`, `kind-unticked` and `pipe-design-phone` became assertions: the first two differed from another shot by less than 7% inside their element, and the phone columns of the other shots already show the phone layout.
- **Every `evidence()` call names the element that shows the feature** (the tab, the map, the popup), so the near-duplicate check compares only there.
- The run: 20 tests in 32 s instead of 44 in 49 s, over the four devices.
