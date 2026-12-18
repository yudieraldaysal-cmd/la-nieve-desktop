from typing import Optional
from datetime import datetime
from pathlib import Path
import os
import shutil
from collections import defaultdict

from lanieve.database.connection import get_db_path, get_connection
from lanieve.database.models import (
    CategoryDto, ProductDto, StockMovementDto, StockMovementType,
    SaleResultDto, CartItemDto, SalesSummaryDto, SalesComparisonDto,
    DailySalesDto, TopSellingProductDto, InventoryInvestmentDto,
    ProductInvestmentDto,
)
import sqlite3


_conn: Optional[sqlite3.Connection] = None


def _get_db() -> sqlite3.Connection:
    global _conn
    if _conn is None:
        _conn = get_connection()
    return _conn


def close_db():
    global _conn
    if _conn:
        _conn.close()
        _conn = None


# ─── Categories ───

def get_all_categories() -> list[CategoryDto]:
    rows = _get_db().execute(
        "SELECT Id, Name FROM Categories ORDER BY Name"
    ).fetchall()
    return [CategoryDto(id=r["Id"], name=r["Name"]) for r in rows]


def create_category(name: str) -> CategoryDto:
    trimmed = name.strip()
    if not trimmed:
        raise ValueError("El nombre de la categoría es obligatorio.")
    db = _get_db()
    exists = db.execute(
        "SELECT 1 FROM Categories WHERE LOWER(Name) = LOWER(?)", (trimmed,)
    ).fetchone()
    if exists:
        raise ValueError(f"Ya existe la categoría '{trimmed}'.")
    cur = db.execute("INSERT INTO Categories (Name) VALUES (?)", (trimmed,))
    db.commit()
    return CategoryDto(id=cur.lastrowid, name=trimmed)


def delete_category(category_id: int):
    db = _get_db()
    row = db.execute(
        "SELECT Name, (SELECT COUNT(*) FROM Products WHERE CategoryId = ?) AS cnt FROM Categories WHERE Id = ?",
        (category_id, category_id),
    ).fetchone()
    if not row:
        raise ValueError("Categoría no encontrada.")
    if row["cnt"] > 0:
        raise ValueError(
            f"No se puede eliminar '{row['Name']}': tiene {row['cnt']} producto(s) asociado(s)."
        )
    db.execute("DELETE FROM Categories WHERE Id = ?", (category_id,))
    db.commit()


# ─── Products ───

def _product_row_to_dto(row) -> ProductDto:
    try:
        cat_name = row["CategoryName"]
    except (KeyError, IndexError, TypeError):
        cat_name = ""
    try:
        img_path = row["ImagePath"]
    except (KeyError, IndexError, TypeError):
        img_path = None
    return ProductDto(
        id=row["Id"],
        category_id=row["CategoryId"],
        category_name=cat_name,
        sku=row["Sku"],
        name=row["Name"],
        sale_price=row["SalePrice"],
        cost_price=row["CostPrice"],
        stock_quantity=row["StockQuantity"],
        min_stock=row["MinStock"],
        is_active=bool(row["IsActive"]),
        image_path=img_path,
    )


def get_all_products(
    search: Optional[str] = None,
    category_id: Optional[int] = None,
    include_inactive: bool = True,
    for_sale_only: bool = False,
) -> list[ProductDto]:
    db = _get_db()
    sql = """
        SELECT p.*, c.Name AS CategoryName
        FROM Products p
        JOIN Categories c ON c.Id = p.CategoryId
        WHERE 1=1
    """
    params = []
    if for_sale_only:
        sql += " AND p.IsActive = 1 AND p.StockQuantity > 0"
    elif not include_inactive:
        sql += " AND p.IsActive = 1"
    if category_id is not None and category_id > 0:
        sql += " AND p.CategoryId = ?"
        params.append(category_id)
    if search:
        term = f"%{search.strip().lower()}%"
        sql += " AND (LOWER(p.Name) LIKE ? OR LOWER(p.Sku) LIKE ?)"
        params.extend([term, term])
    sql += " ORDER BY p.Name"
    rows = db.execute(sql, params).fetchall()
    return [_product_row_to_dto(r) for r in rows]


