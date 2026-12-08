# Step 182 · A risk frames its piece

Ticket #231 of the spec *Pipe design risks: the feed line, heaps and the factory page* (#225). Branch `feat/231-risk-frames-its-piece`, on the integration branch `feat/pipe-design-feed-line-heaps`, after step 180 (#229).

## What changed

- **A risk in the 3D view's *Pipe design* tab is a button.** A click focuses it (`aria-pressed`): the camera turns to its piece with the stage's framing, at least 45 m across so a short pipe isn't seen from too close, and the piece and its ball glow brighter than the other highlights (the kind's colour halfway to white, drawn after them). The piece isn't selected and the tab stays open, so the risk's numbers stay in view.
- **A click in the 3D view no longer switches to *Info* while the *Pipe design* tab is open.** It still selects what it hits, so *Info* shows it when the owner opens that tab.
- `PipeDesignTab` gets a second two-way input, `focused` (`model()`), beside `unticked`; the area page binds it to `focusedRisk`.
- `DesignRiskHighlights` takes `focused` per highlight and answers `focusedBounds()`, the box of the focused piece and its ball, which the area page frames. The area page's framing (`frame`, 20 m minimum for the whole area) and the risk's (45 m) now share `frameBox`.
- **`e2e/pipe-design-3d.spec.ts`**, the area journey extended: the risk clicked is pressed, the *Pipe design* rail button stays pressed, the pixels of the brighter colour on the canvas pass three times the kind's colour seen from afar (the piece is framed and glows), a click on the Packager in the view leaves the tab open (red before the fix), and opening *Info* clears both colours. New screenshot `risk-framed-in-3d`, compared on the 3D view only: the camera is close in, unlike every other shot.

## Why

In a large factory a lit pipe is easy to miss; a click on its risk should bring it into view without losing the list (#225 stories 32 to 34).

## Technical choices to overrule

- **45 m minimum width for a focused risk**, the prototype's number; the whole area keeps its 20 m.
- **Brighter is the kind's colour halfway to white** (`#7cb342` → `#bed9a1`), unlit like the rest, so the test can count it exactly. A thicker tube or a pulsing glow were the alternatives.
- **The camera frames once per click**: the area page remembers the risk it framed (`framedRisk`), so unticking another kind or a redraw doesn't move the camera back. Closing the tab (or unticking the risk's kind) forgets it, so reopening the tab frames the focused risk again; a second click on the same risk doesn't.
- **A click in the view still selects** the machine or pipe it hits while the tab is open (it glows as selected); only the switch to *Info* is held back.
- **The click on the Packager and the pixel counts run on desktop only**, where the tab doesn't lie over the view; the pressed risk and the open tab are asserted on every device.
- **The e2e ran on a private port (4329)** with a throwaway Playwright config: other worktrees' dev servers on 4300 were picked up by `reuseExistingServer`.

## Design

- **Owner**: the area page owns the camera and the focus; `DesignRiskHighlights` owns how a highlight looks and where the focused one is. Its interface grows by a `focused` flag and `focusedBounds()`. Deletion test: without `focusedBounds()` the area page would rebuild the piece's geometry to measure it, a second copy of what the layer already drew.
- **`PipeDesignTab`** stays a list with two two-way inputs; it knows nothing of the camera, so the factory page's tile (#232) can open the tab without touching it.
