-- Read-only demo queries for live presentations
-- Safe to run repeatedly: no INSERT/UPDATE/DELETE/TRUNCATE.

SET search_path TO industry, public;

-- 1) Quick row counts by table
SELECT 'sectors' AS table_name, COUNT(*) AS row_count FROM industry.sectors
UNION ALL
SELECT 'companies', COUNT(*) FROM industry.companies
UNION ALL
SELECT 'products', COUNT(*) FROM industry.products
UNION ALL
SELECT 'sales', COUNT(*) FROM industry.sales
ORDER BY table_name;

-- 2) Company catalog with sector
SELECT
    c.company_id,
    c.company_name,
    s.sector_name,
    c.country,
    c.founded_year
FROM industry.companies c
JOIN industry.sectors s ON s.sector_id = c.sector_id
ORDER BY c.company_name;

-- 3) Revenue by company
SELECT
    company_name,
    sector_name,
    revenue
FROM industry.vw_company_revenue
ORDER BY revenue DESC, company_name;

-- 4) Revenue by region
SELECT
    sl.region,
    SUM(sl.quantity * sl.unit_price)::NUMERIC(14,2) AS revenue
FROM industry.sales sl
GROUP BY sl.region
ORDER BY revenue DESC;

-- 5) Top products by revenue
SELECT
    p.product_name,
    c.company_name,
    SUM(sl.quantity * sl.unit_price)::NUMERIC(14,2) AS revenue
FROM industry.sales sl
JOIN industry.products p ON p.product_id = sl.product_id
JOIN industry.companies c ON c.company_id = p.company_id
GROUP BY p.product_name, c.company_name
ORDER BY revenue DESC
LIMIT 5;

-- 6) JSONB example: products that include a deployment property
SELECT
    p.product_id,
    p.product_name,
    p.metadata->>'deployment' AS deployment
FROM industry.products p
WHERE p.metadata ? 'deployment'
ORDER BY p.product_id;

-- 7) Monthly trend
SELECT
    DATE_TRUNC('month', sl.sale_date)::DATE AS month,
    SUM(sl.quantity * sl.unit_price)::NUMERIC(14,2) AS revenue
FROM industry.sales sl
GROUP BY DATE_TRUNC('month', sl.sale_date)
ORDER BY month;
