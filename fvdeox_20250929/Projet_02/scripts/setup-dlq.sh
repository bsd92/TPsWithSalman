#!/bin/bash

echo "Setting up Dead Letter Queue..."

USER=admin
PASS=secret

# Créer l'exchange DLX
docker-compose exec rabbitmq rabbitmqadmin -u $USER -p $PASS declare exchange \
  name=dlx type=direct durable=true

# Créer la Dead Letter Queue
docker-compose exec rabbitmq rabbitmqadmin -u $USER -p $PASS declare queue \
  name=stock.notifications.dlq durable=true

# Lier la DLQ à l'exchange DLX
docker-compose exec rabbitmq rabbitmqadmin -u $USER -p $PASS declare binding \
  source=dlx destination=stock.notifications.dlq routing_key="stock.failed"

# Créer la queue principale avec DLX
docker-compose exec rabbitmq rabbitmqadmin -u $USER -p $PASS declare queue \
  name=stock.notifications.v2 durable=true \
  arguments='{"x-dead-letter-exchange":"dlx","x-dead-letter-routing-key":"stock.failed"}'

echo "Dead Letter Queue configured!"
echo "Failed messages will go to: stock.notifications.dlq"

