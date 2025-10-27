# TP08 : Jenkins CI/CD Pipeline
-------------------------------------

**Objectif:** Automatiser le build, test et déploiement avec Jenkins

**Durée:** 1 jour (7 heures)

**Ce que vous allez construire:** Pipeline CI/CD complet pour l'API .NET

**Prérequis:** TP01 à TP07 complétés

-------------------------------------

## 1) Installer Jenkins avec Docker

Dans cette section, on installe Jenkins.

Ajoutez Jenkins au docker-compose.yml:

```bash
cd ~/Projet_02

cat >> docker-compose.yml << 'EOF'

  jenkins:
    image: jenkins/jenkins:lts
    ports:
      - "8080:8080"
      - "50000:50000"
    volumes:
      - jenkins_data:/var/jenkins_home
      - /var/run/docker.sock:/var/run/docker.sock
    networks:
      - app-network
    environment:
      - JAVA_OPTS=-Djenkins.install.runSetupWizard=false
EOF
```

Ajoutez le volume:

```bash
# Dans la section volumes:
#   jenkins_data:
```

Démarrez Jenkins:

```bash
docker compose up -d jenkins
```

Récupérez le mot de passe initial:

```bash
docker compose exec jenkins cat /var/jenkins_home/secrets/initialAdminPassword
```

Ouvrez Jenkins:

```bash
echo "http://localhost:8080"
# Entrez le password
# Installez plugins suggérés
```

==> **Ce qu'on a appris:**
- Jenkins = serveur CI/CD open source
- Port 8080 = interface web
- Port 50000 = agents Jenkins
- Volume = persister configuration
- Docker socket = build images depuis Jenkins

-------------------------------------

## 2) Configurer Jenkins

Dans cette section, on configure les plugins nécessaires.

Installez les plugins:

1. Allez dans "Manage Jenkins" → "Manage Plugins"
2. Installez:
   - Docker Pipeline
   - Git
   - Pipeline
   - Blue Ocean (optionnel, UI moderne)

Configurez Docker:

1. "Manage Jenkins" → "Configure System"
2. Ajoutez "Docker" dans "Cloud"
3. Docker Host URI: `unix:///var/run/docker.sock`

Créez credentials:

1. "Manage Jenkins" → "Manage Credentials"
2. Ajoutez:
   - GitHub token (pour pull code)
   - Docker Hub credentials (pour push images)

==> **Ce qu'on a appris:**
- Plugins = étendre fonctionnalités Jenkins
- Credentials = stocker secrets sécurisés
- Cloud = exécuter builds dans containers
- Blue Ocean = UI moderne pour pipelines

-------------------------------------

## 3) Créer un Jenkinsfile

Dans cette section, on définit le pipeline as code.

Créez Jenkinsfile:

```bash
cd ~/Projet_02/services/product-api/ProductApi

cat > Jenkinsfile << 'EOF'
pipeline {
    agent any
    
    environment {
        DOCKER_IMAGE = 'product-api'
        DOCKER_TAG = "${env.BUILD_NUMBER}"
    }
    
    stages {
        stage('Checkout') {
            steps {
                echo 'Pulling code from Git...'
                checkout scm
            }
        }
        
        stage('Restore Dependencies') {
            steps {
                echo 'Restoring .NET dependencies...'
                sh 'dotnet restore'
            }
        }
        
        stage('Build') {
            steps {
                echo 'Building .NET application...'
                sh 'dotnet build --configuration Release --no-restore'
            }
        }
        
        stage('Test') {
            steps {
                echo 'Running tests...'
                sh 'dotnet test --no-build --verbosity normal'
            }
        }
        
        stage('Docker Build') {
            steps {
                echo 'Building Docker image...'
                sh "docker build -t ${DOCKER_IMAGE}:${DOCKER_TAG} ."
                sh "docker tag ${DOCKER_IMAGE}:${DOCKER_TAG} ${DOCKER_IMAGE}:latest"
            }
        }
        
        stage('Docker Push') {
            when {
                branch 'main'
            }
            steps {
                echo 'Pushing Docker image...'
                withCredentials([usernamePassword(credentialsId: 'dockerhub', usernameVariable: 'USER', passwordVariable: 'PASS')]) {
                    sh 'echo $PASS | docker login -u $USER --password-stdin'
                    sh "docker push ${DOCKER_IMAGE}:${DOCKER_TAG}"
                    sh "docker push ${DOCKER_IMAGE}:latest"
                }
            }
        }
        
        stage('Deploy') {
            when {
                branch 'main'
            }
            steps {
                echo 'Deploying application...'
                sh 'docker compose up -d --no-deps product-api'
            }
        }
    }
    
    post {
        success {
            echo 'Pipeline succeeded!'
        }
        failure {
            echo 'Pipeline failed!'
        }
        always {
            echo 'Cleaning up...'
            sh 'docker system prune -f'
        }
    }
}
EOF
```

==> **Ce qu'on a appris:**
- Jenkinsfile = pipeline as code
- agent any = exécuter sur n'importe quel agent
- stages = étapes du pipeline
- environment = variables d'environnement
- when = condition d'exécution
- post = actions après pipeline
- withCredentials = utiliser secrets

