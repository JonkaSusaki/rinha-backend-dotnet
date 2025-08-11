using System.Threading.Channels;
using StackExchange.Redis;

namespace Workers;

public class PaymentWorker : BackgroundService
{
    private readonly Channel<PaymentDTO> _channel;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly HttpClient _defaultClient;
    private readonly HttpClient _fallbackClient;

    public PaymentWorker(Channel<PaymentDTO> channel, IServiceScopeFactory scopeFactory, IHttpClientFactory httpFactory)
    {
        _channel = channel;
        _scopeFactory = scopeFactory;
        _defaultClient = httpFactory.CreateClient("default");
        _fallbackClient = httpFactory.CreateClient("fallback");
    }

    protected override async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        await foreach (var item in _channel.Reader.ReadAllAsync(cancellationToken))
        {
            DateTime data = DateTime.Now;
            using (var scope = _scopeFactory.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<IDatabase>();

                HashEntry[] entry =
                [
                    new HashEntry("amount", item.Amount.ToString()),
                    new HashEntry("date", data.ToUniversalTime().ToString()),
                ];
                var tran = db.CreateTransaction();
                long dataOffset = ((DateTimeOffset)data).ToUnixTimeSeconds();
                tran.HashSetAsync($"payment:{item.CorrelationId}", entry);
                tran.SortedSetAddAsync($"payments:{dataOffset}", item.CorrelationId.ToString(), dataOffset);
                await tran.ExecuteAsync();
            }

            item.RequestedAt = data;

            await RequestService.SendPayment(_defaultClient, _fallbackClient, item, 1);
        }
    }
}