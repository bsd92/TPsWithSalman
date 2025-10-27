# 📋 Travaux Pratiques - Formation Gestion de Stock Multi-Services

## 🎯 Objectifs

Ces travaux pratiques vous permettront de **comprendre**, **tester** et **modifier** une architecture microservices complète avec streaming de données en temps réel. Le projet inclut désormais :
- ✅ **Backend API C# (.NET 8)** avec CRUD complet et 0 erreurs
- ✅ **API REST avec Swagger** pour documentation interactive
- ✅ **Système de streaming RabbitMQ** pour événements temps réel
- ✅ **Import/Export Excel** pour données de test massives
- ✅ **Cache Redis** avec invalidation intelligente
- ✅ **Base PostgreSQL** avec données de test enrichies

## ⚠️ **NOTES IMPORTANTES AVANT DE COMMENCER**

### 🛠️ **Prérequis techniques obligatoires :**
- **Docker Engine 20.10+** et **Docker Compose 2.0+** installés et fonctionnels
- **8GB de RAM minimum** (16GB recommandés pour les tests de charge)
- **10GB d'espace disque libre** pour les images et volumes Docker
- **Ports libres** : 5000, 5432, 6379, 5672, 15672
- **Git** installé pour cloner le repository

### 🚀 **Commandes de démarrage essentielles :**
```bash
# 1. Démarrer TOUS les services (obligatoire pour tous les TPs)
make start
# OU : docker-compose up -d --build

# 2. Vérifier que tous les services sont UP
make status
# OU : docker-compose ps

# 3. Importer les données de test Excel
make import-data
# OU : curl -X POST http://localhost:5000/api/datastreaming/import/all

# 4. Tester la connectivité complète
make api-test
# OU manuellement :
curl http://localhost:5000/api/health
curl http://localhost:5000/swagger  # Documentation API
curl http://localhost:15672  # RabbitMQ Management
```

### 📝 **Instructions générales :**
- **Travaillez dans l'ordre** : Les TPs sont progressifs, chaque TP s'appuie sur les précédents
- **Documentez vos réponses** : Notez les résultats de chaque test et commande
- **Utilisez les corrections** : Le fichier `corrections.md` contient les réponses détaillées
- **En cas de problème** : Consultez la section "Résolution de Problèmes" du README

### 🔧 **Commandes de maintenance courantes :**
```bash
# Redémarrer tous les services
make restart

# Voir les logs en temps réel
make logs

# Simuler streaming temps réel (5 minutes)
make stream-test

# Nettoyer et redémarrer (en cas de problème)
make clean && make start

# Arrêter tous les services
make stop

# Tests de santé complets
make health-check
```

### 🎓 **Conseils pour réussir :**
1. **Lisez attentivement** chaque consigne avant d'agir
2. **Testez systématiquement** vos modifications avec curl
3. **Observez les logs** pour comprendre les interactions entre services
4. **N'hésitez pas à expérimenter** au-delà des consignes
5. **Utilisez les corrections** pour valider vos réponses

---

1. **Prise en main du projet complet**
   Lancez tous les services avec `make start`, importez les données de test avec `make import-data`, et vérifiez l'architecture complète. L'API REST est sur :5000 avec documentation Swagger complète. Testez le streaming temps réel avec `make stream-demo` et vérifiez RabbitMQ Management sur :15672. Documentez l'état de chaque service avec `make status`.

