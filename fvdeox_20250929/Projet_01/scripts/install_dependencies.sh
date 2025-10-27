#!/bin/bash

# 🔧 Script d'installation automatique des dépendances
# Compatible WSL2 + Docker Desktop Windows
# Détecte et installe automatiquement tout ce qui manque

set -e

# Couleurs pour l'affichage
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
NC='\033[0m' # No Color

# Fonctions utilitaires
print_header() {
    echo -e "${BLUE}🔧 === $1 ===${NC}"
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

print_info() {
    echo -e "${BLUE}ℹ️  $1${NC}"
}

# Fonction pour détecter l'environnement
detect_environment() {
    print_header "DÉTECTION DE L'ENVIRONNEMENT"

    # Détection WSL
    if grep -qEi "(Microsoft|WSL)" /proc/version 2>/dev/null; then
        export IS_WSL=true
        print_info "Environnement détecté: WSL2"
    else
        export IS_WSL=false
        print_info "Environnement détecté: Linux natif"
    fi

    # Détection distribution
    if [ -f /etc/os-release ]; then
        . /etc/os-release
        export DISTRO=$ID
        print_info "Distribution: $PRETTY_NAME"
    else
        export DISTRO="unknown"
        print_warning "Distribution non identifiée"
    fi
}

# Fonction pour vérifier sudo
check_sudo() {
    if sudo -n true 2>/dev/null; then
        return 0
    else
        print_warning "Permissions sudo requises pour certaines opérations"
        print_info "Certaines installations nécessitent sudo. Exécutez avec:"
        print_info "sudo make install_deps"
        print_info "OU configurez sudo sans mot de passe pour votre utilisateur"
        return 1
    fi
}

# Fonction pour mettre à jour les paquets
update_packages() {
    print_header "MISE À JOUR DES PAQUETS"

    case $DISTRO in
        ubuntu|debian)
            if check_sudo; then
                if ! sudo apt update 2>/dev/null; then
                    print_warning "Impossible de mettre à jour les paquets (permissions)"
                    print_info "Continuez avec les paquets existants"
                    return 0
                fi
                print_success "Paquets mis à jour"
            else
                print_warning "Paquets non mis à jour (pas de sudo)"
                return 0
            fi
            ;;
        *)
            print_warning "Distribution non supportée pour la mise à jour automatique"
            ;;
    esac
}

# Fonction pour installer les outils de base
install_base_tools() {
    print_header "INSTALLATION DES OUTILS DE BASE"

    local tools_to_install=""

    # Vérification des outils de base
    for tool in curl wget git make; do
        if ! command -v $tool &> /dev/null; then
            tools_to_install="$tools_to_install $tool"
        else
            print_success "$tool déjà installé"
        fi
    done

    # Installation des outils manquants
    if [ -n "$tools_to_install" ]; then
        print_info "Installation de:$tools_to_install"
        case $DISTRO in
            ubuntu|debian)
                if check_sudo; then
                    sudo apt install -y $tools_to_install
                    print_success "Outils de base installés"
                else
                    print_warning "Impossible d'installer automatiquement:$tools_to_install"
                    print_info "Exécutez manuellement: sudo apt install$tools_to_install"
                fi
                ;;
            *)
                print_error "Installation automatique non supportée pour cette distribution"
                return 1
                ;;
        esac
    else
        print_success "Tous les outils de base sont présents"
    fi
}

# Fonction pour configurer Docker sur WSL
configure_docker_wsl() {
    print_header "CONFIGURATION DOCKER WSL"

    if [ "$IS_WSL" = true ]; then
        print_info "Configuration Docker pour WSL2..."

        # Vérifier si Docker Desktop est accessible depuis Windows
        if command -v docker.exe &> /dev/null; then
            print_info "Docker.exe trouvé (Docker Desktop Windows)"

            # Créer des alias si nécessaire
            if ! command -v docker &> /dev/null; then
                print_info "Création d'alias pour docker"
                echo 'alias docker="docker.exe"' >> ~/.bashrc
                echo 'alias docker-compose="docker-compose.exe"' >> ~/.bashrc
                source ~/.bashrc
            fi
        else
            print_warning "Docker Desktop Windows non trouvé"
            print_info "Installation de Docker CE pour WSL2..."
            install_docker_ce
        fi

        # Vérifier Docker Compose
        if ! command -v docker-compose &> /dev/null && ! command -v docker-compose.exe &> /dev/null; then
            print_info "Installation de Docker Compose..."
            install_docker_compose
        fi

    else
        print_info "Système Linux natif détecté"
        if ! command -v docker &> /dev/null; then
            install_docker_ce
        fi
        if ! command -v docker-compose &> /dev/null; then
            install_docker_compose
        fi
    fi
}