def get_product_by_id(product_id: int) -> Optional[ProductDto]:
    row = _get_db().execute(
        "SELECT p.*, c.Name AS CategoryName FROM Products p JOIN Categories c ON c.Id = p.CategoryId WHERE p.Id = ?",
        (product_id,),
    ).fetchone()
    return _product_row_to_dto(row) if row else None


def save_product(req) -> ProductDto:
    db = _get_db()
    sku = req.sku.strip().upper() if req.sku else ""
    name = req.name.strip() if req.name else ""
    if not sku:
        raise ValueError("El SKU es obligatorio.")
    if not name:
        raise ValueError("El nombre es obligatorio.")

    if req.id:
        existing = db.execute(
            "SELECT 1 FROM Products WHERE Sku = ? AND Id != ?", (sku, req.id)
        ).fetchone()
        if existing:
            raise ValueError(f"Ya existe un producto con SKU '{sku}'.")
        db.execute(
            """UPDATE Products SET CategoryId=?, Sku=?, Name=?, SalePrice=?, CostPrice=?,
               StockQuantity=?, MinStock=?, IsActive=?, ImagePath=COALESCE(?, ImagePath)
               WHERE Id=?""",
            (req.category_id, sku, name, req.sale_price, req.cost_price,
             req.stock_quantity, req.min_stock, 1 if req.is_active else 0,
             req.image_path, req.id),
        )
        db.commit()
        return get_product_by_id(req.id)
    else:
        existing = db.execute(
            "SELECT 1 FROM Products WHERE Sku = ?", (sku,)
        ).fetchone()
        if existing:
            raise ValueError(f"Ya existe un producto con SKU '{sku}'.")
        cur = db.execute(
            """INSERT INTO Products (CategoryId, Sku, Name, SalePrice, CostPrice,
               StockQuantity, MinStock, IsActive, ImagePath)
               VALUES (?,?,?,?,?,?,?,?,?)""",
            (req.category_id, sku, name, req.sale_price, req.cost_price,
             req.stock_quantity, req.min_stock, 1 if req.is_active else 0,
             req.image_path),
        )
        db.commit()
        return get_product_by_id(cur.lastrowid)


def delete_product(product_id: int):
    db = _get_db()
    row = db.execute(
        "SELECT ImagePath FROM Products WHERE Id = ?", (product_id,)
    ).fetchone()
    if not row:
        raise ValueError("Producto no encontrado.")
    db.execute("DELETE FROM StockMovements WHERE ProductId = ?", (product_id,))
    db.execute("DELETE FROM SaleItems WHERE ProductId = ?", (product_id,))
    db.execute("DELETE FROM Products WHERE Id = ?", (product_id,))
    db.commit()


# ─── Stock Movements ───

def register_movement(product_id: int, mtype: str, quantity: int, notes: Optional[str] = None):
    if quantity <= 0:
        raise ValueError("La cantidad debe ser mayor a cero.")
    db = _get_db()
    product = db.execute(
        "SELECT StockQuantity FROM Products WHERE Id = ?", (product_id,)
    ).fetchone()
    if not product:
        raise ValueError("Producto no encontrado.")

    delta = quantity
    if mtype == StockMovementType.SALIDA.value:
        delta = -quantity
    new_stock = product["StockQuantity"] + delta
    if new_stock < 0:
        raise ValueError(
            f"Stock insuficiente. Disponible: {product['StockQuantity']}."
        )

    db.execute("UPDATE Products SET StockQuantity = ? WHERE Id = ?", (new_stock, product_id))
    db.execute(
        "INSERT INTO StockMovements (ProductId, Type, Quantity, Notes, CreatedAt) VALUES (?,?,?,?, datetime('now', 'localtime'))",
        (product_id, mtype, quantity, notes),
    )
    db.commit()


