using SaFit.Server;

public class RequestParser
{
    public static HttpRequest Parse(string request)
    {
        var lines = request.Split("\r\n");

        var firstline = lines[0];
        var parts = firstline.Split(" ");
        var method = parts[0];
        var path = parts[1];
        Dictionary<string, string> headers = new Dictionary<string, string>();

        int i = 1;
        while (i < lines.Length && lines[i] != "")
        {
            string line = lines[i];
            int pos = line.IndexOf(": ");
            string key = line.Substring(0, pos);
            string value = line.Substring(pos + 2);
            headers[key] = value;
            i += 1;
        }
        string body = string.Join("\r\n", lines[(i + 1)..]);
        return new HttpRequest(method, path, headers, body);
    }
}