2. **Exploration de l'API et système de streaming**
   Accédez à Swagger (http://localhost:5000/swagger) et testez les nouveaux endpoints de streaming dans DataStreamingController. Testez l'import Excel avec `/api/datastreaming/import/all`, la simulation temps réel avec `/api/datastreaming/stream/simulate`, et la publication d'événements avec `/api/datastreaming/test/publish`. Observez les événements RabbitMQ correspondants.

3. **Utilisation de Swagger pour tester l'API**
   L'interface Swagger sur :5000/swagger offre une documentation complète et interactive : testez les endpoints Products (CRUD complet), Suppliers, Orders, et Users. Explorez les schémas de données, testez les requêtes avec paramètres, et observez les réponses JSON. Utilisez Swagger pour tester l'ajustement de stock et les recherches avancées.

4. **Investigation du système de cache Redis avancé**
   Le cache Redis utilise maintenant des DTOs pour éviter les références circulaires et inclut l'invalidation intelligente. Analysez `backend/Services/CacheService.cs` et `backend/Services/MappingService.cs`. Testez avec `docker-compose exec redis redis-cli`, observez les clés `products:all`, `suppliers:all`, etc. avec leurs TTL de 15 minutes. Vérifiez l'invalidation automatique lors des opérations CRUD.

5. **Exploration du système de messaging RabbitMQ avancé**
   Accédez à RabbitMQ Management (http://localhost:15672) et explorez les nouvelles queues : `stock.events`, `stock.notifications`, `stock.alerts`. Analysez `backend/Services/RabbitMQService.cs` et `backend/Services/EventProcessingService.cs`. Testez les événements temps réel : créez un produit (déclenche low_stock si <10), modifiez une commande (met à jour le stock), et observez les alertes automatiques.

6. **Exploration de la base de données enrichie**
   Connectez-vous à PostgreSQL et explorez les nouvelles tables : `StockMovements`, `ActivityLogs`, `Alerts`. Les données sont importées depuis `data/suppliers_test_data.csv`, `data/products_test_data.csv`, `data/users_test_data.csv`. Analysez les relations étendues et les triggers automatiques pour les mouvements de stock. Vérifiez les données enrichies avec `SELECT * FROM "Products" LIMIT 5;`.

7. **Manipulation complète via Swagger et curl**
   Utilisez Swagger (:5000/swagger) pour tester la gestion complète : créez un produit avec ajustement automatique de stock, modifiez-le pour déclencher des alertes low_stock, supprimez-le et observez les événements RabbitMQ. Testez également avec curl pour l'ajustement manuel de stock et la recherche/filtrage avancé. Observez les événements dans RabbitMQ Management.

8. **Test du workflow complet des commandes avec événements**
   Utilisez Swagger pour tester le cycle complet : création commande → publication événement `order.created` → mise à jour automatique stock → génération `StockMovement` → alerte si stock faible. Observez les événements RabbitMQ en temps réel avec l'interface Management et vérifiez les calculs automatiques de montants totaux.

9. **Surveillance du streaming temps réel**
   Utilisez `make logs` pour surveiller les logs en temps réel. Démarrez la simulation avec `make stream-demo` et observez : événements EventProcessingService, invalidation cache automatique, publication vers queues spécialisées (`stock.events`, `stock.notifications`, `stock.alerts`). Documentez la séquence complète du streaming de données.

10. **Test de charge avec import Excel massif**
    Utilisez l'endpoint `/api/datastreaming/import/all` pour importer massivement les données depuis les fichiers Excel dans `data/`. Observez l'impact sur : performances PostgreSQL, saturation RabbitMQ avec centaines d'événements, évolution cache Redis. Mesurez les temps d'import et analysez les patterns de performance avec `make monitor`.

11. **Exploration des endpoints avancés existants**
    L'API inclut désormais des endpoints avancés : `GET /api/products/search`, `GET /api/products/low-stock`, `POST /api/products/{id}/adjust-stock`. Testez ces fonctionnalités via Swagger et curl. Analysez comment l'ajustement de stock déclenche automatiquement des événements RabbitMQ et met à jour les `StockMovements`.

12. **Optimisation du cache Redis avec DTOs**
    Le cache utilise désormais des DTOs optimisés dans `MappingService.cs` pour éviter les références circulaires. Analysez la différence entre `Product` (entité) et `ProductDto` (cache). Modifiez le TTL dans `ProductsController.cs` ligne 35, testez l'invalidation intelligente lors des CRUD, et mesurez l'amélioration des performances.

13. **Développement d'un client frontend personnalisé**
    Le backend API expose toutes les fonctionnalités via des endpoints REST documentés dans Swagger. Utilisez les réponses JSON pour développer votre propre client frontend (React, Vue, Angular, ou simple HTML/JS). Analysez les modèles de données dans Swagger, testez l'authentification, et implémentez la gestion d'état côté client.

14. **Tests avancés avec curl et jq**
    Utilisez curl et jq pour tester l'API de manière scriptée : `curl -s http://localhost:5000/api/products | jq '.[] | select(.stock < 10)'` pour filtrer les produits en stock faible. Créez des scripts bash pour automatiser les tests de l'API, la création de données, et la surveillance des événements RabbitMQ.

15. **Exploration des événements RabbitMQ enrichis**
    Le système RabbitMQ publie maintenant des événements enrichis vers des queues spécialisées. Analysez `EventProcessingService.cs` : événements `product.created` vers `stock.events`, alertes `low_stock`/`out_of_stock` vers `stock.alerts`, notifications vers `stock.notifications`. Testez la publication d'événements personnalisés avec `/api/datastreaming/test/publish`.

16. **Gestion avancée des fournisseurs avec métadonnees**
    L'API REST expose une gestion complète des fournisseurs avec métadonnees enrichies (adresse, téléphone, email, statut actif). Testez via Swagger l'ajout d'un fournisseur, la liaison automatique aux produits, et l'impact sur les événements `supplier.updated`. Vérifiez la validation des données et la gestion d'erreurs robuste au niveau de l'API.

17. **Création d'un endpoint personnalisé**
    Ajoutez votre propre endpoint à l'API : créez un `StatsController` avec une méthode `GetDashboardStats()` qui retourne les statistiques globales (nombre de produits, commandes, fournisseurs, valeur totale du stock). Utilisez Entity Framework pour les requêtes, testez avec Swagger, et documentez avec les attributs Swagger.

18. **Tests de performance et optimisation**
    Testez les performances de l'API avec des requêtes massives : utilisez Apache Bench (`ab -n 1000 -c 10 http://localhost:5000/api/products`) ou wrk pour mesurer le débit. Analysez l'impact du cache Redis, optimisez les requêtes Entity Framework avec `Include()`, et mesurez l'amélioration. Documentez les résultats avant/après optimisation.

19. **Test de la gestion d'erreurs API robuste**
    L'API implémente une gestion d'erreurs complète avec codes HTTP appropriés, messages d'erreur structurés, et logging. Testez en arrêtant des services (`docker-compose stop postgres`), en envoyant des données invalides, et en simulant des timeouts. Vérifiez que l'API retourne des erreurs 400/404/500 appropriées et des messages utiles.

20. **Optimisation des requêtes avec DTOs et projections**
    L'API utilise déjà des optimisations avancées : DTOs pour éviter over-fetching, projections Entity Framework, `Include()` spécifiques, mapping automatique via `MappingService.cs`. Analysez les logs EF avec `docker-compose logs api`, comparez les performances avant/après DTOs, et mesurez l'impact sur la sérialisation JSON.

21. **Exploration du système d'audit automatique**
    Le système inclut déjà un audit complet via `EventProcessingService.cs` et la table `ActivityLogs`. Chaque action utilisateur génère automatiquement des logs d'audit : création, modification, suppression, connexions. Analysez `RabbitMQBackgroundService.cs` qui consomme les événements en arrière-plan et testez la traçabilité complète.

22. **Tests de l'API avec PostMan et validation**
    L'API est déjà testée fonctionnellement avec 0 erreurs. Créez une collection PostMan pour tester tous les endpoints : CRUD products/suppliers/orders/users, endpoints de streaming, événements RabbitMQ. Testez les cas d'erreur : validation des données, authentification, limites de rate. Documentez les scénarios de test complets.

23. **Utilisation de la recherche et filtrage avancés**
    L'API supporte les paramètres de recherche avancés : `search`, `category`, `minPrice`, `maxPrice`. Testez via Swagger ou curl : `curl "http://localhost:5000/api/products/search?category=Electronics&minPrice=100"`. Testez les performances avec des datasets importants importés depuis Excel, et analysez l'optimisation des requêtes dans les logs Entity Framework.

24. **Exploration de l'historique et traçabilité**
    Le système enregistre automatiquement tous les changements : `StockMovements` pour les mouvements de stock, `ActivityLogs` pour les actions utilisateur, `Alerts` pour les événements critiques. Consultez l'historique via des requêtes SQL PostgreSQL, analysez les patterns de changements, et testez la traçabilité end-to-end en suivant un produit depuis sa création jusqu'à sa vente.

25. **Monitoring et métriques avec endpoints de santé**
    L'API expose des endpoints de monitoring : `/api/health` pour la santé globale, `/api/datastreaming/health` pour RabbitMQ, `/api/datastreaming/status` pour le statut du streaming. Testez ces endpoints avec curl, créez un script de monitoring qui vérifie périodiquement la santé, et analysez les performances. Utilisez `make api-test` pour des tests automatisés.

26. **Exploration de la sécurité et configuration CORS**
    L'API est configurée avec CORS pour permettre l'accès depuis différents clients, validation des données robuste, et gestion des erreurs. Analysez la configuration dans `Program.cs`, testez les headers CORS avec curl (`curl -H "Origin: http://localhost:3000" -I http://localhost:5000/api/products`), et implémentez l'authentification JWT pour sécuriser les endpoints sensibles. Documentez les bonnes pratiques de sécurité.

27. **Health checks et monitoring de production**
    Le système inclut des health checks complets pour PostgreSQL, Redis, RabbitMQ avec détails techniques et temps de réponse. Testez tous les scénarios : arrêt de services, timeouts, erreurs de connexion. Utilisez `make health-check` pour des vérifications automatisées et analysez comment ces métriques seraient utilisées en production avec Docker Swarm ou Kubernetes.

28. **Tests d'intégration avec simulation de charge**
    Le système est testé fonctionnellement avec 0 erreurs. Implémentez des tests de charge avec l'endpoint `/api/datastreaming/stream/simulate` pour simuler des mises à jour temps réel pendant plusieurs minutes. Mesurez les performances avec de gros volumes d'import Excel, testez la résilience avec des pannes simulées, et documentez les limites de performance.

29. **Notifications temps réel avec RabbitMQ et WebSockets**
    Le système utilise RabbitMQ pour les notifications temps réel : alertes stock faible, nouveaux produits, changements commandes. Surveillez les queues RabbitMQ Management pour voir les messages en temps réel. Implémentez un client WebSocket ou SignalR pour consommer ces événements côté frontend, et testez la scalabilité avec plusieurs consommateurs connectés simultanément.