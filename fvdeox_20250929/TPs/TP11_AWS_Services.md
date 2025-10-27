# TP11 : AWS Services (S3, SQS, RDS)
-------------------------------------

**Objectif:** Utiliser les services cloud AWS

**Durée:** 1 jour (7 heures)

**Prérequis:** TP01 à TP10 complétés

-------------------------------------

## 1) Installer LocalStack (simulation AWS locale)

**Note:** On utilise LocalStack pour simuler AWS localement et éviter les coûts.

Ajoutez LocalStack au docker-compose.yml:

```bash
cd ~/Projet_02

cat >> docker-compose.yml << 'ENDLOCALSTACK'

  localstack:
    image: localstack/localstack:latest
    ports:
      - "4566:4566"  # LocalStack endpoint
      - "4571:4571"  # S3 legacy endpoint
    environment:
      - SERVICES=s3,sqs,rds
      - DEBUG=1
      - DATA_DIR=/tmp/localstack/data
    volumes:
      - localstack_data:/tmp/localstack
    networks:
      - app-network

volumes:
  localstack_data:
ENDLOCALSTACK
```

Démarrez LocalStack:

```bash
docker compose up -d localstack
```

Vérifiez que LocalStack fonctionne:

```bash
docker compose logs localstack | grep "Ready"
```

Installez AWS CLI (pour interagir avec LocalStack):

```bash
# Vérifier si AWS CLI est installé
aws --version

# Si pas installé:
curl "https://awscli.amazonaws.com/awscli-exe-linux-x86_64.zip" -o "awscliv2.zip"
unzip awscliv2.zip
mkdir -p ~/.local/bin
./aws/install -i ~/.local/aws-cli -b ~/.local/bin
rm -rf aws awscliv2.zip

# Ajouter au PATH
export PATH=$PATH:~/.local/bin

# Vérifier
aws --version
```

Configurez AWS CLI pour LocalStack:

```bash
aws configure
# AWS Access Key ID: test
# AWS Secret Access Key: test
# Default region: eu-west-1
# Default output: json
```

==> **Ce qu'on a appris:**
- LocalStack = émulateur AWS local gratuit
- Port 4566 = endpoint unique pour tous les services
- Credentials "test/test" = suffisant pour LocalStack
- SERVICES = quels services AWS activer
- Pas de coûts AWS avec LocalStack!

-------------------------------------

## 2) Utiliser S3 pour stockage

**Note:** Ajoutez `--endpoint-url=http://localhost:4566` à toutes les commandes AWS pour utiliser LocalStack.

```bash
cd ~/Projet_02

# Créer un fichier de test
echo "id,name,sku,quantity,price" > data/products.csv
echo "1,Laptop,LAP-001,50,1200" >> data/products.csv

# Créer bucket
aws --endpoint-url=http://localhost:4566 s3 mb s3://mon-projet-stockage

# Upload fichier
aws --endpoint-url=http://localhost:4566 s3 cp data/products.csv s3://mon-projet-stockage/

# Lister
aws --endpoint-url=http://localhost:4566 s3 ls s3://mon-projet-stockage/

# Télécharger
aws --endpoint-url=http://localhost:4566 s3 cp s3://mon-projet-stockage/products.csv ./downloaded.csv
```

Dans l'API .NET:

```bash
dotnet add package AWSSDK.S3
```

```csharp
using Amazon.S3;
using Amazon.S3.Model;

var s3Client = new AmazonS3Client();
var putRequest = new PutObjectRequest
{
    BucketName = "mon-projet-stockage",
    Key = "products.csv",
    FilePath = "data/products.csv"
};
await s3Client.PutObjectAsync(putRequest);
```

==> **Ce qu'on a appris:**
- S3 = stockage objet scalable
- Buckets = conteneurs
- Objects = fichiers
- SDK .NET pour intégrer

-------------------------------------

## 3) Utiliser SQS pour messaging

```bash
# Créer queue
aws --endpoint-url=http://localhost:4566 sqs create-queue --queue-name product-events

# La commande retourne l'URL de la queue, exemple:
# "QueueUrl": "http://localhost:4566/000000000000/product-events"

# Envoyer message
aws --endpoint-url=http://localhost:4566 sqs send-message \
  --queue-url http://localhost:4566/000000000000/product-events \
  --message-body '{"event":"product.created","id":123}'

# Recevoir messages
aws --endpoint-url=http://localhost:4566 sqs receive-message \
  --queue-url http://localhost:4566/000000000000/product-events
```

==> **Ce qu'on a appris:**
- SQS = queue managée AWS
- Alternative à RabbitMQ
- Pay-per-use
- Scalabilité automatique

-------------------------------------

## 4) Utiliser RDS PostgreSQL

```bash
# Créer RDS avec Terraform
resource "aws_db_instance" "postgres" {
  identifier           = "stockdb"
  engine              = "postgres"
  engine_version      = "15.3"
  instance_class      = "db.t3.micro"
  allocated_storage   = 20
  username            = "admin"
  password            = var.db_password
  skip_final_snapshot = true
}
```

==> **Ce qu'on a appris:**
- RDS = base de données managée
- Backups automatiques
- Multi-AZ pour HA
- Plus cher que self-hosted

-------------------------------------

## Résumé

Vous maîtrisez maintenant:
- ✅ AWS CLI
- ✅ S3 pour stockage fichiers
- ✅ SQS pour messaging
- ✅ RDS pour databases
- ✅ IAM pour permissions
- ✅ Intégration dans .NET

**Prochaine étape:** TP12 - Apache Kafka
