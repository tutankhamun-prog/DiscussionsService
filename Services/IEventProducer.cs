namespace DiscussionService.Services
{
    public interface IEventProducer
    {
        Task ProduceAsync<T>(string topic, T message);
    }
}