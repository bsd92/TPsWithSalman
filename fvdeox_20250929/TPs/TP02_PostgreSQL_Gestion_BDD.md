# TP02 : PostgreSQL - Gestion de Base de Données
-------------------------------------

**Objectif:** Maîtriser PostgreSQL pour gérer des données relationnelles

**Durée:** 1 jour (7 heures)

**Ce que vous allez construire:** Un schéma de base de données complet avec requêtes avancées, transactions et optimisations

**Prérequis:** TP01 complété (Docker et Docker Compose)

-------------------------------------

## 1) Démarrer PostgreSQL

Dans cette section, on démarre PostgreSQL et on se connecte.

Allez dans le projet:

```bash
cd ~/Projet_02
```

Vérifiez docker-compose.yml contient PostgreSQL:

```bash
docker compose ps
docker compose up -d postgres
```

Attendez 5 secondes puis connectez-vous:

```bash
docker compose exec postgres psql -U admin -d stockdb
```

Commandes utiles psql:

```sql
\l          -- Lister bases de données
\dt         -- Lister tables
\d products -- Décrire table products
\q          -- Quitter
```

==> **Ce qu'on a appris:**
- PostgreSQL démarre en quelques secondes
- `psql` est le client ligne de commande
- Les commandes `\` sont des meta-commandes psql
- Port 5432 = port par défaut PostgreSQL

-------------------------------------

## 2) Créer les tables du schéma

Dans cette section, on crée toutes les tables du système de gestion de stock.

Connectez-vous à PostgreSQL:

```bash
docker compose exec postgres psql -U admin -d stockdb
```

Créez les tables (copiez-collez dans psql):

```sql
-- Table des fournisseurs
CREATE TABLE suppliers (
    id SERIAL PRIMARY KEY,
    name VARCHAR(255) NOT NULL,
    contact_name VARCHAR(255),
    email VARCHAR(255) UNIQUE,
    phone VARCHAR(50),
    address TEXT,
    city VARCHAR(100),
    country VARCHAR(100) DEFAULT 'France',
    created_at TIMESTAMP DEFAULT NOW(),
    updated_at TIMESTAMP DEFAULT NOW()
);

-- Table des produits
CREATE TABLE products_v2 (
    id SERIAL PRIMARY KEY,
    name VARCHAR(255) NOT NULL,
    sku VARCHAR(100) UNIQUE NOT NULL,
    description TEXT,
    supplier_id INTEGER REFERENCES suppliers(id) ON DELETE SET NULL,
    quantity INTEGER NOT NULL DEFAULT 0 CHECK (quantity >= 0),
    price DECIMAL(10, 2) NOT NULL CHECK (price >= 0),
    reorder_level INTEGER DEFAULT 10,
    category VARCHAR(100),
    is_active BOOLEAN DEFAULT TRUE,
    created_at TIMESTAMP DEFAULT NOW(),
    updated_at TIMESTAMP DEFAULT NOW()
);

-- Table des utilisateurs
CREATE TABLE users (
    id SERIAL PRIMARY KEY,
    username VARCHAR(100) UNIQUE NOT NULL,
    email VARCHAR(255) UNIQUE NOT NULL,
    password_hash VARCHAR(255) NOT NULL,
    full_name VARCHAR(255),
    role VARCHAR(50) DEFAULT 'user' CHECK (role IN ('admin', 'manager', 'user')),
    is_active BOOLEAN DEFAULT TRUE,
    last_login TIMESTAMP,
    created_at TIMESTAMP DEFAULT NOW(),
    updated_at TIMESTAMP DEFAULT NOW()
);

-- Table des commandes
CREATE TABLE orders (
    id SERIAL PRIMARY KEY,
    order_number VARCHAR(50) UNIQUE NOT NULL,
    user_id INTEGER REFERENCES users(id) ON DELETE SET NULL,
    status VARCHAR(50) DEFAULT 'pending' CHECK (status IN ('pending', 'processing', 'shipped', 'delivered', 'cancelled')),
    total_amount DECIMAL(12, 2) NOT NULL DEFAULT 0,
    notes TEXT,
    created_at TIMESTAMP DEFAULT NOW(),
    updated_at TIMESTAMP DEFAULT NOW()
);