def get_recent_movements(count: int = 50) -> list[StockMovementDto]:
    rows = _get_db().execute(
        """SELECT m.*, p.Name AS ProductName
           FROM StockMovements m
           JOIN Products p ON p.Id = m.ProductId
           ORDER BY m.CreatedAt DESC
           LIMIT ?""",
        (count,),
    ).fetchall()
    return [
        StockMovementDto(
            id=r["Id"],
            product_id=r["ProductId"],
            product_name=r["ProductName"],
            type=r["Type"],
            quantity=r["Quantity"],
            notes=r["Notes"],
            created_at=r["CreatedAt"],
        )
        for r in rows
    ]


def get_stock_levels() -> list[ProductDto]:
    return get_all_products(include_inactive=False)


def get_investment() -> InventoryInvestmentDto:
    db = _get_db()
    rows = db.execute(
        "SELECT CostPrice, StockQuantity FROM Products"
    ).fetchall()
    total = sum(r["CostPrice"] * r["StockQuantity"] for r in rows)
    return InventoryInvestmentDto(
        total_invested=total,
        total_products=len(rows),
    )


def get_investment_plan(amount: float) -> list[ProductInvestmentDto]:
    if amount <= 0:
        return []
    db = _get_db()
    year_start = datetime.now().replace(month=1, day=1).strftime("%Y-%m-%d")

    top_sales = db.execute(
        """SELECT si.ProductId, SUM(si.Quantity) AS TotalSold
           FROM SaleItems si
           JOIN Sales s ON s.Id = si.SaleId
           WHERE s.CreatedAt >= ?
           GROUP BY si.ProductId
           ORDER BY TotalSold DESC
           LIMIT 10""",
        (year_start,),
    ).fetchall()

    top_ids = {r["ProductId"] for r in top_sales}
    all_products = db.execute(
        "SELECT Id, Name, CostPrice FROM Products WHERE IsActive = 1 AND CostPrice > 0"
    ).fetchall()

    result = []
    if not top_sales:
        per_product = amount / max(1, len(all_products))
        for p in all_products:
            units = int(per_product / p["CostPrice"])
            if units <= 0:
                continue
            result.append(ProductInvestmentDto(
                product_id=p["Id"],
                product_name=p["Name"],
                cost_price=p["CostPrice"],
                units_to_buy=units,
                subtotal_cost=units * p["CostPrice"],
            ))
        return result

    top_list = [
        (r["ProductId"], r["TotalSold"])
        for r in top_sales
        if any(p["Id"] == r["ProductId"] for p in all_products)
    ]
    rest = [p for p in all_products if p["Id"] not in top_ids]

    top_amount = amount * 0.75
    rest_amount = amount * 0.25
    total_sold = sum(ts for _, ts in top_list)

    if total_sold > 0:
        for pid, tsold in top_list:
            share = top_amount * tsold / total_sold
            p = next(p for p in all_products if p["Id"] == pid)
            units = int(share / p["CostPrice"])
            if units <= 0:
                continue
            result.append(ProductInvestmentDto(
                product_id=p["Id"],
                product_name=p["Name"],
                cost_price=p["CostPrice"],
                units_to_buy=units,
                subtotal_cost=units * p["CostPrice"],
            ))

    if rest:
        per_product = rest_amount / len(rest)
        for p in rest:
            units = int(per_product / p["CostPrice"])
            if units <= 0:
                continue
            result.append(ProductInvestmentDto(
                product_id=p["Id"],
                product_name=p["Name"],
                cost_price=p["CostPrice"],
                units_to_buy=units,
                subtotal_cost=units * p["CostPrice"],
            ))

    return result


# ─── Sales ───

def _generate_sale_number(db) -> str:
    today = datetime.now().strftime("%Y%m%d")
    prefix = f"V-{today}-"
    row = db.execute(
        "SELECT SaleNumber FROM Sales WHERE SaleNumber LIKE ? ORDER BY SaleNumber DESC LIMIT 1",
        (f"{prefix}%",),
    ).fetchone()
    seq = 1
    if row:
        parts = row["SaleNumber"].split("-")
        if len(parts) == 3 and parts[2].isdigit():
            seq = int(parts[2]) + 1
    return f"{prefix}{seq:04d}"


