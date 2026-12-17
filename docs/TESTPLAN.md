# Testplan

## 1. Vad som ska verifieras
Att API:t följer reglerna i [REGLER.md](REGLER.md) för användare, auktioner, bilar, bud, förlängning och status, och att det fungerar driftsatt på Render.

## 2. Prioriterade risker
| Risk | Varför den är viktig | Hur den testas |
| --- | --- | --- |
| Ett ogiltigt bud godkänns | Fel vinnare och fel slutpris | Enhetstester av BidRules, manuella tester |
| Bud efter sluttiden eller fel förlängning | Orättvis auktion | Enhetstester med fast tid |
| Samma bil i två aktiva auktioner | Samma bil säljs två gånger | NSubstitute tester av AuctionCreationService |
| Ogiltig bil eller auktion sparas | Felaktig data i databasen | Enhetstester av CarRules och AuctionRules |
| Obehörig åtkomst | Någon budar eller skapar auktion utan att vara inloggad | API tester och manuella tester av 401 och 403 |
| Sårbara beroenden | Säkerhetshål i produktion | Dependency gate i pipelinen |
| Fel i databasskriptet eller anslutningen | API:t startar men kraschar mot databasen | Integrationstester, health endpoint efter driftsättning |

## 3. Testnivåer och metoder

### Enhetstester (xUnit)
Testar regler som går att köra utan databas, till exempel AuctionRules, CarRules och BidRules. De är snabba och körs vid varje push. Testerna använder en fast tid, 2030-01-01 12:00 UTC, så att resultatet inte beror på när de körs.

### Mockning (NSubstitute)
Testar logik som beror på databasen genom att ersätta repositories med fejkade versioner. AuctionCreationServiceTests visar att en ny bil skapas, att en befintlig bil återanvänds och att svaret blir 409 när bilen redan är i en aktiv auktion, utan att någon databas behövs. RepositoryConfigurationTests fejkar konfigurationen och visar att alla repositories kräver en connection string.

### Integrationstester
Integrationstesterna testar `BidRepository` mot en riktig MySQL databas. Budreglerna ligger delvis i SQL frågor och transaktioner, och det går inte att visa med fejkade beroenden att de fungerar mot databasen.

- Vilken testdatabas som används anges med miljövariabeln `TEST_DB_CONNECTION`. Som skydd vägrar testerna köra om databasens namn inte slutar på `_test`. På så sätt kan de aldrig radera data i en riktig databas av misstag.
- Innan varje test skapas tabellerna från `Database/script.sql`, och all data ersätts med känd testdata. Den består av tre användare, en bil och en pågående auktion med startpris 1000 kr och minsta höjning 100 kr. Varje test börjar därför från samma läge och påverkar inte nästa.
- Testerna kontrollerar både svaret och vad som faktiskt sparats i databasen.

| Test | Vad det visar |
| --- | --- |
| Säljaren budar på egen auktion | Svaret blir 403 |
| Bud under startpriset | Svaret blir 400 och inget bud sparas |
| Bud på auktion som inte finns | Svaret blir 404 |
| Andra budet under minsta höjning | Svaret blir 400 och nuvarande bud är oförändrat |
| Ledande budgivare budar igen | Svaret blir 400 |
| Bud under sista minuten | Sluttiden förlängs med exakt 60 sekunder |
| Giltigt första bud | Svaret blir 201 och nuvarande bud uppdateras i databasen |

I pipelinen startas en tillfällig MySQL 8.4 databas som bara finns under körningen. Lokalt behövs en egen testdatabas och `TEST_DB_CONNECTION`. Utan den misslyckas integrationstesterna, medan övriga tester går som vanligt.

Skriptet `Database/testdata.sql` används för manuell testning lokalt. De automatiska testerna har sin egen testdata, så att de inte beror på vad som finns i skriptet.

### Automatiska API tester
API testerna finns i `ApiIntegrationTests.cs`. De startar hela API:t i minnet med WebApplicationFactory, kopplat till samma testdatabas som integrationstesterna, och skickar riktiga HTTP anrop. De kontrollerar statuskoder, svar och vad som sparas i databasen, och täcker registrering, inloggning, utloggning, skapa och visa auktion, bud samt att åtkomst nekas med 401 och 403 när den ska.

Vi valde WebApplicationFactory i stället för Postman med Newman eftersom testerna då ligger i samma testprojekt, körs med samma `dotnet test` och använder testdatabasen som redan fanns i pipelinen. Postman används i stället för den manuella testningen.

API testerna och integrationstesterna ligger i samma testsamling, `Database`. xUnit kör dem därför efter varandra, så att de inte raderar varandras testdata.

### Manuell och utforskande testning
Görs med Postman och `Http/skapa-auktion.http`. Den hittar sådant som automatiska tester inte täcker, till exempel hur felmeddelanden ser ut och vad som händer med oväntade anrop. Se [TESTMANUS.md](TESTMANUS.md).

API testerna finns i `ApiIntegrationTests.cs`. De startar hela API:t i minnet med WebApplicationFactory, kopplat till samma testdatabas som integrationstesterna, och skickar riktiga HTTP anrop. De kontrollerar statuskoder, svar och vad som sparas i databasen, och täcker registrering, inloggning, utloggning, skapa och visa auktion, bud samt att åtkomst nekas med 401 och 403 när den ska. Vi valde WebApplicationFactory i stället för Postman med Newman eftersom testerna då ligger i samma testprojekt, körs med samma `dotnet test` och använder testdatabasen som redan fanns i pipelinen. Postman används i stället för den manuella testningen.

