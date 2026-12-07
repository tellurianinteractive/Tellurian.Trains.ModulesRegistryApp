-- One-off (2026-12-07): sets Country.Currency, the ISO 4217 code of the currency a meeting's local prices are in
-- (MeetingPurchaseableItem.ItemPriceLocal). Euro countries get EUR, so they show only the price in euro. A country not listed
-- keeps NULL and its meetings show only the price in euro. Safe to run again.
UPDATE dbo.Country SET Currency = N'SEK' WHERE DomainSuffix = N'se';
UPDATE dbo.Country SET Currency = N'NOK' WHERE DomainSuffix = N'no';
UPDATE dbo.Country SET Currency = N'DKK' WHERE DomainSuffix = N'dk';
UPDATE dbo.Country SET Currency = N'CHF' WHERE DomainSuffix = N'ch';
UPDATE dbo.Country SET Currency = N'GBP' WHERE DomainSuffix = N'uk';
UPDATE dbo.Country SET Currency = N'PLN' WHERE DomainSuffix = N'pl';
UPDATE dbo.Country SET Currency = N'CZK' WHERE DomainSuffix = N'cz';
UPDATE dbo.Country SET Currency = N'HUF' WHERE DomainSuffix = N'hu';
UPDATE dbo.Country SET Currency = N'EUR' WHERE DomainSuffix IN (N'de', N'nl', N'it', N'fr', N'at', N'be', N'lu', N'fi', N'es', N'pt', N'ie', N'sk', N'si', N'ee', N'lv', N'lt', N'hr', N'gr');