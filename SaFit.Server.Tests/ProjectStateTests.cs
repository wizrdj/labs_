namespace SaFit.Server.Tests;
using SaFit.Server.Models;


public class ProjectStateTests
{
    [Fact]
    public void NewState_IsEmpty()
    {
        var state = new ProjectState();
        Assert.Equal(0, state.Count);
        Assert.False(state.HasItems());
    }
    [Fact]
    public void AddItem_IncreasesCount()
    {
        var state = new ProjectState();
        state.AddItem("Куртка", "верх");
        Assert.Equal(1, state.Count);
        Assert.True(state.HasItems());
    }
    [Fact]
    public void AddItem_StoresItemWithNameAndCategory()
    {
        var state = new ProjectState();
        state.AddItem("Куртка", "верх");
        Assert.Equal("Куртка", state.Items[0].Name );
        Assert.Equal("верх", state.Items[0].Category);
    }   


  
}