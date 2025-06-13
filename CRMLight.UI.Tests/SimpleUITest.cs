using Xunit;

namespace CRMLight.UI.Tests;

public class SimpleUITest
{
    [Fact]
    public void BasicTest_Passes()
    {
        // Just verify the test project works
        Assert.True(true);
    }
    
    [Fact]
    public void CanTestBasicLogic()
    {
        // Test some basic logic
        var result = 2 + 2;
        Assert.Equal(4, result);
    }
}