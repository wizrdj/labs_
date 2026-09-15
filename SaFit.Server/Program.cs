using System.Net;
using System.Net.Sockets;
using System.Text;

// 1. Создать listener. IPAddress.Any = «слушать на всех сетевых интерфейсах».
//    Конструктор хочет адрес и порт.
var listener = new TcpListener(IPAddress.Any, 8080);

// 2. Включить.
listener.Start();
Console.WriteLine("Слушаю на 8080...");

// 3. Принять ОДНОГО клиента. Метод блокирующий: строка не пойдёт дальше,
//    пока кто-то не подключится. Вернёт TcpClient.
while (true)
{
    TcpClient client = await listener.AcceptTcpClientAsync();


    // 4. Взять линию к этому клиенту.
    NetworkStream stream = client.GetStream();

    // 5. Прочитать то, что он прислал, в буфер (см. аналог выше).
    //    count — сколько байт реально пришло.
    byte[] buffer = new byte[4096];
    int count = stream.Read(buffer, 0, buffer.Length);

    // 6. Превратить ровно `count` байт в строку и напечатать — это и есть сырой HTTP-запрос.
    //    Encoding.UTF8.GetString(...) умеет взять кусок буфера: массив, откуда, сколько.
    string request = Encoding.UTF8.GetString(buffer, 0, count);
    Console.WriteLine(request);

    // 7. Ответить. Пока — самый примитивный ответ, просто чтобы отдать байты.
    //    Строку -> байты (Encoding.UTF8.GetBytes), и записать в stream.
    //    Пока НЕ думай про корректный HTTP — это следующий шаг. Отправь хоть "Hello".
    string body = "<h1>Привет из SaFit</h1>";

    // 2. Длина тела В БАЙТАХ. Не body.Length (это символы!), а через Encoding.UTF8.GetByteCount(body).
    int contentLength = Encoding.UTF8.GetByteCount(body);

    // 3. Собери весь ответ одной строкой: статус-строка, заголовки, ПУСТАЯ строка, тело.
    //    Между всем — \r\n. Число из шага 2 подставь в Content-Length.
    //    Удобно собрать через интерполяцию строк $"...".
    string response =
        "HTTP/1.1 200 OK\r\n" +
        "Content-Type: text/html; charset=utf-8\r\n" +
        $"Content-Length: {contentLength}\r\n" +
        "\r\n" +      // пустая строка — конец заголовков       
        body;


    // 4. Строку -> байты -> в поток. Как у тебя уже было с "Hello", только теперь response.
    byte[] responseBytes = Encoding.UTF8.GetBytes(response);
    stream.Write(responseBytes, 0, responseBytes.Length);

    client.Close();
}