-- Table des items de commande
CREATE TABLE order_items (
    id SERIAL PRIMARY KEY,
    order_id INTEGER REFERENCES orders(id) ON DELETE CASCADE,
    product_id INTEGER REFERENCES products_v2(id) ON DELETE RESTRICT,
    quantity INTEGER NOT NULL CHECK (quantity > 0),
    unit_price DECIMAL(10, 2) NOT NULL,
    subtotal DECIMAL(12, 2) GENERATED ALWAYS AS (quantity * unit_price) STORED,
    created_at TIMESTAMP DEFAULT NOW()
);

-- Table des mouvements de stock
CREATE TABLE stock_movements (
    id SERIAL PRIMARY KEY,
    product_id INTEGER REFERENCES products_v2(id) ON DELETE CASCADE,
    movement_type VARCHAR(50) NOT NULL CHECK (movement_type IN ('in', 'out', 'adjustment')),
    quantity INTEGER NOT NULL,
    reference VARCHAR(100),
    notes TEXT,
    user_id INTEGER REFERENCES users(id) ON DELETE SET NULL,
    created_at TIMESTAMP DEFAULT NOW()
);
```

Vérifiez:

```sql
\dt
SELECT table_name FROM information_schema.tables WHERE table_schema = 'public';
```

==> **Ce qu'on a appris:**
- `SERIAL` = auto-incrément (1, 2, 3...)
- `PRIMARY KEY` = identifiant unique
- `REFERENCES` = clé étrangère (lien entre tables)
- `ON DELETE CASCADE` = supprime aussi les enfants
- `ON DELETE SET NULL` = met NULL si parent supprimé
- `ON DELETE RESTRICT` = empêche suppression si enfants existent
- `CHECK` = validation des valeurs
- `UNIQUE` = valeur unique dans toute la table
- `GENERATED ALWAYS AS` = colonne calculée automatiquement

-------------------------------------

## 3) Créer des index pour la performance

Dans cette section, on accélère les requêtes avec des index.

Dans psql, créez les index:

```sql
-- Index sur les clés étrangères (pour les JOINs)
CREATE INDEX idx_products_v2_supplier_id ON products_v2(supplier_id);
CREATE INDEX idx_orders_user_id ON orders(user_id);
CREATE INDEX idx_order_items_order_id ON order_items(order_id);
CREATE INDEX idx_order_items_product_id ON order_items(product_id);
CREATE INDEX idx_stock_movements_product_id ON stock_movements(product_id);

-- Index sur colonnes recherchées souvent
CREATE INDEX idx_products_v2_sku ON products_v2(sku);
CREATE INDEX idx_products_v2_category ON products_v2(category);
CREATE INDEX idx_orders_status ON orders(status);

-- Index composites (plusieurs colonnes)
CREATE INDEX idx_products_v2_active_category ON products_v2(is_active, category);
CREATE INDEX idx_orders_status_created ON orders(status, created_at);

-- Index partiel (seulement produits actifs)
CREATE INDEX idx_active_products ON products_v2(name) WHERE is_active = TRUE;
```

Listez les index:

```sql
\di
```

==> **Ce qu'on a appris:**
- Index = accélère SELECT mais ralentit INSERT/UPDATE
- Index sur clés étrangères = JOINs plus rapides
- Index composites = pour requêtes avec plusieurs WHERE
- Index partiels = pour filtres fréquents (économie espace)
- PostgreSQL crée automatiquement index sur PRIMARY KEY et UNIQUE

-------------------------------------

## 4) Insérer des données (INSERT)

Dans cette section, on ajoute des données dans les tables.

Insérez des fournisseurs:

```sql
-- Un seul fournisseur
INSERT INTO suppliers (name, contact_name, email, phone, city, country)
VALUES ('TechSupply Co', 'Jean Dupont', 'contact@techsupply.fr', '0123456789', 'Paris', 'France');

