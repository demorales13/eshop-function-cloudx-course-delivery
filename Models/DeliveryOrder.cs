using Newtonsoft.Json;

namespace DeliveryOrderProcessor.Models;

public class DeliveryOrder
{
    [JsonProperty("id")]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    [JsonProperty("orderId")]
    public string OrderId { get; set; } = string.Empty;

    [JsonProperty("customerId")]
    public string CustomerId { get; set; } = string.Empty;

    [JsonProperty("items")]
    public List<OrderItem> Items { get; set; } = new();

    [JsonProperty("deliveryAddress")]
    public string DeliveryAddress { get; set; } = string.Empty;

    [JsonProperty("status")]
    public string Status { get; set; } = "Pending";

    [JsonProperty("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class OrderItem
{
    [JsonProperty("productId")]
    public string ProductId { get; set; } = string.Empty;

    [JsonProperty("productName")]
    public string ProductName { get; set; } = string.Empty;

    [JsonProperty("quantity")]
    public int Quantity { get; set; }

    [JsonProperty("unitPrice")]
    public decimal UnitPrice { get; set; }
}
