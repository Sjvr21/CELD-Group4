using Xunit;
namespace Celd.Api.Tests;
public sealed class CiFailureEvidenceTest
{
    [Fact]
    public void AC14_Deliberate_failure_demonstrates_required_check()
    {
        Assert.Fail("AC-14 controlled failure demonstration; remove before release.");
    }
}
