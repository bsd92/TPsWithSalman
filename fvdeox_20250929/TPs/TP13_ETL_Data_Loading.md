# TP13 : ETL & Data Loading
-------------------------------------

**Objectif:** Créer pipelines ETL pour charger données

**Durée:** 1 jour (7 heures)

**Prérequis:** TP01 à TP12 complétés

-------------------------------------

## 1) Concepts ETL

**Extract:** Extraire données sources (CSV, API, DB)
**Transform:** Nettoyer, valider, transformer
**Load:** Charger dans destination (DB, Data Warehouse)

==> **Ce qu'on a appris:**
- ETL = intégration données
- Batch vs streaming
- Data quality = crucial

-------------------------------------

## 2) ETL en Python

Vérifiez que Python3 est installé:

```bash
python3 --version
```

Si Python3 n'est pas installé:

```bash
# Sur Ubuntu/Debian
sudo apt update && sudo apt install -y python3 python3-venv python3-pip

# Vérifier
python3 --version
pip3 --version
```

Créez l'environnement Python:

```bash
mkdir ~/Projet_02/etl
cd ~/Projet_02/etl

python3 -m venv venv
source venv/bin/activate
pip install pandas psycopg2-binary requests
```

```python
# etl_products.py
import pandas as pd
import psycopg2
from datetime import datetime

def extract_csv(file_path):
    """Extract from CSV"""
    df = pd.read_csv(file_path)
    print(f"Extracted {len(df)} rows")
    return df

def transform(df):
    """Transform data"""
    # Clean
    df = df.dropna(subset=['Name', 'SKU'])
    
    # Validate
    df = df[df['Price'] > 0]
    df = df[df['Quantity'] >= 0]
    
    # Add columns
    df['LoadedAt'] = datetime.now()
    
    print(f"Transformed to {len(df)} rows")
    return df

def load_postgres(df):
    """Load to PostgreSQL"""
    conn = psycopg2.connect(
        host='localhost',
        database='stockdb',
        user='admin',
        password='secret123'
    )
    
    cur = conn.cursor()
    
    for _, row in df.iterrows():
        cur.execute("""
            INSERT INTO products (name, sku, quantity, price, category)
            VALUES (%s, %s, %s, %s, %s)
            ON CONFLICT (sku) DO UPDATE
            SET quantity = EXCLUDED.quantity,
                price = EXCLUDED.price
        """, (row['Name'], row['SKU'], row['Quantity'], row['Price'], row['Category']))
    
    conn.commit()
    print(f"Loaded {len(df)} rows")
    cur.close()
    conn.close()

# Run ETL
if __name__ == '__main__':
    df = extract_csv('../data/products.csv')
    df = transform(df)
    load_postgres(df)
    print("ETL completed!")
```

==> **Ce qu'on a appris:**
- Pandas = manipulation données
- Extract = lire CSV
- Transform = nettoyer, valider
- Load = insérer en DB
- ON CONFLICT = upsert (update or insert)

-------------------------------------

## 3) ETL avec Apache Airflow

```bash
# docker-compose.yml
  airflow:
    image: apache/airflow:latest
    environment:
      - AIRFLOW__CORE__EXECUTOR=LocalExecutor
      - AIRFLOW__DATABASE__SQL_ALCHEMY_CONN=postgresql+psycopg2://admin:secret@postgres/airflow
    ports:
      - "8081:8080"
```

```python
# dags/product_etl_dag.py
from airflow import DAG
from airflow.operators.python import PythonOperator
from datetime import datetime

def extract_task():
    # Extract logic
    pass

def transform_task():
    # Transform logic
    pass

def load_task():
    # Load logic
    pass

with DAG(
    'product_etl',
    start_date=datetime(2024, 1, 1),
    schedule_interval='0 2 * * *',  # 2 AM daily
    catchup=False
) as dag:
    
    extract = PythonOperator(task_id='extract', python_callable=extract_task)
    transform = PythonOperator(task_id='transform', python_callable=transform_task)
    load = PythonOperator(task_id='load', python_callable=load_task)
    
    extract >> transform >> load
```

==> **Ce qu'on a appris:**
- Airflow = orchestration ETL
- DAG = Directed Acyclic Graph
- schedule_interval = cron
- Dependencies = extract >> transform >> load

-------------------------------------

## Résumé

Vous maîtrisez maintenant:
- ✅ Concepts ETL
- ✅ Python Pandas pour transform
- ✅ Psycopg2 pour PostgreSQL
- ✅ Apache Airflow pour orchestration
- ✅ Scheduling avec cron
- ✅ Error handling et logging

**Prochaine étape:** TP14 - Ansible
