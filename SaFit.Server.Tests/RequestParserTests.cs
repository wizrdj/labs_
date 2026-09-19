namespace SaFit.Server.Tests;

public class RequestParserTests
{
    [Fact]
    public void Parse_ReadsMethodAndPath()
    {
        string request = "GET / HTTP/1.1\r\nHost: localhost\r\n\r\n";

        var result = RequestParser.Parse(request);
        Assert.Equal("GET", result.Method);
        Assert.Equal("/", result.Path);
        Assert.Equal("localhost", result.Headers["Host"]);
    }

    [Fact]
    public void Parse_ReadsBody()
    {
        string request = "POST /action HTTP/1.1\r\n\r\nusername=den";

        var result = RequestParser.Parse(request);
        Assert.Equal("username=den", result.Body);
    }
}
