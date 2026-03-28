using System.Reflection;

namespace CatAgent.Launcher.Tests;

public class TokenEstimatorTests
{
    [Fact]
    public void AddInput_Text_ReturnsEstimatedDeltaAndAccumulatesInputTotal()
    {
        var estimator = CreateEstimator();

        var delta = InvokeAdd(estimator, "AddInput", "abcdefgh");

        Assert.Equal(2, delta);
        Assert.Equal(2, GetTotal(estimator, "InputTotal"));
        Assert.Equal(0, GetTotal(estimator, "OutputTotal"));
    }

    [Fact]
    public void AddOutput_BlankText_ReturnsZeroAndDoesNotIncrementOutputTotal()
    {
        var estimator = CreateEstimator();

        var delta = InvokeAdd(estimator, "AddOutput", "   ");

        Assert.Equal(0, delta);
        Assert.Equal(0, GetTotal(estimator, "InputTotal"));
        Assert.Equal(0, GetTotal(estimator, "OutputTotal"));
    }

    [Fact]
    public void AddOutput_SeparatesOutputAccumulationFromInputAccumulation()
    {
        var estimator = CreateEstimator();

        var firstDelta = InvokeAdd(estimator, "AddOutput", "abcd");
        var secondDelta = InvokeAdd(estimator, "AddOutput", "abcdefgh");

        Assert.Equal(1, firstDelta);
        Assert.Equal(2, secondDelta);
        Assert.Equal(0, GetTotal(estimator, "InputTotal"));
        Assert.Equal(3, GetTotal(estimator, "OutputTotal"));
    }

    private static object CreateEstimator()
    {
        var type = Type.GetType("CatAgent.Launcher.Tokens.TokenEstimator, CatAgent.Launcher", throwOnError: true)!;
        return Activator.CreateInstance(type)!;
    }

    private static int InvokeAdd(object estimator, string methodName, string? value)
    {
        var method = estimator.GetType().GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)!;
        return (int)method.Invoke(estimator, new object?[] { value })!;
    }

    private static int GetTotal(object estimator, string propertyName)
    {
        var property = estimator.GetType().GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance)!;
        return (int)property.GetValue(estimator)!;
    }
}
