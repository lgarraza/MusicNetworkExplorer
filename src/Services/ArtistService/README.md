# ArtistService

REST microservice that resolves an artist by name, crawls [MusicBrainz](https://musicbrainz.org)
for their band memberships, caches the result in PostgreSQL, and returns a drill-down-ready DTO.

## Architecture

```
Domain/            Artist, Band, Membership entities
Infrastructure/     ArtistContext (EF Core), MusicBrainzClient, ImageServiceClient
Application/        CQRS query + handler (MediatR), DTOs
Controllers/        REST endpoint
Extensions/         DI wiring
Migrations/         EF Core migrations
Tests/              Unit (mocked/in-memory) + integration (WebApplicationFactory) tests
```

### Request flow (`GetArtistHandler`)

1. Look up the artist locally by name.
2. If found and `FetchedAt` is less than 24h old (and `fresh=true` wasn't requested), return the cached DTO.
3. Otherwise crawl MusicBrainz (`IMusicBrainzClient`):
   - `GET /ws/2/artist?query={name}&fmt=json` to resolve the best-scoring match.
   - `GET /ws/2/artist/{mbid}?inc=artist-rels&fmt=json` to pull `member of band` relations.
4. Upsert the `Artist`, related `Band`s, and `Membership` rows.
5. If the artist has no `ImageUrl`, kick off a fire-and-forget call to `IImageServiceClient` (its own
   DI scope, via `IServiceScopeFactory`) so the HTTP response isn't blocked on ImageService.
6. If the crawl fails but a stale cached record exists, that stale record is returned rather than a 404.

MusicBrainz's 1 request/second limit is enforced by `MusicBrainzClient` via a semaphore-guarded
`Task.Delay` between calls (shared across the client's lifetime, not `Thread.Sleep`, so it doesn't
block a thread pool thread).

## Running locally

### 1. Start PostgreSQL

```powershell
docker run --name musicnetwork-pg -e POSTGRES_PASSWORD=postgres -e POSTGRES_DB=musicnetwork -p 5432:5432 -d postgres:16
```

### 2. Apply migrations

```powershell
cd src/Services/ArtistService
dotnet ef database update
```

### 3. Run the service

```powershell
dotnet run
```

The service listens on `http://localhost:5050` (see `Properties/launchSettings.json`).

### 4. Try it

```powershell
curl "http://localhost:5050/api/artists/Queen"
curl "http://localhost:5050/api/artists/Queen?fresh=true"
curl "http://localhost:5050/api/artists/Queen?limit=10"
```

Responses:
- `200 OK` — `ArtistDto` with the artist's bands/membership dates.
- `404 Not Found` — artist not cached locally and no match on MusicBrainz.
- `500 Internal Server Error` — unexpected failure (logged via Serilog).

## Configuration (`appsettings.json`)

| Key | Purpose |
|---|---|
| `ConnectionStrings:ArtistDb` | PostgreSQL connection string |
| `MusicBrainz:BaseUrl` | MusicBrainz API base URL |
| `MusicBrainz:UserAgent` | Required MusicBrainz User-Agent header |
| `ImageService:BaseUrl` | Base URL of the ImageService microservice |

## Tests

```powershell
cd Tests
dotnet test
```

- **Unit** (`Tests/Unit`): `GetArtistHandler` logic (cache-hit, crawl, stale-fallback, not-found,
  forced refresh) against an EF Core InMemory database with mocked `IMusicBrainzClient`/
  `IImageServiceClient`; `MusicBrainzClient` JSON parsing and partial-date parsing against a fake
  `HttpMessageHandler` (no real network calls).
- **Integration** (`Tests/Integration`): full HTTP pipeline via `WebApplicationFactory<Program>`,
  with `ArtistContext` swapped to EF Core InMemory and `IMusicBrainzClient`/`IImageServiceClient`
  swapped to mocks, so the tests don't require a live PostgreSQL instance or network access. Point
  `ConnectionStrings:ArtistDb` at a real database and remove the InMemory override in
  `TestFactory.ConfigureWebHost` to run against real PostgreSQL instead.

## Migrations

```powershell
dotnet ef migrations add <Name>
dotnet ef database update
```

`InitialCreate` creates `Artists`, `Bands`, and `Memberships` (composite PK on
`ArtistMbId`+`BandMbId`) with FKs and cascade delete.
