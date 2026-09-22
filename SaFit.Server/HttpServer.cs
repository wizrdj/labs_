using System.Net;
using System.Net.Sockets;
using System.Text;
using SaFit.Server.Models;

namespace SaFit.Server;

public class HttpServer
{
    // общее состояние и роутер — ОДИН раз на весь сервер, поля класса
    private readonly ProjectState _state = new ProjectState();
    private readonly Router _router = new Router();
    
    
    private async Task HandleClientAsync(TcpClient client)
    {
        try
        {
            NetworkStream stream = client.GetStream();

            string requestText = await ReadRequestAsync(stream);

            if (string.IsNullOrEmpty(requestText))
                return;

            Console.WriteLine(requestText);

            HttpRequest request = RequestParser.Parse(requestText);

            HttpResponse response = _router.Route(request, _state);

            int contentLength = Encoding.UTF8.GetByteCount(response.Body);

            string responseText =
                $"HTTP/1.1 {response.StatusCode} {ReasonPhrase(response.StatusCode)}\r\n" +
                $"Content-Type: {response.ContentType}\r\n" +
                $"Content-Length: {contentLength}\r\n" +
                "\r\n" +
                response.Body;

            byte[] responseBytes = Encoding.UTF8.GetBytes(responseText);
            await stream.WriteAsync(responseBytes, 0, responseBytes.Length);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка: {ex.Message}");
        }
        finally
        {
            client.Close();
        }
    }
    
    private static string ReasonPhrase(int code)
    {
        if (code == 200)
            return "OK";
        if (code == 404)
            return "Not Found";
        return string.Empty;
    }

    

    public async Task Start()
    {
        var listener = new TcpListener(IPAddress.Any, 8080);
        listener.Start();
        Console.WriteLine("Слушаю на 8080...");
        while (true)
        {
            TcpClient client = await listener.AcceptTcpClientAsync();
            _ = HandleClientAsync(client);
        }

        
    }

    // Читает ОДИН HTTP-запрос из потока целиком: сначала заголовки (до пустой
    // строки), потом ровно Content-Length байт тела. Возвращает весь запрос текстом.
    private static async Task<string> ReadRequestAsync(NetworkStream stream)
    {
        byte[] buffer = new byte[4096];
        var received = new List<byte>();   // сюда копим все прочитанные байты

        // --- 1. Читаем, пока не увидим конец заголовков (\r\n\r\n) ---
        int headerEnd = -1;
        while (headerEnd == -1)
        {
            int read = await stream.ReadAsync(buffer, 0, buffer.Length);
            if (read == 0) break;                       // клиент закрыл соединение
            received.AddRange(buffer[..read]);          // добавили прочитанный кусок

            string soFar = Encoding.UTF8.GetString(received.ToArray());
            headerEnd = soFar.IndexOf("\r\n\r\n");      // -1, если границы ещё нет
        }

        if (headerEnd == -1)
        {
            return string.Empty;
        }

        // --- 2. Из заголовков достаём Content-Length ---
        string headersText = Encoding.UTF8.GetString(received.ToArray(), 0, headerEnd);
        int contentLength = GetContentLength(headersText);

        // --- 3. Дочитываем недостающие байты тела ---
        int bodyStart = headerEnd + 4;                  // 4 = длина "\r\n\r\n"
        int bodyAlready = received.Count - bodyStart;   // сколько тела уже прочитали

        while (bodyAlready < contentLength)
        {
            int read = await stream.ReadAsync(buffer, 0, buffer.Length);
            if (read == 0) break;
            received.AddRange(buffer[..read]);
            bodyAlready += read;
        }

        return Encoding.UTF8.GetString(received.ToArray());
    }

    // Ищет в тексте заголовков строку "Content-Length: N" и возвращает N.
    // Если заголовка нет (например, у GET) — тела нет, вернуть 0.
    private static int GetContentLength(string headersText)
    {
        string[] lines = headersText.Split("\r\n");

        foreach (string line in lines)   // перебираем каждую строку заголовков
        {
            if (line.StartsWith("Content-Length:"))
            {
                
                string value = line.Substring("Content-Length:".Length);
                return int.Parse(value.Trim());
            }
        }

        return 0;   // заголовка Content-Length нет (например, GET) — тела нет
    }
}