-- Plusieurs fournisseurs d'un coup
INSERT INTO suppliers (name, contact_name, email, city, country)
VALUES
    ('ElectroWorld', 'Marie Martin', 'info@electroworld.fr', 'Lyon', 'France'),
    ('GadgetPlus', 'Pierre Bernard', 'sales@gadgetplus.fr', 'Marseille', 'France'),
    ('ITDistrib', 'Sophie Dubois', 'contact@itdistrib.fr', 'Toulouse', 'France');
```

Insérez des produits avec RETURNING:

```sql
INSERT INTO products_v2 (name, sku, supplier_id, quantity, price, category)
VALUES
    ('Laptop Dell XPS 15', 'LAP-DEL-001', 1, 50, 1299.99, 'Computers'),
    ('Mouse Logitech MX', 'MOU-LOG-001', 2, 200, 79.99, 'Accessories'),
    ('Keyboard Mechanical', 'KEY-MEC-001', 2, 150, 129.99, 'Accessories'),
    ('Monitor 27"', 'MON-27-001', 3, 75, 399.99, 'Monitors')
RETURNING id, name, sku;
```

Insérez un utilisateur:

```sql
INSERT INTO users (username, email, password_hash, full_name, role)
VALUES ('admin', 'admin@stock.com', 'hash123', 'Admin User', 'admin');
```

Insérez depuis une autre table:

```sql
INSERT INTO stock_movements (product_id, movement_type, quantity, reference, user_id)
SELECT id, 'in', quantity, 'INITIAL_STOCK', 1
FROM products_v2;
```

==> **Ce qu'on a appris:**
- `INSERT INTO ... VALUES` = ajouter une ligne
- `VALUES (...), (...)` = plusieurs lignes en une requête (plus rapide)
- `RETURNING` = récupérer les données insérées (IDs générés)
- `INSERT INTO ... SELECT` = insérer depuis une autre requête

-------------------------------------

## 5) Lire les données (SELECT)

Dans cette section, on récupère les données avec SELECT.

Requêtes simples:

```sql
-- Tout
SELECT * FROM products_v2;

-- Colonnes spécifiques
SELECT id, name, sku, price FROM products_v2;

-- Avec conditions WHERE
SELECT name, quantity, price
FROM products_v2
WHERE quantity < 100 AND is_active = TRUE;

-- Recherche avec LIKE
SELECT name, sku
FROM products_v2
WHERE name LIKE '%Laptop%';

-- ILIKE = insensible à la casse (PostgreSQL)
SELECT name FROM products_v2 WHERE name ILIKE '%laptop%';
```

Tri et pagination:

```sql
-- ORDER BY
SELECT name, price, quantity
FROM products_v2
ORDER BY price DESC, quantity ASC;

-- LIMIT et OFFSET (pagination)
SELECT name, price
FROM products_v2
ORDER BY price DESC
LIMIT 10 OFFSET 0;  -- Page 1
-- LIMIT 10 OFFSET 10;  -- Page 2
```

Agrégations:

```sql
SELECT
    category,
    COUNT(*) as total_products,
    AVG(price) as avg_price,
    MIN(price) as min_price,
    MAX(price) as max_price,
    SUM(quantity) as total_quantity
FROM products_v2
WHERE is_active = TRUE
GROUP BY category
HAVING COUNT(*) > 1
ORDER BY total_products DESC;
```

==> **Ce qu'on a appris:**
- `WHERE` = filtrer les lignes
- `LIKE '%text%'` = recherche de motif (% = n'importe quoi)
- `ILIKE` = LIKE insensible à la casse (PostgreSQL)
- `ORDER BY` = tri (ASC ascendant, DESC descendant)
- `LIMIT` = limiter nombre de résultats
- `OFFSET` = sauter des résultats (pagination)
- `GROUP BY` = regrouper
- `HAVING` = filtrer après GROUP BY
- Fonctions: COUNT, AVG, MIN, MAX, SUM

-------------------------------------

## 6) Mettre à jour (UPDATE)

Dans cette section, on modifie les données existantes.

Updates simples:

```sql
-- UPDATE simple
UPDATE products_v2
SET quantity = 100
WHERE sku = 'LAP-DEL-001';

-- Plusieurs colonnes
UPDATE products_v2
SET
    quantity = quantity + 50,
    updated_at = NOW()
