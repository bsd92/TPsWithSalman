#!/bin/bash

# 🔍 Script de Validation du Projet Stock Management
# Ce script vérifie que toutes les dépendances sont installées
# et que le projet peut être démarré correctement

echo "🔍 === VALIDATION DU SETUP STOCK MANAGEMENT ==="
echo

# Couleurs pour les messages
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
NC='\033[0m' # No Color

# Fonction pour afficher un succès
success() {
    echo -e "${GREEN}✅ $1${NC}"
}

# Fonction pour afficher une erreur
error() {
    echo -e "${RED}❌ $1${NC}"
}

# Fonction pour afficher un warning
warning() {
    echo -e "${YELLOW}⚠️  $1${NC}"
}

# Fonction pour afficher une info
info() {
    echo -e "${BLUE}ℹ️  $1${NC}"
}

ERRORS=0

echo "🛠️ === VÉRIFICATION DES PRÉREQUIS ==="
echo

# Vérifier Docker
if command -v docker &> /dev/null; then
    DOCKER_VERSION=$(docker --version | cut -d' ' -f3 | cut -d',' -f1)
    success "Docker installé : version $DOCKER_VERSION"

    # Vérifier si Docker est démarré
    if docker info &> /dev/null; then
        success "Docker daemon est actif"
    else
        error "Docker daemon n'est pas actif - Démarrez Docker"
        ERRORS=$((ERRORS+1))
    fi
else
    error "Docker n'est pas installé"
    ERRORS=$((ERRORS+1))
fi

# Vérifier Docker Compose
if command -v docker-compose &> /dev/null; then
    COMPOSE_VERSION=$(docker-compose --version | cut -d' ' -f3 | cut -d',' -f1)
    success "Docker Compose installé : version $COMPOSE_VERSION"
else
    error "Docker Compose n'est pas installé"
    ERRORS=$((ERRORS+1))
fi

# Vérifier Git
if command -v git &> /dev/null; then
    GIT_VERSION=$(git --version | cut -d' ' -f3)
    success "Git installé : version $GIT_VERSION"
else
    warning "Git non installé - Nécessaire pour cloner/contribuer au projet"
fi

# Vérifier curl
if command -v curl &> /dev/null; then
    success "curl disponible pour les tests API"
else
    warning "curl non installé - Nécessaire pour tester l'API"
fi

echo
echo "💾 === VÉRIFICATION SYSTÈME ==="
echo

# Vérifier la RAM
TOTAL_RAM=$(free -m | awk '/^Mem:/{print $2}')
if [ "$TOTAL_RAM" -ge 8192 ]; then
    success "RAM suffisante : ${TOTAL_RAM}MB (minimum 8GB)"
else
    warning "RAM limitée : ${TOTAL_RAM}MB (recommandé : 8GB minimum)"
fi

# Vérifier l'espace disque
AVAILABLE_SPACE=$(df . | awk 'NR==2 {print $4}')
AVAILABLE_GB=$((AVAILABLE_SPACE / 1024 / 1024))
if [ "$AVAILABLE_GB" -ge 10 ]; then
    success "Espace disque suffisant : ${AVAILABLE_GB}GB disponibles"
else
    warning "Espace disque limité : ${AVAILABLE_GB}GB (recommandé : 10GB minimum)"
fi

echo
echo "🔌 === VÉRIFICATION DES PORTS ==="
echo

# Liste des ports à vérifier
PORTS=(5000 5432 6379 5672 15672)
PORTS_OK=0

for PORT in "${PORTS[@]}"; do
    if lsof -i :$PORT &> /dev/null; then
        error "Port $PORT déjà utilisé"
        if command -v lsof &> /dev/null; then
            echo "   Processus : $(lsof -ti :$PORT | xargs ps -p | tail -n +2)"
        fi
        ERRORS=$((ERRORS+1))
    else
        success "Port $PORT libre"
        PORTS_OK=$((PORTS_OK+1))
    fi
done

echo
echo "📁 === VÉRIFICATION STRUCTURE PROJET ==="
echo

# Vérifier les fichiers essentiels
REQUIRED_FILES=(
    "docker-compose.yml"
    "README.md"
    "TP.md"
    "corrections.md"
    "backend/Program.cs"
    "backend/StockManagement.API.csproj"
    "backend/appsettings.json"
    "database/init.sql"
)

FILES_OK=0
for FILE in "${REQUIRED_FILES[@]}"; do
    if [ -f "$FILE" ]; then
        success "Fichier présent : $FILE"
        FILES_OK=$((FILES_OK+1))
    else
        error "Fichier manquant : $FILE"
        ERRORS=$((ERRORS+1))
    fi
done

# Vérifier les répertoires
REQUIRED_DIRS=(
    "backend"
    "database"
    "data"
    "scripts"
)

DIRS_OK=0
for DIR in "${REQUIRED_DIRS[@]}"; do
    if [ -d "$DIR" ]; then
        success "Répertoire présent : $DIR"
        DIRS_OK=$((DIRS_OK+1))
    else
        error "Répertoire manquant : $DIR"
        ERRORS=$((ERRORS+1))
    fi
done

echo
echo "🐳 === TEST DOCKER COMPOSE ==="
echo

# Vérifier la validité du docker-compose.yml
if docker-compose config &> /dev/null; then
    success "docker-compose.yml valide"
else
    error "Erreur dans docker-compose.yml"
    echo "Détails :"
    docker-compose config
    ERRORS=$((ERRORS+1))
fi

# Vérifier les images de base
info "Téléchargement des images de base (peut prendre quelques minutes)..."
IMAGES=("postgres:15-alpine" "redis:7-alpine" "rabbitmq:3-management-alpine" "node:18-alpine" "mcr.microsoft.com/dotnet/aspnet:8.0")

for IMAGE in "${IMAGES[@]}"; do
    if docker pull "$IMAGE" &> /dev/null; then
        success "Image téléchargée : $IMAGE"
    else
        error "Échec téléchargement : $IMAGE"
        ERRORS=$((ERRORS+1))
    fi
done

echo
echo "📊 === RÉSUMÉ ==="
echo

if [ $ERRORS -eq 0 ]; then
    echo -e "${GREEN}🎉 VALIDATION RÉUSSIE !${NC}"
    echo
    success "Tous les prérequis sont satisfaits"
    success "Le projet peut être démarré avec : docker-compose up -d --build"
    echo
    info "Commandes suivantes recommandées :"
    echo "   1. make start  (ou docker-compose up -d --build)"
    echo "   2. make status  (vérifier que tout est UP)"
    echo "   3. curl http://localhost:5000/api/health"
    echo "   4. Ouvrir http://localhost:5000/swagger pour tester l'API"
else
    echo -e "${RED}❌ VALIDATION ÉCHOUÉE${NC}"
    echo
    error "Nombre d'erreurs trouvées : $ERRORS"
    echo
    info "Corrigez les erreurs ci-dessus avant de continuer"
    info "Consultez README.md pour les instructions d'installation"
fi

echo
echo "🏁 === FIN DE VALIDATION ==="
exit $ERRORS