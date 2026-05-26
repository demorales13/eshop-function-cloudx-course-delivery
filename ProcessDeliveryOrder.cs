using DeliveryOrderProcessor.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Cosmos;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;

namespace DeliveryOrderProcessor;

public class ProcessDeliveryOrder
{
    private readonly CosmosClient _cosmosClient;
    private readonly ILogger _logger;
    private readonly string _databaseId;
    private readonly string _containerId;

    public ProcessDeliveryOrder(
        CosmosClient cosmosClient,
        ILoggerFactory loggerFactory)
    {
        _cosmosClient = cosmosClient;
        _logger = loggerFactory.CreateLogger<ProcessDeliveryOrder>();

        _databaseId = Environment.GetEnvironmentVariable("CosmosDbDatabaseId")
            ?? throw new InvalidOperationException("CosmosDbDatabaseId is not configured.");

        _containerId = Environment.GetEnvironmentVariable("CosmosDbContainerId")
            ?? throw new InvalidOperationException("CosmosDbContainerId is not configured.");
    }

    [Function("ProcessDeliveryOrder")]
    public async Task<IActionResult> Run(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "delivery-orders")]
        HttpRequest req)
    {
        _logger.LogInformation("Received delivery order request.");

        string requestBody;
        using (var reader = new StreamReader(req.Body))
        {
            requestBody = await reader.ReadToEndAsync();
        }

        if (string.IsNullOrWhiteSpace(requestBody))
        {
            return new BadRequestObjectResult("Request body is empty.");
        }

        DeliveryOrder? order;
        try
        {
            order = JsonConvert.DeserializeObject<DeliveryOrder>(requestBody);
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Invalid JSON payload received.");
            return new BadRequestObjectResult("Invalid JSON payload.");
        }

        if (order == null)
        {
            return new BadRequestObjectResult("Could not parse delivery order from request body.");
        }

        // Ensure the document always has a unique id and a timestamp
        if (string.IsNullOrWhiteSpace(order.Id))
        {
            order.Id = Guid.NewGuid().ToString();
        }

        order.CreatedAt = DateTime.UtcNow;

        if (string.IsNullOrWhiteSpace(order.OrderId))
        {
            order.OrderId = order.Id;
        }

        try
        {
            var database = _cosmosClient.GetDatabase(_databaseId);
            var container = database.GetContainer(_containerId);

            var response = await container.UpsertItemAsync(
                item: order,
                partitionKey: new PartitionKey(order.OrderId));

            _logger.LogInformation(
                "Delivery order saved to CosmosDB. OrderId: {OrderId}, DocumentId: {Id}, StatusCode: {StatusCode}",
                order.OrderId,
                order.Id,
                response.StatusCode);

            return new CreatedResult($"/delivery-orders/{order.Id}", order);
        }
        catch (CosmosException ex)
        {
            _logger.LogError(ex, "CosmosDB error while saving order {OrderId}.", order.OrderId);
            return new ObjectResult(new { error = "Failed to save delivery order.", detail = ex.Message })
            {
                StatusCode = (int)ex.StatusCode
            };
        }
    }
}
