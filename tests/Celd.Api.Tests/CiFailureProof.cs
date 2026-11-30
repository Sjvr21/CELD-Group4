using Xunit;

namespace Celd.Api.Tests;

// AC-14 controlled CI demonstration. TEMPORARY: delete this file after
// capturing the failing pull-request workflow run. Never merge it.
public sealed class CiFailureProof
{
    [Fact]
    public void AC14_Intentional_failure_to_prove_ci_rejects_a_bad_check()
    {
        Assert.True(false, "AC-14 controlled failure: intentionally failing assertion");
    }
}
