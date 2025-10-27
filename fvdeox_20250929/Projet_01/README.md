# Système de Gestion de Stock Multi-Services

## Le Projet

**Qu'est-ce que c'est :** Application backend de gestion de stock avec API REST .NET 8, streaming RabbitMQ temps réel, cache Redis, et base PostgreSQL. Import/export Excel inclus.

**Ce qui marche :** API REST complète avec CRUD, streaming temps réel, 0 erreurs backend, données de test pré-chargées, documentation Swagger interactive.

## 🚀 Installation et Démarrage (Step-by-Step)

### Prérequis
- Docker 20.10+ et Docker Compose 2.0+
- 8GB RAM minimum
- 10GB d'espace disque libre
- Ports disponibles : 5000, 5432, 6380, 5672, 15672

### Étape 1 : Nettoyage complet (si installation précédente)

Si vous avez une installation précédente qui a échoué ou est incomplète, commencez par un nettoyage complet :

```bash
# Arrêter tous les conteneurs du projet
docker-compose down -v --remove-orphans

# Nettoyer tous les conteneurs arrêtés
docker container prune -f

# Nettoyer toutes les images non utilisées (optionnel mais recommandé)
docker image prune -a -f

# Nettoyer tous les volumes non utilisés (⚠️ supprime les données)
docker volume prune -f

# Nettoyer le cache de build (optionnel)
docker builder prune -a -f

# Libérer les ports système si nécessaire
# Si vous avez Redis/PostgreSQL installés localement :
pkill -f redis-server 2>/dev/null || true
pkill -f postgres 2>/dev/null || true
```

**⚠️ IMPORTANT** : Si les commandes `pkill` échouent avec "Operation not permitted", c'est normal. Les services Docker fonctionneront sur des ports alternatifs (Redis sur 6380 au lieu de 6379).

### Étape 2 : Cloner le projet (si pas déjà fait)

```bash
git clone https://github.com/codeur66/fvdeox_20250929.git
cd fvdeox_20250929
# Note: Les fichiers du projet sont dans Projet_01/
# Utilisez 'make' depuis la racine ou 'cd Projet_01' pour docker-compose
```

### Étape 3 : Vérifier l'environnement

```bash
# Vérifier que Docker fonctionne
docker --version
docker-compose --version
docker info

# Si Docker daemon n'est pas actif, démarrez-le :
# Linux : sudo systemctl start docker
# WSL2 : Démarrez Docker Desktop dans Windows
```

### Étape 4 : Démarrer tous les services

```bash
# Option 1 : Utiliser make (recommandé - fonctionne depuis la racine)
make start

# Option 2 : Utiliser docker-compose directement (depuis Projet_01/)
cd Projet_01 && docker-compose up -d --build
```

**Attendez 15-20 secondes** que tous les services démarrent complètement.

### Étape 5 : Vérifier l'état des services

```bash
# Vérifier que tous les conteneurs sont UP
make status
# OU
docker-compose ps

# Vérifier la santé de l'API
curl http://localhost:5000/api/health
# Résultat attendu : {"status":"healthy","timestamp":"..."}
```

**État attendu** : Tous les services doivent afficher `Up` :
```
fvdeox_20250929_api_1        Up      0.0.0.0:5000->5000/tcp
fvdeox_20250929_postgres_1   Up      0.0.0.0:5432->5432/tcp
fvdeox_20250929_rabbitmq_1   Up      0.0.0.0:5672->5672/tcp, 0.0.0.0:15672->15672/tcp
fvdeox_20250929_redis_1      Up      0.0.0.0:6380->6379/tcp
```

### Étape 6 : Accéder aux interfaces

- **API Swagger (documentation interactive)** : http://localhost:5000/swagger
- **API Health Check** : http://localhost:5000/api/health
- **RabbitMQ Management** : http://localhost:15672 (identifiants : guest/guest)

### Étape 7 : Tester l'API

```bash
# Test rapide de tous les endpoints principaux
make api-test

# Test manuel des endpoints
curl http://localhost:5000/api/products
curl http://localhost:5000/api/suppliers
curl http://localhost:5000/api/orders
```

### Étape 8 : Import des données de test

**IMPORTANT** : Avant le premier import, réinitialisez les séquences PostgreSQL pour éviter les problèmes d'IDs :

```bash
# Réinitialiser les séquences et nettoyer la base
docker exec $(docker-compose ps -q postgres) psql -U postgres -d StockManagement -c \
  "ALTER SEQUENCE suppliers_id_seq RESTART WITH 1;
   ALTER SEQUENCE users_id_seq RESTART WITH 1;
   ALTER SEQUENCE products_id_seq RESTART WITH 1;
   TRUNCATE TABLE suppliers CASCADE;
   TRUNCATE TABLE users CASCADE;"

# Puis importer les données
make import-data
```

