namespace SaFit.Server.Tests;

public class FormParserTests
{
    [Fact]
    public void Parse_ReadsTwoFields()
    {
        string body = "name=Куртка&category=верх";
        var form = FormParser.Parse(body);
        Assert.Equal("Куртка", form["name"]);
        Assert.Equal("верх", form["category"]);
    }
    [Fact]
    public void Parse_SkipsSegmentWithoutEquals()
    {
        string body = "name=Куртка&broken";
        var form = FormParser.Parse(body);
        Assert.Equal("Куртка", form["name"]);
        Assert.False(form.ContainsKey("broken"));
    }

   
}