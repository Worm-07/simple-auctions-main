# CI/CD pipeline

Pipelinen finns i `.github/workflows/main.yml`. Den körs vid varje push och pull request mot `dev` och `main`, och kan också startas för hand under fliken Actions.

`dev` är den gren där gruppens arbete samlas och testas. `main` är det som levereras. Därför driftsätts API:t bara från `main`.

## Jobb

### 1. Bygg, kontrollera och testa
Jobbet startar en tillfällig MySQL 8.4 databas, `simple_auctions_test`, som bara finns under körningen och används av integrationstesterna.

1. Kontrollerar formateringen i de C# filer som en pull request ändrar. Bara ändrade filer kontrolleras, så att befintlig kod som ingen rört inte stoppar arbetet.
2. Återställer paket och bygger i Release läge.
3. Kör dependency gate, se nedan.
4. Kör alla tester, både enhetstester och integrationstester mot testdatabasen, mot det bygge som just gjordes och mäter kodtäckning.
5. Skriver en sammanfattning av kodtäckningen på körningens sida under Summary.
6. Sparar testresultat och täckningsrapport som artefakten `testresultat`. Det sker även när tester misslyckas, eftersom resultaten behövs mest då.
7. Bygger Docker imagen med samma Dockerfile som Render använder, så att fel i den upptäcks redan i pull requesten.

### 2. Statisk kodanalys (CodeQL)
CodeQL läser C# koden utan att köra den och letar efter säkerhetsproblem, till exempel SQL injektion. Fynden visas under Security, Code scanning i repot.

### 3. Driftsätt till Render
Körs bara vid push till `main` och bara om de två andra jobben är gröna.
1. Anropar Renders deploy hook med exakt den commit som pipelinen testat.
2. Frågar Renders API tills den nya versionen är live, eller avbryter om den misslyckas. Det behövs för att kontrollen i nästa steg annars skulle kunna få svar från den gamla versionen.
3. Kontrollerar att `/health` svarar 200. Endpointen öppnar en anslutning till databasen, så ett grönt svar visar att både API:t och databasen fungerar i den driftsatta miljön.

Två driftsättningar kan aldrig köras samtidigt.

## Dependency gate
Regeln är att leveransen stoppas om något NuGet paket i API:t, direkt eller transitivt, har en känd sårbarhet med allvarlighetsgraden High eller Critical. Sårbarheter med lägre allvarlighetsgrad stoppar inte, men syns i loggen och ska bedömas av gruppen.

Regeln körs innan testerna, så att ett sårbart paket stoppar pipelinen så tidigt som möjligt.

## Molntjänst
API:t körs på Render i en Docker container. Render valdes eftersom läraren rekommenderade det, eftersom gratisnivån räcker för ett kursprojekt och eftersom driftsättningen kan styras helt från pipelinen med en deploy hook. Databasen är den gemensamma MySQL databasen i molnet som gruppen har tillgång till (konto user07). Den driftsatta appen ansluter med connection stringen i Renders miljöinställningar.

Render kör .NET appar i Docker, så projektet har en Dockerfile. Den bygger appen i ett steg och kör den i en mindre image i ett andra steg. Appen körs som en vanlig användare i containern, inte som administratör, för att begränsa skadan om någon skulle hitta ett säkerhetshål.

Auto deploy är avstängt hos Render, så att bara pipelinen kan starta driftsättningar. Render använder `/health` som health check och skickar inte trafik till en ny version förrän den svarar friskt.

Gratisnivån pausar tjänsten efter 15 minuter utan trafik. Första anropet efter en paus tar därför ungefär en minut.

Driftsatt API: <https://simple-auctions-main.onrender.com>

## Miljöinställningar och hemligheter
Inga lösenord eller nycklar finns i koden.

| Namn | Var | Vad |
| --- | --- | --- |
| `ConnectionStrings__AuctionDatabase` | Render, Environment | Anslutning till databasen |
| `RENDER_DEPLOY_HOOK_URL` | GitHub, Secrets | Startar driftsättning |
| `RENDER_API_KEY` | GitHub, Secrets | Läser status på driftsättningen |
| `RENDER_SERVICE_ID` | GitHub, Variables | Vilken tjänst hos Render |
| `API_URL` | GitHub, Variables | Adressen till det driftsatta API:t |
| `TEST_DB_CONNECTION` | Workflowfilen | Anslutning till den tillfälliga testdatabasen i pipelinen |

Lösenordet till testdatabasen står direkt i workflowfilen. Det är ett medvetet val, eftersom databasen bara finns under körningen, aldrig nås utifrån och inte innehåller riktig data.

Lokalt används `dotnet user-secrets` enligt README.

## Så granskar man en pull request
1. Kontrollera att båda jobben är gröna.
2. Öppna körningen och läs kodtäckningen under Summary.
3. Ladda ner `testresultat` om något test har misslyckats.
4. Titta under Security om CodeQL har hittat något nytt.

## Säkerhetsrisk och åtgärd
Risk. Inloggningen på `POST /api/auth/login` har ingen begränsning av antal försök. En angripare kan prova tusentals lösenord mot samma konto utan att stoppas.

Åtgärd. Lägg till rate limiting med .NETs inbyggda `AddRateLimiter`, till exempel högst 5 försök per minut och IP adress, och svara 429 när gränsen nås. Det kan kompletteras med att ett konto låses en stund efter flera misslyckade försök.

## Kända begränsningar
- Sessioner sparas i serverns minne och försvinner när tjänsten startar om eller pausas. Inloggade användare måste då logga in igen.
- Gratisnivån pausar tjänsten efter 15 minuter utan trafik.
- Dependency gate kontrollerar bara API:t, inte testprojektets paket, eftersom det är API:t som levereras.
