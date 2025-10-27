-- Base de données StockManagement - Initialisation

-- Table Utilisateurs
CREATE TABLE IF NOT EXISTS Users (
    Id SERIAL PRIMARY KEY,
    Email VARCHAR(255) UNIQUE NOT NULL,
    FirstName VARCHAR(100) NOT NULL,
    LastName VARCHAR(100) NOT NULL,
    Role VARCHAR(50) DEFAULT 'Employee',
    IsActive BOOLEAN DEFAULT true,
    CreatedAt TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- Table Fournisseurs
CREATE TABLE IF NOT EXISTS Suppliers (
    Id SERIAL PRIMARY KEY,
    Name VARCHAR(255) NOT NULL,
    ContactEmail VARCHAR(255),
    ContactPhone VARCHAR(20),
    Address TEXT,
    City VARCHAR(100),
    PostalCode VARCHAR(20),
    Country VARCHAR(100) DEFAULT 'France',
    IsActive BOOLEAN DEFAULT true,
    CreatedAt TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- Table Produits
CREATE TABLE IF NOT EXISTS Products (
    Id SERIAL PRIMARY KEY,
    Name VARCHAR(255) NOT NULL,
    Description TEXT,
    SKU VARCHAR(100) UNIQUE NOT NULL,
    Price DECIMAL(10,2) NOT NULL,
    StockQuantity INTEGER DEFAULT 0,
    MinimumStock INTEGER DEFAULT 10,
    Category VARCHAR(100),
    SupplierId INTEGER REFERENCES Suppliers(Id),
    IsActive BOOLEAN DEFAULT true,
    CreatedAt TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- Table Commandes
CREATE TABLE IF NOT EXISTS Orders (
    Id SERIAL PRIMARY KEY,
    OrderNumber VARCHAR(50) UNIQUE NOT NULL,
    SupplierId INTEGER REFERENCES Suppliers(Id),
    Status VARCHAR(50) DEFAULT 'Pending',
    TotalAmount DECIMAL(10,2) DEFAULT 0,
    OrderDate TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    DeliveryDate TIMESTAMP,
    CreatedBy INTEGER REFERENCES Users(Id),
    CreatedAt TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- Table Détails des Commandes
CREATE TABLE IF NOT EXISTS OrderItems (
    Id SERIAL PRIMARY KEY,
    OrderId INTEGER REFERENCES Orders(Id) ON DELETE CASCADE,
    ProductId INTEGER REFERENCES Products(Id),
    Quantity INTEGER NOT NULL,
    UnitPrice DECIMAL(10,2) NOT NULL,
    TotalPrice DECIMAL(10,2) GENERATED ALWAYS AS (Quantity * UnitPrice) STORED,
    CreatedAt TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- Table Mouvements de Stock
CREATE TABLE IF NOT EXISTS StockMovements (
    Id SERIAL PRIMARY KEY,
    ProductId INTEGER REFERENCES Products(Id),
    MovementType VARCHAR(20) NOT NULL, -- 'IN' ou 'OUT'
    Quantity INTEGER NOT NULL,
    Reference VARCHAR(100), -- Référence commande, vente, etc.
    Notes TEXT,
    CreatedBy INTEGER REFERENCES Users(Id),
    CreatedAt TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- Insertion de données de test
INSERT INTO Users (Email, FirstName, LastName, Role) VALUES
('admin@stockapp.com', 'Admin', 'System', 'Admin'),
('john.doe@stockapp.com', 'John', 'Doe', 'Manager'),
('jane.smith@stockapp.com', 'Jane', 'Smith', 'Employee')
ON CONFLICT (Email) DO NOTHING;

INSERT INTO Suppliers (Name, ContactEmail, ContactPhone, Address, City, PostalCode) VALUES
('TechDistrib France', 'contact@techdistrib.fr', '01.23.45.67.89', '123 Avenue de la Tech', 'Paris', '75001'),
('ElectroSupply', 'info@electrosupply.fr', '02.34.56.78.90', '456 Rue de l''Électronique', 'Lyon', '69000'),
('InnoveParts', 'sales@innoveparts.fr', '03.45.67.89.01', '789 Boulevard Innovation', 'Toulouse', '31000')
ON CONFLICT DO NOTHING;

INSERT INTO Products (Name, Description, SKU, Price, StockQuantity, MinimumStock, Category, SupplierId) VALUES
('Ordinateur Portable HP', 'HP Pavilion 15 pouces, 8GB RAM, 256GB SSD', 'HP-PAV-15-001', 699.99, 25, 5, 'Informatique', 1),
('Souris Logitech MX Master', 'Souris ergonomique sans fil', 'LOG-MX-MASTER', 89.99, 50, 10, 'Accessoires', 1),
('Clavier Mécanique Corsair', 'Clavier gaming RGB', 'COR-K95-RGB', 179.99, 15, 3, 'Gaming', 2),
('Écran Samsung 24"', 'Écran Full HD IPS 24 pouces', 'SAM-24-FHD', 199.99, 12, 5, 'Moniteurs', 2),
('Casque Audio Sony', 'Casque Bluetooth avec réduction de bruit', 'SONY-WH-1000', 299.99, 8, 2, 'Audio', 3)
ON CONFLICT (SKU) DO NOTHING;

INSERT INTO Orders (OrderNumber, SupplierId, Status, TotalAmount, CreatedBy) VALUES
('ORD-2024-001', 1, 'Delivered', 1579.97, 2),
('ORD-2024-002', 2, 'Pending', 579.98, 2),
('ORD-2024-003', 3, 'Processing', 899.97, 1)
ON CONFLICT (OrderNumber) DO NOTHING;

INSERT INTO OrderItems (OrderId, ProductId, Quantity, UnitPrice) VALUES
(1, 1, 2, 699.99),
(1, 2, 2, 89.99),
(2, 3, 1, 179.99),
(2, 4, 2, 199.99),
(3, 5, 3, 299.99);

INSERT INTO StockMovements (ProductId, MovementType, Quantity, Reference, CreatedBy) VALUES
(1, 'IN', 30, 'INITIAL_STOCK', 1),
(2, 'IN', 60, 'INITIAL_STOCK', 1),
(3, 'IN', 20, 'INITIAL_STOCK', 1),
(4, 'IN', 15, 'INITIAL_STOCK', 1),
(5, 'IN', 10, 'INITIAL_STOCK', 1),
(1, 'OUT', 5, 'SALE-001', 2),
(2, 'OUT', 10, 'SALE-002', 3);

-- Index pour les performances
CREATE INDEX IF NOT EXISTS idx_products_sku ON Products(SKU);
CREATE INDEX IF NOT EXISTS idx_products_supplier ON Products(SupplierId);
CREATE INDEX IF NOT EXISTS idx_orders_number ON Orders(OrderNumber);
CREATE INDEX IF NOT EXISTS idx_orders_status ON Orders(Status);
CREATE INDEX IF NOT EXISTS idx_stock_movements_product ON StockMovements(ProductId);
CREATE INDEX IF NOT EXISTS idx_stock_movements_date ON StockMovements(CreatedAt);