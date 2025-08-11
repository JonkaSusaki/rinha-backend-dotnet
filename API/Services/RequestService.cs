public static class RequestService
{
    public static async Task SendPayment(HttpClient defaultClient, HttpClient fallback, PaymentDTO payment, int cliId = 1)
    {
        try
        {
            await SendPayment(cliId % 2 == 1 ? defaultClient : fallback, payment);
        }
        catch (Exception)
        {
            await SendPayment(defaultClient, fallback, payment, cliId + 1);
        }
    }

    public static async Task SendPayment(HttpClient client, PaymentDTO payment)
    {
        var response = await client.PostAsJsonAsync("payments", payment);
        response.EnsureSuccessStatusCode();
    }

}