namespace SaFit.Server.Tests;
using SaFit.Server;
using SaFit.Server.Models;
public class RouterTests
{
    [Fact]
    public void Route_UnknownPath_Returns404()
    {
        var router = new Router();
        var state = new ProjectState();
        
        // Arrange: router, state, и request на несуществующий путь.
        var request = new HttpRequest("GET", "/nope", new Dictionary<string, string>(), "");
        var response = router.Route(request, state);
        Assert.Equal(404, response.StatusCode);
    }
}