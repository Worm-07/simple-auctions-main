# Auktionsregler, bilauktion med förlängning (anti sniping)

Reglerna bygger på gruppens första version och har uppdaterats under arbetet.

## Auktionsmodell
- Stigande auktion med öppen budgivning. Det högsta giltiga budet när auktionen avslutas vinner.
- Tjänsten auktionerar bara ut bilar, och varje auktion gäller exakt en bil.
- Alla tider sparas och jämförs i UTC enligt serverns klocka. Klientens tid används aldrig.

## Skapa auktion
- Alla inloggade användare får skapa auktioner. En utloggad användare får 401.
- En auktion har en bil, beskrivning, StartPrice, MinimumBidIncrement, StartTime och EndTime.
- StartTime får ligga högst 1 minut bakåt i tiden, så att ett anrop med starttiden "nu" inte nekas på grund av fördröjning. Utelämnas den används tiden då auktionen skapas.
- EndTime måste ligga minst 1 timme och högst 7 dagar efter StartTime. Båda gränserna gäller inklusive, så exakt 1 timme och exakt 7 dagar godkänns. Utelämnas EndTime blir den StartTime + 7 dagar.
- Belopp (StartPrice, MinimumBidIncrement och bud) anges i hela kronor och måste vara mellan 1 och 10 000 000 kr. Ett belopp med decimaler, till exempel 55.5, nekas med 400. MinimumBidIncrement är 10 kr om inget annat anges.

## Bilar
- En bil har märke, modell, årsmodell, miltal, bränsle, växellåda, hästkrafter, färg (valfri) och registreringsnummer.
- Bilen skapas i samma anrop som auktionen. Säljaren skickar bilens uppgifter tillsammans med auktionens.
- Registreringsnumret sparas med versaler och utan mellanslag, så att "abc 123" och "ABC123" räknas som samma bil. Formatet är tre bokstäver, två siffror och sist en siffra eller bokstav, till exempel ABC123 eller ABC12A.
- Samma bil får bara finnas i en kommande eller pågående auktion åt gången, annars blir svaret 409. Finns registreringsnumret redan men utan aktiv auktion återanvänds den befintliga bilen.
- Årsmodell måste vara mellan 1886 och nästa kalenderår. Miltal (i mil) måste vara 0 eller mer, och hästkrafter större än 0.
- Bränsle är Bensin, Diesel, El, Hybrid, Laddhybrid eller Gas. Växellåda är Manuell eller Automat. Andra värden ger 400.
- Auktionens titel visas som märke, modell och årsmodell, till exempel "Volvo V70 2012", och sparas inte separat.

## Bud
- Endast inloggade användare får lägga bud.
- Säljaren får inte buda på sin egen auktion och får 403.
- Bud tas bara emot när auktionen har status Under auktion, det vill säga när StartTime ≤ nu < EndTime. Ett bud som tas emot exakt på EndTime eller senare nekas.
- Det första budet måste vara minst StartPrice (bud ≥ StartPrice).
- Varje senare bud måste vara minst högsta bud + MinimumBidIncrement.
- Den som redan har högsta budet får inte lägga ett nytt bud.
- Ett lagt bud kan inte dras tillbaka.
- Budläggning ska vara atomisk, så att två samtidiga bud inte båda godkänns. Om två bud med samma belopp kommer samtidigt gäller det som sparas först, och det andra nekas eftersom det inte längre uppfyller kravet på minsta höjning.
- Om auctions.current_bid används ska den uppdateras i samma transaktion som budet sparas, så att den alltid är lika med det högsta budet i bids. (förslag)
- Ett ogiltigt bud ger 400 med ett felmeddelande och sparas inte.

## Förlängning (anti sniping)
- Om ett giltigt bud tas emot när det är 60 sekunder eller mindre kvar (EndTime − 60 s ≤ budtid < EndTime) förlängs auktionen så att ny EndTime blir gammal EndTime + 60 sekunder.
- Auktionen kan förlängas obegränsat många gånger.
- Endast giltiga bud förlänger auktionen. Ett nekat bud påverkar inte EndTime.
- Exempel med EndTime 12:00:00. Bud 11:58:59 ger ingen förlängning, bud 11:59:00 ger ny EndTime 12:01:00, bud 11:59:59 ger också 12:01:00, och bud 12:00:00 nekas.

## Status
- Kommande när nu < StartTime. Auktionen syns men tar inte emot bud. (förslag)
- Under auktion när StartTime ≤ nu < EndTime.
- Såld när nu ≥ EndTime och auktionen har minst ett bud. Vinnaren är den med högsta budet, och slutpriset är det budet.
- Avslutad när nu ≥ EndTime och auktionen fick aldrig några bud. Ingen vinnare.
- Status räknas ut från tiden vid varje anrop. Den sparas inte i databasen. (förslag)

