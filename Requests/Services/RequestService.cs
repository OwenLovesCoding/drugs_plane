namespace RequestAllServices
{
    public class RequestService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;

        public RequestService(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _configuration = configuration;
            httpClient.BaseAddress = configuration.GetValue<Uri>("RXNorm:BaseUrl");
        }

        public async Task<string> GetDataAsync(string value)
        {
            // var response = await _httpClient.GetAsync(url);
            // response.EnsureSuccessStatusCode();
            // return await response.Content.ReadAsStringAsync();

            try
            {
                var response = await _httpClient.GetAsync(
                    $"/REST/spellingsuggestions.json?name={value}"
                );
                response.EnsureSuccessStatusCode();
                return await response.Content.ReadAsStringAsync();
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
    }
}
