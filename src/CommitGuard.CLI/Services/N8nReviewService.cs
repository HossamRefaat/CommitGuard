using System.Net.Http.Json;
using System.Text.Json;
using CommitGuard.CLI.Models;

namespace CommitGuard.CLI.Services;

public sealed class N8nReviewService : IN8nReviewService
{
    private readonly HttpClient _httpClient;
    private readonly string _webhookUrl;

    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web)
        {
            PropertyNameCaseInsensitive = true
        };

    public N8nReviewService(
        HttpClient httpClient,
        string webhookUrl)
    {
        ArgumentNullException.ThrowIfNull(httpClient);

        if (!Uri.TryCreate(
                webhookUrl,
                UriKind.Absolute,
                out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp &&
             uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new ArgumentException(
                "A valid HTTP or HTTPS webhook URL is required.",
                nameof(webhookUrl));
        }

        _httpClient = httpClient;
        _webhookUrl = uri.ToString();
    }

    public async Task<ReviewResponse> SendReviewRequestAsync(
        ReviewRequest request,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.PostAsJsonAsync(
            _webhookUrl,
            request,
            JsonOptions,
            cancellationToken);

        var responseContent =
            await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"n8n returned {(int)response.StatusCode} " +
                $"({response.StatusCode}). Response: {responseContent}",
                null,
                response.StatusCode);
        }

        try
        {
            var review = JsonSerializer.Deserialize<ReviewResponse>(
                responseContent,
                JsonOptions);

            return review ?? throw new InvalidOperationException(
                "n8n returned an empty review response.");
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException(
                "Could not deserialize the review response from n8n. " +
                $"Response: {responseContent}",
                ex);
        }
    }
}