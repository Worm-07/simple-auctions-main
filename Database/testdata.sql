-- Testdata för utveckling. RADERAR ALL BEFINTLIG DATA i users, cars, auctions och bids.
-- Alla användare får lösenordet Test1234! (påhittad testdata).
-- Kör mot rätt databas (ingen USE-rad här).

-- 1. Lösenordshash för "Test1234!" (alla testanvändare har samma lösenord)
SET @hash = 'AQAAAAIAAYagAAAAECgS8BTx9KU6Cp4gMJiTU9cbsGvxIdtYuWUBKpXElCKEf60V+lIYm8Gs/o00F81zZA==';

-- 2. Rensa
DELETE FROM bids     WHERE id > 0;
DELETE FROM auctions WHERE id > 0;
DELETE FROM cars     WHERE id > 0;
DELETE FROM users    WHERE id > 0;

-- 3. Användare (1 = säljare, 2-3 = budgivare, 4 = admin)
INSERT INTO users (id, first_name, last_name, email, password_hash, is_admin, is_blocked) VALUES
 (1, 'Sara', 'Säljare',    'sara@test.se',  @hash, FALSE, FALSE),
 (2, 'Bo',   'Budgivare',  'bo@test.se',    @hash, FALSE, FALSE),
 (3, 'Cia',  'Budgivare',  'cia@test.se',   @hash, FALSE, FALSE),
 (4, 'Adam', 'Admin',      'adam@test.se',  @hash, TRUE,  FALSE),
 (5, 'Berit','Blockerad',  'berit@test.se', @hash, FALSE, TRUE);

-- 4. Bilar
INSERT INTO cars (id, brand, model, year, mileage, fuel_type, transmission, horse_power, color, reg_number) VALUES
 (1, 'Volvo', 'V70',     2010, 150000, 'Diesel', 'Manuell', 163, 'Svart',  'TST001'),
 (2, 'Saab',  '9-3',     2008, 210000, 'Bensin', 'Automat', 150, 'Silver', 'TST002'),
 (3, 'Tesla', 'Model 3', 2020,  60000, 'El',     'Automat', 283, 'Vit',    'TST003'),
 (4, 'Ford',  'Focus',   2015, 120000, 'Bensin', 'Manuell', 125, 'Blå',    'TST004'),
 (5, 'Audi',  'A4',      2012, 180000, 'Diesel', 'Automat', 177, 'Grå',    'TST005');

-- 5. Auktioner (tider relativt nu, UTC)
INSERT INTO auctions (id, car_id, seller_id, description, start_price, minimum_bid_increment, current_bid, start_time, end_time) VALUES
 (1, 1, 1, 'Pågående, inga bud',          1000, 100, NULL, UTC_TIMESTAMP(6) - INTERVAL 1 HOUR, UTC_TIMESTAMP(6) + INTERVAL 1 DAY),
 (2, 2, 1, 'Pågående, har bud',           5000, 100, 5200, UTC_TIMESTAMP(6) - INTERVAL 1 HOUR, UTC_TIMESTAMP(6) + INTERVAL 10 MINUTE),
 (3, 3, 1, 'Ej påbörjad',                20000, 500, NULL, UTC_TIMESTAMP(6) + INTERVAL 1 DAY,  UTC_TIMESTAMP(6) + INTERVAL 3 DAY),
 (4, 4, 1, 'Avslutad med vinnare',        1000, 100, 1300, UTC_TIMESTAMP(6) - INTERVAL 3 DAY,  UTC_TIMESTAMP(6) - INTERVAL 1 DAY),
 (5, 5, 1, 'Avslutad utan bud',           3000, 100, NULL, UTC_TIMESTAMP(6) - INTERVAL 3 DAY,  UTC_TIMESTAMP(6) - INTERVAL 1 DAY);

-- 6. Bud (högsta budet per auktion ska stämma med current_bid)
INSERT INTO bids (auction_id, buyer_id, amount, bid_time) VALUES
 (2, 2, 5000, UTC_TIMESTAMP(6) - INTERVAL 50 MINUTE),
 (2, 3, 5100, UTC_TIMESTAMP(6) - INTERVAL 40 MINUTE),
 (2, 2, 5200, UTC_TIMESTAMP(6) - INTERVAL 30 MINUTE),
 (4, 2, 1000, UTC_TIMESTAMP(6) - INTERVAL 2 DAY),
 (4, 3, 1300, UTC_TIMESTAMP(6) - INTERVAL 30 HOUR);
