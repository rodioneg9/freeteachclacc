using FreeTeachClass.Application.Services;

namespace FreeTeachClass.Application.Tests;

public sealed class ExternalLinkResolverTests
{
    [Theory]
    [InlineData("https://example.com/path?x=1#frag", "example.com")]
    [InlineData("http://example.com", "example.com")]
    [InlineData("https://classroom.google.com/c/123/a/456/details", "classroom.google.com")]
    [InlineData("  https://example.com/file  ", "example.com")]
    public void Resolve_AcceptsAbsoluteHttpAndHttpsLinks(string value, string expectedHost)
    {
        var uri = ExternalLinkResolver.Resolve(value);

        Assert.NotNull(uri);
        Assert.Equal(expectedHost, uri!.Host);
    }

    [Theory]
    [InlineData("mailto:student@example.com")]
    [InlineData("MAILTO:student@example.com")]
    public void Resolve_AllowsMailtoByDefault(string value)
    {
        var uri = ExternalLinkResolver.Resolve(value);

        Assert.NotNull(uri);
        Assert.Equal("mailto", uri!.Scheme);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("example.com/page")]
    [InlineData("//example.com/page")]
    [InlineData("not a link")]
    [InlineData("https://")]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:text/html,<script>alert(1)</script>")]
    [InlineData("file:///C:/Windows/System32/calc.exe")]
    [InlineData("ftp://example.com/file")]
    public void Resolve_RejectsMissingRelativeMalformedOrUnsafeLinks(string? value)
    {
        Assert.Null(ExternalLinkResolver.Resolve(value));
    }

    [Theory]
    [InlineData("mailto:student@example.com")]
    [InlineData("MAILTO:student@example.com")]
    [InlineData("javascript:alert(1)")]
    [InlineData("file:///C:/Windows/System32/calc.exe")]
    public void Resolve_WhenMailtoDisallowed_RejectsMailtoAndNonHttpSchemes(string value)
    {
        Assert.Null(ExternalLinkResolver.Resolve(value, allowMailto: false));
    }

    [Fact]
    public void Resolve_Https_IsAcceptedWhenMailtoDisallowed()
    {
        Assert.NotNull(ExternalLinkResolver.Resolve("https://example.com/file", allowMailto: false));
    }

    [Fact]
    public void Resolve_PreservesPathQueryAndFragment()
    {
        var uri = ExternalLinkResolver.Resolve("https://example.com/a/b?x=1#top");

        Assert.NotNull(uri);
        Assert.Equal("/a/b", uri!.AbsolutePath);
        Assert.Equal("?x=1", uri.Query);
        Assert.Equal("#top", uri.Fragment);
    }
}
