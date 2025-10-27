# TP14 : Ansible - Configuration Management
-------------------------------------

**Objectif:** Automatiser configuration avec Ansible

**Durée:** 1 jour (7 heures)

**Prérequis:** TP01 à TP13 complétés

-------------------------------------

## 1) Installer Ansible

Vérifiez si Ansible est installé:

```bash
ansible --version
```

Si pas installé, installez Ansible:

```bash
# Sur Ubuntu/Debian (nécessite sudo)
sudo apt update
sudo apt install -y ansible

# Alternative: installation via pip (sans sudo)
python3 -m pip install --user ansible

# Ajouter au PATH si installation via pip
export PATH=$PATH:~/.local/bin

# Vérifier l'installation
ansible --version
```

==> **Ce qu'on a appris:**
- Ansible = automation agentless
- SSH pour communiquer
- YAML pour playbooks
- Idempotent = réexécuter safe
- Installation possible via apt (sudo) ou pip (sans sudo)

-------------------------------------

## 2) Inventory

```bash
mkdir ~/Projet_02/ansible
cd ~/Projet_02/ansible

cat > inventory.ini << 'ENDINV'
[webservers]
web1 ansible_host=192.168.1.10 ansible_user=ubuntu
web2 ansible_host=192.168.1.11 ansible_user=ubuntu

[databases]
db1 ansible_host=192.168.1.20 ansible_user=ubuntu

[all:vars]
ansible_python_interpreter=/usr/bin/python3
ENDINV
```

==> **Ce qu'on a appris:**
- Inventory = liste serveurs
- Groups = organiser serveurs
- Variables = paramètres

-------------------------------------

## 3) Playbook

```yaml
# playbook.yml
---
- name: Deploy Product API
  hosts: webservers
  become: yes
  
  tasks:
    - name: Update apt cache
      apt:
        update_cache: yes
    
    - name: Install Docker
      apt:
        name: docker.io
        state: present
    
    - name: Start Docker service
      service:
        name: docker
        state: started
        enabled: yes
    
    - name: Pull API image
      docker_image:
        name: product-api:latest
        source: pull
    
    - name: Run API container
      docker_container:
        name: product-api
        image: product-api:latest
        state: started
        ports:
          - "5000:5000"
        env:
          ASPNETCORE_ENVIRONMENT: Production
```

Exécuter:

```bash
ansible-playbook -i inventory.ini playbook.yml
```

==> **Ce qu'on a appris:**
- Playbook = liste de tâches
- Tasks = actions à exécuter
- Modules = apt, docker, service...
- become = sudo
- Idempotent = safe réexécuter

-------------------------------------

## 4) Roles

```bash
ansible-galaxy init roles/product-api

# roles/product-api/tasks/main.yml
---
- name: Install dependencies
  apt:
    name: "{{ item }}"
    state: present
  loop:
    - docker.io
    - docker-compose

- name: Deploy application
  docker_compose:
    project_src: /opt/product-api
    state: present
```

Utiliser:

```yaml
- hosts: webservers
  roles:
    - product-api
```

==> **Ce qu'on a appris:**
- Roles = réutiliser code
- ansible-galaxy = gérer roles
- Structure roles standardisée

-------------------------------------

## Résumé

Vous maîtrisez maintenant:
- ✅ Ansible installation
- ✅ Inventory pour gérer serveurs
- ✅ Playbooks pour automatiser
- ✅ Modules (apt, docker, service...)
- ✅ Roles pour réutilisabilité
- ✅ Variables et templates

**FÉLICITATIONS!** Vous avez terminé les 14 TPs! 🎉

**Votre stack complète:**
- Docker & Docker Compose
- PostgreSQL
- .NET API
- RabbitMQ & Kafka
- Redis
- JWT Security
- Jenkins CI/CD
- Kubernetes
- Terraform
- AWS (S3, SQS, RDS)
- ETL avec Python/Airflow
- Ansible

Vous êtes maintenant DevOps Full Stack! 🚀
