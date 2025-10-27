#!/bin/bash

echo "=========================================="
echo "Testing RabbitMQ Exchanges"
echo "=========================================="

# Identifiants RabbitMQ
USER=admin
PASS=secret

# Test Direct Exchange
echo -e "\n1. Creating Direct Exchange..."
docker-compose exec rabbitmq rabbitmqadmin -u $USER -p $PASS declare exchange \
  name=orders.direct type=direct durable=true

# Test Fanout Exchange
echo -e "\n2. Creating Fanout Exchange..."
docker-compose exec rabbitmq rabbitmqadmin -u $USER -p $PASS declare exchange \
  name=notifications.fanout type=fanout durable=true

# Test Topic Exchange
echo -e "\n3. Creating Topic Exchange..."
docker-compose exec rabbitmq rabbitmqadmin -u $USER -p $PASS declare exchange \
  name=logs.topic type=topic durable=true

# Create queues
echo -e "\n4. Creating test queues..."
docker-compose exec rabbitmq rabbitmqadmin -u $USER -p $PASS declare queue \
  name=test.queue1 durable=true

docker-compose exec rabbitmq rabbitmqadmin -u $USER -p $PASS declare queue \
  name=test.queue2 durable=true

# Bind queues to exchanges
echo -e "\n5. Binding queues to exchanges..."
docker-compose exec rabbitmq rabbitmqadmin -u $USER -p $PASS declare binding \
  source=logs.topic destination=test.queue1 routing_key="*.critical"

docker-compose exec rabbitmq rabbitmqadmin -u $USER -p $PASS declare binding \
  source=logs.topic destination=test.queue2 routing_key="kern.*"

echo "=========================================="
echo "Done! Check http://localhost:15672"
echo "=========================================="
