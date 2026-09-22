namespace SaFit.Server;
using SaFit.Server.Controllers;
using SaFit.Server.Models;






public class Router

{
    private readonly HomeController _home = new HomeController();
    public HttpResponse Route(HttpRequest request, ProjectState state)
    {

        if (request.Method == "GET" && request.Path == "/")
            return _home.Index();
        if (request.Method == "GET" && request.Path == "/status")
            return _home.Status(state);
        if (request.Method == "POST" && request.Path == "/action")
            return _home.Action(request, state);
        return new HttpResponse("Not Found", "text/html; charset=utf-8", 404);
    }

}