-------------------------------------

## 4) Créer un projet Jenkins

Dans cette section, on configure le job Jenkins.

Créez le projet:

1. Jenkins → "New Item"
2. Nom: "product-api-pipeline"
3. Type: "Pipeline"
4. OK

Configurez:

1. **General:**
   - Description: "Build and deploy Product API"
   - GitHub project URL (si applicable)

2. **Build Triggers:**
   - Cochez "GitHub hook trigger for GITScm polling"
   - Ou "Poll SCM": `H/5 * * * *` (toutes les 5 min)

3. **Pipeline:**
   - Definition: "Pipeline script from SCM"
   - SCM: Git
   - Repository URL: votre repo
   - Branch: */main
   - Script Path: services/product-api/ProductApi/Jenkinsfile

4. Sauvegardez

==> **Ce qu'on a appris:**
- Pipeline job = exécuter Jenkinsfile
- SCM polling = vérifier changements Git
- Webhook = GitHub déclenche build automatiquement
- Branch = quelle branche surveiller

-------------------------------------

## 5) Exécuter le premier build

Dans cette section, on lance le pipeline.

Lancez le build:

1. Allez sur le projet
2. Cliquez "Build Now"
3. Regardez les logs en temps réel

Vérifiez chaque stage:

```
✅ Checkout - Code pulled
✅ Restore - Dependencies restored
✅ Build - Compiled successfully
✅ Test - All tests passed
✅ Docker Build - Image created
✅ Docker Push - Image pushed (if main branch)
✅ Deploy - Container updated
```

Inspectez les logs:

```bash
# Dans Jenkins UI ou:
docker compose logs jenkins | tail -100
```

==> **Ce qu'on a appris:**
- Build Now = déclencher manuellement
- Console Output = logs du build
- Stage View = visualiser progression
- Durée de chaque stage
- Blue Ocean = meilleure visualisation

-------------------------------------

## 6) Ajouter des tests unitaires

Dans cette section, on ajoute des tests à l'API.

Créez projet de tests:

```bash
cd ~/Projet_02/services/product-api
dotnet new xunit -n ProductApi.Tests
cd ProductApi.Tests
dotnet add reference ../ProductApi/ProductApi.csproj
dotnet add package Moq --version 4.20.70
dotnet add package FluentAssertions --version 6.12.0
```

Créez ProductsControllerTests.cs:

```bash
cat > ProductsControllerTests.cs << 'EOF'
using Xunit;
using Moq;
using FluentAssertions;
using ProductApi.Controllers;
using ProductApi.Data;
using ProductApi.Services;
using Microsoft.Extensions.Logging;

namespace ProductApi.Tests;

public class ProductsControllerTests
{
    [Fact]
    public void GetProducts_ShouldReturnProducts()
    {
        // Arrange
        var mockContext = new Mock<AppDbContext>();
        var mockPublisher = new Mock<IMessagePublisher>();
        var mockCache = new Mock<ICacheService>();
        var mockLogger = new Mock<ILogger<ProductsController>>();
        
        var controller = new ProductsController(
            mockContext.Object,
            mockPublisher.Object,
            mockCache.Object,
            mockLogger.Object
        );
        
        // Act
        var result = controller.GetProducts();
        
        // Assert
        result.Should().NotBeNull();
    }
}
EOF
```

Lancez les tests:

```bash
dotnet test
```

==> **Ce qu'on a appris:**
- xUnit = framework de test .NET
- Moq = créer des mocks
- FluentAssertions = assertions lisibles
- Arrange-Act-Assert = pattern de test
- Jenkins exécutera ces tests automatiquement

-------------------------------------

## 7) Configurer les notifications

Dans cette section, on ajoute des notifications.

Installez plugins notification:

1. Manage Jenkins → Plugins
2. Installez "Email Extension"
3. Configure email SMTP

Ajoutez au Jenkinsfile:

```groovy
post {
    success {
        emailext (
            subject: "✅ Build Success: ${env.JOB_NAME} #${env.BUILD_NUMBER}",
            body: "Build succeeded!\nCheck: ${env.BUILD_URL}",
            to: 'team@example.com'
        )
    }
    failure {
        emailext (
            subject: "❌ Build Failed: ${env.JOB_NAME} #${env.BUILD_NUMBER}",
            body: "Build failed!\nCheck: ${env.BUILD_URL}",
            to: 'team@example.com'
        )
    }
}
```

Ou intégration Slack:

```groovy
post {
    always {
        slackSend(
            channel: '#builds',
            color: currentBuild.result == 'SUCCESS' ? 'good' : 'danger',
            message: "Build ${env.BUILD_NUMBER}: ${currentBuild.result}"
        )
    }
}
```

==> **Ce qu'on a appris:**
- emailext = envoyer emails
- slackSend = notifier sur Slack
- currentBuild = infos du build en cours
- Notifications = alerter équipe rapidement

-------------------------------------

## 8) Multi-branch pipeline

Dans cette section, on gère plusieurs branches.

