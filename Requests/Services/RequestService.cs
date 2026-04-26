using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;

namespace RequestAllServices
{
    public class RequestService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;

        // private readonly IMemoryCache _cache;

        public RequestService(
            HttpClient httpClient,
            IConfiguration configuration
        // IMemoryCache cache
        )
        {
            _httpClient = httpClient;
            _configuration = configuration;
            // _cache = cache;
            httpClient.BaseAddress = configuration.GetValue<Uri>("RXNorm:BaseUrl");
        }

        public async Task GetSuggestionsAsync(string value)
        {
            try
            {
                var response = await _httpClient.GetAsync(
                    $"/REST/spellingsuggestions.json?name={value}"
                );
                response.EnsureSuccessStatusCode();
                // return await response.Content.ReadAsStringAsync();
                var content = JsonSerializer.Deserialize<JsonElement>(
                    await response.Content.ReadAsStringAsync()
                );

                var allSuggestions = content
                    .GetProperty("suggestionGroup")
                    .GetProperty("suggestionList")
                    .GetProperty("suggestion");

                // Console.WriteLine($"Received suggestions: {allSuggestions.GetType()}");

                var toObject = JsonSerializer.Deserialize<List<string>>(
                    allSuggestions.GetRawText()
                );
                // Console.WriteLine($"Deserialized suggestions: {toObject?.GetType()}");

                await this.GiveSuggestionsAsync(toObject!);
            }
            catch (UriFormatException Ux)
            {
                // Handle invalid URL format
                Console.WriteLine($"Invalid URL format: {Ux.Message}");
                throw;
            }
            catch (InvalidOperationException ex)
            {
                // Handle invalid operations, such as invalid URLs
                Console.WriteLine($"Invalid operation: {ex.Message}");
                throw;
            }
            catch (OperationCanceledException optionsEx)
            {
                // Handle request cancellations
                Console.WriteLine($"Request Operation canceled: {optionsEx.Message}");
                throw;
            }
            catch (HttpRequestException ex)
            {
                // Handle HTTP request errors
                Console.WriteLine($"Request error: {ex.Message}");
                throw;
            }
        }

        public async Task<Dictionary<int, string>> GiveSuggestionsAsync(List<string> names)
        {
            var suggestions = new Dictionary<int, string>();
            foreach (var item in names)
            {
                suggestions.Add(names.IndexOf(item), item.ToString());
            }
            // return suggestions;
            // return suggestions;
            return suggestions;
        }
    }
}