WHERE id = 1;

-- Avec RETURNING
UPDATE products_v2
SET price = price * 0.9  -- Réduction 10%
WHERE category = 'Computers'
RETURNING id, name, price;
```

UPDATE conditionnel:

```sql
-- Avec CASE
UPDATE products_v2
SET reorder_level = CASE
    WHEN category = 'Computers' THEN 5
    WHEN category = 'Accessories' THEN 20
    ELSE 10
END;

-- UPDATE depuis autre table
UPDATE products_v2 p
SET quantity = p.quantity - oi.quantity
FROM order_items oi
WHERE p.id = oi.product_id AND oi.order_id = 1;
```

==> **Ce qu'on a appris:**
- **TOUJOURS utiliser WHERE** sinon toutes les lignes changent
- `RETURNING` = voir ce qui a changé
- `CASE` = conditions dans UPDATE
- `quantity = quantity + 50` = incrémenter
- Toujours tester avec SELECT avant UPDATE massif

-------------------------------------

## 7) Supprimer (DELETE)

Dans cette section, on supprime des données.

Deletes avec conditions:

```sql
-- DELETE simple
DELETE FROM products_v2
WHERE is_active = FALSE AND quantity = 0;

-- Avec RETURNING
DELETE FROM products_v2
WHERE created_at < NOW() - INTERVAL '1 year'
RETURNING id, name, sku;

-- Avec sous-requête
DELETE FROM stock_movements
WHERE product_id IN (
    SELECT id FROM products_v2 WHERE is_active = FALSE
);
```

TRUNCATE:

```sql
-- TRUNCATE vide toute la table (plus rapide que DELETE)
TRUNCATE TABLE stock_movements;

-- Avec CASCADE (supprime aussi dans tables liées)
TRUNCATE TABLE orders CASCADE;
```

==> **Ce qu'on a appris:**
- **TOUJOURS utiliser WHERE** sinon toute la table disparaît
- `RETURNING` = voir ce qui est supprimé
- `ON DELETE CASCADE` supprime automatiquement les enfants
- `TRUNCATE` = plus rapide que DELETE mais pas de WHERE
- Faire un backup avant DELETE massif
- Tester avec SELECT d'abord

-------------------------------------

## 8) JOINs - Relier les tables

Dans cette section, on combine les données de plusieurs tables.

INNER JOIN:

```sql
-- Produits avec fournisseurs
SELECT
    p.name AS product_name,
    p.sku,
    p.price,
    s.name AS supplier_name,
    s.city AS supplier_city
FROM products_v2 p
INNER JOIN suppliers s ON p.supplier_id = s.id;

-- JOIN multiple tables
SELECT
    o.order_number,
    o.status,
    u.username,
    p.name AS product_name,
    oi.quantity,
    oi.unit_price,
    oi.subtotal
FROM orders o
INNER JOIN users u ON o.user_id = u.id
INNER JOIN order_items oi ON o.id = oi.order_id
INNER JOIN products_v2 p ON oi.product_id = p.id
WHERE o.status = 'processing'
ORDER BY o.created_at DESC;
```

LEFT JOIN:

```sql
-- Tous les produits même sans fournisseur
SELECT
    p.name AS product_name,
    p.sku,
    s.name AS supplier_name
FROM products_v2 p
LEFT JOIN suppliers s ON p.supplier_id = s.id;

-- Trouver produits sans fournisseur
SELECT
    p.id,
    p.name,
    p.sku
