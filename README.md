# ZimmerMatch Server

The API behind ZimmerMatch, a vacation rental system. Guests search and book, owners manage their properties, and an admin oversees users and bookings.

Built with C#, .NET 9, Entity Framework Core and SQL Server.

- Client: [ZimmerMatch-client](https://github.com/sarigetsel/ZimmerMatch-client)
- Screenshots and demo video: [ZimmerMatch](https://github.com/sarigetsel/ZimmerMatch)

## Structure

| Project | What it holds |
|---|---|
| `ZimmerMatch` | Controllers, JWT setup, Swagger |
| `Service` | Business logic, AutoMapper profile |
| `Repository` | Entities and data access |
| `DataContext` | `DbContext` and migrations |
| `Common` | DTOs and enums |

A request goes from controller to service to repository. Controllers only see DTOs, never the entities.

## Search

The search endpoint accepts regular filters (city, price, rooms, pool, jacuzzi, sauna) and free text in Hebrew.

Free text is handled in `ZimmerService`:

- Each word is compared to the name, city and description. A match in the name is worth more than a match in the description.
- Typos are allowed. I implemented Levenshtein distance with dynamic programming, and the number of allowed mistakes depends on the length of the word.
- Numbers get their meaning from the words around them, so "עד 800 שקל" is read as a maximum price and "לפחות 3 חדרים" as a minimum number of rooms.
- Searching for a region (north, south, center) also finds properties in its cities.

Results are sorted by score. If nothing matches the text, the filtered list is returned.

## Bookings

Before a booking is saved, every day in the range is checked. If one of them is taken, the request is rejected with the date that caused it. Otherwise the days are marked as booked.

## Users and permissions

Passwords are hashed, and login returns a JWT.

| Role | Can do |
|---|---|
| Guest | Search, book, see their own bookings |
| Owner | Also manage their own properties and see bookings for them |
| Admin | Manage users and bookings, remove properties |

Admin accounts can't be created through registration.

## AI concierge

`POST /api/Chat/ask` answers questions about a property. The server adds the property's details to the prompt and sends the conversation to Gemini, so the API key stays on the server.

## Main endpoints

| Method | Path | Access |
|---|---|---|
| POST | `/api/User/register` | Public |
| POST | `/api/User/login` | Public |
| GET | `/api/Zimmer` | Public |
| GET | `/api/Zimmer/search` | Public |
| GET | `/api/Zimmer/similar/{id}` | Public |
| POST, PUT | `/api/Zimmer` | Owner |
| POST | `/api/Booking` | Logged in |
| GET | `/api/Booking/my-bookings` | Logged in |
| GET | `/api/Booking/owner-bookings` | Owner, Admin |
| GET | `/api/Booking` | Admin |

The full list is in Swagger.

## Running locally

You need the .NET 9 SDK, SQL Server and the EF tool (`dotnet tool install --global dotnet-ef`).

1. Create `ZimmerMatch/appsettings.json`. It is not in the repository because it holds keys.

```json
{
  "Jwt": {
    "Key": "a random string of at least 32 characters",
    "Issuer": "https://localhost:7195/",
    "Audience": "https://localhost:7195/"
  },
  "ConnectionStrings": {
    "database-work": "server=.;database=ZimmerMatch;trusted_connection=true;TrustServerCertificate=True"
  },
  "GeminiSettings": {
    "ApiKey": "your Gemini key"
  }
}
```

2. Create the database:

```bash
dotnet ef database update --project DataContext --startup-project DataContext --connection "server=.;database=ZimmerMatch;trusted_connection=true;TrustServerCertificate=True"
```

3. Run the API:

```bash
dotnet run --project ZimmerMatch --launch-profile https
```

Swagger opens at `https://localhost:7195/swagger`. The client is expected on `http://localhost:5173`.
