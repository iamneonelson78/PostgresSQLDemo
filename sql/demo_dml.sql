BEGIN;

TRUNCATE TABLE industry.sales, industry.products, industry.companies, industry.sectors
RESTART IDENTITY CASCADE;

INSERT INTO industry.sectors (sector_name)
VALUES
('Technology'),
('Healthcare'),
('Manufacturing'),
('Energy');

INSERT INTO industry.companies (company_name, sector_id, country, founded_year, profile)
VALUES
('Northwind Systems', 1, 'Canada', 2008, '{"employees":450,"public":false,"hq":"Toronto"}'::jsonb),
('Helix Biocare', 2, 'Germany', 1999, '{"employees":1200,"public":true,"hq":"Berlin"}'::jsonb),
('ForgeMotion', 3, 'United States', 1986, '{"employees":3200,"public":true,"hq":"Detroit"}'::jsonb),
('GreenGrid Power', 4, 'United Kingdom', 2012, '{"employees":760,"public":false,"hq":"Manchester"}'::jsonb);

INSERT INTO industry.products (company_id, product_name, category, unit_price, launched_on, metadata)
VALUES
(1, 'Nimbus ERP', 'Software', 1200.00, '2021-05-10', '{"deployment":"cloud","tier":"enterprise"}'::jsonb),
(1, 'Orbit API Gateway', 'Software', 450.00, '2023-03-20', '{"deployment":"hybrid","tier":"mid-market"}'::jsonb),
(2, 'Pulse Monitor X', 'Medical Device', 980.00, '2020-09-15', '{"certifications":["CE","ISO13485"],"portable":true}'::jsonb),
(3, 'AutoLine Robot Arm', 'Industrial Equipment', 15000.00, '2019-01-30', '{"payloadKg":25,"aiEnabled":true}'::jsonb),
(4, 'SolarHub Inverter', 'Energy Hardware', 5200.00, '2022-07-05', '{"efficiency":"98.2%","gridReady":true}'::jsonb);

INSERT INTO industry.sales (product_id, sale_date, region, quantity, unit_price, channel)
VALUES
(1, '2026-01-12', 'North America', 8, 1180.00, 'Direct'),
(1, '2026-02-02', 'Europe', 5, 1200.00, 'Partner'),
(2, '2026-01-28', 'Asia Pacific', 12, 430.00, 'Online'),
(3, '2026-02-09', 'Europe', 20, 950.00, 'Direct'),
(4, '2026-01-17', 'North America', 3, 14900.00, 'Partner'),
(4, '2026-02-11', 'Middle East', 2, 15200.00, 'Direct'),
(5, '2026-01-22', 'Europe', 6, 5100.00, 'Partner');

COMMIT;

SELECT s.sector_name, COUNT(*) AS company_count
FROM industry.companies c
JOIN industry.sectors s ON s.sector_id = c.sector_id
GROUP BY s.sector_name
ORDER BY company_count DESC, s.sector_name;

SELECT
    c.company_name,
    p.product_name,
    SUM(sl.quantity * sl.unit_price)::NUMERIC(14,2) AS revenue
FROM industry.sales sl
JOIN industry.products p ON p.product_id = sl.product_id
JOIN industry.companies c ON c.company_id = p.company_id
GROUP BY c.company_name, p.product_name
ORDER BY revenue DESC;

SELECT company_id, company_name, sector_name, revenue
FROM industry.vw_company_revenue
ORDER BY revenue DESC;

SELECT
    p.product_id,
    p.product_name,
    p.metadata->>'deployment' AS deployment
FROM industry.products p
WHERE p.metadata ? 'deployment'
ORDER BY p.product_id;

UPDATE industry.products
SET unit_price = unit_price * 1.03
WHERE category = 'Software';

DELETE FROM industry.sales
WHERE sale_date < DATE '2026-01-20';

SELECT sale_id, product_id, sale_date, region, quantity, unit_price, channel
FROM industry.sales
ORDER BY sale_id;