## Användare och behörighet
- Registrering kräver förnamn, efternamn, e post och ett lösenord på minst 8 tecken. E post måste vara unik. Man loggar in med e post och lösenord, och lösenord sparas hashade. (förslag)
- Utloggade användare får lista och visa auktioner, men inte buda eller skapa auktioner. (förslag)
- Det finns två roller, Användare och Admin. Adminkonton skapas via testdata, inte via registrering. (förslag)
- Budhistoriken visar belopp, tidpunkt och budgivarens förnamn och första bokstav i efternamnet, till exempel "Anna S.". E post och fullständigt efternamn visas aldrig för andra. Vinnaren visas på samma sätt när status är Såld. (förslag)

## Spärrning
- Spärren gäller direkt. Varje anrop som skapar en auktion eller lägger ett bud kontrollerar i databasen att användaren inte är spärrad, inte bara inloggningen. En spärrad användare som redan är inloggad får 403. (förslag)
- En spärrad användare som loggar in med rätt uppgifter får 403. Fel e post eller lösenord ger 401 som vanligt. (förslag)
- En spärrad användares pågående auktioner fortsätter till sluttiden, och bud som redan är lagda står kvar och kan vinna. (förslag)
- Endast admin får spärra en användare och häva spärren. En vanlig användare som försöker får 403.
- En admin kan inte spärra sig själv (400) eller en annan admin (403). (förslag)
- Att spärra en användare som inte finns ger 404. Att spärra en redan spärrad användare ändrar inget och ger inget fel. (förslag)

## Lista auktioner
- Listan över aktiva auktioner visar som standard status Kommande och Under auktion. Sålda och avslutade auktioner visas när man filtrerar på status. (förslag)
- Listan kan sorteras på sluttid, starttid, nuvarande pris och antal bud. (förslag)
- Auktioner kan filtreras på status, märke, bränsle, växellåda och årsmodell. (förslag)
- En auktion som inte finns ger 404.

## Felkoder och ordning
När flera regler bryts samtidigt kontrolleras de i den här ordningen, och den första regeln som bryts avgör svaret. (förslag)

1. Inte inloggad ger 401.
2. Spärrad användare ger 403.
3. Auktionen finns inte ger 404.
4. Säljaren budar på sin egen auktion ger 403.
5. Auktionen pågår inte ger 400.
6. Budgivaren har redan högsta budet ger 400.
7. Ogiltigt belopp (format, gränser, StartPrice eller minsta höjning) ger 400.

Exempel. Om säljaren budar för lågt på sin egen avslutade auktion blir svaret 403.

## Gränsfall som ska testas
- Inga bud ger status Avslutad och ingen vinnare.
- Ett enda bud exakt på StartPrice godkänns och ger status Såld med slutpris StartPrice.
- Bud på StartPrice − 1 nekas.
- Bud på högsta bud + MinimumBidIncrement godkänns, medan 1 kr mindre nekas.
- Bud 61, 60 och 59 sekunder före EndTime samt exakt på EndTime.
- Två samtidiga bud med samma belopp.
- Bud på egen auktion, på kommande auktion och från en spärrad användare.
- Ledande budgivare som försöker höja sitt eget bud.
- En spärrad användare som redan är inloggad försöker buda (403).
- En vanlig användare försöker spärra någon (403).
- StartPrice 1 kr och MinimumBidIncrement 10 kr. Ett första bud på exakt 10 kr godkänns, eftersom första budet bara jämförs med StartPrice.
- Bud på en auktion som inte finns (404).
- Belopp 55 godkänns och 55.5 nekas.
- EndTime exakt 1 timme och exakt 7 dagar efter StartTime godkänns.
- Två kommande eller pågående auktioner för samma registreringsnummer (409).
- Årsmodell, miltal och hästkrafter på gränserna.

## Beslut som togs under arbetet
- Den första versionen sa att en auktion har titel, beskrivning och kategori, medan databasen använde car_id. Gruppen ändrade reglerna så att bilen skapas i samma anrop och titeln räknas fram från bilen.
- Regeln att StartTime inte fick ligga bakåt i tiden ändrades till 1 minuts marginal, eftersom ett anrop med "nu" annars kunde nekas på grund av fördröjning.
- Bränsle och växellåda godkänns oavsett stora eller små bokstäver och sparas med standardstavning, till exempel bensin blir Bensin.
- En bil som återanvänds behåller sina gamla uppgifter, till exempel miltalet.
- Beskrivningen är valfri och högst 2000 tecken, vilket också är kolumnens storlek i databasen.
- Statusen Avbruten togs bort när admin fick spärra användare i stället för att avbryta auktioner.
