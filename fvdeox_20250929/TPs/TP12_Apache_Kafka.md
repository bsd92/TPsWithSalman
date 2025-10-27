# TP12 : Apache Kafka - Streaming de Données
-------------------------------------

**Objectif:** Implémenter streaming temps réel avec Kafka

**Durée:** 1 jour (7 heures)

**Prérequis:** TP01 à TP11 complétés

-------------------------------------

## 1) Installer Kafka

```bash
cd ~/Projet_02

cat >> docker-compose.yml << 'ENDKAFKA'

  zookeeper:
    image: confluentinc/cp-zookeeper:latest
    environment:
      ZOOKEEPER_CLIENT_PORT: 2181
    networks:
      - app-network

  kafka:
    image: confluentinc/cp-kafka:latest
    depends_on:
      - zookeeper
    ports:
      - "9092:9092"
    environment:
      KAFKA_BROKER_ID: 1
      KAFKA_ZOOKEEPER_CONNECT: zookeeper:2181
      KAFKA_ADVERTISED_LISTENERS: PLAINTEXT://kafka:9092
      KAFKA_OFFSETS_TOPIC_REPLICATION_FACTOR: 1
    networks:
      - app-network
ENDKAFKA

docker compose up -d zookeeper kafka
```

==> **Ce qu'on a appris:**
- Kafka = plateforme streaming distribué
- Zookeeper = coordination (bientôt obsolète)
- Topics = canaux de messages
- Partitions = parallélisme

-------------------------------------

## 2) Créer topics et produire messages

```bash
# Créer topic
docker compose exec kafka kafka-topics \
  --create --topic stock-events \
  --bootstrap-server kafka:9092 \
  --partitions 3 \
  --replication-factor 1

# Lister topics
docker compose exec kafka kafka-topics \
  --list --bootstrap-server kafka:9092

# Produire message
docker compose exec kafka kafka-console-producer \
  --topic stock-events \
  --bootstrap-server kafka:9092
> {"event":"product.created","id":1}
> Ctrl+C

# Consommer messages
docker compose exec kafka kafka-console-consumer \
  --topic stock-events \
  --from-beginning \
  --bootstrap-server kafka:9092
```

==> **Ce qu'on a appris:**
- kafka-topics = gérer topics
- kafka-console-producer = CLI producer
- kafka-console-consumer = CLI consumer
- from-beginning = lire depuis début

-------------------------------------

## 3) Producer .NET

```bash
cd ~/Projet_02/services/product-api/ProductApi
dotnet add package Confluent.Kafka --version 2.3.0
```

```csharp
using Confluent.Kafka;

public class KafkaProducer
{
    private readonly IProducer<string, string> _producer;
    
    public KafkaProducer()
    {
        var config = new ProducerConfig
        {
            BootstrapServers = "kafka:9092"
        };
        _producer = new ProducerBuilder<string, string>(config).Build();
    }
    
    public async Task PublishAsync(string topic, string key, string value)
    {
        var message = new Message<string, string>
        {
            Key = key,
            Value = value
        };
        
        var result = await _producer.ProduceAsync(topic, message);
        Console.WriteLine($"Delivered to {result.TopicPartitionOffset}");
    }
}
```

==> **Ce qu'on a appris:**
- Confluent.Kafka = client officiel .NET
- ProducerConfig = configuration
- Key = routing vers partition
- Async = non-bloquant

-------------------------------------

## 4) Consumer .NET

```csharp
public class KafkaConsumer : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var config = new ConsumerConfig
        {
            BootstrapServers = "kafka:9092",
            GroupId = "stock-consumer-group",
            AutoOffsetReset = AutoOffsetReset.Earliest
        };
        
        using var consumer = new ConsumerBuilder<string, string>(config).Build();
        consumer.Subscribe("stock-events");
        
        while (!stoppingToken.IsCancellationRequested)
        {
            var result = consumer.Consume(stoppingToken);
            Console.WriteLine($"Received: {result.Message.Value}");
            
            // Traiter message
            ProcessMessage(result.Message.Value);
        }
    }
}
```

==> **Ce qu'on a appris:**
- Consumer Group = load balancing
- AutoOffsetReset = depuis où lire
- Subscribe = s'abonner à topic
- Consume = lire messages

-------------------------------------

## Résumé

Vous maîtrisez maintenant:
- ✅ Installation Kafka
- ✅ Topics et partitions
- ✅ Producer .NET
- ✅ Consumer avec consumer groups
- ✅ Kafka vs RabbitMQ (streaming vs messaging)

**Prochaine étape:** TP13 - ETL & Data Loading