**Résultat attendu** :
```
📥 Importation des fournisseurs...
✅ Succès: 15 fournisseurs

📥 Importation des produits...
✅ Succès: 50 produits

📥 Importation des utilisateurs...
✅ Succès: 20 utilisateurs

🎉 Importation terminée !
```

**Vérifier l'import** :
```bash
# Via API
curl http://localhost:5000/api/suppliers
curl http://localhost:5000/api/products
curl http://localhost:5000/api/users

# Via PostgreSQL directement
docker exec $(docker-compose ps -q postgres) psql -U postgres -d StockManagement -c \
  "SELECT 'Suppliers:' as type, COUNT(*) FROM suppliers
   UNION ALL SELECT 'Products:', COUNT(*) FROM products
   UNION ALL SELECT 'Users:', COUNT(*) FROM users;"
```

### 🎉 C'est prêt !

Votre API backend est maintenant opérationnelle. Consultez la documentation Swagger pour explorer tous les endpoints disponibles : http://localhost:5000/swagger

---

## Comment Travailler Dessus

1. **Démarrer le projet complet**
   ```bash
   make start                    # Démarre tous les services
   make import-data             # Importe les données Excel (suppliers, products, users)
   make status                  # Vérifie que tout est UP
   ```

2. **Accéder aux interfaces**
   - API Backend + Swagger : http://localhost:5000/swagger
   - API Health Check : http://localhost:5000/api/health
   - RabbitMQ Management : http://localhost:15672 (guest/guest)

3. **Tester le streaming temps réel**
   ```bash
   make stream-test             # Simule 5 minutes d'événements RabbitMQ
   curl -X POST http://localhost:5000/api/datastreaming/stream/simulate?durationMinutes=3
   ```

4. **Voir les logs en temps réel**
   ```bash
   make logs                    # Tous les services
   docker-compose logs -f api   # API seulement
   docker-compose logs -f rabbitmq  # RabbitMQ seulement
   ```

5. **Travailler sur l'API Backend**
   ```bash
   cd backend
   # Controllers : Controllers/ (ProductsController, DataStreamingController)
   # Services : Services/ (RabbitMQService, EventProcessingService, CacheService)
   # Models : Models/ (Product, Supplier, Order, User)
   docker-compose restart api   # Après modifications
   ```

6. **Modifier les données de test**
   ```bash
   # Fichiers dans data/ : suppliers_test_data.csv, products_test_data.csv, users_test_data.csv
   make import-data             # Réimporte après modifications
   ```

7. **Tester l'API manuellement**
   ```bash
   # Santé générale
   curl http://localhost:5000/api/health

   # Endpoints principaux
   curl http://localhost:5000/api/products
   curl http://localhost:5000/api/suppliers
   curl http://localhost:5000/api/orders
   curl http://localhost:5000/api/users

   # Streaming
   curl http://localhost:5000/api/datastreaming/status
   curl -X POST http://localhost:5000/api/datastreaming/import/all
   ```

8. **Tester RabbitMQ**
   ```bash
   # Interface web : http://localhost:15672 (guest/guest)
   # Voir les queues : stock.events, stock.notifications, stock.alerts
   # Publier événement test :
   curl -X POST http://localhost:5000/api/datastreaming/test/publish \
     -H "Content-Type: application/json" \
     -d '{"eventType":"test.event","data":{"message":"test"},"entityType":"Test"}'
   ```

9. **Accéder aux bases de données**
    ```bash
    # PostgreSQL
    docker-compose exec postgres psql -U postgres -d StockManagement
    # Redis
    docker-compose exec redis redis-cli
    # Voir les clés cache : KEYS products:*
    ```

## 🔧 Dépannage et Résolution de Problèmes

### ❌ Problème : Import de données échoue (0 succès)

**Symptômes** : Vous obtenez `✅ Succès: 0` lors de `make import-data`

**Causes corrigées dans cette version** :
1. ✅ Services Docker non démarrés
2. ✅ Parseur CSV qui ne gérait pas les champs avec guillemets et virgules
3. ✅ Mapping Entity Framework incorrect (colonnes PostgreSQL en lowercase)
4. ✅ Incompatibilité DateTime (UtcNow vs timestamp without time zone)
5. ✅ Répertoire /app/data manquant dans le conteneur
6. ✅ Import des utilisateurs absent du Makefile

**Solution complète** :

