"""
Database schema initialization.
Mirrors LaNieveDbContext from the original WPF app.
"""

CREATE_TABLES = """
CREATE TABLE IF NOT EXISTS Categories (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL CHECK(Name != '')
);

CREATE TABLE IF NOT EXISTS Products (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CategoryId INTEGER NOT NULL REFERENCES Categories(Id),
    Sku TEXT NOT NULL UNIQUE,
    Name TEXT NOT NULL,
    SalePrice REAL NOT NULL DEFAULT 0,
    CostPrice REAL NOT NULL DEFAULT 0,
    StockQuantity INTEGER NOT NULL DEFAULT 0,
    MinStock INTEGER NOT NULL DEFAULT 0,
    IsActive INTEGER NOT NULL DEFAULT 1,
    ImagePath TEXT
);

CREATE TABLE IF NOT EXISTS StockMovements (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ProductId INTEGER NOT NULL REFERENCES Products(Id),
    Type TEXT NOT NULL CHECK(Type IN ('Entrada', 'Salida', 'Ajuste')),
    Quantity INTEGER NOT NULL,
    Notes TEXT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now', 'localtime'))
);

CREATE TABLE IF NOT EXISTS Sales (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    SaleNumber TEXT NOT NULL UNIQUE,
    Total REAL NOT NULL DEFAULT 0,
    TotalCost REAL NOT NULL DEFAULT 0,
    TotalProfit REAL NOT NULL DEFAULT 0,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now', 'localtime'))
);

CREATE TABLE IF NOT EXISTS SaleItems (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    SaleId INTEGER NOT NULL REFERENCES Sales(Id),
    ProductId INTEGER NOT NULL REFERENCES Products(Id),
    Quantity INTEGER NOT NULL,
    UnitPrice REAL NOT NULL DEFAULT 0,
    UnitCost REAL NOT NULL DEFAULT 0,
    Subtotal REAL NOT NULL DEFAULT 0
);

CREATE TABLE IF NOT EXISTS MonthlyLedgers (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Year INTEGER NOT NULL,
    Month INTEGER NOT NULL,
    OpeningProfit REAL NOT NULL DEFAULT 0,
    Revenue REAL NOT NULL DEFAULT 0,
    Cost REAL NOT NULL DEFAULT 0,
    Profit REAL NOT NULL DEFAULT 0,
    UNIQUE(Year, Month)
);

CREATE TABLE IF NOT EXISTS AppSettings (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Key TEXT NOT NULL UNIQUE,
    Value TEXT NOT NULL
);

CREATE INDEX IF NOT EXISTS idx_stockmovements_product ON StockMovements(ProductId);
CREATE INDEX IF NOT EXISTS idx_stockmovements_created ON StockMovements(CreatedAt);
CREATE INDEX IF NOT EXISTS idx_saleitems_sale ON SaleItems(SaleId);
CREATE INDEX IF NOT EXISTS idx_sales_created ON Sales(CreatedAt);
CREATE INDEX IF NOT EXISTS idx_products_category ON Products(CategoryId);
"""

SEED_DATA = """
INSERT OR IGNORE INTO Categories (Id, Name) VALUES
    (1, 'Helados'),
    (2, 'Postres'),
    (3, 'Bebidas');

INSERT OR IGNORE INTO Products (Id, CategoryId, Sku, Name, SalePrice, CostPrice, StockQuantity, MinStock, IsActive) VALUES
    (1, 1, 'HEL-001', 'Helado vainilla 1L', 4500, 2200, 30, 10, 1),
    (2, 1, 'HEL-002', 'Helado chocolate 1L', 4800, 2400, 25, 10, 1),
    (3, 1, 'HEL-003', 'Helado frutilla 1L', 4700, 2350, 8, 10, 1),
    (4, 2, 'POS-001', 'Brownie porción', 2500, 900, 40, 15, 1),
    (5, 2, 'POS-002', 'Waffle con crema', 3200, 1200, 20, 8, 1),
    (6, 3, 'BEB-001', 'Milkshake vainilla', 3800, 1500, 15, 5, 1),
    (7, 3, 'BEB-002', 'Café helado', 2900, 1100, 12, 5, 1),
    (8, 3, 'BEB-003', 'Agua mineral 500ml', 1200, 400, 50, 20, 1);
"""


def initialize_db(conn):
    conn.executescript(CREATE_TABLES)
    row = conn.execute("SELECT COUNT(*) FROM Categories").fetchone()
    if row[0] == 0:
        conn.executescript(SEED_DATA)
    conn.commit()