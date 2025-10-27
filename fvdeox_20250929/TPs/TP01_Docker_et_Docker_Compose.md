# TP01 : Docker & Docker Compose
-------------------------------------

**Objectif:** Maîtriser Docker et créer votre premier projet containerisé

**Durée:** 1 jour (7 heures)

**Ce que vous allez construire:** Un système de gestion de stock avec API, base de données et cache

-------------------------------------

## 1) Vérifier et installer Docker

Dans cette section, on s'assure que Docker fonctionne sur votre machine.

Tapez ces commandes:

```bash
docker --version
docker info
docker ps
```

Si Docker n'est pas installé, installez-le depuis https://docs.docker.com/get-docker/

==> **Ce qu'on a appris:**
- Docker version doit être 20.10+
- `docker info` montre l'état du daemon
- Si erreur, démarrez Docker Desktop

-------------------------------------

## 2) Installer Docker Compose

Dans cette section, on installe Docker Compose si ce n'est pas déjà fait.

Vérifiez d'abord si Docker Compose est installé:

```bash
docker compose version
```

Si la commande échoue, installez Docker Compose:

```bash
mkdir -p ~/.docker/cli-plugins/
curl -SL https://github.com/docker/compose/releases/download/v2.24.5/docker-compose-linux-x86_64 -o ~/.docker/cli-plugins/docker-compose
chmod +x ~/.docker/cli-plugins/docker-compose
```

Vérifiez l'installation:

```bash
docker compose version
```

==> **Ce qu'on a appris:**
- Docker Compose = outil pour orchestrer plusieurs conteneurs
- Version moderne = plugin Docker CLI (`docker compose`)
- Ancienne version = commande standalone (`docker-compose`)
- On utilise la syntaxe moderne avec espace: `docker compose`

-------------------------------------

## 3) Lancer votre premier conteneur

Dans cette section, on lance un serveur web Nginx.

Tapez cette commande:

```bash
docker run -d -p 8080:80 --name mon-nginx nginx:alpine
```

Vérifiez:

```bash
docker ps
curl http://localhost:8080
```

Arrêtez et supprimez:

```bash
docker stop mon-nginx
docker rm mon-nginx
```

==> **Ce qu'on a appris:**
- `docker run` crée et démarre un conteneur
- `-d` = mode background
- `-p 8080:80` = mapper les ports
- `--name` donne un nom au conteneur
- Alpine = version légère (5MB vs 150MB)

-------------------------------------

## 3) Créer la structure du projet

Dans cette section, on crée le dossier du projet où vous allez tout construire.

Tapez ces commandes:

```bash
cd ~
mkdir -p Projet_02/services
mkdir -p Projet_02/database
mkdir -p Projet_02/data
cd Projet_02
pwd
```

Créez un fichier README:

```bash
cat > README.md << 'EOF'
# Projet 02 - Système de Gestion de Stock

Projet construit étape par étape via les TPs.

## Structure
- services/ : Microservices (API .NET, services Java)
- database/ : Scripts SQL
- data/ : Données CSV pour import
EOF
```

Vérifiez:

```bash
ls -la
cat README.md
```