```bash
# 1. Vérifier que les services sont démarrés
make status
# Tous les services doivent être "Up"

# 2. Vérifier que l'API est accessible
curl http://localhost:5000/api/health
# Doit retourner : {"status":"healthy","timestamp":"..."}

# 3. Réinitialiser la base de données (IMPORTANT pour le premier import)
docker exec $(docker-compose ps -q postgres) psql -U postgres -d StockManagement -c \
  "ALTER SEQUENCE suppliers_id_seq RESTART WITH 1;
   ALTER SEQUENCE users_id_seq RESTART WITH 1;
   ALTER SEQUENCE products_id_seq RESTART WITH 1;
   TRUNCATE TABLE suppliers CASCADE;
   TRUNCATE TABLE users CASCADE;"

# 4. Lancer l'import
make import-data

# 5. Vérifier le résultat
docker exec $(docker-compose ps -q postgres) psql -U postgres -d StockManagement -c \
  "SELECT 'Suppliers' as entity, COUNT(*) FROM suppliers
   UNION ALL SELECT 'Products', COUNT(*) FROM products
   UNION ALL SELECT 'Users', COUNT(*) FROM users;"
```

**Résultat attendu après import** :
- 15 suppliers
- 50 products
- 20 users

### Problèmes d'Installation ou de Démarrage

#### 🚨 Les services ne démarrent pas

**Symptômes** : Erreurs lors de `make start` ou `docker-compose up`, conteneurs qui s'arrêtent immédiatement.

**Solution - Nettoyage complet et redémarrage** :
```bash
# 1. Arrêter tout proprement
docker-compose down -v --remove-orphans

# 2. Nettoyer complètement Docker
docker container prune -f
docker volume prune -f
docker network prune -f

# 3. Libérer les ports si nécessaire
pkill -f redis-server 2>/dev/null || true
pkill -f postgres 2>/dev/null || true

# 4. Attendre 5 secondes
sleep 5

# 5. Redémarrer
make start
```

#### 🚨 Erreur "port already in use" / "address already in use"

**Symptômes** : Message d'erreur indiquant qu'un port est déjà utilisé (5000, 5432, 6380, 5672, 15672).

**Solution** :
```bash
# Identifier les processus qui utilisent les ports
sudo lsof -i :5000 -i :5432 -i :6380 -i :5672 -i :15672

# Arrêter les conteneurs Docker qui utilisent ces ports
docker ps -q --filter "publish=5000" | xargs -r docker stop
docker ps -q --filter "publish=5432" | xargs -r docker stop
docker ps -q --filter "publish=6380" | xargs -r docker stop
docker ps -q --filter "publish=5672" | xargs -r docker stop
docker ps -q --filter "publish=15672" | xargs -r docker stop

# Redémarrer
docker-compose down && make start
```

#### 🚨 Erreur "Cannot connect to Docker daemon"

**Symptômes** : Docker n'est pas accessible.

**Solution** :
```bash
# Linux : Démarrer Docker
sudo systemctl start docker
sudo systemctl enable docker

# WSL2 : Démarrer Docker Desktop dans Windows
# Puis vérifier dans WSL :
docker info
```

#### 🚨 Installation corrompue / État incohérent

**Symptômes** : Comportement erratique, services qui démarrent puis s'arrêtent, erreurs de base de données.

**Solution - Nettoyage BRUTAL et réinstallation** :
```bash
# ⚠️ ATTENTION : Ceci supprime TOUT (données incluses)

# 1. Arrêter et supprimer tous les conteneurs du projet
docker-compose down -v --remove-orphans

# 2. Supprimer TOUS les conteneurs (même d'autres projets)
docker rm -f $(docker ps -aq) 2>/dev/null || true

# 3. Supprimer TOUTES les images (reconstruction complète)
docker rmi -f $(docker images -q) 2>/dev/null || true

# 4. Supprimer TOUS les volumes (⚠️ perte de données)
docker volume rm $(docker volume ls -q) 2>/dev/null || true

# 5. Supprimer TOUS les réseaux personnalisés
docker network prune -f

# 6. Nettoyer le système complet
docker system prune -a -f --volumes

# 7. Redémarrer Docker
sudo systemctl restart docker  # Linux
# OU redémarrer Docker Desktop sur Windows/Mac

# 8. Attendre 10 secondes
sleep 10

# 9. Reconstruire et redémarrer
make start
```

#### 🚨 Erreur "No space left on device"

**Symptômes** : Espace disque insuffisant.

**Solution** :
```bash
# Nettoyer les images et conteneurs inutilisés
docker system prune -a -f --volumes

# Vérifier l'espace libéré
df -h

# Si toujours insuffisant, libérer de l'espace disque manuellement
```

#### 🚨 Conteneur redémarre en boucle

