# Backend

ASP.NET Core on .NET 10 with EF Core and Npgsql. Nullable is on.

## Shape of a feature

`src/<Feature>/` holds `<Feature>Controller.cs`, `<Feature>Service.cs` (interface and class in one
file), an optional static `<Feature>Mapper.cs`, and `Models/` for entities and DTOs. Copy
`src/Collections/` or `src/Users/`.

- Namespaces are flat: `namespace Collections;` for services and models, even inside `Models/`,
  and `Collections.Controllers` for controllers.
- Register every new service in `Program.cs` as `AddScoped<IXService, XService>()`.
- Inject through primary constructors: `public class XService(AppDbContext db) : IXService`.
- Use `AsNoTracking()` on read queries and `DateTime.UtcNow` for times.

## Controllers

- `[ApiController]` and `[Authorize]` on the class. Use `[AllowAnonymous]` only on purpose; today
  only login and the avatar GET, which an `<img>` loads without a token, have it. Registration is switched off on purpose, so leave it commented out.
- Routes start with `api/`, for example `[Route("api/collections")]`.
- Get the caller with `User.GetUserId()` and pass the `int` to the service. It reads the
  `NameIdentifier` claim that JwtBearer maps from `sub`, so never set `MapInboundClaims = false`.
- Return DTOs, never entities. Mutations with nothing to return give `NoContent()`.
- Controllers do not catch exceptions.

## Services and errors

- Services own validation and ownership checks. Filter by `userId` in the query, and when the row
  is missing or belongs to someone else, throw `NotFoundException`. Do not throw a 403.
- Throw the `ApiException` subclasses in `src/Exceptions/` (`BadRequest`, `Unauthorized`,
  `NotFound`, `Conflict`, `ServiceUnavailable`). The middleware turns them into
  `{ "error": "<message>" }` with the matching status, and the frontend shows the message for 503.
- Validate by hand in the service. There are no DataAnnotations.

## DTOs

Classes with `{ get; set; }`, using `required` for mandatory fields. Name them `XRequest` and
`XResponse`; Collections keeps several in one `Requests.cs` and `Responses.cs`. Map entities in a
static mapper or inline.

## Deezer

`DeezerService` is a typed `HttpClient` set up in `Program.cs`. Keep `Accept-Language: en`, because
genre names come back in that language. It retries Deezer's quota error and then throws
`ServiceUnavailableException`. `UpcBackfillService` runs once at startup and waits between calls to
stay under the rate limit. Any new bulk call to Deezer needs the same pacing.

## Database

- `AppDbContext` is in `src/Data/Database.cs`. Relations are set up with the fluent API there.
- Add a migration from `backend/` with
  `dotnet ef migrations add <Name> -o src/Data/Migrations` (`dotnet-ef` is a global tool). Keep the
  generated files in the same change.
- `Program.cs` calls `Database.Migrate()` at startup, so a migration runs against production on the
  next deploy. Write it so it keeps existing rows: backfill or default new required columns.
- Album rows are shared by all users. Anything that belongs to one user (rating, comment, favourite
  tracks) goes on the collection entry, `CollectionAlbum`.
- Activity events are upserted, one per user, album and type, not appended.

## Config

`Jwt:Secret` and `ConnectionStrings:Default` are required, and the app fails at startup without
them. Locally they come from `appsettings.Development.json`; in production they come from the
environment variables `Jwt__Secret` and `ConnectionStrings__Default`. CORS origins are hard-coded in
`Program.cs`.
