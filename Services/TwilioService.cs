using SmsScheduler.Interfaces;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace SmsScheduler.Services;

public class TwilioService : ISmsService
{
    private readonly IConfiguration _config;
    private readonly HttpClient _http;
    private readonly ILogger<TwilioService> _logger;

    public TwilioService(IConfiguration config, HttpClient http, ILogger<TwilioService> logger)
    {
        _config = config;
        _http = http;
        _logger = logger;
    }

    public async Task<bool> SendSmsAsync(string phoneNumber, string message)
    {
        var accountSid = _config["Twilio:AccountSid"];
        var authToken = _config["Twilio:AuthToken"];
        var fromNumber = _config["Twilio:FromNumber"];

        try
        {
            // Twilio naudoja Basic Auth + form-urlencoded
            var credentials = Convert.ToBase64String(
                Encoding.ASCII.GetBytes($"{accountSid}:{authToken}"));

            _http.DefaultRequestHeaders.Clear();
            _http.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Basic", credentials);

            var formData = new Dictionary<string, string>
            {
                ["To"] = phoneNumber,
                ["From"] = fromNumber,
                ["Body"] = message
            };

            var url = $"https://api.twilio.com/2010-04-01/Accounts/{accountSid}/Messages.json";
            var response = await _http.PostAsync(url, new FormUrlEncodedContent(formData));
            var body = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Twilio klaida {Status}: {Body}", response.StatusCode, body);
                Console.WriteLine($"❌ TWILIO KLAIDA: {response.StatusCode}");
                Console.WriteLine($"❌ ATSAKYMAS: {body}");
                return false;
            }

            _logger.LogInformation("SMS išsiųsta → {Phone}", phoneNumber);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Klaida siunčiant SMS → {Phone}", phoneNumber);
            return false;
        }
    }
   
}