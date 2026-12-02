IF DB_ID('SmartSupplyDB') IS NULL
    CREATE DATABASE SmartSupplyDB;
GO

USE SmartSupplyDB;
GO

-- ---------------------------------------------------------------------
-- 1. admins : 
-- ---------------------------------------------------------------------
CREATE TABLE admins (
    user_id        INT IDENTITY(1,1) PRIMARY KEY,
    username       VARCHAR(50)  NOT NULL,
    password_hash  VARCHAR(255) NOT NULL,

    CONSTRAINT UQ_admins_username UNIQUE (username)
);
GO

-- default login:  admin / admin123
INSERT INTO admins (username, password_hash)
VALUES ('admin', LOWER(CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', 'admin123'), 2)));
GO

-- ---------------------------------------------------------------------
-- 2. categories
-- ---------------------------------------------------------------------
CREATE TABLE categories (
    category_id    INT IDENTITY(1,1) PRIMARY KEY,
    category_name  VARCHAR(100) NOT NULL,
    description    VARCHAR(255) NULL,

    CONSTRAINT UQ_categories_name UNIQUE (category_name)
);
GO

-- ---------------------------------------------------------------------
-- 3. products : 
-- ---------------------------------------------------------------------
CREATE TABLE products (
    product_id     INT IDENTITY(1,1) PRIMARY KEY,
    product_name   VARCHAR(100)  NOT NULL,
    category_id    INT           NULL,
    unit_price     DECIMAL(10,2) NOT NULL CONSTRAINT DF_products_price   DEFAULT 0.00, 
    quantity       INT           NOT NULL CONSTRAINT DF_products_qty     DEFAULT 0,
    reorder_level  INT           NOT NULL CONSTRAINT DF_products_reorder DEFAULT 10,
    is_active      BIT           NOT NULL CONSTRAINT DF_products_active  DEFAULT 1,

    CONSTRAINT CK_products_price   CHECK (unit_price >= 0),
    CONSTRAINT CK_products_qty     CHECK (quantity >= 0),
    CONSTRAINT CK_products_reorder CHECK (reorder_level >= 0),
    CONSTRAINT FK_products_categories
        FOREIGN KEY (category_id) REFERENCES categories(category_id)
        ON DELETE SET NULL
);
GO

-- ---------------------------------------------------------------------
-- 4. quotations (header)    5. quotation_items (lines)
-- ---------------------------------------------------------------------
CREATE TABLE inventory_movements (
    transaction_id    INT IDENTITY(1,1) PRIMARY KEY,
    product_id        INT NOT NULL,
    transaction_type  VARCHAR(10) NOT NULL
        CHECK (transaction_type IN ('Stock In', 'Stock Out')),
    quantity          INT NOT NULL CHECK (quantity > 0),
    transaction_date  DATETIME NOT NULL DEFAULT GETDATE(),
    remarks           VARCHAR(255),

    CONSTRAINT FK_translog_products
        FOREIGN KEY (product_id) REFERENCES products(product_id)
);
GO

CREATE TABLE quotations (
    quotation_id      INT IDENTITY(1,1) PRIMARY KEY,
    quotation_number  AS ('QT-' + RIGHT('000000' + CAST(quotation_id AS VARCHAR(10)), 6)) PERSISTED,
    created_by        INT          NOT NULL,
    quotation_date    DATETIME     NOT NULL CONSTRAINT DF_quotations_date DEFAULT GETDATE(),

    CONSTRAINT FK_quotations_admins
        FOREIGN KEY (created_by) REFERENCES admins(user_id)
);
GO

CREATE TABLE quotation_items (
    quotation_item_id INT IDENTITY(1,1) PRIMARY KEY,
    quotation_id      INT           NOT NULL,
    product_id        INT           NOT NULL,
    quantity          INT           NOT NULL,
    unit_price        DECIMAL(10,2) NOT NULL,  

    CONSTRAINT CK_qitems_qty   CHECK (quantity > 0),
    CONSTRAINT CK_qitems_price CHECK (unit_price >= 0),
    CONSTRAINT FK_qitems_quotations
        FOREIGN KEY (quotation_id) REFERENCES quotations(quotation_id) ON DELETE CASCADE,
    CONSTRAINT FK_qitems_products
        FOREIGN KEY (product_id) REFERENCES products(product_id),
    CONSTRAINT UQ_qitems_product_per_quote UNIQUE (quotation_id, product_id)
);
GO

-- ---------------------------------------------------------------------
-- 6. sales (header)  +  7. sale_items (lines)
-- ---------------------------------------------------------------------
CREATE TABLE sales (
    sale_id        INT IDENTITY(1,1) PRIMARY KEY,
    sale_number    AS ('OR-' + RIGHT('000000' + CAST(sale_id AS VARCHAR(10)), 6)) PERSISTED,
    sale_date      DATETIME      NOT NULL CONSTRAINT DF_sales_date DEFAULT GETDATE(),
    total_amount   DECIMAL(12,2) NOT NULL,
    cash_received  DECIMAL(12,2) NOT NULL,
    created_by     INT           NOT NULL,
    receipt_path   VARCHAR(400)  NULL,

    CONSTRAINT CK_sales_total CHECK (total_amount >= 0),
    CONSTRAINT CK_sales_cash  CHECK (cash_received >= total_amount),
    CONSTRAINT FK_sales_admins
        FOREIGN KEY (created_by) REFERENCES admins(user_id)
);
GO

CREATE TABLE sale_items (
    sale_item_id  INT IDENTITY(1,1) PRIMARY KEY,
    sale_id       INT           NOT NULL,
    product_id    INT           NOT NULL,
    quantity      INT           NOT NULL,
    unit_price    DECIMAL(10,2) NOT NULL,  

    CONSTRAINT CK_sitems_qty   CHECK (quantity > 0),
    CONSTRAINT CK_sitems_price CHECK (unit_price >= 0),
    CONSTRAINT FK_sitems_sales
        FOREIGN KEY (sale_id) REFERENCES sales(sale_id) ON DELETE CASCADE,
    CONSTRAINT FK_sitems_products
        FOREIGN KEY (product_id) REFERENCES products(product_id),
    CONSTRAINT UQ_sitems_product_per_sale UNIQUE (sale_id, product_id)
);
GO

-- ---------------------------------------------------------------------
-- 8. movement_types : lookup table (direction +1 adds stock, -1 removes)
-- ---------------------------------------------------------------------
CREATE TABLE movement_types (
    type_id    INT IDENTITY(1,1) PRIMARY KEY,
    type_name  VARCHAR(30) NOT NULL,
    direction  SMALLINT    NOT NULL,

    CONSTRAINT UQ_movement_types_name UNIQUE (type_name),
    CONSTRAINT CK_movement_types_dir  CHECK (direction IN (1, -1))
);
GO

INSERT INTO movement_types (type_name, direction) VALUES
    ('Stock In',           1),   
    ('Stock Out',         -1),   
    ('Sale',              -1);   
GO

-- ---------------------------------------------------------------------
-- 9. inventory_movements : every stock change, who made it, and why
-- ---------------------------------------------------------------------
CREATE TABLE inventory_movements (
    movement_id    INT IDENTITY(1,1) PRIMARY KEY,
    product_id     INT          NOT NULL,
    type_id        INT          NOT NULL,
    quantity       INT          NOT NULL,                
    movement_date  DATETIME     NOT NULL CONSTRAINT DF_movements_date DEFAULT GETDATE(),
    sale_id        INT          NULL,                   
    created_by     INT          NOT NULL,
    remarks        VARCHAR(255) NULL,

    CONSTRAINT CK_movements_qty CHECK (quantity > 0),
    CONSTRAINT FK_movements_products
        FOREIGN KEY (product_id) REFERENCES products(product_id),
    CONSTRAINT FK_movements_types
        FOREIGN KEY (type_id) REFERENCES movement_types(type_id),
    CONSTRAINT FK_movements_sales
        FOREIGN KEY (sale_id) REFERENCES sales(sale_id),
    CONSTRAINT FK_movements_admins
        FOREIGN KEY (created_by) REFERENCES admins(user_id)
);
GO

-- ---------------------------------------------------------------------
-- 10. transaction_log (VIEW) : 
-- ---------------------------------------------------------------------
CREATE OR ALTER VIEW transaction_log AS
SELECT  m.movement_date  AS log_date,
        p.product_name,
        t.type_name      AS log_type,
        CASE t.direction WHEN 1 THEN 'In' WHEN -1 THEN 'Out' ELSE 'None' END AS direction,
        m.quantity,
        CASE WHEN m.sale_id IS NOT NULL
             THEN 'Sold through POS terminal'      
             ELSE m.remarks                       
        END              AS remarks,
        a.username       AS recorded_by
FROM inventory_movements m
JOIN products       p ON p.product_id = m.product_id
JOIN movement_types t ON t.type_id    = m.type_id
JOIN admins         a ON a.user_id    = m.created_by

UNION ALL

SELECT  q.quotation_date,
        p.product_name,
        'Quotation',
        'None',
        i.quantity,
        'Saved a quotation',  
        a.username
FROM quotation_items i
JOIN quotations q ON q.quotation_id = i.quotation_id
JOIN products   p ON p.product_id   = i.product_id
JOIN admins     a ON a.user_id      = q.created_by;
GO