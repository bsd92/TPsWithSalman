# TP10 : Terraform - Infrastructure as Code
-------------------------------------

**Objectif:** Provisionner l'infrastructure avec Terraform

**Durée:** 1 jour (7 heures)

**Prérequis:** TP01 à TP09 complétés

-------------------------------------

## 1) Installer Terraform

Vérifiez si Terraform est installé:

```bash
terraform version
```

Si pas installé, installez Terraform:

```bash
# Télécharger Terraform
wget https://releases.hashicorp.com/terraform/1.6.0/terraform_1.6.0_linux_amd64.zip

# Vérifier que unzip est installé
which unzip || echo "unzip not found - install with: sudo apt install unzip -y"

# Extraire
unzip terraform_1.6.0_linux_amd64.zip

# Installer dans ~/.local/bin (pas besoin de sudo)
mkdir -p ~/.local/bin
mv terraform ~/.local/bin/
rm terraform_1.6.0_linux_amd64.zip

# Ajouter au PATH si nécessaire (ajouter à ~/.bashrc ou ~/.zshrc)
export PATH=$PATH:~/.local/bin

# Vérifier l'installation
terraform version
```

==> **Ce qu'on a appris:**
- Terraform = IaC déclaratif
- HCL = HashiCorp Configuration Language
- Installation locale dans ~/.local/bin sans privilèges root

-------------------------------------

## 2) Créer l'infrastructure

```bash
mkdir -p ~/Projet_02/terraform

cat > ~/Projet_02/terraform/main.tf << 'ENDTF'
terraform {
  required_providers {
    docker = {
      source  = "kreuzwerker/docker"
      version = "~> 3.0"
    }
  }
}

provider "docker" {}

resource "docker_network" "app_network" {
  name = "app-network"
}

resource "docker_volume" "postgres_data" {
  name = "postgres_data"
}

resource "docker_container" "postgres" {
  name  = "postgres"
  image = "postgres:15-alpine"
  
  env = [
    "POSTGRES_DB=stockdb",
    "POSTGRES_USER=admin",
    "POSTGRES_PASSWORD=secret123"
  ]
  
  ports {
    internal = 5432
    external = 5432
  }
  
  networks_advanced {
    name = docker_network.app_network.name
  }
  
  volumes {
    volume_name    = docker_volume.postgres_data.name
    container_path = "/var/lib/postgresql/data"
  }
}
ENDTF
```

==> **Ce qu'on a appris:**
- resource = déclarer ressource
- provider = fournisseur (AWS, Azure, Docker...)
- terraform init = initialiser
- terraform plan = prévisualiser
- terraform apply = créer infrastructure

-------------------------------------

## 3) Modules Terraform

```bash
mkdir ~/Projet_02/terraform/modules/database

cat > ~/Projet_02/terraform/modules/database/main.tf << 'ENDTF'
variable "db_name" {}
variable "db_user" {}
variable "db_password" {}

resource "docker_container" "db" {
  name  = var.db_name
  image = "postgres:15-alpine"
  env = [
    "POSTGRES_DB=${var.db_name}",
    "POSTGRES_USER=${var.db_user}",
    "POSTGRES_PASSWORD=${var.db_password}"
  ]
}

output "db_host" {
  value = docker_container.db.name
}
ENDTF
```

Utiliser le module:

```hcl
module "database" {
  source = "./modules/database"
  db_name = "stockdb"
  db_user = "admin"
  db_password = "secret"
}
```

==> **Ce qu'on a appris:**
- Modules = réutiliser code
- Variables = paramétrer
- Outputs = exposer valeurs
- DRY = Don't Repeat Yourself

-------------------------------------

## Résumé

Vous maîtrisez maintenant:
- ✅ Terraform syntax (HCL)
- ✅ Providers et resources
- ✅ Variables et outputs
- ✅ Modules réutilisables
- ✅ State management
- ✅ Infrastructure versionnée

**Prochaine étape:** TP11 - AWS Services
