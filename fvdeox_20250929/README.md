# Système de Gestion de Stock Multi-Services

## Structure du Projet

Ce dépôt contient un système de gestion de stock avec architecture multi-services.

### Organisation des Fichiers

```
fvdeox_20250929/
├── .gitignore              # Configuration Git (racine)
├── .claude/                # Configuration Claude Code (racine)
├── .idea/                  # Configuration IDE (racine)
├── Makefile                # Makefile de redirection vers Projet_01
├── README.md               # Ce fichier
└── Projet_01/              # PROJET PRINCIPAL
    ├── backend/            # API Backend .NET 8
    ├── data/               # Données de test (CSV, Excel)
    ├── database/           # Scripts SQL d'initialisation
    ├── scripts/            # Scripts utilitaires
    ├── docker-compose.yml  # Configuration Docker
    ├── Makefile            # Commandes Make du projet
    ├── README.md           # Documentation complète
    └── TP.md               # Travaux pratiques
```

## Démarrage Rapide

### Depuis la racine (recommandé)
```bash
make help        # Afficher l'aide
make start       # Démarrer tous les services
make status      # Vérifier l'état des services
make import-data # Importer les données de test
```

Le Makefile à la racine redirige automatiquement toutes les commandes vers `Projet_01/`.

### Depuis Projet_01/
```bash
cd Projet_01
make help        # Afficher l'aide
make start       # Démarrer tous les services
```

### Avec Docker Compose directement
```bash
cd Projet_01
docker-compose up -d --build
```

## Documentation Complète

Pour la documentation complète du projet, consultez :
- **[Projet_01/README.md](Projet_01/README.md)** - Documentation principale et guide d'installation
- **[Projet_01/TP.md](Projet_01/TP.md)** - Travaux pratiques et exercices

## Services Disponibles

Une fois démarré, le projet expose les services suivants :
- **API Backend** : http://localhost:5000
- **Swagger UI** : http://localhost:5000/swagger
- **RabbitMQ Management** : http://localhost:15672 (guest/guest)
- **PostgreSQL** : localhost:5432
- **Redis** : localhost:6380

## Support

Pour toute question ou problème :
1. Consultez la section "Dépannage" dans [Projet_01/README.md](Projet_01/README.md)
2. Vérifiez l'état des services avec `make status`
3. Consultez les logs avec `make logs`