### Testtekniker
- Ekvivalensklasser, till exempel giltiga och ogiltiga bränslen och registreringsnummer.
- Gränsvärden, till exempel sluttid på 3599, 3600, 604800 och 604801 sekunder, årsmodell 1885, 1886 och nästa år, och belopp 10 000 000 och 10 000 001.

### TDD
Nya regler byggdes testdrivet. Först skrevs ett test som blev rött, sedan minsta möjliga kod som gjorde det grönt. Båda stegen committades för sig, så ordningen syns i historiken, till exempel i branchen bilar.

### Feländringar
För att visa att testerna verkligen fångar fel gjordes avsiktliga fel i koden.
- I sluttidsregeln byttes `>` mot `>=`. Testet för exakt 7 dagar blev rött.
- I mönstret för registreringsnummer byttes `{2}` mot `{1,2}`. Testet för ABC12 blev rött.
- Kontrollen av connection stringen i BidRepository togs bort. NSubstitute testet för saknad connection string blev rött.

## 4. Testdata och testmiljö
| Miljö | Vad |
| --- | --- |
| Lokalt | .NET 10 och MySQL enligt README, med påhittade användare och bilar |
| Testdata | `Database/testdata.sql` med påhittade användare, bilar och auktioner |
| Pipeline | GitHub Actions på Ubuntu med .NET 10 |
| Integrationstester | Lokalt en egen databas som slutar på `_test`. I pipelinen en tillfällig MySQL 8.4 databas |
| Driftsatt | Render med Docker, och den gemensamma MySQL databasen i molnet (konto user07) |

Olika testnivåer körs i olika miljöer. Enhetstester körs lokalt och i pipelinen. Utforskande testning görs lokalt, där skräpdata inte spelar någon roll. Mot den driftsatta miljön görs bara några få kontroller som visar att leveransen fungerar.

## 5. Resultat
- Alla automatiska tester körs i pipelinen vid varje push och pull request mot `dev` och `main`.
- Körningen på `dev` den 16 december 2026 hade 129 tester. Alla 129 gick igenom och inget misslyckades eller hoppades över. [Länk till körningen](https://github.com/Worm-07/simple-auctions-main/actions/runs/49830579555)
- Kodtäckningen enligt pipelinens rapport var 92,4 procent av raderna (468 av 506) och 85,5 procent av grenarna (183 av 214).
- Hög täckning visar att koden körs av testerna, inte att varje resultat kontrolleras. Därför kompletteras den med feländringar, se avsnitt 3.
- Testresultat och täckningsrapport finns som artefakten `testresultat` på varje körning.
- Resultaten från de manuella testerna finns i [TESTMANUS.md](TESTMANUS.md).

## 6. Avvikelser
| Avvikelse | Hur den hittades | Åtgärd |
| --- | --- | --- |
| I ursprungskoden godkändes bud lägre än det högsta budet | Kodgranskning | Regel om minsta höjning |
| I ursprungskoden godkändes bud efter sluttiden | Kodgranskning | Kontroll av öppettider |
| I ursprungskoden kunde säljaren buda på sin egen auktion | Kodgranskning | Regel som ger 403 |
| En tom connection string stoppades inte när API:t startade | NSubstitute test | Dokumenterad, felet syns först vid första databasanropet |
| En starttid satt till "nu" från klienten nekades på grund av fördröjning | Analys av regeln | Regeln ändrades till 1 minuts marginal |
| BidRulesTests kompilerade inte efter att budbelopp ändrats till heltal | Testkörning efter sammanslagning | Testerna uppdaterades |
| Rester av en mergekonflikt i script.sql gick igenom pipelinen | Kodgranskning | Rättat. Visar att det behövs tester mot riktig databas |

## 7. Exempel där flera underlag uppdaterades
Regeldokumentets första version sa att en auktion har titel, beskrivning och kategori, medan databasen använde car_id. Motsägelsen upptäcktes när Skapa auktion byggdes. Gruppen ändrade reglerna så att bilen skapas i samma anrop och titeln räknas fram från märke, modell och årsmodell. Därefter uppdaterades regeldokumentet, CreateAuctionDto, AuctionRules och dess tester, databasskriptet och de manuella testanropen.

## 8. Kvarvarande begränsningar och risker
- Två auktioner för samma bil som skapas exakt samtidigt kan båda gå igenom, eftersom kontrollen och sparandet inte sker i samma transaktion.
- Märke och modell har ingen längdkontroll i koden, men databasen tillåter bara 100 och 250 tecken.
- Inloggningen saknar begränsning av antal försök.
- Kolumnen för spärrade användare finns, men spärrning kontrolleras inte i koden.
- Sessioner sparas i serverns minne och försvinner när tjänsten startar om.
- Bara `BidRepository` har egna integrationstester. `AuctionRepository`, `CarRepository` och `UserRepository` testas mot databasen indirekt genom API testerna, men inte var för sig.
- Gratisnivån hos Render pausar tjänsten efter 15 minuter utan trafik, så första anropet efter en paus tar ungefär en minut.
