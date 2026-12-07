# Step 157 · The layout job in Playwright's image

The owner (2026-12-08): the layout job's "Install browsers" step took 15 minutes. `npx playwright install --with-deps chromium webkit` downloads the browsers and installs, through apt, the Linux libraries WebKit needs, on every run.

**What changed:** the job runs inside Microsoft's image `mcr.microsoft.com/playwright:v1.65.1-noble`, which has Node, the browsers and their libraries already. The install step and `setup-node` go; `npm ci` and `npm run e2e` stay. `--user 1001` runs it as the image's non-root user, as Playwright's own docs set it up for GitHub Actions.

**The one thing to keep in step:** the image's tag is the `@playwright/test` version locked in `web/package-lock.json` (1.65.1). When Playwright is upgraded, the tag moves with it; if they drift, the job stops with "Executable doesn't exist" rather than testing in the wrong browser.

**Left as it was:** the journeys job, which runs only after a merge, also installs Chromium; it runs the API and the analysis service with .NET beside PostgreSQL and RabbitMQ, so moving it into the image needs .NET in there too. And the npm cache: `setup-node` kept it, the image doesn't, which costs about a minute against the fifteen.

| CI | Java world |
|---|---|
| **`container:` on a GitHub Actions job:** every step runs inside that image instead of on the bare runner, with the checkout mounted. | The same as running a Jenkins stage `agent { docker { image '…' } }`, or GitLab CI's `image:`. |