**Symptômes** : Un conteneur redémarre continuellement (visible avec `docker-compose ps`).

**Solution** :
```bash
# Identifier le conteneur problématique
docker-compose ps

# Voir les logs du conteneur qui redémarre (exemple : api)
docker-compose logs --tail=100 api

# Solutions selon l'erreur :
# - Si erreur de connexion DB : attendre 30 secondes que PostgreSQL démarre
# - Si erreur de build : reconstruire sans cache
docker-compose build --no-cache
docker-compose up -d
```

### Script de Diagnostic Automatique

Si vous rencontrez des problèmes persistants, utilisez ce script de diagnostic :

```bash
#!/bin/bash
echo "=== DIAGNOSTIC DOCKER ==="
echo ""
echo "1. Version Docker :"
docker --version
docker-compose --version
echo ""
echo "2. État Docker :"
docker info 2>&1 | head -5
echo ""
echo "3. Conteneurs actifs :"
docker ps
echo ""
echo "4. Conteneurs du projet :"
docker-compose ps
echo ""
echo "5. Ports utilisés :"
sudo lsof -i :5000 -i :5432 -i :6380 -i :5672 -i :15672 2>/dev/null || echo "Aucun port occupé"
echo ""
echo "6. Espace disque :"
df -h | grep -E "Filesystem|/$"
echo ""
echo "7. Logs récents API :"
docker-compose logs --tail=20 api 2>/dev/null || echo "API non démarrée"
```

Sauvegardez ce script dans `diagnostic.sh`, rendez-le exécutable avec `chmod +x diagnostic.sh`, puis lancez-le avec `./diagnostic.sh`.

---

## Comment Débugger

10. **Problème : Services ne démarrent pas après installation**
    ```bash
    # Voir section "Dépannage et Résolution de Problèmes" ci-dessus
    # Pour un nettoyage rapide :
    docker-compose down -v && docker system prune -f && make start
    ```

11. **Problème : Erreurs API**
    ```bash
    docker-compose logs -f api   # Voir erreurs en temps réel
    curl http://localhost:5000/api/health  # Tester santé
    docker-compose restart api   # Redémarrer API
    ```

12. **Problème : RabbitMQ ne reçoit pas d'événements**
    ```bash
    docker-compose logs -f rabbitmq          # Logs RabbitMQ
    curl http://localhost:15672               # Interface web accessible ?
    docker-compose restart rabbitmq          # Redémarrer RabbitMQ
    ```

13. **Problème : Base de données PostgreSQL**
    ```bash
    docker-compose logs -f postgres          # Logs PostgreSQL
    docker-compose exec postgres psql -U postgres -c "\l"  # Lister bases
    docker-compose restart postgres          # Redémarrer DB
    ```

14. **Problème : Cache Redis**
    ```bash
    docker-compose exec redis redis-cli ping  # Test connexion (doit retourner PONG)
    docker-compose exec redis redis-cli KEYS "*"  # Voir clés stockées
    docker-compose restart redis              # Redémarrer cache
    ```

15. **Problème : Ports déjà utilisés**
    ```bash
    sudo lsof -i :5000 -i :5432 -i :6379 -i :5672 -i :15672  # Voir qui utilise les ports
    sudo kill -9 <PID>          # Tuer processus si nécessaire
    ```

16. **Diagnostic complet**
    ```bash
    make health-check            # Vérifie tout automatiquement
    docker stats                 # Utilisation ressources
    df -h                        # Espace disque
    free -h                      # Mémoire disponible
    ```

17. **Nettoyage d'urgence**
    ```bash
    docker-compose down -v --remove-orphans  # Arrête et supprime tout
    docker system prune -a                   # Nettoie Docker complètement
    make start                                # Redémarre proprement
    ```

18. **Collecter infos pour support**
    ```bash
    docker-compose ps > debug.txt            # État services
    docker-compose logs --tail=100 >> debug.txt  # Derniers logs
    docker --version >> debug.txt            # Version Docker
    uname -a >> debug.txt                     # Info système
    ```

## Commandes Makefile Disponibles

- `make start` - Démarre tous les services
- `make stop` - Arrête tous les services
- `make restart` - Redémarre tous les services
- `make status` - État des services
- `make logs` - Logs en temps réel
- `make clean` - Nettoie et supprime les données
- `make import-data` - Importe les données Excel
- `make stream-test` - Test streaming 5 minutes
- `make health-check` - Vérifie santé complète
- `make help` - Aide complète

## Services et Ports

- **API Backend** : 5000 (Swagger : /swagger)
- **RabbitMQ Management** : 15672 (guest/guest)
- **PostgreSQL** : 5432
- **Redis** : 6380 (mapped from internal 6379)