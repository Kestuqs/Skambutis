using SmsScheduler.Interfaces;

namespace SmsScheduler.Services;

public class TeliaService : ISmsService
{
    private readonly IConfiguration _config;
    private readonly HttpClient _http;
    private readonly ILogger<TeliaService> _logger;

    public TeliaService(IConfiguration config, HttpClient http, ILogger<TeliaService> logger)
    {
        _config = config;
        _http = http;
        _logger = logger;
    }

    public async Task<bool> SendSmsAsync(string phoneNumber, string message)
    {
        var url = _config["Telia:ApiUrl"];
        var token = _config["Telia:Token"];
        var sender = _config["Telia:Sender"];

        if (string.IsNullOrEmpty(url) || string.IsNullOrEmpty(token))
        {
            _logger.LogWarning("Telia API nustatymai nesukonfigūruoti.");
            return false;
        }

        try
        {
            _http.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

            var payload = new
            {
                to = phoneNumber,
                from = sender,
                message = message
            };

            var response = await _http.PostAsJsonAsync(url, payload);

            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync();
                _logger.LogError("Telia API klaida {Status}: {Body}", response.StatusCode, body);
                return false;
            }

            _logger.LogInformation("SMS išsiųsta → {Phone}", phoneNumber);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Klaida siunčiant SMS į {Phone}", phoneNumber);
            return false;
        }
    }
}