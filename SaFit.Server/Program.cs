using System.Net;
using System.Net.Sockets;
using System.Text;

var listener = new TcpListener(IPAddress.Any, 8080);

listener.Start();
Console.WriteLine("Слушаю на 8080...");

while (true)
{
    TcpClient client = await listener.AcceptTcpClientAsync();

    NetworkStream stream = client.GetStream();

    byte[] buffer = new byte[4096];
    int count = stream.Read(buffer, 0, buffer.Length);

    string request = Encoding.UTF8.GetString(buffer, 0, count);
    Console.WriteLine(request);

    var result = RequestParser.Parse(request);
    Console.WriteLine(result.Method);
    Console.WriteLine(result.Path);

    string body = "<h1>Привет из SaFit</h1>";

    int contentLength = Encoding.UTF8.GetByteCount(body);

    string response =
        "HTTP/1.1 200 OK\r\n" +
        "Content-Type: text/html; charset=utf-8\r\n" +
        $"Content-Length: {contentLength}\r\n" +
        "\r\n" +
        body;

    byte[] responseBytes = Encoding.UTF8.GetBytes(response);
    stream.Write(responseBytes, 0, responseBytes.Length);

    client.Close();
}