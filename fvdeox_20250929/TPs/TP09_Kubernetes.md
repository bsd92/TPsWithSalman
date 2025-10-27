# TP09 : Kubernetes - Orchestration de Containers
-------------------------------------

**Objectif:** Déployer et orchestrer les microservices avec Kubernetes

**Durée:** 1 jour (7 heures)

**Ce que vous allez construire:** Cluster Kubernetes avec API, DB, Redis

**Prérequis:** TP01 à TP08 complétés

-------------------------------------

## 1) Installer Kubernetes (Minikube/K3s)

Vérifiez si Minikube et kubectl sont installés:

```bash
minikube version
kubectl version --client
```

Si pas installés, installez-les:

```bash
# Installer Minikube
curl -LO https://storage.googleapis.com/minikube/releases/latest/minikube-linux-amd64
mkdir -p ~/.local/bin
install minikube-linux-amd64 ~/.local/bin/minikube
rm minikube-linux-amd64

# Ajouter au PATH si nécessaire (ajouter à ~/.bashrc ou ~/.zshrc)
export PATH=$PATH:~/.local/bin

# Installer kubectl
curl -LO "https://dl.k8s.io/release/$(curl -L -s https://dl.k8s.io/release/stable.txt)/bin/linux/amd64/kubectl"
install kubectl ~/.local/bin/kubectl
rm kubectl

# Vérifier les installations
minikube version
kubectl version --client
```

Démarrez Minikube:

```bash
minikube start --driver=docker
kubectl cluster-info
```

==> **Ce qu'on a appris:**
- Minikube = Kubernetes local pour dev
- kubectl = CLI pour gérer K8s
- --driver=docker = utilise Docker au lieu de VM
- ~/.local/bin = installation locale sans sudo
- Pods, Deployments, Services concepts de base

-------------------------------------

## 2) Créer les manifests Kubernetes

Créez les fichiers YAML:

```bash
mkdir -p ~/Projet_02/k8s

cat > ~/Projet_02/k8s/product-api-deployment.yaml << 'ENDYAML'
apiVersion: apps/v1
kind: Deployment
metadata:
  name: product-api
spec:
  replicas: 3
  selector:
    matchLabels:
      app: product-api
  template:
    metadata:
      labels:
        app: product-api
    spec:
      containers:
      - name: product-api
        image: product-api:latest
        imagePullPolicy: Never
        ports:
        - containerPort: 5000
        env:
        - name: ASPNETCORE_ENVIRONMENT
          value: "Production"
        - name: ConnectionStrings__DefaultConnection
          valueFrom:
            secretKeyRef:
              name: db-secret
              key: connection-string
ENDYAML

cat > ~/Projet_02/k8s/product-api-service.yaml << 'ENDYAML'
apiVersion: v1
kind: Service
metadata:
  name: product-api-service
spec:
  type: LoadBalancer
  selector:
    app: product-api
  ports:
  - port: 80
    targetPort: 5000
ENDYAML
```

==> **Ce qu'on a appris:**
- Deployment = définir replicas et rolling updates
- Service = exposer pods avec load balancing
- replicas: 3 = haute disponibilité

-------------------------------------

## 3) Créer ConfigMaps et Secrets

```bash
kubectl create secret generic db-secret \
  --from-literal=connection-string='Host=postgres;Database=stockdb;Username=admin;Password=secret'

kubectl create configmap app-config \
  --from-literal=redis-host=redis \
  --from-literal=rabbitmq-host=rabbitmq
```

==> **Ce qu'on a appris:**
- ConfigMap = configuration non sensible
- Secret = données sensibles (base64)
- Séparation config et code

-------------------------------------

## 4) Déployer sur Kubernetes

```bash
kubectl apply -f ~/Projet_02/k8s/
kubectl get pods
kubectl get services
kubectl logs -f product-api-xxx
```

==> **Ce qu'on a appris:**
- kubectl apply = déployer manifests
- kubectl get = lister ressources
- kubectl logs = voir logs
- kubectl describe pod = debugger

-------------------------------------

## 5) Scaling et Rolling Updates

```bash
# Scale horizontalement
kubectl scale deployment product-api --replicas=5

# Rolling update
kubectl set image deployment/product-api product-api=product-api:v2

# Rollback
kubectl rollout undo deployment/product-api

# Autoscaling
kubectl autoscale deployment product-api --cpu-percent=70 --min=2 --max=10
```

==> **Ce qu'on a appris:**
- Scale = augmenter/diminuer replicas
- Rolling update = zero downtime
- Rollback = revenir version précédente
- HPA = autoscaling basé CPU/mémoire

-------------------------------------

## Résumé

Vous maîtrisez maintenant:
- ✅ Concepts Kubernetes (Pods, Deployments, Services)
- ✅ Manifests YAML
- ✅ ConfigMaps et Secrets
- ✅ Scaling horizontal
- ✅ Rolling updates et rollbacks
- ✅ Autoscaling

**Prochaine étape:** TP10 - Terraform
