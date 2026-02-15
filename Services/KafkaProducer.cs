using Confluent.Kafka;
using System.Text.Json;

namespace DiscussionService.Services
{
    public class KafkaProducer : IEventProducer, IDisposable
    {
        private readonly IProducer<Null, string> _producer;
        private readonly ILogger<KafkaProducer> _logger;

        public KafkaProducer(IConfiguration configuration, ILogger<KafkaProducer> logger)
        {
            _logger = logger;

            var bootstrapServers = configuration["Kafka:BootstrapServers"] ?? "localhost:29092";

            var config = new ProducerConfig
            {
                BootstrapServers = bootstrapServers
            };

            _producer = new ProducerBuilder<Null, string>(config).Build();
            _logger.LogInformation($"Kafka Producer initialized with servers: {bootstrapServers}");
        }

        public async Task ProduceAsync<T>(string topic, T message)
        {
            var jsonMessage = JsonSerializer.Serialize(message);
            var kafkaMessage = new Message<Null, string> { Value = jsonMessage };

            try
            {
                var deliveryResult = await _producer.ProduceAsync(topic, kafkaMessage);
                _logger.LogInformation($" [Kafka] Message sent to topic '{topic}' | Partition: {deliveryResult.Partition.Value} | Offset: {deliveryResult.Offset.Value}");
            }
            catch (ProduceException<Null, string> e)
            {
                _logger.LogError($"❌ [Kafka] Error sending message: {e.Error.Reason}");
            }
        }

        public void Dispose()
        {
            _producer.Flush(TimeSpan.FromSeconds(10));
            _producer.Dispose();
            GC.SuppressFinalize(this);
        }
    }
}