# Fonction pour installer Docker CE
install_docker_ce() {
    print_header "INSTALLATION DOCKER CE"

    case $DISTRO in
        ubuntu|debian)
            # Supprimer les anciennes versions
            sudo apt remove -y docker docker-engine docker.io containerd runc 2>/dev/null || true

            # Installer les prérequis
            sudo apt install -y apt-transport-https ca-certificates curl gnupg lsb-release

            # Ajouter la clé GPG Docker
            curl -fsSL https://download.docker.com/linux/$DISTRO/gpg | sudo gpg --dearmor -o /usr/share/keyrings/docker-archive-keyring.gpg

            # Ajouter le dépôt Docker
            echo "deb [arch=$(dpkg --print-architecture) signed-by=/usr/share/keyrings/docker-archive-keyring.gpg] https://download.docker.com/linux/$DISTRO $(lsb_release -cs) stable" | sudo tee /etc/apt/sources.list.d/docker.list > /dev/null

            # Installer Docker
            sudo apt update
            sudo apt install -y docker-ce docker-ce-cli containerd.io

            # Configurer les permissions
            sudo usermod -aG docker $USER

            print_success "Docker CE installé"
            print_warning "Redémarrez votre terminal pour utiliser Docker sans sudo"
            ;;
        *)
            print_error "Installation Docker automatique non supportée pour cette distribution"
            return 1
            ;;
    esac
}

# Fonction pour installer Docker Compose
install_docker_compose() {
    print_header "INSTALLATION DOCKER COMPOSE"

    # Obtenir la dernière version
    local latest_version=$(curl -s https://api.github.com/repos/docker/compose/releases/latest | grep '"tag_name":' | sed -E 's/.*"([^"]+)".*/\1/')

    if [ -z "$latest_version" ]; then
        latest_version="v2.21.0"  # Version de fallback
        print_warning "Impossible de détecter la dernière version, utilisation de $latest_version"
    fi

    # Télécharger et installer
    sudo curl -L "https://github.com/docker/compose/releases/download/$latest_version/docker-compose-$(uname -s)-$(uname -m)" -o /usr/local/bin/docker-compose
    sudo chmod +x /usr/local/bin/docker-compose

    # Créer un lien symbolique si nécessaire
    if [ ! -f /usr/bin/docker-compose ]; then
        sudo ln -s /usr/local/bin/docker-compose /usr/bin/docker-compose
    fi

    print_success "Docker Compose installé"
}

# Fonction pour installer Node.js
install_nodejs() {
    print_header "INSTALLATION NODE.JS"

    if command -v node &> /dev/null; then
        local node_version=$(node --version)
        print_success "Node.js déjà installé: $node_version"
        return 0
    fi

    print_info "Installation de Node.js 18 LTS..."

    case $DISTRO in
        ubuntu|debian)
            # Installer NodeSource repository
            curl -fsSL https://deb.nodesource.com/setup_18.x | sudo -E bash -
            sudo apt install -y nodejs
            ;;
        *)
            print_warning "Installation automatique Node.js non supportée"
            print_info "Veuillez installer Node.js 18+ manuellement"
            return 1
            ;;
    esac

    print_success "Node.js installé"
}

# Fonction pour installer .NET
install_dotnet() {
    print_header "INSTALLATION .NET 8"

    if command -v dotnet &> /dev/null; then
        local dotnet_version=$(dotnet --version)
        print_success ".NET déjà installé: $dotnet_version"
        return 0
    fi

    print_info "Installation de .NET 8..."

    case $DISTRO in
        ubuntu)
            # Ajouter le dépôt Microsoft
            wget https://packages.microsoft.com/config/$DISTRO/$(lsb_release -rs)/packages-microsoft-prod.deb -O packages-microsoft-prod.deb
            sudo dpkg -i packages-microsoft-prod.deb
            rm packages-microsoft-prod.deb

            # Installer .NET
            sudo apt update
            sudo apt install -y dotnet-sdk-8.0
            ;;
        *)
            print_warning "Installation automatique .NET non supportée"
            print_info "Veuillez installer .NET 8+ manuellement"
            return 1
            ;;
    esac

    print_success ".NET 8 installé"
}

