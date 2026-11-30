using Microsoft.Extensions.Logging;
using SaFit.Application.Interfaces;

namespace SaFit.Infrastructure.Auth;

// Mock-отправка: письмо пишется в лог. Реальный SMTP/SendGrid — та же реализация интерфейса, подмена в DI.
public class LogEmailSender : IEmailSender
{
    private readonly ILogger<LogEmailSender> _logger;

    public LogEmailSender(ILogger<LogEmailSender> logger) => _logger = logger;

    public Task SendAsync(string to, string subject, string body, CancellationToken ct = default)
    {
        _logger.LogInformation("[EMAIL → {To}] {Subject}\n{Body}", to, subject, body);
        return Task.CompletedTask;
    }
}
