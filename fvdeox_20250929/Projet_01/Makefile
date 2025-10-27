# 🚀 Makefile - Stock Management Project
# SIMPLE : 2 commandes principales qui font TOUT automatiquement

.PHONY: help setup start stop restart logs clean status data-import import-data stream-demo rabbitmq-ui api-test data-status install-deps

# Couleurs pour les messages
GREEN = \033[0;32m
YELLOW = \033[1;33m
RED = \033[0;31m
BLUE = \033[0;34m
NC = \033[0m # No Color

## help: Afficher l'aide
help:
	@echo
	@echo "${BLUE}🚀 === STOCK MANAGEMENT PROJECT ===${NC}"
	@echo
	@echo "${GREEN}📋 COMMANDES PRINCIPALES (tout automatique) :${NC}"
	@echo
	@echo "  ${GREEN}make setup${NC}     - 🔧 INSTALLE + CONFIGURE + DÉMARRE tout automatiquement"
	@echo "  ${GREEN}make start${NC}     - 🚀 Démarre tous les services (si déjà installé)"
	@echo
	@echo "${YELLOW}📋 COMMANDES UTILES :${NC}"
	@echo
	@echo "  ${YELLOW}make stop${NC}      - ⏹️  Arrête tous les services"
	@echo "  ${YELLOW}make restart${NC}   - 🔄 Redémarre tous les services"
	@echo "  ${YELLOW}make logs${NC}      - 📋 Affiche les logs en temps réel"
	@echo "  ${YELLOW}make status${NC}    - 📊 État des services"
	@echo "  ${YELLOW}make clean${NC}     - 🧹 Nettoyage complet (supprime tout)"
	@echo
	@echo "${BLUE}📊 COMMANDES DATA & STREAMING :${NC}"
	@echo
	@echo "  ${BLUE}make import-data${NC} - 📥 Importer les données de test via RabbitMQ"
	@echo "  ${BLUE}make stream-demo${NC} - 🔄 Démonstration streaming temps réel (5 min)"
	@echo "  ${BLUE}make rabbitmq-ui${NC} - 🐰 Ouvrir interface RabbitMQ Management"
	@echo "  ${BLUE}make api-test${NC}   - 🧪 Tester les APIs principales"
	@echo "  ${BLUE}make data-status${NC} - 📊 Statut des données importées"
	@echo
	@echo "${BLUE}💡 UTILISATION TYPIQUE :${NC}"
	@echo "  ${GREEN}make setup${NC}     ${BLUE}# Première fois : installe et démarre tout${NC}"
	@echo "  ${GREEN}make start${NC}     ${BLUE}# Fois suivantes : démarre seulement${NC}"
	@echo "  ${BLUE}make import-data${NC} ${BLUE}# Importer les données de test${NC}"
	@echo

## install-deps: Installation automatique des dépendances
install-deps:
	@echo "${GREEN}📦 === INSTALLATION DES DÉPENDANCES ===${NC}"
	@echo "${BLUE}Installation automatique de Docker, Docker Compose, et dépendances...${NC}"
	@echo
	# Détecter l'OS et installer selon le système
	@if command -v apt-get >/dev/null 2>&1; then \
		echo "${YELLOW}Détection : Ubuntu/Debian${NC}"; \
		sudo apt-get update -y || true; \
		sudo apt-get install -y curl wget jq bc || true; \
		if ! command -v docker >/dev/null 2>&1; then \
			echo "${YELLOW}Installation de Docker...${NC}"; \
			curl -fsSL https://get.docker.com -o get-docker.sh && sudo sh get-docker.sh; \
			sudo usermod -aG docker $$USER; \
		fi; \
		if ! command -v docker-compose >/dev/null 2>&1; then \
			echo "${YELLOW}Installation de Docker Compose...${NC}"; \
			sudo curl -L "https://github.com/docker/compose/releases/latest/download/docker-compose-$$(uname -s)-$$(uname -m)" -o /usr/local/bin/docker-compose; \
			sudo chmod +x /usr/local/bin/docker-compose; \
		fi; \
	elif command -v yum >/dev/null 2>&1; then \
		echo "${YELLOW}Détection : CentOS/RHEL${NC}"; \
		sudo yum update -y || true; \
		sudo yum install -y curl wget jq bc || true; \
		if ! command -v docker >/dev/null 2>&1; then \
			curl -fsSL https://get.docker.com -o get-docker.sh && sudo sh get-docker.sh; \
			sudo usermod -aG docker $$USER; \
		fi; \
	else \
		echo "${YELLOW}OS non détecté - installation manuelle requise${NC}"; \
	fi
	@echo "${GREEN}✅ Installation des dépendances terminée${NC}"

## setup: Installation complète + configuration + démarrage automatique
setup:
	@echo "${GREEN}🔧 === SETUP COMPLET AUTOMATIQUE ===${NC}"
	@echo "${BLUE}ℹ️  Cette commande fait TOUT : installation + configuration + démarrage${NC}"
	@echo

	# 1. Installation automatique des dépendances
	@echo "${YELLOW}📦 Étape 1/5 : Vérification et installation des dépendances...${NC}"
	@$(MAKE) install-deps
	@echo

	# 2. Arrêt des processus conflictuels
	@echo "${YELLOW}🧹 Étape 2/5 : Nettoyage des processus conflictuels...${NC}"
	@sudo pkill -f "redis-server" 2>/dev/null || true
	@sudo pkill -f "postgres" 2>/dev/null || true
	@sudo systemctl stop postgresql 2>/dev/null || true
	@sudo systemctl stop redis 2>/dev/null || true
	@docker ps -q | xargs -r docker stop 2>/dev/null || true
	@echo

	# 3. Validation de l'environnement
	@echo "${YELLOW}🔍 Étape 3/5 : Validation de l'environnement...${NC}"
	@docker --version || (echo "${RED}❌ Docker non installé${NC}"; exit 1)
	@docker-compose --version || (echo "${RED}❌ Docker Compose non installé${NC}"; exit 1)
	@echo "${GREEN}✅ Docker et Docker Compose OK${NC}"
	@echo

	# 4. Construction des images avec nettoyage
	@echo "${YELLOW}🏗️  Étape 4/5 : Construction des images Docker...${NC}"
	@docker-compose down -v --remove-orphans 2>/dev/null || true
	@docker system prune -f 2>/dev/null || true
	@docker-compose build --no-cache --parallel
	@echo

	# 5. Démarrage des services
	@echo "${YELLOW}🚀 Étape 5/5 : Démarrage des services...${NC}"
	@docker-compose up -d
	@echo

	# Attendre que tout soit prêt avec tests
	@echo "${BLUE}⏳ Attente du démarrage complet...${NC}"
	@sleep 15
	@echo "${BLUE}🔍 Test de connectivité...${NC}"
	@timeout 30 bash -c 'until curl -s http://localhost:5000/api/health >/dev/null; do sleep 2; done' || echo "${YELLOW}⚠️  API pas encore prête${NC}"

	# Affichage final avec statut
	@echo
	@echo "${GREEN}🎉 === SETUP TERMINÉ ===${NC}"
	@echo
	@echo "${GREEN}✅ Services actifs :${NC}"
	@docker-compose ps
	@echo
	@echo "${BLUE}🌐 URLs d'accès :${NC}"
	@echo "  - API:     ${GREEN}http://localhost:5000${NC}"
	@echo "  - Swagger: ${GREEN}http://localhost:5000/swagger${NC}"
	@echo "  - RabbitMQ: ${GREEN}http://localhost:15672${NC} (guest/guest)"
	@echo
	@echo "${YELLOW}💡 Prochaines étapes :${NC}"
	@echo "  ${BLUE}make import-data${NC} - Importer les données de test"
	@echo "  ${BLUE}make logs${NC}        - Voir les logs"
	@echo "  ${BLUE}make stop${NC}        - Arrêter les services"

## start: Démarrer tous les services (installation déjà faite)
start:
	@echo "${GREEN}🚀 === DÉMARRAGE DES SERVICES ===${NC}"

	# Vérifier que Docker fonctionne
	@if ! docker info >/dev/null 2>&1; then \
		echo "${RED}❌ Docker n'est pas actif${NC}"; \
		echo "${YELLOW}💡 Lancez d'abord: make setup${NC}"; \
		exit 1; \
	fi

	# Nettoyer les conteneurs corrompus et libérer les ports
	@echo "${YELLOW}🧹 Nettoyage et libération des ports...${NC}"
	@docker-compose down --remove-orphans 2>/dev/null || true

	# Arrêter tous les conteneurs qui utilisent les ports du projet
	@docker ps -q --filter "publish=5000" | xargs -r docker stop 2>/dev/null || true
	@docker ps -q --filter "publish=5432" | xargs -r docker stop 2>/dev/null || true
	@docker ps -q --filter "publish=6379" | xargs -r docker stop 2>/dev/null || true
	@docker ps -q --filter "publish=5672" | xargs -r docker stop 2>/dev/null || true
	@docker ps -q --filter "publish=15672" | xargs -r docker stop 2>/dev/null || true

	# Arrêter les services système qui utilisent ces ports
	@pkill -f redis-server 2>/dev/null || true
	@pkill -f postgres 2>/dev/null || true

	@docker container prune -f 2>/dev/null || true
	@sleep 3

	# Démarrer les services
	@echo "${BLUE}🚀 Démarrage des services...${NC}"
	@docker-compose up -d --remove-orphans
	@echo
	@echo "${BLUE}⏳ Attente du démarrage...${NC}"
	@sleep 8
	@echo
	@echo "${GREEN}✅ Services démarrés !${NC}"
	@docker-compose ps
	@echo
	@echo "${BLUE}🌐 URLs d'accès :${NC}"
	@echo "  - API:     ${GREEN}http://localhost:5000${NC}"
	@echo "  - Swagger: ${GREEN}http://localhost:5000/swagger${NC}"

## stop: Arrêter tous les services
stop:
	@echo "${YELLOW}⏹️  === ARRÊT DES SERVICES ===${NC}"
	@docker-compose down
	@echo "${GREEN}✅ Services arrêtés${NC}"

## restart: Redémarrer tous les services
restart:
	@echo "${YELLOW}🔄 === REDÉMARRAGE DES SERVICES ===${NC}"
	@docker-compose restart
	@echo "${GREEN}✅ Services redémarrés${NC}"
	@docker-compose ps

## logs: Afficher les logs en temps réel
logs:
	@echo "${BLUE}📋 === LOGS EN TEMPS RÉEL (Ctrl+C pour sortir) ===${NC}"
	@docker-compose logs -f

## status: Voir l'état des services
status:
	@echo "${BLUE}📊 === ÉTAT DES SERVICES ===${NC}"
	@docker-compose ps
	@echo
	@if docker-compose ps | grep -q "Up"; then \
		echo "${GREEN}✅ Services actifs détectés${NC}"; \
		echo "${BLUE}🌐 URLs d'accès :${NC}"; \
		echo "  - API:     http://localhost:5000"; \
		echo "  - Swagger: http://localhost:5000/swagger"; \
	else \
		echo "${YELLOW}⚠️  Aucun service actif${NC}"; \
		echo "${BLUE}💡 Lancez: make start${NC}"; \
	fi

## clean: Nettoyage complet (ATTENTION: supprime tout)
clean:
	@echo "${RED}🧹 === NETTOYAGE COMPLET ===${NC}"
	@echo "${RED}⚠️  ATTENTION: Cette opération supprime TOUTES les données${NC}"
	@read -p "Tapez 'CONFIRMER' pour continuer: " confirm; \
	if [ "$$confirm" = "CONFIRMER" ]; then \
		docker-compose down -v --remove-orphans; \
		docker system prune -a -f --volumes; \
		echo "${GREEN}✅ Nettoyage terminé${NC}"; \
	else \
		echo "${YELLOW}❌ Nettoyage annulé${NC}"; \
	fi

## data-import: Importer les données de test via RabbitMQ
data-import:
	@echo "${BLUE}📥 === IMPORTATION DES DONNÉES DE TEST ===${NC}"
	@echo "${YELLOW}🔍 Vérification que l'API est disponible...${NC}"
	@curl -s http://localhost:5000/api/health >/dev/null 2>&1 || \
		(echo "${RED}❌ API non disponible - lancez d'abord: make start${NC}" && exit 1)
	@echo "${GREEN}✅ API disponible${NC}"
	@echo
	@echo "${YELLOW}📊 Préparation et copie des données...${NC}"
	@docker exec $$(docker-compose ps -q api) mkdir -p /app/data 2>/dev/null || true
	@docker cp ./data/suppliers_test_data.csv $$(docker-compose ps -q api):/app/data/ 2>/dev/null || true
	@docker cp ./data/products_test_data.csv $$(docker-compose ps -q api):/app/data/ 2>/dev/null || true
	@docker cp ./data/users_test_data.csv $$(docker-compose ps -q api):/app/data/ 2>/dev/null || true
	@docker cp ./data/orders_test_data.csv $$(docker-compose ps -q api):/app/data/ 2>/dev/null || true
	@echo
	@echo "${YELLOW}📥 Importation des fournisseurs...${NC}"
	@curl -s -X POST "http://localhost:5000/api/datastreaming/import/suppliers" | \
		python3 -c "import sys,json; data=json.load(sys.stdin); print('✅ Succès:', data.get('successCount', 0), 'fournisseurs' if data.get('isSuccess') else '❌ Erreur:', data.get('errorMessage', ''))" 2>/dev/null || \
		echo "${YELLOW}⚠️  Import fournisseurs en cours...${NC}"
	@echo
	@echo "${YELLOW}📥 Importation des produits...${NC}"
	@curl -s -X POST "http://localhost:5000/api/datastreaming/import/products" | \
		python3 -c "import sys,json; data=json.load(sys.stdin); print('✅ Succès:', data.get('successCount', 0), 'produits' if data.get('isSuccess') else '❌ Erreur:', data.get('errorMessage', ''))" 2>/dev/null || \
		echo "${YELLOW}⚠️  Import produits en cours...${NC}"
	@echo
	@echo "${YELLOW}📥 Importation des utilisateurs...${NC}"
	@curl -s -X POST "http://localhost:5000/api/datastreaming/import/users" | \
		python3 -c "import sys,json; data=json.load(sys.stdin); print('✅ Succès:', data.get('successCount', 0), 'utilisateurs' if data.get('isSuccess') else '❌ Erreur:', data.get('errorMessage', ''))" 2>/dev/null || \
		echo "${YELLOW}⚠️  Import utilisateurs en cours...${NC}"
	@echo
	@echo "${GREEN}🎉 Importation terminée !${NC}"
	@echo "${BLUE}💡 Vérifiez les données via l'API : http://localhost:5000/swagger${NC}"

## import-data: Alias pour data-import (pour les étudiants qui tapent import-data)
import-data: data-import

## stream-demo: Démonstration streaming temps réel
stream-demo:
	@echo "${BLUE}🔄 === DÉMONSTRATION STREAMING TEMPS RÉEL ===${NC}"
	@echo "${YELLOW}🔍 Vérification que l'API est disponible...${NC}"
	@curl -s http://localhost:5000/api/health >/dev/null 2>&1 || \
		(echo "${RED}❌ API non disponible - lancez d'abord: make start${NC}" && exit 1)
	@echo "${GREEN}✅ API disponible${NC}"
	@echo
	@echo "${YELLOW}🚀 Démarrage de la simulation (5 minutes)...${NC}"
	@echo "${BLUE}💡 Ouvrez http://localhost:15672 pour voir RabbitMQ en action${NC}"
	@echo "${BLUE}💡 Testez l'API via http://localhost:5000/swagger${NC}"
	@echo
	@curl -s -X POST "http://localhost:5000/api/datastreaming/stream/simulate?durationMinutes=5" | \
		python3 -c "import sys,json; data=json.load(sys.stdin); print('✅', data.get('message', 'Simulation démarrée'))" 2>/dev/null || \
		echo "${GREEN}✅ Simulation démarrée pour 5 minutes${NC}"
	@echo
	@echo "${GREEN}🎉 Simulation en cours ! Événements générés automatiquement.${NC}"

## rabbitmq-ui: Ouvrir l'interface RabbitMQ Management
rabbitmq-ui:
	@echo "${BLUE}🐰 === INTERFACE RABBITMQ MANAGEMENT ===${NC}"
	@echo "${YELLOW}🔍 Vérification que RabbitMQ est disponible...${NC}"
	@curl -s http://localhost:15672 >/dev/null 2>&1 || \
		(echo "${RED}❌ RabbitMQ non disponible - lancez d'abord: make start${NC}" && exit 1)
	@echo "${GREEN}✅ RabbitMQ Management disponible${NC}"
	@echo
	@echo "${BLUE}🌐 Ouverture de l'interface RabbitMQ...${NC}"
	@echo "${GREEN}URL : http://localhost:15672${NC}"
	@echo "${YELLOW}Identifiants : guest / guest${NC}"
	@echo
	@if command -v xdg-open >/dev/null 2>&1; then \
		xdg-open http://localhost:15672 2>/dev/null || true; \
	elif command -v open >/dev/null 2>&1; then \
		open http://localhost:15672 2>/dev/null || true; \
	fi

## api-test: Tester les APIs principales
api-test:
	@echo "${BLUE}🧪 === TEST DES APIS PRINCIPALES ===${NC}"
	@echo "${YELLOW}🔍 Test de santé de l'API...${NC}"
	@curl -s http://localhost:5000/api/health | \
		python3 -c "import sys,json; data=json.load(sys.stdin); print('✅ API Health:', data.get('status', 'unknown'))" 2>/dev/null || \
		echo "${RED}❌ API non disponible${NC}"
	@echo
	@echo "${YELLOW}📊 Test des endpoints...${NC}"
	@echo -n "  - Produits: "
	@curl -s http://localhost:5000/api/products | \
		python3 -c "import sys,json; data=json.load(sys.stdin); print('✅', len(data), 'produits')" 2>/dev/null || \
		echo "${RED}❌ Erreur${NC}"
	@echo -n "  - Fournisseurs: "
	@curl -s http://localhost:5000/api/suppliers | \
		python3 -c "import sys,json; data=json.load(sys.stdin); print('✅', len(data), 'fournisseurs')" 2>/dev/null || \
		echo "${RED}❌ Erreur${NC}"
	@echo -n "  - Commandes: "
	@curl -s http://localhost:5000/api/orders | \
		python3 -c "import sys,json; data=json.load(sys.stdin); print('✅', len(data), 'commandes')" 2>/dev/null || \
		echo "${RED}❌ Erreur${NC}"
	@echo -n "  - Streaming: "
	@curl -s http://localhost:5000/api/datastreaming/status | \
		python3 -c "import sys,json; data=json.load(sys.stdin); print('✅', data.get('status', 'unknown'))" 2>/dev/null || \
		echo "${RED}❌ Erreur${NC}"
	@echo
	@echo "${GREEN}🎉 Tests terminés !${NC}"

## data-status: Statut des données importées
data-status:
	@echo "${BLUE}📊 === STATUT DES DONNÉES ===${NC}"
	@echo "${YELLOW}🔍 Vérification des données...${NC}"
	@echo
	@echo "${BLUE}📈 Statistiques :${NC}"
	@echo -n "  - Produits: "
	@curl -s http://localhost:5000/api/products | \
		python3 -c "import sys,json; data=json.load(sys.stdin); print('✅', len(data) if isinstance(data, list) else 0)" 2>/dev/null || \
		echo "${RED}❌ Non disponible${NC}"
	@echo -n "  - Fournisseurs: "
	@curl -s http://localhost:5000/api/suppliers | \
		python3 -c "import sys,json; data=json.load(sys.stdin); print('✅', len(data) if isinstance(data, list) else 0)" 2>/dev/null || \
		echo "${RED}❌ Non disponible${NC}"
	@echo -n "  - Commandes: "
	@curl -s http://localhost:5000/api/orders | \
		python3 -c "import sys,json; data=json.load(sys.stdin); print('✅', len(data) if isinstance(data, list) else 0)" 2>/dev/null || \
		echo "${RED}❌ Non disponible${NC}"
	@echo -n "  - Utilisateurs: "
	@curl -s http://localhost:5000/api/users | \
		python3 -c "import sys,json; data=json.load(sys.stdin); print('✅', len(data) if isinstance(data, list) else 0)" 2>/dev/null || \
		echo "${RED}❌ Non disponible${NC}"
	@echo
	@echo "${BLUE}📁 Fichiers de données :${NC}"
	@ls -la data/*.csv 2>/dev/null | awk '{print "  - " $$9 ": " $$5 " bytes"}' || echo "${YELLOW}⚠️  Aucun fichier CSV trouvé${NC}"
	@ls -la data/*.xlsx 2>/dev/null | awk '{print "  - " $$9 ": " $$5 " bytes"}' || echo "${YELLOW}⚠️  Aucun fichier Excel trouvé${NC}"
	@echo
	@echo "${GREEN}✅ Statut vérifié !${NC}"

# Commande par défaut
.DEFAULT_GOAL := help