FROM products_v2 p
LEFT JOIN suppliers s ON p.supplier_id = s.id
WHERE s.id IS NULL;
```

==> **Ce qu'on a appris:**
- `INNER JOIN` = seulement lignes avec correspondance dans les 2 tables
- `LEFT JOIN` = toutes lignes de gauche + correspondances de droite
- `ON` = condition de jointure
- Alias (`p`, `s`) rendent requêtes lisibles
- `WHERE s.id IS NULL` trouve les orphelins

-------------------------------------

## 9) CTEs - Common Table Expressions

Dans cette section, on utilise WITH pour rendre les requêtes lisibles.

CTE simple:

```sql
-- Produits à réapprovisionner
WITH low_stock AS (
    SELECT
        id,
        name,
        sku,
        quantity,
        reorder_level
    FROM products_v2
    WHERE quantity <= reorder_level
)
SELECT * FROM low_stock ORDER BY quantity ASC;
```

CTE multiples:

```sql
WITH
supplier_stats AS (
    SELECT
        s.id,
        s.name,
        COUNT(p.id) AS product_count,
        AVG(p.price) AS avg_price
    FROM suppliers s
    LEFT JOIN products_v2 p ON s.id = p.supplier_id
    GROUP BY s.id, s.name
),
top_suppliers AS (
    SELECT *
    FROM supplier_stats
    WHERE product_count >= 2
    ORDER BY product_count DESC
    LIMIT 5
)
SELECT * FROM top_suppliers;
```

==> **Ce qu'on a appris:**
- `WITH` = créer table temporaire pour la requête
- CTEs rendent requêtes plus lisibles que sous-requêtes
- Plusieurs CTEs séparés par virgules
- CTEs peuvent être référencés plusieurs fois
- CTEs évalués une seule fois (optimisation)

-------------------------------------

## 10) Transactions - Garantir la cohérence

Dans cette section, on protège l'intégrité des données avec les transactions.

Transaction simple:

```sql
-- Démarrer
BEGIN;

-- Opérations
UPDATE products_v2 SET quantity = quantity - 10 WHERE id = 1;
INSERT INTO stock_movements (product_id, movement_type, quantity, reference)
VALUES (1, 'out', 10, 'ORDER-123');

-- Valider
COMMIT;

-- OU annuler
-- ROLLBACK;
```

Transaction de commande complète:

```sql
BEGIN;

-- 1. Créer commande
INSERT INTO orders (order_number, user_id, status, total_amount)
VALUES ('ORD-2024-001', 1, 'pending', 0)
RETURNING id;  -- Supposons id=1

-- 2. Ajouter items
INSERT INTO order_items (order_id, product_id, quantity, unit_price)
VALUES
    (1, 1, 2, 1299.99),
    (1, 2, 3, 79.99);

-- 3. Calculer total
UPDATE orders
SET total_amount = (
    SELECT SUM(subtotal) FROM order_items WHERE order_id = 1
)
WHERE id = 1;

-- 4. Déduire du stock
UPDATE products_v2 p
SET quantity = p.quantity - oi.quantity
FROM order_items oi
WHERE p.id = oi.product_id AND oi.order_id = 1;

-- Valider
COMMIT;
```

Savepoints:

```sql
BEGIN;

INSERT INTO suppliers (name, email) VALUES ('Supplier A', 'a@test.com');

-- Savepoint
SAVEPOINT after_supplier;

INSERT INTO products_v2 (name, sku, supplier_id, quantity, price)
VALUES ('Product X', 'PRD-X-001', 1, 100, 99.99);

-- Annuler depuis savepoint
ROLLBACK TO SAVEPOINT after_supplier;

-- L'insertion du fournisseur est toujours là
COMMIT;
```

==> **Ce qu'on a appris:**
- `BEGIN` démarre transaction
- `COMMIT` valide tout
- `ROLLBACK` annule tout
- Transaction = ACID (Atomique, Cohérente, Isolée, Durable)
- Tout réussit ou tout échoue ensemble
- `SAVEPOINT` = point de restauration partielle

-------------------------------------

## 11) Functions et Triggers

Dans cette section, on automatise avec des fonctions et déclencheurs.

Créez une fonction:

```sql
-- Fonction pour updated_at
CREATE OR REPLACE FUNCTION update_updated_at_column()
RETURNS TRIGGER AS $$
BEGIN
    NEW.updated_at = NOW();
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

-- Fonction de vérification stock
CREATE OR REPLACE FUNCTION check_stock_availability(
    p_product_id INTEGER,
    p_quantity INTEGER
)
RETURNS BOOLEAN AS $$
DECLARE
    v_current_stock INTEGER;
BEGIN
    SELECT quantity INTO v_current_stock
    FROM products_v2
    WHERE id = p_product_id;

    RETURN v_current_stock >= p_quantity;
