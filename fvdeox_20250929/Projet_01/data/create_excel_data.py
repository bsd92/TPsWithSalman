#!/usr/bin/env python3
"""
Script pour créer un fichier Excel complet avec toutes les données de test
pour le système de gestion de stock avec streaming RabbitMQ
"""

import pandas as pd
from datetime import datetime, timedelta
import random
import os

def create_comprehensive_excel():
    """Crée un fichier Excel avec toutes les données de test"""

    # Dictionnaire pour stocker tous les DataFrames
    data_sheets = {}

    # Charger les données CSV existantes
    csv_files = {
        'Suppliers': 'suppliers_test_data.csv',
        'Products': 'products_test_data.csv',
        'Users': 'users_test_data.csv',
        'Orders': 'orders_test_data.csv',
        'OrderItems': 'order_items_test_data.csv'
    }

    # Charger chaque fichier CSV
    for sheet_name, csv_file in csv_files.items():
        try:
            df = pd.read_csv(csv_file)
            data_sheets[sheet_name] = df
            print(f"✅ Chargé {csv_file}: {len(df)} lignes")
        except FileNotFoundError:
            print(f"❌ Fichier {csv_file} non trouvé")

    # Créer des données supplémentaires pour le streaming

    # 1. Mouvements de stock (pour le streaming temps réel)
    stock_movements = []
    movement_id = 1

    for i in range(200):  # 200 mouvements de stock
        movement = {
            'id': movement_id,
            'product_id': random.randint(1, 50),
            'movement_type': random.choice(['IN', 'OUT', 'ADJUSTMENT', 'TRANSFER']),
            'quantity': random.randint(-50, 100),
            'reference_type': random.choice(['ORDER', 'ADJUSTMENT', 'TRANSFER', 'RETURN']),
            'reference_id': random.randint(1, 30),
            'reason': random.choice([
                'Réception commande fournisseur',
                'Vente client',
                'Ajustement inventaire',
                'Transfert entrepôt',
                'Retour client',
                'Produit défectueux',
                'Correction erreur',
                'Réapprovisionnement'
            ]),
            'created_by': random.randint(1, 20),
            'created_at': (datetime.now() - timedelta(days=random.randint(0, 30))).strftime('%Y-%m-%d %H:%M:%S')
        }
        stock_movements.append(movement)
        movement_id += 1

    data_sheets['StockMovements'] = pd.DataFrame(stock_movements)

    # 2. Alertes système (pour notifications temps réel)
    alerts = []
    alert_id = 1

    for i in range(100):  # 100 alertes
        alert = {
            'id': alert_id,
            'type': random.choice(['LOW_STOCK', 'OUT_OF_STOCK', 'OVERSTOCK', 'EXPIRED', 'PRICE_CHANGE']),
            'severity': random.choice(['INFO', 'WARNING', 'CRITICAL']),
            'product_id': random.randint(1, 50),
            'message': random.choice([
                'Stock faible détecté',
                'Produit en rupture de stock',
                'Surstock important',
                'Produit proche de l\'expiration',
                'Changement de prix significatif',
                'Fournisseur en retard',
                'Commande annulée'
            ]),
            'is_read': random.choice([True, False]),
            'created_at': (datetime.now() - timedelta(days=random.randint(0, 7))).strftime('%Y-%m-%d %H:%M:%S')
        }
        alerts.append(alert)
        alert_id += 1

    data_sheets['Alerts'] = pd.DataFrame(alerts)

    # 3. Configuration système
    config = [
        {'key': 'LOW_STOCK_THRESHOLD', 'value': '10', 'description': 'Seuil d\'alerte stock faible'},
        {'key': 'CURRENCY', 'value': 'EUR', 'description': 'Devise par défaut'},
        {'key': 'VAT_RATE', 'value': '20.0', 'description': 'Taux de TVA (%)'},
        {'key': 'AUTO_REORDER', 'value': 'true', 'description': 'Réapprovisionnement automatique'},
        {'key': 'NOTIFICATION_EMAIL', 'value': 'admin@fvde.com', 'description': 'Email pour notifications'},
        {'key': 'BACKUP_FREQUENCY', 'value': 'daily', 'description': 'Fréquence des sauvegardes'},
        {'key': 'SESSION_TIMEOUT', 'value': '3600', 'description': 'Timeout session (secondes)'},
        {'key': 'MAX_UPLOAD_SIZE', 'value': '10485760', 'description': 'Taille max upload (bytes)'}
    ]

    data_sheets['SystemConfig'] = pd.DataFrame(config)

    # 4. Logs d'activité (pour audit)
    activity_logs = []
    log_id = 1

    actions = [
        'CREATE_PRODUCT', 'UPDATE_PRODUCT', 'DELETE_PRODUCT',
        'CREATE_ORDER', 'UPDATE_ORDER', 'DELETE_ORDER',
        'CREATE_SUPPLIER', 'UPDATE_SUPPLIER', 'DELETE_SUPPLIER',
        'LOGIN', 'LOGOUT', 'CHANGE_PASSWORD',
        'STOCK_ADJUSTMENT', 'EXPORT_DATA', 'IMPORT_DATA'
    ]

    for i in range(500):  # 500 logs d'activité
        log = {
            'id': log_id,
            'user_id': random.randint(1, 20),
            'action': random.choice(actions),
            'entity_type': random.choice(['Product', 'Order', 'Supplier', 'User', 'System']),
            'entity_id': random.randint(1, 100),
            'ip_address': f"192.168.1.{random.randint(1, 254)}",
            'user_agent': 'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36',
            'created_at': (datetime.now() - timedelta(days=random.randint(0, 30))).strftime('%Y-%m-%d %H:%M:%S')
        }
        activity_logs.append(log)
        log_id += 1

    data_sheets['ActivityLogs'] = pd.DataFrame(activity_logs)

    # 5. Catégories de produits
    categories = [
        {'id': 1, 'name': 'Informatique', 'description': 'Matériel et logiciels informatiques', 'parent_id': None},
        {'id': 2, 'name': 'Téléphonie', 'description': 'Smartphones et accessoires', 'parent_id': 1},
        {'id': 3, 'name': 'Écologie', 'description': 'Produits écologiques et durables', 'parent_id': None},
        {'id': 4, 'name': 'Mécanique', 'description': 'Pièces et composants mécaniques', 'parent_id': None},
        {'id': 5, 'name': 'Électronique', 'description': 'Composants électroniques', 'parent_id': 1},
        {'id': 6, 'name': 'Bureau', 'description': 'Fournitures de bureau', 'parent_id': None},
        {'id': 7, 'name': 'Alimentaire', 'description': 'Produits alimentaires', 'parent_id': None},
        {'id': 8, 'name': 'Construction', 'description': 'Matériaux de construction', 'parent_id': None},
        {'id': 9, 'name': 'Outillage', 'description': 'Outils professionnels', 'parent_id': 8},
        {'id': 10, 'name': 'Sécurité', 'description': 'Équipements de sécurité', 'parent_id': None},
        {'id': 11, 'name': 'Textile', 'description': 'Vêtements et textiles', 'parent_id': None},
        {'id': 12, 'name': 'Chimie', 'description': 'Produits chimiques', 'parent_id': None},
        {'id': 13, 'name': 'Automobile', 'description': 'Pièces automobiles', 'parent_id': None},
        {'id': 14, 'name': 'Réseau', 'description': 'Équipements réseau', 'parent_id': 1},
        {'id': 15, 'name': 'Sport', 'description': 'Articles de sport', 'parent_id': None},
        {'id': 16, 'name': 'Fitness', 'description': 'Équipements de fitness', 'parent_id': 15},
        {'id': 17, 'name': 'Médical', 'description': 'Matériel médical', 'parent_id': None},
        {'id': 18, 'name': 'Énergie', 'description': 'Solutions énergétiques', 'parent_id': None}
    ]

    data_sheets['Categories'] = pd.DataFrame(categories)

    # Sauvegarder dans un fichier Excel
    excel_filename = f'stock_management_test_data_{datetime.now().strftime("%Y%m%d_%H%M%S")}.xlsx'

    with pd.ExcelWriter(excel_filename, engine='openpyxl') as writer:
        for sheet_name, df in data_sheets.items():
            df.to_excel(writer, sheet_name=sheet_name, index=False)
            print(f"✅ Feuille '{sheet_name}' créée avec {len(df)} lignes")

    print(f"\n🎉 Fichier Excel créé: {excel_filename}")
    print(f"📊 Total: {len(data_sheets)} feuilles de données")
    print(f"📈 Total des enregistrements: {sum(len(df) for df in data_sheets.values())}")

    return excel_filename

