using Chores.Core.Data;

namespace Chores.Core.Tests;

public class JoinCodeTests
{
    [Fact]
    public void Code_can_be_typed_the_way_it_is_shown()
    {
        var code = JoinCode.Create();
        Assert.Equal(code, JoinCode.Clean(JoinCode.Format(code)));
        Assert.Equal(code, JoinCode.Clean($" {JoinCode.Format(code).ToLowerInvariant()} "));
    }

    [Theory]
    [InlineData("")]
    [InlineData("ABC")]
    [InlineData("ABCD-23456")]
    [InlineData("ABCD-0000")]
    public void Anything_else_is_not_a_code(string typed) => Assert.Null(JoinCode.Clean(typed));
}
