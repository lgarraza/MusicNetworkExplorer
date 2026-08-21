# Music Network Explorer — Web

Angular 18 frontend, Container/Presenter architecture with Signals.

## Stack

- Angular 18 (standalone components, no NgModules)
- Signals for state (`MusicService`), RxJS for async glue (`switchMap`, `takeUntilDestroyed`)
- Angular Material (indigo-pink theme)
- Tailwind CSS v3 (v4 isn't compatible with Angular 18's build tooling yet; `preflight` is
  disabled so its reset doesn't fight Material's own base styles)
- D3 v7 for the network graph
- Angular's built-in esbuild + Vite dev-server pipeline (Angular 17+ `ng serve` already runs on
  Vite under the hood; there's no separate hand-rolled Vite config)

## Run

```bash
npm install
npm start        # ng serve, http://localhost:4200
```

Requires ArtistService running and reachable at the URL in `src/environments/environment*.ts`
(defaults to `http://localhost:5001/api` — ArtistService's docker-compose port — not the API
Gateway, since the Gateway has no YARP routes configured yet). ArtistService also needs a CORS
policy allowing `http://localhost:4200` (already added in `Program.cs`, configurable via
`Cors:AllowedOrigins`).

## What's implemented vs. the original spec

- **Band Detail** derives its data from the band entries already present on the currently-loaded
  `ArtistDto` (`MusicService.findBandByMbId`) rather than calling a `GET /api/bands/{mbid}`
  endpoint — BandService doesn't expose that yet. Visiting `/band/:mbid` directly (fresh page
  load, no artist loaded) shows a "search an artist first" state instead of real data.
- **Graph** renders a real D3 force-directed ego-graph (the current artist + their bands) since
  there's no backend "whole network" endpoint yet. A "Network graph" button on the artist page
  navigates to it via the router (client-side, so the in-memory artist stays loaded);
  there's no other way to reach `/graph` with data.
- Dropped the `.module.ts` files from the original folder listing — everything here is a
  standalone component, so NgModules would be dead weight.
- `MusicService`'s signals are private with `.asReadonly()` public getters, not raw mutable
  signals, so only the service can call `.set()`.
- Modern Angular control flow (`@if`/`@for`) instead of `*ngIf`/`*ngFor`, and `input()` signal
  inputs without a redundant `@Input()` decorator.
- Timeline bar widths/offsets in `membership-timeline-presenter` are computed from real
  join/leave years, not the placeholder fixed values from the original spec.

## Known cosmetic gaps

- No band `founded`/`dissolved` data for most seeded bands (MusicBrainz just doesn't have it for
  many of these) — the timeline and band card show "Unknown" for those, which is correct given
  the data, not a bug.