def create_streaming_data():
    """Crée des données spécifiques pour tester le streaming RabbitMQ"""

    # Données de test pour streaming en temps réel
    streaming_events = []

    # Générer des événements de streaming
    event_types = [
        'product.created', 'product.updated', 'product.deleted',
        'order.created', 'order.updated', 'order.status_changed',
        'stock.adjusted', 'stock.low_threshold', 'stock.out_of_stock',
        'supplier.created', 'supplier.updated',
        'user.login', 'user.logout', 'user.created'
    ]

    for i in range(1000):  # 1000 événements de streaming
        event = {
            'id': i + 1,
            'event_type': random.choice(event_types),
            'entity_id': random.randint(1, 100),
            'payload': f'{{"data": "test_data_{i}", "timestamp": "{datetime.now().isoformat()}"}}',
            'routing_key': random.choice(event_types).replace('.', '_'),
            'priority': random.randint(1, 5),
            'retry_count': random.randint(0, 3),
            'created_at': (datetime.now() - timedelta(minutes=random.randint(0, 1440))).strftime('%Y-%m-%d %H:%M:%S')
        }
        streaming_events.append(event)

    # Sauvegarder les événements de streaming
    streaming_df = pd.DataFrame(streaming_events)
    streaming_filename = f'streaming_events_{datetime.now().strftime("%Y%m%d_%H%M%S")}.csv'
    streaming_df.to_csv(streaming_filename, index=False)

    print(f"🔄 Données de streaming créées: {streaming_filename}")
    print(f"📊 {len(streaming_events)} événements générés")

    return streaming_filename

if __name__ == "__main__":
    print("🚀 Création des données de test pour le système de gestion de stock")
    print("=" * 60)

    try:
        # Créer le fichier Excel principal
        excel_file = create_comprehensive_excel()

        print("\n" + "=" * 60)

        # Créer les données de streaming
        streaming_file = create_streaming_data()

        print("\n" + "=" * 60)
        print("✅ Tous les fichiers de données ont été créés avec succès!")
        print(f"📁 Fichier Excel principal: {excel_file}")
        print(f"📁 Fichier événements streaming: {streaming_file}")
        print("\n🎯 Ces données peuvent maintenant être utilisées pour:")
        print("   • Tester l'importation de données")
        print("   • Alimenter la base de données")
        print("   • Tester le streaming RabbitMQ")
        print("   • Valider les fonctionnalités CRUD")
        print("   • Tests de performance")

    except Exception as e:
        print(f"❌ Erreur lors de la création des données: {e}")
        import traceback
        traceback.print_exc()