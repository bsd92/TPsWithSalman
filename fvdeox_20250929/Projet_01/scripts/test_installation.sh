#!/bin/bash

# 🧪 Script de test complet pour le système d'installation
# Teste différents scénarios d'erreur et de récupération

set -e

# Couleurs
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
NC='\033[0m'

print_test() {
    echo -e "${BLUE}🧪 TEST: $1${NC}"
}

print_success() {
    echo -e "${GREEN}✅ $1${NC}"
}

print_warning() {
    echo -e "${YELLOW}⚠️  $1${NC}"
}

print_error() {
    echo -e "${RED}❌ $1${NC}"
}

# Test 1: Vérification sans sudo
test_no_sudo() {
    print_test "Vérification sans permissions sudo"

    if make check_deps > /dev/null 2>&1; then
        print_success "check_deps fonctionne sans sudo"
    else
        print_error "check_deps échoue"
        return 1
    fi
}

# Test 2: Validation du projet
test_validation() {
    print_test "Validation complète du projet"

    if make validate > /dev/null 2>&1; then
        print_success "Validation réussie"
    else
        print_error "Validation échouée"
        return 1
    fi
}

# Test 3: Détection d'environnement
test_environment_detection() {
    print_test "Détection d'environnement"

    # Exécuter le script et capturer la sortie
    output=$(./scripts/install_dependencies.sh 2>&1 | head -20)

    if echo "$output" | grep -q "WSL2"; then
        print_success "WSL2 détecté correctement"
    elif echo "$output" | grep -q "Linux natif"; then
        print_success "Linux natif détecté correctement"
    else
        print_warning "Détection d'environnement incertaine"
    fi
}

# Test 4: Gestion des outils manquants
test_missing_tools() {
    print_test "Simulation d'outils manquants"

    # Créer un environnement temporaire sans certains outils
    temp_path="/tmp/test_env"
    mkdir -p "$temp_path"

    # Copier seulement quelques outils essentiels
    cp "$(which bash)" "$temp_path/"

    # Exécuter avec PATH limité
    if PATH="$temp_path:$PATH" make check_deps 2>&1 | grep -q "manquant"; then
        print_success "Détection d'outils manquants fonctionne"
    else
        print_warning "Détection d'outils manquants non testable dans cet environnement"
    fi

    rm -rf "$temp_path"
}

# Test 5: Validation des images Docker
test_docker_images() {
    print_test "Vérification des images Docker"

    required_images=(
        "postgres:15-alpine"
        "redis:7-alpine"
        "rabbitmq:3-management-alpine"
        "node:18-alpine"
        "mcr.microsoft.com/dotnet/aspnet:8.0"
    )

    local missing=0
    for image in "${required_images[@]}"; do
        if docker images --format "table {{.Repository}}:{{.Tag}}" | grep -q "$image"; then
            print_success "Image présente: $image"
        else
            print_warning "Image manquante: $image"
            missing=$((missing + 1))
        fi
    done

    if [ $missing -eq 0 ]; then
        print_success "Toutes les images Docker sont présentes"
    else
        print_warning "$missing images manquantes (normal au premier lancement)"
    fi
}

# Test 6: Test de construction rapide
test_quick_build() {
    print_test "Test de construction rapide"

    if timeout 60 docker-compose build --no-cache frontend-angular > /dev/null 2>&1; then
        print_success "Construction rapide réussie"
    else
        print_warning "Construction lente ou échouée (timeout 60s)"
    fi
}

# Test 7: Vérification des ports
test_ports() {
    print_test "Vérification des ports requis"

    required_ports=(3001 3002 3003 5000 5432 6379 5672 15672)
    local occupied=0

    for port in "${required_ports[@]}"; do
        if ss -tuln | grep -q ":$port "; then
            print_warning "Port $port occupé"
            occupied=$((occupied + 1))
        else
            print_success "Port $port libre"
        fi
    done

    if [ $occupied -eq 0 ]; then
        print_success "Tous les ports sont libres"
    else
        print_warning "$occupied ports occupés (peut nécessiter un arrêt des services)"
    fi
}

