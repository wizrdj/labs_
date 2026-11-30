namespace SaFit.Application.Interfaces;

// Отправка писем. В лабе — mock, пишет в лог. Интерфейс в Application, чтобы в тестах мокался.
public interface IEmailSender
{
    Task SendAsync(string to, string subject, string body, CancellationToken ct = default);
}
