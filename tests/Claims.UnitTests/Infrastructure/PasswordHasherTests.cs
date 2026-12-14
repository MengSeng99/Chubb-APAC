using Claims.Infrastructure.Identity;
using Xunit;

namespace Claims.UnitTests.Infrastructure;

public sealed class PasswordHasherTests
{
    private readonly Pbkdf2PasswordHasher _hasher = new();

    [Fact]
    public void Hash_is_salted_and_not_the_plaintext()
    {
        var first = _hasher.Hash("Chubb@2026");
        var second = _hasher.Hash("Chubb@2026");

        Assert.NotEqual(first, second);
        Assert.DoesNotContain("Chubb@2026", first);
        Assert.StartsWith("pbkdf2-sha256$", first);
    }

    [Fact]
    public void Verify_accepts_correct_password_and_rejects_wrong_password()
    {
        var hash = _hasher.Hash("Chubb@2026");

        Assert.True(_hasher.Verify(hash, "Chubb@2026"));
        Assert.False(_hasher.Verify(hash, "wrong-password"));
    }

    [Fact]
    public void Verify_rejects_malformed_hash()
    {
        Assert.False(_hasher.Verify("not-a-hash", "Chubb@2026"));
        Assert.False(_hasher.Verify(string.Empty, "Chubb@2026"));
    }
}
