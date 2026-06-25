using SmsScheduler.Interfaces;
using Vonage;
using Vonage.Messaging;
using Vonage.Request;

namespace SmsScheduler.Services;

public class VonageService : ISmsService
{
    private readonly IConfiguration _config;
    private readonly ILogger<VonageService> _logger;

    public VonageService(IConfiguration config, ILogger<VonageService> logger)
    {
        _config = config;
        _logger = logger;
    }

    public async Task<bool> SendSmsAsync(string phoneNumber, string message)
    {
        var apiKey = _config["Vonage:ApiKey"];
        var apiSecret = _config["Vonage:ApiSecret"];
        var sender = _config["Vonage:Sender"] ?? "Skambutis";

        if (string.IsNullOrEmpty(apiKey) || string.IsNullOrEmpty(apiSecret))
        {
            _logger.LogWarning("Vonage kredencialai nesukonfigūruoti.");
            return false;
        }

        try
        {
            var credentials = Credentials.FromApiKeyAndSecret(apiKey, apiSecret);
            var client = new VonageClient(credentials);

            var response = await client.SmsClient.SendAnSmsAsync(new SendSmsRequest
            {
                To = phoneNumber,
                From = sender,
                Text = message
            });

            var msg = response.Messages[0];

            if (msg.Status != "0")
            {
                _logger.LogError("Vonage klaida: {Status} — {Error}",
                    msg.Status, msg.ErrorText);
                Console.WriteLine($"❌ VONAGE KLAIDA: {msg.Status} — {msg.ErrorText}");
                return false;
            }

            _logger.LogInformation("SMS išsiųsta → {Phone}", phoneNumber);
            Console.WriteLine($"✅ SMS išsiųsta → {phoneNumber}");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Klaida siunčiant SMS → {Phone}", phoneNumber);
            Console.WriteLine($"❌ EXCEPTION: {ex.Message}");
            return false;
        }
    }
}