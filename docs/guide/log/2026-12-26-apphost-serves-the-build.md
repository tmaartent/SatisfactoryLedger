# The AppHost serves the built web app

A tooling step for #494, after #327: the owner doesn't need live reload for reviews, so the Angular dev server goes from the AppHost.

## What was measured

| With the AppHost up | Dev server | The build |
|---|---|---|
| Free memory | 0.7 GB | 2.1 GB |
| The web app's own process | about 2 GB | 44 MB |

Both on the owner's laptop, with 5.4 GB and 4.9 GB free before the start. The start, its web build included, took 44 s.

## What was built

- **`web/serve.mjs`**, the page tests' server moved up from `web/e2e/`. With `--proxy` it passes `/api` on to the API and the Assistant, to the addresses `proxy.conf.js` gives the dev server too. It refuses a host name it doesn't know, as the dev server did: only `localhost`, an address and the tailnet's `.ts.net` (ADR-0033). A call only ever goes to those two addresses, and a path it can't read is a 400. `web/serve.test.mjs` runs with `npm run lint`, beside the lint rules' tests.
- **`npm run app`** builds into `web/dist/app` and serves it; the AppHost runs it on port 4200. `npm start` is still the dev server.
- **`apphost.ps1 build`** builds the app anew while the AppHost runs; a refresh shows it.
- **The journeys** run on the build as well, through the same proxy, so they cover it. They always start a server of their own: one that runs already would serve an older build.
- **`checkout-processes.ps1`** tells the AppHost's web app from a page test server by the folder it serves: `dist\app`, or `dist\e2e` and `dist\stack` (the journeys).

## .NET points worth noticing

- **`AddJavaScriptApp` runs an npm script,** whichever one: Aspire only passes the environment (`services__api__https__0`, from `WithReference`) and watches the process. It's a Docker Compose service with a `command`, without the container.
- **`builder.AppHostDirectory`** is the AppHost project's folder. A relative path given to `AddJavaScriptApp` is resolved from it; one passed as a script's argument isn't, so the code makes that absolute.

## Design

`serve.mjs` owns serving a build: the router's fallback, the proxy, the known hosts. Its interface is a folder, a port and two options. Deletion test: without it the page tests, the journeys and the AppHost each need a server of their own.

## Shortcuts

None.

## Technical choices to overrule

- **A small server of our own,** not nginx or YARP in a container or the API serving the files: it was there for the page tests, needs no package and reuses `proxy.conf.js`.
- **After a change in `web/`, someone runs the build:** nothing watches the files, because a watching build stays in memory as the dev server did.
- **Static files aren't compressed,** as with the dev server. The API's answers are, by the API.