def _ensure_ledger_exists(db, year: int, month: int, opening_profit: float = 0):
    row = db.execute(
        "SELECT 1 FROM MonthlyLedgers WHERE Year = ? AND Month = ?", (year, month)
    ).fetchone()
    if not row:
        db.execute(
            "INSERT INTO MonthlyLedgers (Year, Month, OpeningProfit, Revenue, Cost, Profit) VALUES (?,?,?,0,0,?)",
            (year, month, opening_profit, opening_profit),
        )


def _ensure_current_month(db):
    today = datetime.now()
    current_key = f"{today.year:04d}-{today.month:02d}"

    setting = db.execute(
        "SELECT Value FROM AppSettings WHERE Key = 'LastProcessedMonth'"
    ).fetchone()

    if not setting:
        db.execute(
            "INSERT OR IGNORE INTO AppSettings (Key, Value) VALUES ('LastProcessedMonth', ?)",
            (current_key,),
        )
        _ensure_ledger_exists(db, today.year, today.month, 0)
        return

    if setting["Value"] == current_key:
        _ensure_ledger_exists(db, today.year, today.month, 0)
        return

    try:
        last_parts = setting["Value"].split("-")
        last_year, last_month = int(last_parts[0]), int(last_parts[1])
        prev_ledger = db.execute(
            "SELECT Profit FROM MonthlyLedgers WHERE Year = ? AND Month = ?",
            (last_year, last_month),
        ).fetchone()
        carry = prev_ledger["Profit"] if prev_ledger else 0
        _ensure_ledger_exists(db, today.year, today.month, carry)
    except Exception:
        _ensure_ledger_exists(db, today.year, today.month, 0)

    db.execute("UPDATE AppSettings SET Value = ? WHERE Key = 'LastProcessedMonth'", (current_key,))


def complete_sale(items: list[CartItemDto]) -> SaleResultDto:
    if not items:
        raise ValueError("El carrito está vacío.")

    db = _get_db()
    product_ids = list(set(i.product_id for i in items))
    placeholders = ",".join("?" * len(product_ids))
    products = {
        r["Id"]: r
        for r in db.execute(
            f"SELECT Id, Name, StockQuantity, IsActive FROM Products WHERE Id IN ({placeholders})",
            product_ids,
        ).fetchall()
    }

    for item in items:
        p = products.get(item.product_id)
        if not p:
            raise ValueError(f"Producto no encontrado: {item.name}")
        if not p["IsActive"]:
            raise ValueError(f"El producto '{item.name}' no está activo.")
        if item.quantity > p["StockQuantity"]:
            raise ValueError(
                f"Stock insuficiente para '{item.name}'. Disponible: {p['StockQuantity']}, solicitado: {item.quantity}."
            )

    try:
        db.execute("BEGIN IMMEDIATE TRANSACTION")

        _ensure_current_month(db)

        sale_number = _generate_sale_number(db)
        total_revenue = sum(i.subtotal for i in items)
        total_cost = sum(i.unit_cost * i.quantity for i in items)
        total_profit = total_revenue - total_cost

        cur = db.execute(
            "INSERT INTO Sales (SaleNumber, Total, TotalCost, TotalProfit) VALUES (?,?,?,?)",
            (sale_number, total_revenue, total_cost, total_profit),
        )
        sale_id = cur.lastrowid

        for item in items:
            db.execute(
                "UPDATE Products SET StockQuantity = StockQuantity - ? WHERE Id = ?",
                (item.quantity, item.product_id),
            )
            db.execute(
                "INSERT INTO SaleItems (SaleId, ProductId, Quantity, UnitPrice, UnitCost, Subtotal) VALUES (?,?,?,?,?,?)",
                (sale_id, item.product_id, item.quantity, item.unit_price, item.unit_cost, item.subtotal),
            )
            db.execute(
                "INSERT INTO StockMovements (ProductId, Type, Quantity, Notes) VALUES (?, 'Salida', ?, ?)",
                (item.product_id, item.quantity, f"Venta {sale_number}"),
            )

        today = datetime.now()
        ledger = db.execute(
            "SELECT Id, OpeningProfit FROM MonthlyLedgers WHERE Year = ? AND Month = ?",
            (today.year, today.month),
        ).fetchone()

        if not ledger:
            db.execute(
                "INSERT INTO MonthlyLedgers (Year, Month, OpeningProfit, Revenue, Cost, Profit) VALUES (?,?,0,?,?,?)",
                (today.year, today.month, total_revenue, total_cost, total_revenue - total_cost),
            )
        else:
            db.execute(
                "UPDATE MonthlyLedgers SET Revenue = Revenue + ?, Cost = Cost + ?, Profit = OpeningProfit + Revenue - Cost WHERE Id = ?",
                (total_revenue, total_cost, ledger["Id"]),
            )

        db.commit()
        return SaleResultDto(
            sale_id=sale_id,
            sale_number=sale_number,
            total=total_revenue,
            total_profit=total_profit,
            created_at=datetime.now(),
        )
    except Exception:
        db.rollback()
        raise


