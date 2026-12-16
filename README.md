# Bilauktion

Ett REST API för bilauktioner byggt i C# och .NET 10 med en MySQL databas. Projektet är gjort i kursen Test, integration, leverans (MAI26MA) och utgår från lärarens [simple-auctions](https://github.com/WeeHorse/simple-auctions).

En säljare lägger upp en bil med startpris och sluttid. Inloggade användare lägger bud, och den som har högsta budet när tiden går ut vinner. Kommer ett bud in under den sista minuten förlängs auktionen med en minut, så att ingen kan vinna genom att buda i sista sekunden.

Fokus i projektet ligger på testning, kvalitetssäkring och automatisk leverans, inte på antal funktioner.

## Innehåll

- [Driftsatt API](#driftsatt-api)
- [Det här behöver du](#det-här-behöver-du)
- [Starta API:t lokalt](#starta-apit-lokalt)
- [Köra testerna](#köra-testerna)
- [Testdatabas och testdata](#testdatabas-och-testdata)
- [CI/CD](#cicd)
- [Endpoints](#endpoints)
- [Projektstruktur](#projektstruktur)
- [Kända begränsningar och risker](#kända-begränsningar-och-risker)
- [Gruppen](#gruppen)

Mer dokumentation finns i mappen `docs`.

| Fil | Innehåll |
| --- | --- |
| [docs/REGLER.md](docs/REGLER.md) | Auktionsregler, gränsfall och beslut |
| [docs/TESTPLAN.md](docs/TESTPLAN.md) | Teststrategi, risker, resultat och avvikelser |
| [docs/TESTMANUS.md](docs/TESTMANUS.md) | Manuella testmanus med förväntade och faktiska resultat |
| [docs/PIPELINE.md](docs/PIPELINE.md) | Pipelinen, dependency gate, driftsättning och säkerhet |
| [docs/ARBETSFORDELNING.md](docs/ARBETSFORDELNING.md) | Vem som gjort vad och hur AI använts |

## Driftsatt API

API:t körs på Render på <https://simple-auctions-main.onrender.com>.

Kontrollera att API:t och databasen fungerar på [/health](https://simple-auctions-main.onrender.com/health), som ska svara

```json
{ "status": "ok" }
```

Gratisnivån hos Render pausar tjänsten efter 15 minuter utan trafik, så första anropet efter en paus kan ta ungefär en minut.

Startsidan svarar med
API:t körs i Azure på [ADRESSEN].

Kontrollera att det svarar genom att öppna adressen i webbläsaren. Svaret ska vara

```json
{ "message": "Simple Auctions API" }
```

## Det här behöver du

- .NET 10 SDK
- MySQL 8.0.16 eller senare
- Ett API testverktyg, till exempel Postman eller tillägget REST Client i VS Code

## Starta API:t lokalt

1. Klona repot och gå till mappen.

```bash
git clone https://github.com/Worm-07/simple-auctions-main.git
cd simple-auctions-main
```

2. Kör `Database/script.sql` i din SQL klient. Skriptet skapar databasen `simple_auctions` och alla tabeller utan att radera befintlig data.

3. Skapa ett eget databaskonto för API:t. Kör med ett administratörskonto och välj ett eget lösenord.

```sql
CREATE USER 'auctionuser'@'localhost' IDENTIFIED BY 'byt-till-eget-losenord';
GRANT SELECT, INSERT, UPDATE, DELETE ON simple_auctions.* TO 'auctionuser'@'localhost';
```

4. Spara anslutningen som en user secret, så att lösenordet aldrig hamnar i koden.

```bash
dotnet user-secrets set "ConnectionStrings:AuctionDatabase" "Server=localhost;Port=3306;Database=simple_auctions;User ID=auctionuser;Password=byt-till-eget-losenord;"
```

5. Starta API:t.

```bash
dotnet run
```

API:t svarar nu på `http://localhost:5000`. Färdiga anrop att prova finns i `Http/skapa-auktion.http`.

## Köra testerna

```bash
dotnet test SimpleAuctions.test/SimpleAuctions.test.csproj
```

Testerna är uppdelade så här.


## Köra testerna

```bash
dotnet test SimpleAuctions.test/SimpleAuctions.test.csproj
```

Testerna är uppdelade så här.

| Testfil | Vad den testar |
| --- | --- |
| `AuctionsRulesTests.cs` | Regler för att skapa auktion, belopp, starttid, sluttid och beskrivning |
| `CarRulesTests.cs` | Regler för bilar, registreringsnummer, årsmodell, bränsle och växellåda |
| `BidRulesTests.cs` | Budregler, minsta höjning, säljare och ledande budgivare, öppettider och förlängning |
| `AuctionCreationServiceTests.cs` | Skapa auktion med fejkade repositories (NSubstitute), ny bil, återanvänd bil och 409 |
| `RepositoryConfigurationTests.cs` | Att repositories kräver en connection string (NSubstitute) |
| `BidRepositoryIntegrationTests.cs` | Budläggning mot en riktig testdatabas, statuskoder, att data sparas och förlängning |

Alla tester utom integrationstesterna körs utan databas.

## Testdatabas och testdata

Integrationstesterna körs mot en egen testdatabas, aldrig mot den riktiga. Som skydd vägrar de köra om databasens namn inte slutar på `_test`.

1. Skapa en tom testdatabas i din SQL klient.

```sql
CREATE DATABASE simple_auctions_test CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
```

2. Sätt miljövariabeln `TEST_DB_CONNECTION` innan du kör testerna. I PowerShell

```powershell
$env:TEST_DB_CONNECTION = "Server=localhost;Port=3306;Database=simple_auctions_test;User ID=root;Password=ditt-losenord;"
```

3. Kör testerna som vanligt.

Testerna skapar själva tabellerna från `Database/script.sql` och ersätter all data med känd testdata före varje test. Därför börjar varje test från samma läge.

Utan `TEST_DB_CONNECTION` misslyckas integrationstesterna, medan övriga tester går. Vill du bara köra testerna som inte behöver databas

```bash
dotnet test SimpleAuctions.test/SimpleAuctions.test.csproj --filter "FullyQualifiedName!~Integration"
```

I pipelinen startas en tillfällig MySQL databas automatiskt, så där körs alla tester.

För manuell testning finns `Database/testdata.sql` med påhittade användare, bilar och auktioner. Skriptet raderar all befintlig data i tabellerna, så kör det bara mot en databas för utveckling. Alla testanvändare har lösenordet `Test1234!`.

Alla användare och bilar i testdata är påhittade.

## CI/CD

Pipelinen i `.github/workflows/main.yml` körs vid varje push och pull request mot `dev` och `main`.

1. Bygger API:t och kör alla tester. Testresultaten sparas som artefakten `testresultat` på varje körning.
2. Dependency gate stoppar leveransen om något paket har en känd sårbarhet med allvarlighetsgraden High eller Critical.
3. CodeQL gör statisk kodanalys. Fynd visas under fliken Security.
4. Vid push till `main`, och bara om allt ovan är grönt, driftsätts API:t på Render och pipelinen kontrollerar att det svarar på `/health`.

Hemligheter som lösenord, deploy hook och API nyckel ligger i GitHub Secrets och i Render, aldrig i koden. Mer finns i [docs/PIPELINE.md](docs/PIPELINE.md).


Enhetstesterna behöver ingen databas.

## Testdatabas och testdata

[Fylls i när integrationstesterna är klara. Beskriv hur testdatabasen skapas, vilken testdata som används och hur den återställs.]

Alla användare och bilar i testdata är påhittade.

## CI/CD

Pipelinen i `.github/workflows/main.yml` körs vid varje push och pull request mot `dev` och `main`.

1. Bygger API:t och kör alla tester. Testresultaten sparas som artefakten `testresultat` på varje körning.
2. Dependency gate stoppar leveransen om något paket har en känd sårbarhet med allvarlighetsgraden High eller Critical.
3. CodeQL gör statisk kodanalys. Fynd visas under fliken Security.
4. Vid push till `main`, och bara om allt ovan är grönt, driftsätts API:t i Azure och pipelinen kontrollerar att det svarar.

Hemligheter som lösenord och publiceringsprofil ligger i GitHub Secrets och i Azure, aldrig i koden. Mer finns i [docs/PIPELINE.md](docs/PIPELINE.md).

## Endpoints

| Metod | URL | Funktion | Inloggning |
| --- | --- | --- | --- |
| POST | /api/users | Registrera användare | Nej |
| GET | /api/users/{id} | Visa egen användare | Ja |
| POST | /api/auth/login | Logga in | Nej |
| GET | /api/auth/login | Kontrollera inloggning | Ja |
| DELETE | /api/auth/login | Logga ut | Ja |
| GET | /api/auctions | Lista auktioner | Nej |
| GET | /api/auctions/{id} | Visa auktion med bil, bud och resultat | Nej |
| POST | /api/auctions | Skapa auktion med bil | Ja |
| GET | /api/auctions/{id}/bids | Visa bud på en auktion | Nej |
| POST | /api/auctions/{id}/bids | Lägg bud | Ja |
| GET | /api/cars | Lista bilar | Nej |

Exempel på att skapa en auktion.

```json
{
  "car": {
    "brand": "Volvo",
    "model": "V70",
    "year": 2012,
    "mileage": 15000,
    "fuelType": "Diesel",
    "transmission": "Automat",
    "horsePower": 181,
    "color": "Svart",
    "regNumber": "ABC123"
  },
  "description": "Välskött bil med servicebok",
  "startPrice": 50000,
  "minimumBidIncrement": 500,
  "endTime": "2030-01-03T12:00:00Z"
}
```

Alla tider anges i UTC enligt ISO 8601, till exempel `2030-01-03T12:00:00Z`. Belopp anges i hela kronor.

## Projektstruktur

| Mapp eller fil | Ansvar |
| --- | --- |
| `Program.cs` | Konfiguration, dependency injection, session och endpoints |
| `Endpoints/` | Tar emot anrop, kontrollerar inloggning och skickar svar |
| `Services/` | Logik som kombinerar flera repositories, till exempel att skapa en auktion med bil |
| `Rules/` | Regler för auktioner, bilar och bud som kan testas utan databas |
| `Repositories/` | SQL frågor mot MySQL |
| `Models/` och `DTOs/` | Data i systemet och data in och ut ur API:t |
| `Database/script.sql` | Skapar databasen och tabellerna |
| `SimpleAuctions.test/` | Automatiska tester |
| `Http/` | Färdiga anrop för manuell testning |
| `docs/` | Dokumentation |

## Kända begränsningar och risker

- Lista, filtrera och sortera auktioner, se egna auktioner och auktioner man budat på är inte färdigt. [Uppdatera när det är gjort]
- Kolumnerna för admin och spärrad användare finns i databasen, men spärrning kontrolleras inte i koden ännu. [Uppdatera när det är gjort]
- Inloggningen saknar begränsning av antal försök, så ett lösenord kan gissas med många anrop.
- Två auktioner för samma bil som skapas exakt samtidigt kan båda gå igenom, eftersom kontrollen och sparandet inte sker i samma transaktion.
- Märke och modell har ingen längdkontroll i koden, men databasen tillåter bara 100 och 250 tecken.
- Sessioner sparas i serverns minne och försvinner när API:t startas om.

Fler risker och hur de testas finns i [docs/TESTPLAN.md](docs/TESTPLAN.md).

## Gruppen

| Namn | GitHub |
| --- | --- |
| Andreas Ackovski | BlizzyGlizzy4 |
| Emil Chau | Worm-07 |
| Tung | ?? |