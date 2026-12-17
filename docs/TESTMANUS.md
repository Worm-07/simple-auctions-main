# Manuella testmanus

Verktyg är Postman och `Http/skapa-auktion.http` i VS Code. Fyll i kolumnen Faktiskt när testet körs, och skriv Godkänd eller Avvikelse under Status.

## Lokalt

Förutsättning för alla tester är att API:t körs lokalt mot en databas med tabellerna från `Database/script.sql`.

### Registrering och inloggning
| ID | Förutsättning | Testdata | Steg | Förväntat | Faktiskt | Status |
| --- | --- | --- | --- | --- | --- | --- |
| L1 | Ingen | Påhittad användare | POST /api/users | 201 | | |
| L2 | L1 är gjord | Samma e post | POST /api/users | 409 | | |
| L3 | L1 är gjord | Rätt lösenord | POST /api/auth/login | 200 | | |
| L4 | L1 är gjord | Fel lösenord | POST /api/auth/login | 401 | | |
| L5 | Inloggad | Ingen | DELETE /api/auth/login, sedan GET /api/auth/login | 204, sedan 401 | | |

### Skapa auktion
| ID | Förutsättning | Testdata | Steg | Förväntat | Faktiskt | Status |
| --- | --- | --- | --- | --- | --- | --- |
| L6 | Inloggad | Bil "abc 123", startpris 50000 | POST /api/auctions | 201, bilen sparas som ABC123 | | |
| L7 | L6 är gjord | Samma registreringsnummer | POST /api/auctions | 409 | | |
| L8 | Inloggad | Registreringsnummer AB1234 | POST /api/auctions | 400 | | |
| L9 | Inloggad | Bränsle Etanol | POST /api/auctions | 400 | | |
| L10 | Inloggad | Startpris 55.5 | POST /api/auctions | 400 | | |
| L11 | Inloggad | Sluttid 30 minuter efter start | POST /api/auctions | 400 | | |
| L12 | Utloggad | Giltig auktion | POST /api/auctions | 401 | | |
| L13 | L6 är gjord | Ingen | GET /api/auctions/{id} | 200, titel "Volvo V70 2012" | | |

### Bud
| ID | Förutsättning | Testdata | Steg | Förväntat | Faktiskt | Status |
| --- | --- | --- | --- | --- | --- | --- |
| L14 | Pågående auktion, annan användare inloggad | Bud lika med startpris | POST /api/auctions/{id}/bids | 201 | | |
| L15 | L14 är gjord | Bud lägre än högsta bud plus minsta höjning | POST bud | 400 | | |
| L16 | Säljaren inloggad | Bud på egen auktion | POST bud | 403 | | |
| L17 | Ledande budgivare inloggad | Nytt bud | POST bud | 400 | | |
| L18 | Auktion som inte finns | Valfritt bud | POST /api/auctions/9999/bids | 404 | | |
| [fler] | | | | | | |

## Driftsatt miljö (Render)

Här görs bara några få kontroller som visar att leveransen fungerar. Den utforskande testningen görs lokalt.

| ID | Steg | Förväntat | Faktiskt | Status |
| --- | --- | --- | --- | --- |
| R1 | Öppna adressen | `{"message":"Simple Auctions API"}` | `{"message":"Simple Auctions API"}` | Godkänd |
| R2 | Öppna adressen följt av /health | `{"status":"ok"}` | `{"status":"ok"}` | Godkänd |
| R3 | GET /api/auctions | 200 och en lista | 200, lista med X auktioner | Godkänd |
| R4 | POST /api/auctions utan att vara inloggad | 401 | 401 | Godkänd |
| R5 | Registrera en påhittad användare, logga in och skapa en auktion | 201 | 201, 200 OK, 201 Created | Godkänd |