# ─── Sales Summary ───

def get_sales_summary() -> SalesSummaryDto:
    _ensure_current_month(_get_db())
    db = _get_db()
    today = datetime.today()
    start = today.strftime("%Y-%m-%d")
    end = today.replace(hour=23, minute=59, second=59).strftime("%Y-%m-%d %H:%M:%S")

    daily = db.execute(
        "SELECT COALESCE(SUM(Total),0) AS Rev, COALESCE(SUM(TotalProfit),0) AS Profit FROM Sales WHERE CreatedAt >= ? AND CreatedAt <= ?",
        (start, end),
    ).fetchone()

    ledger = db.execute(
        "SELECT OpeningProfit, Revenue, Cost, Profit FROM MonthlyLedgers WHERE Year = ? AND Month = ?",
        (today.year, today.month),
    ).fetchone()

    opening = ledger["OpeningProfit"] if ledger else 0
    m_rev = ledger["Revenue"] if ledger else 0
    m_profit = ledger["Profit"] if ledger else opening

    return SalesSummaryDto(
        daily_revenue=daily["Rev"],
        daily_profit=daily["Profit"],
        monthly_revenue=m_rev,
        monthly_profit=m_profit,
        monthly_opening_profit=opening,
        today=today,
    )


def get_daily_history(days: int = 30) -> list[DailySalesDto]:
    db = _get_db()
    rows = db.execute(
        """SELECT s.Id AS SaleId, s.CreatedAt, s.Total, s.TotalProfit,
                  (SELECT SUM(si2.Quantity) FROM SaleItems si2 WHERE si2.SaleId = s.Id) AS ProductsSold
           FROM Sales s
           WHERE s.CreatedAt >= date('now', ?)
           ORDER BY s.CreatedAt DESC""",
        (f"-{days - 1} days",),
    ).fetchall()

    groups: dict[str, dict] = {}
    for r in rows:
        d = r["CreatedAt"][:10]
        if d not in groups:
            groups[d] = {"revenue": 0.0, "profit": 0.0, "items": 0, "transactions": 0}
        groups[d]["revenue"] += r["Total"]
        groups[d]["profit"] += r["TotalProfit"]
        groups[d]["items"] += r["ProductsSold"] or 0
        groups[d]["transactions"] += 1

    result = []
    for d in sorted(groups.keys(), reverse=True):
        v = groups[d]
        result.append(DailySalesDto(
            date=d,
            total_revenue=v["revenue"],
            total_profit=v["profit"],
            products_sold=v["items"],
            transaction_count=v["transactions"],
        ))
    return result


