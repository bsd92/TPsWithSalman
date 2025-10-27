-- Create products table
CREATE TABLE IF NOT EXISTS products (
    id SERIAL PRIMARY KEY,
    name VARCHAR(255) NOT NULL,
    sku VARCHAR(100) UNIQUE NOT NULL,
    quantity INTEGER NOT NULL DEFAULT 0,
    price DECIMAL(10, 2) NOT NULL,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- Insert sample data
INSERT INTO products (name, sku, quantity, price) VALUES
('Laptop Dell', 'LAP-001', 50, 1200.00),
('Mouse Logitech', 'MOU-001', 200, 25.00),
('Keyboard Mech', 'KEY-001', 150, 75.00);

-- Create index
CREATE INDEX idx_products_sku ON products(sku);