END;
$$ LANGUAGE plpgsql;
```

Testez la fonction:

```sql
SELECT check_stock_availability(1, 10);
```

Créez des triggers:

```sql
-- Trigger pour updated_at automatique
CREATE TRIGGER update_products_v2_updated_at
    BEFORE UPDATE ON products_v2
    FOR EACH ROW
    EXECUTE FUNCTION update_updated_at_column();

CREATE TRIGGER update_suppliers_updated_at
    BEFORE UPDATE ON suppliers
    FOR EACH ROW
    EXECUTE FUNCTION update_updated_at_column();

-- Fonction trigger pour mouvements de stock
CREATE OR REPLACE FUNCTION log_stock_movement()
RETURNS TRIGGER AS $$
BEGIN
    IF (TG_OP = 'UPDATE') THEN
        IF (NEW.quantity != OLD.quantity) THEN
            INSERT INTO stock_movements (
                product_id,
                movement_type,
                quantity,
                reference
            )
            VALUES (
                NEW.id,
                CASE
                    WHEN NEW.quantity > OLD.quantity THEN 'in'
                    ELSE 'out'
                END,
                ABS(NEW.quantity - OLD.quantity),
                'AUTO_TRIGGER'
            );
        END IF;
    END IF;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

-- Trigger pour enregistrer changements stock
CREATE TRIGGER product_stock_change
    AFTER UPDATE ON products_v2
    FOR EACH ROW
    WHEN (OLD.quantity IS DISTINCT FROM NEW.quantity)
    EXECUTE FUNCTION log_stock_movement();
```

Testez:

```sql
UPDATE products_v2 SET quantity = 200 WHERE id = 1;
SELECT * FROM stock_movements;
```

==> **Ce qu'on a appris:**
- `CREATE FUNCTION` = créer fonction
- `plpgsql` = langage procédural PostgreSQL
- `TRIGGER` = s'exécute automatiquement sur INSERT/UPDATE/DELETE
- `BEFORE/AFTER` = quand le trigger s'exécute
- `NEW` et `OLD` = valeurs avant/après modification
- Triggers automatisent tâches répétitives

-------------------------------------

## 12) Optimisation avec EXPLAIN

Dans cette section, on analyse et optimise les requêtes.

EXPLAIN sans exécution:

```sql
EXPLAIN
SELECT p.name, s.name AS supplier
FROM products_v2 p
INNER JOIN suppliers s ON p.supplier_id = s.id
WHERE p.price > 500;
```

EXPLAIN ANALYZE avec exécution:

```sql
EXPLAIN ANALYZE
SELECT p.name, s.name AS supplier
FROM products_v2 p
INNER JOIN suppliers s ON p.supplier_id = s.id
WHERE p.price > 500;
```

Analyse complète:

```sql
EXPLAIN (ANALYZE, BUFFERS, VERBOSE)
SELECT
    o.order_number,
    COUNT(oi.id) AS item_count,
    SUM(oi.subtotal) AS total
FROM orders o
INNER JOIN order_items oi ON o.id = oi.order_id
WHERE o.created_at >= NOW() - INTERVAL '30 days'
GROUP BY o.id, o.order_number
ORDER BY total DESC
LIMIT 10;
```

Voir utilisation des index:

```sql
SELECT
    schemaname,
    tablename,
    indexname,
    idx_scan,
    idx_tup_read
FROM pg_stat_user_indexes
ORDER BY idx_scan DESC;
```

==> **Ce qu'on a appris:**
- `EXPLAIN` = montre plan d'exécution
- `ANALYZE` = exécute réellement la requête
- `Seq Scan` = scan séquentiel (lent sur grandes tables)
- `Index Scan` = utilise index (rapide)
- Le "cost" est une estimation
- Chercher opérations coûteuses dans plan
- Index sur WHERE, JOIN, ORDER BY

-------------------------------------

## 13) Backup et Restore

Dans cette section, on sauvegarde et restaure la base.

Faire un backup:

```bash
# Depuis le terminal (pas psql)
cd ~/Projet_02