# Fonction pour démarrer les services Docker
start_docker_service() {
    print_header "DÉMARRAGE DES SERVICES DOCKER"

    if [ "$IS_WSL" = true ]; then
        print_info "WSL détecté - vérification Docker..."

        # D'abord essayer Docker CE installé localement
        if command -v docker &> /dev/null; then
            if ! docker info &> /dev/null; then
                print_info "Tentative de démarrage du daemon Docker CE..."

                # Ajouter l'utilisateur au groupe docker
                sudo usermod -aG docker $USER || true

                # Méthodes pour démarrer Docker en WSL
                if command -v systemctl &> /dev/null; then
                    sudo systemctl start docker 2>/dev/null || true
                    sudo systemctl enable docker 2>/dev/null || true
                    sleep 3
                fi

                # Si systemctl ne marche pas, essayer service
                if ! docker info &> /dev/null; then
                    sudo service docker start 2>/dev/null || true
                    sleep 3
                fi

                # Dernier recours: démarrage direct
                if ! docker info &> /dev/null; then
                    print_info "Démarrage direct du daemon..."
                    sudo dockerd &> /dev/null &
                    sleep 5
                fi

                # Test final
                if docker info &> /dev/null; then
                    print_success "Docker CE démarré avec succès"
                else
                    print_warning "Docker CE ne démarre pas - essai Docker Desktop"
                fi
            else
                print_success "Docker CE actif"
            fi
        fi

        # Fallback: essayer Docker Desktop
        if ! docker info &> /dev/null && command -v docker.exe &> /dev/null; then
            if docker.exe info &> /dev/null 2>&1; then
                print_success "Docker Desktop Windows est actif"
                # Créer des alias
                echo 'alias docker="docker.exe"' >> ~/.bashrc 2>/dev/null || true
                echo 'alias docker-compose="docker-compose.exe"' >> ~/.bashrc 2>/dev/null || true
            else
                print_warning "Ni Docker CE ni Docker Desktop ne sont actifs"
                print_info "Démarrez Docker Desktop dans Windows et activez WSL integration"
            fi
        fi
    else
        # Linux natif
        if ! systemctl is-active docker &> /dev/null; then
            print_info "Démarrage du service Docker..."
            sudo systemctl start docker
            sudo systemctl enable docker
        fi
        print_success "Service Docker actif"
    fi
}

# Fonction pour créer le fichier corrections.md
create_corrections_file() {
    print_header "CRÉATION DU FICHIER CORRECTIONS"

    if [ ! -f "corrections.md" ]; then
        cat > corrections.md << 'EOF'
# 📝 Corrections et Solutions

## Problèmes courants et leurs solutions

### Docker et WSL2

#### Problème: Docker daemon not running
**Solution:**
1. Vérifier que Docker Desktop est démarré dans Windows
2. Activer WSL 2 integration dans Docker Desktop Settings
3. Redémarrer Docker Desktop

#### Problème: Permission denied
**Solution:**
```bash
sudo usermod -aG docker $USER
# Redémarrer le terminal
```

### Builds Frontend

#### Problème: npm ci --omit=dev fails
**Solution:** Utiliser `npm ci` au lieu de `npm ci --omit=dev` dans les Dockerfiles

### Configuration

#### Problème: Ports occupés
**Solution:**
```bash
# Vérifier les ports utilisés
sudo netstat -tlnp | grep :3001
# Arrêter les processus si nécessaire
sudo fuser -k 3001/tcp
```

### Base de données

#### Problème: Connection refused PostgreSQL
**Solution:**
1. Vérifier que le conteneur PostgreSQL est démarré
2. Attendre l'initialisation complète de la DB
3. Vérifier les variables d'environnement

## Commandes utiles

```bash
# Installation complète
make install_deps

# Validation
make validate

# Démarrage
make start

# Logs
make logs

# Nettoyage
make clean
```

## Support

En cas de problème persistant:
1. Exécuter `make validate` pour diagnostiquer
2. Consulter les logs avec `make logs`
3. Nettoyer et redémarrer avec `make clean && make start`
EOF
        print_success "Fichier corrections.md créé"
    else
        print_success "Fichier corrections.md existe déjà"
    fi
}

