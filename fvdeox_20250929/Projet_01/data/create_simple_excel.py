#!/usr/bin/env python3
"""
Script simple pour créer un fichier Excel avec les données de test CSV
"""

import csv
import os
from datetime import datetime

try:
    from openpyxl import Workbook
    from openpyxl.styles import Font, PatternFill
    OPENPYXL_AVAILABLE = True
except ImportError:
    OPENPYXL_AVAILABLE = False
    print("⚠️  openpyxl non disponible, création de fichiers CSV uniquement")

def create_excel_from_csv():
    """Convertit les fichiers CSV en fichier Excel"""

    csv_files = {
        'Suppliers': 'suppliers_test_data.csv',
        'Products': 'products_test_data.csv',
        'Users': 'users_test_data.csv',
        'Orders': 'orders_test_data.csv',
        'OrderItems': 'order_items_test_data.csv'
    }

    if not OPENPYXL_AVAILABLE:
        print("📋 Fichiers CSV disponibles:")
        for sheet_name, csv_file in csv_files.items():
            if os.path.exists(csv_file):
                with open(csv_file, 'r', encoding='utf-8') as f:
                    reader = csv.reader(f)
                    lines = sum(1 for row in reader) - 1  # -1 pour l'en-tête
                    print(f"   ✅ {csv_file}: {lines} lignes")
        return None

    # Créer le fichier Excel
    wb = Workbook()
    wb.remove(wb.active)  # Supprimer la feuille par défaut

    # Style pour les en-têtes
    header_font = Font(bold=True, color="FFFFFF")
    header_fill = PatternFill(start_color="366092", end_color="366092", fill_type="solid")

    total_rows = 0

    for sheet_name, csv_file in csv_files.items():
        if not os.path.exists(csv_file):
            print(f"❌ Fichier {csv_file} non trouvé")
            continue

        # Créer une nouvelle feuille
        ws = wb.create_sheet(title=sheet_name)

        # Lire le fichier CSV
        with open(csv_file, 'r', encoding='utf-8') as f:
            reader = csv.reader(f)

            for row_num, row in enumerate(reader, 1):
                for col_num, value in enumerate(row, 1):
                    cell = ws.cell(row=row_num, column=col_num, value=value)

                    # Appliquer le style aux en-têtes
                    if row_num == 1:
                        cell.font = header_font
                        cell.fill = header_fill

        # Ajuster la largeur des colonnes
        for column in ws.columns:
            max_length = 0
            column_letter = column[0].column_letter
            for cell in column:
                try:
                    if len(str(cell.value)) > max_length:
                        max_length = len(str(cell.value))
                except:
                    pass
            adjusted_width = min(max_length + 2, 50)
            ws.column_dimensions[column_letter].width = adjusted_width

        rows_count = ws.max_row - 1  # -1 pour l'en-tête
        total_rows += rows_count
        print(f"✅ Feuille '{sheet_name}' créée avec {rows_count} lignes")

    # Sauvegarder le fichier
    excel_filename = f'stock_management_test_data_{datetime.now().strftime("%Y%m%d_%H%M%S")}.xlsx'
    wb.save(excel_filename)

    print(f"\n🎉 Fichier Excel créé: {excel_filename}")
    print(f"📊 Total: {len(wb.sheetnames)} feuilles")
    print(f"📈 Total des enregistrements: {total_rows}")

    return excel_filename

def list_available_data():
    """Liste les données disponibles"""
    print("📁 Fichiers de données disponibles dans le répertoire:")

    files = [f for f in os.listdir('.') if f.endswith('.csv')]

    for file in sorted(files):
        try:
            with open(file, 'r', encoding='utf-8') as f:
                reader = csv.reader(f)
                lines = sum(1 for row in reader) - 1  # -1 pour l'en-tête
                print(f"   📄 {file}: {lines} lignes")
        except Exception as e:
            print(f"   ❌ {file}: erreur ({e})")

if __name__ == "__main__":
    print("📊 Création de fichier Excel à partir des données CSV")
    print("=" * 60)

    # Lister les données disponibles
    list_available_data()
    print("\n" + "=" * 60)

    # Créer le fichier Excel
    excel_file = create_excel_from_csv()

    if excel_file:
        print("\n🎯 Le fichier Excel peut maintenant être utilisé pour:")
        print("   • Import de données en masse")
        print("   • Tests de l'application")
        print("   • Démonstrations")
        print("   • Streaming de données via RabbitMQ")
    else:
        print("\n💡 Utilisez les fichiers CSV directement pour les tests")
        print("   Installez openpyxl pour créer des fichiers Excel")