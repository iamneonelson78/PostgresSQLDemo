DROP SCHEMA IF EXISTS industry CASCADE;
CREATE SCHEMA industry;

CREATE OR REPLACE FUNCTION industry.set_updated_at()
RETURNS TRIGGER AS $$
BEGIN
    NEW.updated_at = NOW();
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TABLE industry.sectors (
    sector_id INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    sector_name VARCHAR(100) NOT NULL UNIQUE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE industry.companies (
    company_id INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    company_name VARCHAR(150) NOT NULL UNIQUE,
    sector_id INTEGER NOT NULL REFERENCES industry.sectors(sector_id),
    country VARCHAR(80) NOT NULL,
    founded_year INTEGER CHECK (founded_year BETWEEN 1800 AND EXTRACT(YEAR FROM NOW())::INTEGER),
    profile JSONB NOT NULL DEFAULT '{}'::jsonb,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE industry.products (
    product_id INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    company_id INTEGER NOT NULL REFERENCES industry.companies(company_id) ON DELETE CASCADE,
    product_name VARCHAR(150) NOT NULL,
    category VARCHAR(80) NOT NULL,
    unit_price NUMERIC(12,2) NOT NULL CHECK (unit_price > 0),
    launched_on DATE,
    metadata JSONB NOT NULL DEFAULT '{}'::jsonb,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT uq_products_company_product UNIQUE (company_id, product_name)
);

CREATE TABLE industry.sales (
    sale_id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    product_id INTEGER NOT NULL REFERENCES industry.products(product_id) ON DELETE RESTRICT,
    sale_date DATE NOT NULL,
    region VARCHAR(50) NOT NULL,
    quantity INTEGER NOT NULL CHECK (quantity > 0),
    unit_price NUMERIC(12,2) NOT NULL CHECK (unit_price > 0),
    channel VARCHAR(30) NOT NULL CHECK (channel IN ('Direct', 'Partner', 'Online')),
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX ix_companies_sector ON industry.companies (sector_id);
CREATE INDEX ix_companies_country ON industry.companies (country);
CREATE INDEX ix_companies_profile_gin ON industry.companies USING GIN (profile);
CREATE INDEX ix_products_company ON industry.products (company_id);
CREATE INDEX ix_products_category ON industry.products (category);
CREATE INDEX ix_products_metadata_gin ON industry.products USING GIN (metadata);
CREATE INDEX ix_sales_product_date ON industry.sales (product_id, sale_date);
CREATE INDEX ix_sales_region ON industry.sales (region);

CREATE TRIGGER trg_sectors_set_updated_at
BEFORE UPDATE ON industry.sectors
FOR EACH ROW
EXECUTE FUNCTION industry.set_updated_at();

CREATE TRIGGER trg_companies_set_updated_at
BEFORE UPDATE ON industry.companies
FOR EACH ROW
EXECUTE FUNCTION industry.set_updated_at();

CREATE TRIGGER trg_products_set_updated_at
BEFORE UPDATE ON industry.products
FOR EACH ROW
EXECUTE FUNCTION industry.set_updated_at();

CREATE TRIGGER trg_sales_set_updated_at
BEFORE UPDATE ON industry.sales
FOR EACH ROW
EXECUTE FUNCTION industry.set_updated_at();

CREATE OR REPLACE VIEW industry.vw_company_revenue AS
SELECT
    c.company_id,
    c.company_name,
    sct.sector_name,
    COALESCE(SUM(sl.quantity * sl.unit_price), 0)::NUMERIC(14,2) AS revenue
FROM industry.companies c
JOIN industry.sectors sct ON sct.sector_id = c.sector_id
LEFT JOIN industry.products p ON p.company_id = c.company_id
LEFT JOIN industry.sales sl ON sl.product_id = p.product_id
GROUP BY c.company_id, c.company_name, sct.sector_name;
