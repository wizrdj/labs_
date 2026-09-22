namespace SaFit.Server;

public record HttpResponse(string Body, string ContentType, int StatusCode);
