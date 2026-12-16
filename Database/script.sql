-- Skapar tabellerna i den databas du är ansluten till. Befintlig data raderas inte.
-- Lokalt: skapa databasen först och välj den:
--   CREATE DATABASE IF NOT EXISTS simple_auctions CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
--   USE simple_auctions;
-- Molndatabasen (user07): kör bara det här skriptet, databasen är redan vald.

CREATE TABLE IF NOT EXISTS users (
    id INT AUTO_INCREMENT PRIMARY KEY,
    first_name VARCHAR(100) NOT NULL,
    last_name VARCHAR(100) NOT NULL,
    email VARCHAR(254) NOT NULL UNIQUE,
    password_hash VARCHAR(512) NOT NULL,
    is_admin BOOLEAN NOT NULL DEFAULT FALSE,
    is_blocked BOOLEAN NOT NULL DEFAULT FALSE
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS cars (
    id INT AUTO_INCREMENT PRIMARY KEY,
    brand VARCHAR (100) NOT NULL,
    model VARCHAR(250) NOT NULL,
    year INT NOT NULL,
    mileage INT NOT NULL,
    fuel_type VARCHAR (100) NOT NULL,
    transmission VARCHAR(100) NOT NULL,
    horse_power INT NOT NULL,
    color VARCHAR (200),
    reg_number VARCHAR (15) NOT NULL UNIQUE
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS auctions (
    id INT AUTO_INCREMENT PRIMARY KEY,
    car_id INT NOT NULL,
    seller_id INT NOT NULL,
    description VARCHAR(2000) NULL,
    start_price BIGINT NOT NULL,
    minimum_bid_increment BIGINT NOT NULL DEFAULT 10,
    current_bid BIGINT,
    start_time DATETIME(6) NOT NULL COMMENT 'UTC',
    end_time DATETIME(6) NOT NULL COMMENT 'UTC',
    FOREIGN KEY (seller_id) REFERENCES users(id),
    FOREIGN KEY (car_id) REFERENCES cars(id)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS bids (
    id INT AUTO_INCREMENT PRIMARY KEY,
    auction_id INT NOT NULL,
    buyer_id INT NOT NULL,
    amount BIGINT NOT NULL,
    bid_time DATETIME(6) NOT NULL COMMENT 'UTC',
    FOREIGN KEY (buyer_id) REFERENCES users(id),
    FOREIGN KEY (auction_id) REFERENCES auctions(id),
    INDEX auction_amount (auction_id, amount)
) ENGINE=InnoDB;
