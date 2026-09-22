using System.Net;   // WebUtility.UrlDecode

namespace SaFit.Server;

// Разбирает тело формы (application/x-www-form-urlencoded), например
// "name=Куртка&category=верх", в словарь { "name" -> "Куртка", "category" -> "верх" }.
public class FormParser
{
    public static Dictionary<string, string> Parse(string body)
    {
        var result = new Dictionary<string, string>();

        // пустое тело (например, у GET) — вернуть пустой словарь
        if (string.IsNullOrEmpty(body))
            return result;
        string[] lines = body.Split('&');
        foreach (var line in lines)
        {
            string[] parts = line.Split('=');
            if (parts.Length < 2)
                continue; 
            string key = WebUtility.UrlDecode(parts[0]);
            string value = WebUtility.UrlDecode(parts[1]);
            result[key] = value;
        }
        
        return result;
    }
}