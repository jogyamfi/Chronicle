using Chronicle.Web.Services;

namespace Chronicle.Tests.Services;

public class PasswordHasherTests
{
    [Fact]
    public void Verify_AcceptsTheCorrectPassword()
    {
        var hash = PasswordHasher.Hash("correct horse battery staple");

        Assert.True(PasswordHasher.Verify("correct horse battery staple", hash));
    }

    [Fact]
    public void Verify_RejectsTheWrongPassword()
    {
        var hash = PasswordHasher.Hash("correct horse battery staple");

        Assert.False(PasswordHasher.Verify("Correct horse battery staple", hash));
        Assert.False(PasswordHasher.Verify(string.Empty, hash));
    }

    [Fact]
    public void Hash_IsSaltedSoRepeatsDiffer()
    {
        var first = PasswordHasher.Hash("same-password");
        var second = PasswordHasher.Hash("same-password");

        Assert.NotEqual(first, second);
        Assert.True(PasswordHasher.Verify("same-password", first));
        Assert.True(PasswordHasher.Verify("same-password", second));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-hash")]
    [InlineData("v1.210000.notbase64.notbase64")]
    [InlineData("v2.210000.AAAA.AAAA")]
    [InlineData("v1.0.AAAA.AAAA")]
    public void Verify_ReturnsFalseForMalformedHashes(string? encoded)
    {
        Assert.False(PasswordHasher.Verify("anything", encoded));
    }
}