==> **Ce qu'on a appris:**
- `mkdir -p` crée des dossiers (même si parents n'existent pas)
- `cat > file << 'EOF'` crée un fichier avec contenu multi-lignes
- On organise le projet avant de coder

-------------------------------------

## 4) Créer votre première image Docker

Dans cette section, on crée une image personnalisée.

Créez un dossier de test:

```bash
mkdir ~/test-docker
cd ~/test-docker
```

Créez le fichier Dockerfile:

```bash
cat > Dockerfile << 'EOF'
FROM nginx:alpine
COPY index.html /usr/share/nginx/html/
EXPOSE 80
CMD ["nginx", "-g", "daemon off;"]
EOF
```

Créez index.html:

```bash
cat > index.html << 'EOF'
<!DOCTYPE html>
<html>
<head><title>Test Docker</title></head>
<body>
    <h1>Hello Docker!</h1>
    <p>Ma première image.</p>
</body>
</html>
EOF
```

Construisez l'image:

```bash
docker build -t mon-site:v1 .
```

Lancez un conteneur:

```bash
docker run -d -p 8080:80 --name mon-site mon-site:v1
curl http://localhost:8080
```

Nettoyez:

```bash
docker stop mon-site
docker rm mon-site
```

==> **Ce qu'on a appris:**
- `FROM` = image de base
- `COPY` = copier fichiers vers l'image
- `EXPOSE` = documenter le port
- `CMD` = commande au démarrage
- `docker build -t nom:tag .` construit l'image
- Le `.` = dossier de contexte

-------------------------------------

## 5) Créer une API simple avec Docker

Dans cette section, on crée une vraie API dans le projet.

Allez dans le projet:

```bash
cd ~/Projet_02/services
mkdir inventory-api
cd inventory-api
```

Créez le fichier app.js (API Node.js simple):

```bash
cat > app.js << 'EOF'
const http = require('http');

const products = [
    { id: 1, name: 'Laptop', quantity: 50, price: 1200 },
    { id: 2, name: 'Mouse', quantity: 200, price: 25 },
    { id: 3, name: 'Keyboard', quantity: 150, price: 75 }
];

const server = http.createServer((req, res) => {
    res.setHeader('Content-Type', 'application/json');

    if (req.url === '/api/products' && req.method === 'GET') {
        res.writeHead(200);
        res.end(JSON.stringify(products));
    } else if (req.url === '/api/health' && req.method === 'GET') {
        res.writeHead(200);
        res.end(JSON.stringify({ status: 'healthy' }));
    } else {
        res.writeHead(404);
        res.end(JSON.stringify({ error: 'Not found' }));
    }
});

server.listen(3000, () => {
    console.log('API listening on port 3000');
});
EOF
```

Créez le Dockerfile:

```bash
cat > Dockerfile << 'EOF'
FROM node:18-alpine
WORKDIR /app
COPY app.js .
EXPOSE 3000
CMD ["node", "app.js"]
EOF
```

Construisez et lancez:

```bash
docker build -t inventory-api:v1 .
docker run -d -p 3000:3000 --name inventory-api inventory-api:v1
```

Testez:

```bash
curl http://localhost:3000/api/products
curl http://localhost:3000/api/health
```

Voyez les logs:

```bash
docker logs inventory-api
```

Arrêtez:

```bash
docker stop inventory-api
docker rm inventory-api
```

==> **Ce qu'on a appris:**
- On peut créer une API simple en quelques lignes
- Node.js Alpine = image très légère pour APIs
- `docker logs` montre la sortie de l'application
- L'API est isolée dans son conteneur

-------------------------------------

## 6) Docker Compose - Orchestrer plusieurs services

Dans cette section, on va lancer API + Base de données ensemble.

Allez à la racine du projet:

```bash
cd ~/Projet_02
```

Créez le fichier docker-compose.yml:

```bash
cat > docker-compose.yml << 'EOF'
version: '3.8'

services:
  api:
    build: ./services/inventory-api
    ports:
      - "3000:3000"
    environment:
      - NODE_ENV=development
      - DB_HOST=postgres
    depends_on:
      - postgres
    networks:
      - app-network

  postgres:
    image: postgres:15-alpine
    environment:
      - POSTGRES_DB=stockdb
      - POSTGRES_USER=admin
      - POSTGRES_PASSWORD=secret123
    ports:
      - "5432:5432"
    volumes:
      - postgres_data:/var/lib/postgresql/data
    networks:
      - app-network

  redis:
    image: redis:7-alpine
    ports:
      - "6379:6379"
    networks:
      - app-network

networks:
  app-network:
    driver: bridge

volumes:
  postgres_data:
EOF
```

Démarrez tous les services:

```bash
docker compose up -d
```

Vérifiez l'état:

```bash
docker compose ps
```

Testez l'API:

```bash
curl http://localhost:3000/api/products
```

Voyez les logs:

```bash
docker compose logs -f api
```

Arrêtez tout (Ctrl+C puis):

```bash
docker compose down
```

==> **Ce qu'on a appris:**
- Docker Compose orchestre plusieurs conteneurs
- Un fichier YAML définit tous les services
- `services:` liste les conteneurs
- `depends_on` définit l'ordre de démarrage
- `networks` connecte les conteneurs
- `volumes` persiste les données
- Les services communiquent par leur nom (ex: `postgres`)
- `docker compose up -d` démarre tout
- `docker compose down` arrête tout

-------------------------------------

## 7) Ajouter un script SQL d'initialisation

Dans cette section, on initialise automatiquement la base de données.

Créez le dossier database:

```bash
cd ~/Projet_02
mkdir -p database
cd database
```

Créez le fichier init.sql:

```bash
cat > init.sql << 'EOF'
-- Create products table
CREATE TABLE IF NOT EXISTS products (
    id SERIAL PRIMARY KEY,
    name VARCHAR(255) NOT NULL,
    sku VARCHAR(100) UNIQUE NOT NULL,
    quantity INTEGER NOT NULL DEFAULT 0,
    price DECIMAL(10, 2) NOT NULL,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- Insert sample data
INSERT INTO products (name, sku, quantity, price) VALUES
('Laptop Dell', 'LAP-001', 50, 1200.00),
('Mouse Logitech', 'MOU-001', 200, 25.00),
('Keyboard Mech', 'KEY-001', 150, 75.00);

-- Create index
CREATE INDEX idx_products_sku ON products(sku);
EOF
```

Modifiez le docker-compose.yml pour monter ce fichier:

```bash
cd ~/Projet_02
```

Éditez docker-compose.yml (ajoutez cette ligne dans le service postgres, section volumes):

```yaml
    volumes:
      - postgres_data:/var/lib/postgresql/data
      - ./database/init.sql:/docker-entrypoint-initdb.d/init.sql
```

Version complète du service postgres:

```bash
cat > docker-compose.yml << 'EOF'
version: '3.8'

services:
  api:
    build: ./services/inventory-api
    ports:
      - "3000:3000"
    environment:
      - NODE_ENV=development
      - DB_HOST=postgres
    depends_on:
      - postgres
    networks:
      - app-network

  postgres:
    image: postgres:15-alpine
    environment:
      - POSTGRES_DB=stockdb
      - POSTGRES_USER=admin
      - POSTGRES_PASSWORD=secret123
    ports:
      - "5432:5432"
    volumes:
      - postgres_data:/var/lib/postgresql/data
      - ./database/init.sql:/docker-entrypoint-initdb.d/init.sql
    networks:
      - app-network

  redis:
    image: redis:7-alpine
    ports:
      - "6379:6379"
    networks:
      - app-network

networks:
  app-network:
    driver: bridge

volumes:
  postgres_data:
EOF
```

Redémarrez avec init DB:

```bash
docker compose down -v
docker compose up -d
```

Attendez 10 secondes puis testez:

```bash
docker compose exec postgres psql -U admin -d stockdb -c "SELECT * FROM products;"
```

==> **Ce qu'on a appris:**
- `/docker-entrypoint-initdb.d/` exécute les scripts SQL au premier démarrage
- Les volumes persistent les données entre redémarrages
- `-v` dans `docker compose down` supprime les volumes (pour réinitialiser)
- On peut se connecter à PostgreSQL depuis l'hôte
- Les données sont créées automatiquement

-------------------------------------

## 8) Volumes - Persister les données

Dans cette section, on comprend comment les données survivent aux redémarrages.

Créez un volume:

```bash
docker volume create mes-donnees
docker volume ls
```

Utilisez le volume:

```bash
docker run -d \
  --name test-volume \
  -v mes-donnees:/data \
  alpine sh -c "echo 'Hello' > /data/test.txt && sleep 3600"
```

Vérifiez:

```bash
docker exec test-volume cat /data/test.txt
```

Supprimez le conteneur:

```bash
docker stop test-volume
docker rm test-volume
```

Recréez et vérifiez que les données sont toujours là:

```bash
docker run -d \
  --name test-volume2 \
  -v mes-donnees:/data \
  alpine sleep 3600

docker exec test-volume2 cat /data/test.txt
```

Nettoyez:

```bash
docker stop test-volume2
docker rm test-volume2
docker volume rm mes-donnees
```

==> **Ce qu'on a appris:**
- Les volumes persistent après suppression du conteneur
- 3 types: volumes nommés, bind mounts, tmpfs
- Volumes nommés = gérés par Docker (prod)
- Bind mounts = monter dossier hôte (dev)
- `-v nom:/path` monte un volume
- `-v $(pwd):/app` monte dossier actuel

-------------------------------------

## 9) Réseaux - Connecter les conteneurs

Dans cette section, on teste la communication entre conteneurs.

Créez un réseau:

```bash
docker network create test-network
docker network ls
```

Lancez une DB:

```bash
docker run -d \
  --name test-db \
  --network test-network \
  -e POSTGRES_PASSWORD=secret \
  postgres:15-alpine
```

Connectez-vous depuis un autre conteneur:

```bash
docker run -it --rm \
  --network test-network \
  postgres:15-alpine \
  psql -h test-db -U postgres
```

(Tapez `\q` pour quitter psql)

Testez avec ping:

```bash
docker run --rm \
  --network test-network \
  alpine ping -c 3 test-db
```

Nettoyez:

```bash
docker stop test-db
docker rm test-db
docker network rm test-network
```

==> **Ce qu'on a appris:**
- Les conteneurs sur le même réseau communiquent par leur nom
- Le nom du conteneur = nom DNS
- Docker Compose crée automatiquement un réseau
- Pas besoin d'exposer les ports pour communication interne

-------------------------------------

## 10) Variables d'environnement

Dans cette section, on configure l'application sans rebuild.

Passez des variables:

```bash
docker run -d \
  -e DB_USER=admin \
  -e DB_PASSWORD=secret \
  --name test-env \
  alpine sh -c 'echo "User: $DB_USER, Pass: $DB_PASSWORD" && sleep 3600'
```

Vérifiez:

```bash
docker logs test-env
```

Créez un fichier .env:

```bash
cd ~/Projet_02
cat > .env << 'EOF'
POSTGRES_DB=stockdb
POSTGRES_USER=admin
POSTGRES_PASSWORD=secret123
NODE_ENV=development
EOF
```

Utilisez dans docker-compose (déjà fait dans notre docker-compose.yml):

```yaml
services:
  postgres:
    env_file:
      - .env
```

Nettoyez:

```bash
docker stop test-env
docker rm test-env
```

==> **Ce qu'on a appris:**
- Variables d'environnement configurent sans rebuild
- `-e KEY=VALUE` passe une variable
- `env_file` charge depuis un fichier
- `.env` ne doit JAMAIS être dans Git
- Créez `.env.example` comme template

-------------------------------------

## 11) Debugging

Dans cette section, on apprend à débugger les problèmes.

Voyez les logs:

```bash
cd ~/Projet_02
docker compose logs api
docker compose logs -f api  # Temps réel
docker compose logs --tail 50 api
```

Entrez dans un conteneur:

```bash
docker compose exec api sh
# Dedans: ls, ps, env, exit
```

Inspectez:

```bash
docker compose exec api env
docker stats
docker inspect inventory_api
```

Problèmes courants:

```bash
# Port occupé
sudo lsof -i :3000
docker run -p 3001:3000 mon-image  # Changer de port

# Conteneur s'arrête
docker logs mon-conteneur
docker ps -a
docker run -it mon-image sh

# Problème réseau
docker network inspect app-network
docker compose exec api ping postgres

# Problème permissions
docker compose exec api ls -la /data
```

==> **Ce qu'on a appris:**
- `docker logs` = première commande debug
- `docker exec -it` = entrer dans conteneur
- `docker inspect` = toutes les infos
- `docker stats` = ressources
- Toujours vérifier les logs en premier

-------------------------------------

## 12) Nettoyage

Dans cette section, on libère de l'espace disque.

Voyez l'utilisation:

```bash
docker system df
```

Nettoyez:

```bash
# Conteneurs arrêtés
docker container prune

# Images non utilisées
docker image prune
docker image prune -a

# Volumes non utilisés
docker volume prune

# Tout nettoyer
docker system prune -a --volumes
```

Arrêtez le projet:

```bash
cd ~/Projet_02
docker compose down
```

==> **Ce qu'on a appris:**
- Docker consomme vite l'espace
- `docker system df` = voir usage
- `prune` supprime ce qui n'est pas utilisé
- `-a` = même ressources récentes
- `--volumes` = DANGER pour les données
- Nettoyage hebdomadaire recommandé

-------------------------------------

## Résumé des commandes essentielles

Conteneurs:
```bash
docker run -d -p 8080:80 --name app nginx
docker ps
docker stop app
docker rm app
docker logs -f app
docker exec -it app sh
```

Images:
```bash
docker build -t nom:tag .
docker images
docker rmi mon-image
```

Docker Compose:
```bash
docker compose up -d
docker compose down
docker compose ps
docker compose logs -f
docker compose exec api sh
```

Nettoyage:
```bash
docker system df
docker system prune -a --volumes
```

-------------------------------------

## Conclusion

Vous avez construit:
- ✅ Une API simple containerisée
- ✅ Une base PostgreSQL avec init automatique
- ✅ Un cache Redis
- ✅ Orchestration avec Docker Compose
- ✅ Volumes pour persistance
- ✅ Réseaux pour communication

**Prochaine étape:** TP02 - PostgreSQL où vous allez créer le schéma complet de la base de données

**Votre projet maintenant:**
```
Projet_02/
├── docker-compose.yml
├── .env
├── README.md
├── services/
│   └── inventory-api/
│       ├── app.js
│       └── Dockerfile
└── database/
    └── init.sql
```