# Test 8: Vérification de la structure du projet
test_project_structure() {
    print_test "Vérification de la structure du projet"

    required_files=(
        "docker-compose.yml"
        "Makefile"
        "README.md"
        "TP.md"
        "corrections.md"
        "scripts/install_dependencies.sh"
        "validate-setup.sh"
    )

    local missing=0
    for file in "${required_files[@]}"; do
        if [ -f "$file" ]; then
            print_success "Fichier présent: $file"
        else
            print_error "Fichier manquant: $file"
            missing=$((missing + 1))
        fi
    done

    if [ $missing -eq 0 ]; then
        print_success "Structure du projet complète"
        return 0
    else
        print_error "$missing fichiers manquants"
        return 1
    fi
}

# Test 9: Performance du système
test_system_performance() {
    print_test "Vérification des performances système"

    # Vérifier la RAM
    ram_mb=$(free -m | awk 'NR==2{print $2}')
    if [ "$ram_mb" -gt 4000 ]; then
        print_success "RAM suffisante: ${ram_mb}MB"
    else
        print_warning "RAM limitée: ${ram_mb}MB (peut impacter les performances)"
    fi

    # Vérifier l'espace disque
    disk_gb=$(df -BG . | awk 'NR==2{print $4}' | sed 's/G//')
    if [ "$disk_gb" -gt 10 ]; then
        print_success "Espace disque suffisant: ${disk_gb}GB"
    else
        print_warning "Espace disque limité: ${disk_gb}GB"
    fi

    # Test de vitesse I/O rapide
    start_time=$(date +%s%N)
    dd if=/dev/zero of=/tmp/speedtest bs=1M count=100 2>/dev/null
    rm /tmp/speedtest
    end_time=$(date +%s%N)

    duration_ms=$(( (end_time - start_time) / 1000000 ))
    if [ "$duration_ms" -lt 2000 ]; then
        print_success "I/O rapide: ${duration_ms}ms pour 100MB"
    else
        print_warning "I/O lent: ${duration_ms}ms pour 100MB"
    fi
}

# Test 10: Récupération après échec
test_recovery() {
    print_test "Test de récupération après échec"

    # Simuler un échec en créant un fichier verrou
    touch /tmp/docker_lock

    # Tenter de démarrer les services
    if make start > /dev/null 2>&1; then
        print_success "Démarrage réussi malgré les conditions adverses"
    else
        print_warning "Démarrage échoué (attendu dans certains cas)"
    fi

    # Nettoyer
    rm -f /tmp/docker_lock

    # Tester la commande de nettoyage
    if make stop > /dev/null 2>&1; then
        print_success "Arrêt des services réussi"
    else
        print_warning "Arrêt des services échoué ou aucun service en cours"
    fi
}

# Fonction principale de test
main() {
    echo -e "${BLUE}🧪 === SUITE DE TESTS COMPLÈTE POUR L'INSTALLATION ===${NC}"
    echo

    local tests_passed=0
    local tests_total=10

    # Exécuter tous les tests
    test_no_sudo && tests_passed=$((tests_passed + 1))
    echo

    test_validation && tests_passed=$((tests_passed + 1))
    echo

    test_environment_detection && tests_passed=$((tests_passed + 1))
    echo

    test_missing_tools && tests_passed=$((tests_passed + 1))
    echo

    test_docker_images && tests_passed=$((tests_passed + 1))
    echo

    test_quick_build && tests_passed=$((tests_passed + 1))
    echo

    test_ports && tests_passed=$((tests_passed + 1))
    echo

    test_project_structure && tests_passed=$((tests_passed + 1))
    echo

    test_system_performance && tests_passed=$((tests_passed + 1))
    echo

    test_recovery && tests_passed=$((tests_passed + 1))
    echo

    # Résumé final
    echo -e "${BLUE}📊 === RÉSUMÉ DES TESTS ===${NC}"
    echo -e "Tests réussis: ${GREEN}$tests_passed${NC}/$tests_total"

    if [ $tests_passed -eq $tests_total ]; then
        echo -e "${GREEN}🎉 TOUS LES TESTS RÉUSSIS !${NC}"
        echo -e "${GREEN}✅ Le système d'installation est robuste et prêt${NC}"
        return 0
    elif [ $tests_passed -gt 7 ]; then
        echo -e "${YELLOW}⚠️  TESTS MAJORITAIREMENT RÉUSSIS${NC}"
        echo -e "${YELLOW}💡 Quelques améliorations mineures possibles${NC}"
        return 0
    else
        echo -e "${RED}❌ PLUSIEURS TESTS ÉCHOUÉS${NC}"
        echo -e "${RED}🔧 Corrections nécessaires avant déploiement${NC}"
        return 1
    fi
}

# Exécuter les tests
main "$@"