# Fonction pour vérifier la configuration finale
verify_installation() {
    print_header "VÉRIFICATION FINALE"

    local errors=0

    # Vérifier Docker
    if command -v docker &> /dev/null || command -v docker.exe &> /dev/null; then
        if docker info &> /dev/null || docker.exe info &> /dev/null; then
            print_success "Docker fonctionne"
        else
            print_error "Docker installé mais daemon non actif"
            errors=$((errors + 1))
        fi
    else
        print_error "Docker non trouvé"
        errors=$((errors + 1))
    fi

    # Vérifier Docker Compose
    if command -v docker-compose &> /dev/null || command -v docker-compose.exe &> /dev/null; then
        print_success "Docker Compose disponible"
    else
        print_error "Docker Compose non trouvé"
        errors=$((errors + 1))
    fi

    # Vérifier Git
    if command -v git &> /dev/null; then
        print_success "Git disponible"
    else
        print_error "Git non trouvé"
        errors=$((errors + 1))
    fi

    # Vérifier curl
    if command -v curl &> /dev/null; then
        print_success "curl disponible"
    else
        print_error "curl non trouvé"
        errors=$((errors + 1))
    fi

    return $errors
}

# Mode sans sudo pour vérifications uniquement
check_only_mode() {
    print_header "MODE VÉRIFICATION UNIQUEMENT"
    print_info "Vérification des dépendances sans installation"
    echo

    # Détection de l'environnement
    detect_environment
    echo

    # Vérifications sans sudo
    print_header "VÉRIFICATION DES OUTILS"

    local missing_tools=""
    for tool in curl wget git make; do
        if command -v $tool &> /dev/null; then
            print_success "$tool disponible"
        else
            print_warning "$tool manquant"
            missing_tools="$missing_tools $tool"
        fi
    done

    # Vérifier Docker
    print_header "VÉRIFICATION DOCKER"
    if command -v docker &> /dev/null || command -v docker.exe &> /dev/null; then
        if docker info &> /dev/null || docker.exe info &> /dev/null 2>/dev/null; then
            print_success "Docker fonctionne"
        else
            print_warning "Docker installé mais daemon non actif"
            print_info "Démarrez Docker Desktop ou le service Docker"
        fi
    else
        print_warning "Docker non trouvé"
        if [ "$IS_WSL" = true ]; then
            print_info "Installez Docker Desktop sur Windows et activez WSL integration"
        else
            print_info "Installez Docker CE: curl -fsSL https://get.docker.com | sudo sh"
        fi
    fi

    # Vérifier Docker Compose
    if command -v docker-compose &> /dev/null || command -v docker-compose.exe &> /dev/null; then
        print_success "Docker Compose disponible"
    else
        print_warning "Docker Compose manquant"
    fi

    if [ -n "$missing_tools" ]; then
        print_header "INSTALLATION MANUELLE REQUISE"
        print_info "Pour installer les outils manquants:"
        print_info "sudo apt update && sudo apt install -y$missing_tools"
    fi
}

# Fonction principale
main() {
    print_header "INSTALLATION AUTOMATIQUE DES DÉPENDANCES"

    # Vérifier si sudo est disponible
    if ! check_sudo; then
        print_warning "Mode vérification uniquement (pas de sudo)"
        check_only_mode
        return 0
    fi

    print_info "Ce script va installer automatiquement toutes les dépendances manquantes"
    echo

    # Détection de l'environnement
    detect_environment
    echo

    # Mise à jour des paquets
    update_packages
    echo

    # Installation des outils de base
    install_base_tools
    echo

    # Configuration Docker
    configure_docker_wsl
    echo

    # Installation Node.js (optionnel pour le développement)
    install_nodejs
    echo

    # Installation .NET (optionnel pour le développement)
    install_dotnet
    echo

    # Démarrage des services
    start_docker_service
    echo

    # Création du fichier corrections
    create_corrections_file
    echo

    # Vérification finale
    if verify_installation; then
        print_header "INSTALLATION TERMINÉE AVEC SUCCÈS"
        print_success "Toutes les dépendances sont installées et configurées"
        print_info "Utilisez 'make validate' pour vérifier la configuration"
        print_info "Utilisez 'make start' pour démarrer le projet"
    else
        print_header "INSTALLATION TERMINÉE AVEC DES AVERTISSEMENTS"
        print_warning "Certaines dépendances nécessitent une attention manuelle"
        print_info "Consultez le fichier corrections.md pour plus d'informations"
    fi
}

# Exécution du script principal
main "$@"