# Backup complet
docker compose exec postgres pg_dump -U admin stockdb > backup_full.sql

# Backup d'une table
docker compose exec postgres pg_dump -U admin -t products_v2 stockdb > backup_products.sql

# Backup format compressé
docker compose exec postgres pg_dump -U admin -Fc stockdb > backup.dump
```

Restaurer:

```bash
# Restaurer SQL
cat backup_full.sql | docker compose exec -T postgres psql -U admin stockdb

# Restaurer dump compressé
docker compose exec -T postgres pg_restore -U admin -d stockdb < backup.dump

# Recréer base complètement
docker compose exec postgres dropdb -U admin stockdb
docker compose exec postgres createdb -U admin stockdb
cat backup_full.sql | docker compose exec -T postgres psql -U admin stockdb
```

Créer un script de backup automatique:

```bash
cat > ~/Projet_02/scripts/backup.sh << 'EOF'
#!/bin/bash
DATE=$(date +%Y%m%d_%H%M%S)
BACKUP_DIR=~/Projet_02/backups
mkdir -p $BACKUP_DIR

cd ~/Projet_02
docker compose exec postgres pg_dump -U admin stockdb > $BACKUP_DIR/backup_$DATE.sql

echo "Backup created: $BACKUP_DIR/backup_$DATE.sql"

# Garder seulement les 7 derniers backups
ls -t $BACKUP_DIR/backup_*.sql | tail -n +8 | xargs rm -f
EOF

chmod +x ~/Projet_02/scripts/backup.sh
```

Testez le backup:

```bash
~/Projet_02/scripts/backup.sh
ls -lh ~/Projet_02/backups/
```

==> **Ce qu'on a appris:**
- `pg_dump` = sauvegarder base de données
- `-t table` = sauvegarder une table
- `-Fc` = format compressé
- `pg_restore` = restaurer dump compressé
- Faire backups réguliers automatisés (cron)
- Toujours tester backups sur environnement dev

-------------------------------------

## Résumé des commandes essentielles

Connexion psql:
```bash
docker compose exec postgres psql -U admin -d stockdb
\l          # Lister bases
\dt         # Lister tables
\d table    # Décrire table
\q          # Quitter
```

SQL CRUD:
```sql
-- CREATE
INSERT INTO table (col1, col2) VALUES (val1, val2);

-- READ
SELECT * FROM table WHERE condition;

-- UPDATE
UPDATE table SET col1 = val1 WHERE condition;

-- DELETE
DELETE FROM table WHERE condition;
```

SQL Avancé:
```sql
-- JOINs
SELECT * FROM t1 INNER JOIN t2 ON t1.id = t2.t1_id;
SELECT * FROM t1 LEFT JOIN t2 ON t1.id = t2.t1_id;

-- Agrégations
SELECT category, COUNT(*), AVG(price)
FROM products_v2
GROUP BY category;

-- CTEs
WITH cte AS (SELECT ...) SELECT * FROM cte;

-- Transactions
BEGIN; ... COMMIT; -- ou ROLLBACK;
```

Backup:
```bash
pg_dump -U admin stockdb > backup.sql
cat backup.sql | psql -U admin stockdb
```

-------------------------------------

## Conclusion

Vous maîtrisez maintenant:
- ✅ PostgreSQL avec Docker
- ✅ Création de tables avec contraintes
- ✅ CRUD complet (INSERT, SELECT, UPDATE, DELETE)
- ✅ JOINs et relations entre tables
- ✅ CTEs pour requêtes lisibles
- ✅ Transactions pour intégrité des données
- ✅ Functions et Triggers pour automatisation
- ✅ Optimisation avec index et EXPLAIN
- ✅ Backup et restore automatisés

**Prochaine étape:** TP03 - .NET API Development où vous allez créer une API REST complète

**Votre projet maintenant:**
```
Projet_02/
├── docker-compose.yml
├── .env
├── README.md
├── services/
│   └── inventory-api/
│       ├── app.js
│       └── Dockerfile
├── database/
│   └── init.sql
├── scripts/
│   └── backup.sh
└── backups/
    └── backup_YYYYMMDD_HHMMSS.sql
```