def get_comparison() -> SalesComparisonDto:
    db = _get_db()
    today = datetime.today()
    today_start = today.strftime("%Y-%m-%d")
    today_end = today.strftime("%Y-%m-%d 23:59:59")

    if today.day > 1:
        yd = today.replace(day=today.day - 1)
    else:
        yd = today
    yesterday_start = yd.strftime("%Y-%m-%d")

    ts = db.execute(
        "SELECT COALESCE(SUM(Total),0) AS R, COALESCE(SUM(TotalProfit),0) AS P FROM Sales WHERE CreatedAt >= ? AND CreatedAt <= ?",
        (today_start, today_end),
    ).fetchone()

    ys = db.execute(
        "SELECT COALESCE(SUM(Total),0) AS R, COALESCE(SUM(TotalProfit),0) AS P FROM Sales WHERE CreatedAt >= ? AND CreatedAt < ?",
        (yesterday_start, today_start),
    ).fetchone()

    pm = today.replace(month=today.month - 1) if today.month > 1 else today.replace(year=today.year - 1, month=12)
    curr_ledger = db.execute(
        "SELECT Revenue, Profit FROM MonthlyLedgers WHERE Year = ? AND Month = ?",
        (today.year, today.month),
    ).fetchone()
    prev_ledger = db.execute(
        "SELECT Revenue, Profit FROM MonthlyLedgers WHERE Year = ? AND Month = ?",
        (pm.year, pm.month),
    ).fetchone()

    return SalesComparisonDto(
        today_revenue=ts["R"],
        today_profit=ts["P"],
        yesterday_revenue=ys["R"],
        yesterday_profit=ys["P"],
        month_revenue=curr_ledger["Revenue"] if curr_ledger else 0,
        month_profit=curr_ledger["Profit"] if curr_ledger else 0,
        prev_month_revenue=prev_ledger["Revenue"] if prev_ledger else 0,
        prev_month_profit=prev_ledger["Profit"] if prev_ledger else 0,
    )


def get_top_selling(from_date_str: str, count: int = 5) -> list[TopSellingProductDto]:
    db = _get_db()
    rows = db.execute(
        """SELECT si.ProductId, p.Name, SUM(si.Quantity) AS Qty, SUM(si.Subtotal) AS Rev
           FROM SaleItems si
           JOIN Products p ON p.Id = si.ProductId
           JOIN Sales s ON s.Id = si.SaleId
           WHERE s.CreatedAt >= ?
           GROUP BY si.ProductId
           ORDER BY Qty DESC
           LIMIT ?""",
        (from_date_str, count),
    ).fetchall()
    return [
        TopSellingProductDto(
            product_id=r["ProductId"],
            product_name=r["Name"],
            total_quantity_sold=r["Qty"],
            total_revenue=r["Rev"],
        )
        for r in rows
    ]


# ─── Data Management ───

def reset_all_data():
    db = _get_db()
    db.executescript("""
        DELETE FROM SaleItems;
        DELETE FROM Sales;
        DELETE FROM StockMovements;
        DELETE FROM Products;
        DELETE FROM Categories;
        DELETE FROM MonthlyLedgers;
        DELETE FROM AppSettings;
    """)
    db.commit()


def export_backup():
    backup_path = str(Path(get_db_path()).parent / "LaNieve_backup.data")
    db = _get_db()
    db.execute(f"VACUUM INTO '{backup_path}'")
    db.commit()


def import_backup():
    backup_path = str(Path(get_db_path()).parent / "LaNieve_backup.data")
    if not os.path.exists(backup_path):
        raise FileNotFoundError("No se encontró el archivo de respaldo.")
    global _conn
    if _conn:
        _conn.close()
        _conn = None
    main_path = get_db_path()
    shutil.copy2(backup_path, main_path)
    _get_db()


def reset_all_data():
    db = _get_db()
    tables = ["SaleItems", "Sales", "StockMovements", "MonthlyLedgers", "Products", "Categories"]
    for table in tables:
        db.execute(f"DELETE FROM {table}")
    db.execute("DELETE FROM AppSettings WHERE Key NOT IN ('LicenseUserId', 'LicenseLastCode', 'LicenseLastVerified')")
    db.commit()


def update_product_stock(product_id: int, new_stock: int):
    db = _get_db()
    db.execute("UPDATE Products SET StockQuantity = ? WHERE Id = ?", (new_stock, product_id))
    db.commit()