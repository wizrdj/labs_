namespace SaFit.Server.Controllers;
using SaFit;
using SaFit.Server.Models;
using System.Net;

public class HomeController
{
    private static string ViewPath(string fileName)
    {
        return Path.Combine(AppContext.BaseDirectory, "Views", fileName);
    }

    public HttpResponse Index()
    {
        string html = File.ReadAllText(ViewPath("index.html"));
        return new HttpResponse(html, "text/html; charset=utf-8", 200);
    }
    public HttpResponse Status(ProjectState state)
    {
        string html = File.ReadAllText(ViewPath("status.html"));
        
        html = html.Replace("{{count}}", state.Count.ToString());

        // модель хранит время в UTC — переводим в московское только для показа
        var moscowZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Moscow");
        var moscowTime = TimeZoneInfo.ConvertTimeFromUtc(state.UpdatedAt, moscowZone);
        html = html.Replace("{{updated}}", moscowTime.ToString("dd.MM.yyyy HH:mm:ss"));
        
        string rows = "";
        foreach (var item in state.Items)
        {
            rows += $"<li>{WebUtility.HtmlEncode(item.Name)} ({WebUtility.HtmlEncode(item.Category)})</li>";
        }   
        html = html.Replace("{{items}}", rows);

  
        return new HttpResponse(html, "text/html; charset=utf-8", 200);

    }
    public HttpResponse Action(HttpRequest request, ProjectState state)
    {
        var form = FormParser.Parse(request.Body);
        string name = form["name"];
        string category = form["category"];
        state.AddItem(name, category);
        return Status(state);
    }
    


}
