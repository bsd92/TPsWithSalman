namespace ProductApi.Messaging;

public interface IMessagePublisher
{
    void PublishStockChanged(int productId, int oldQuantity, int newQuantity);
    void PublishProductCreated(int productId, string productName);
    void PublishProductDeleted(int productId, string productName);
}