Créez Multi-branch Pipeline:

1. New Item → "Multibranch Pipeline"
2. Nom: "product-api-multibranch"
3. Branch Sources → Git
4. Repository URL
5. Découvrir branches automatiquement

Jenkinsfile adapté aux branches:

```groovy
pipeline {
    agent any
    
    stages {
        stage('Build') {
            steps {
                echo "Building branch: ${env.BRANCH_NAME}"
                sh 'dotnet build'
            }
        }
        
        stage('Deploy to Dev') {
            when {
                branch 'develop'
            }
            steps {
                echo 'Deploying to DEV environment'
            }
        }
        
        stage('Deploy to Staging') {
            when {
                branch 'staging'
            }
            steps {
                echo 'Deploying to STAGING environment'
            }
        }
        
        stage('Deploy to Production') {
            when {
                branch 'main'
            }
            steps {
                input 'Deploy to production?'
                echo 'Deploying to PRODUCTION environment'
            }
        }
    }
}
```

==> **Ce qu'on a appris:**
- Multibranch = pipeline par branche
- env.BRANCH_NAME = nom de la branche
- input = demander confirmation
- Environnements: dev, staging, production
- Feature branches = testées automatiquement

-------------------------------------

## 9) Quality gates et code coverage

Dans cette section, on ajoute des quality gates.

Installez SonarQube:

```bash
# Ajoutez au docker-compose.yml
  sonarqube:
    image: sonarqube:community
    ports:
      - "9000:9000"
    environment:
      - SONAR_ES_BOOTSTRAP_CHECKS_DISABLE=true
    networks:
      - app-network
```

Configurez dans Jenkinsfile:

```groovy
stage('Code Analysis') {
    steps {
        withSonarQubeEnv('SonarQube') {
            sh 'dotnet sonarscanner begin /k:"product-api"'
            sh 'dotnet build'
            sh 'dotnet sonarscanner end'
        }
    }
}

stage('Quality Gate') {
    steps {
        timeout(time: 1, unit: 'HOURS') {
            waitForQualityGate abortPipeline: true
        }
    }
}
```

Ajoutez code coverage:

```bash
dotnet add package coverlet.collector
dotnet test /p:CollectCoverage=true /p:CoverletOutputFormat=opencover
```

==> **Ce qu'on a appris:**
- SonarQube = analyse qualité code
- Quality Gate = bloquer si qualité insuffisante
- Code coverage = pourcentage code testé
- waitForQualityGate = attendre résultat
- Bugs, vulnerabilities, code smells détectés

-------------------------------------

## 10) Backup et disaster recovery

Dans cette section, on sauvegarde la config Jenkins.

Backup Jenkins:

```bash
cat > scripts/backup-jenkins.sh << 'EOF'
#!/bin/bash

BACKUP_DIR=~/Projet_02/backups/jenkins
DATE=$(date +%Y%m%d_%H%M%S)

mkdir -p $BACKUP_DIR

# Backup Jenkins home
docker compose exec jenkins tar czf /tmp/jenkins-backup.tar.gz /var/jenkins_home
docker cp jenkins:/tmp/jenkins-backup.tar.gz $BACKUP_DIR/jenkins_$DATE.tar.gz

echo "Jenkins backup saved: $BACKUP_DIR/jenkins_$DATE.tar.gz"
EOF

chmod +x scripts/backup-jenkins.sh
```

Restaurer:

```bash
cat > scripts/restore-jenkins.sh << 'EOF'
#!/bin/bash

BACKUP_FILE=$1

if [ -z "$BACKUP_FILE" ]; then
    echo "Usage: ./restore-jenkins.sh <backup-file>"
    exit 1
fi

docker cp $BACKUP_FILE jenkins:/tmp/restore.tar.gz
docker compose exec jenkins tar xzf /tmp/restore.tar.gz -C /

echo "Jenkins restored. Restart: docker compose restart jenkins"
EOF

chmod +x scripts/restore-jenkins.sh
```

==> **Ce qu'on a appris:**
- Backup régulier = essentiel
- jenkins_home = tout la config
- Automatiser avec cron
- Tester restauration régulièrement
- Versionner Jenkinsfile = config as code

-------------------------------------

## Résumé

Vous maîtrisez maintenant:
- ✅ Installation Jenkins avec Docker
- ✅ Jenkinsfile et pipeline as code
- ✅ Stages: build, test, deploy
- ✅ Tests unitaires automatiques
- ✅ Docker build et push
- ✅ Notifications email/Slack
- ✅ Multi-branch pipelines
- ✅ Quality gates avec SonarQube
- ✅ Code coverage
- ✅ Backup et restore

**Prochaine étape:** TP09 - Kubernetes où vous orchestrerez les containers

**Votre projet maintenant:**
```
Projet_02/
├── docker-compose.yml (+ Jenkins)
├── services/
│   └── product-api/
│       ├── ProductApi/
│       │   └── Jenkinsfile
│       └── ProductApi.Tests/
│           └── ProductsControllerTests.cs
└── scripts/
    ├── backup-jenkins.sh
    └── restore-jenkins.sh
```
