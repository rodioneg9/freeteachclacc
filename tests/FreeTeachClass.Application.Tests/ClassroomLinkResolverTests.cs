using FreeTeachClass.Application.Services;

namespace FreeTeachClass.Application.Tests;

public sealed class ClassroomLinkResolverTests
{
    [Theory]
    [InlineData("https://classroom.google.com/c/123/a/456/details")]
    [InlineData("https://classroom.google.com/u/0/c/123/a/456/details?hl=en")]
    [InlineData("https://CLASSROOM.GOOGLE.COM/c/123/a/456/details")]
    [InlineData("  https://classroom.google.com/c/123/a/456/details  ")]
    [InlineData("https://classroom.google.com:443/c/123/a/456/details")]
    public void Resolve_Accepts_OfficialHttpsClassroomLinks(string value)
    {
        var uri = ClassroomLinkResolver.Resolve(value);

        Assert.NotNull(uri);
        Assert.Equal(Uri.UriSchemeHttps, uri!.Scheme);
        Assert.Equal(ClassroomLinkResolver.OfficialHost, uri.Host);
    }

    [Fact]
    public void Resolve_PreservesOfficialPathQueryAndFragment()
    {
        var uri = ClassroomLinkResolver.Resolve(
            "https://classroom.google.com/c/123/a/456/details?hl=en#work");

        Assert.NotNull(uri);
        Assert.Equal("/c/123/a/456/details", uri!.AbsolutePath);
        Assert.Equal("?hl=en", uri.Query);
        Assert.Equal("#work", uri.Fragment);
        Assert.Equal("https://classroom.google.com/c/123/a/456/details?hl=en#work", uri.AbsoluteUri);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("classroom.google.com/c/123/a/456/details")]
    [InlineData("//classroom.google.com/c/123/a/456/details")]
    [InlineData("not a link")]
    [InlineData("https://")]
    public void Resolve_RejectsMissingRelativeOrMalformedValues(string? value)
    {
        Assert.Null(ClassroomLinkResolver.Resolve(value));
    }

    [Theory]
    [InlineData("http://classroom.google.com/c/123/a/456/details")]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:text/html,<script>alert(1)</script>")]
    [InlineData("file:///C:/Windows/System32/calc.exe")]
    [InlineData("mailto:student@example.com")]
    [InlineData("ftp://classroom.google.com/c/123/a/456/details")]
    public void Resolve_RejectsNonHttpsAndUnsafeSchemes(string value)
    {
        Assert.Null(ClassroomLinkResolver.Resolve(value));
    }

    [Theory]
    [InlineData("https://example.com/c/123/a/456/details")]
    [InlineData("https://classroom.google.com.evil.example/c/123/a/456/details")]
    [InlineData("https://evil.classroom.google.com/c/123/a/456/details")]
    [InlineData("https://classroom.google.co.uk/c/123/a/456/details")]
    [InlineData("https://drive.google.com/file/d/123")]
    [InlineData("https://classroom.google.com@evil.example/c/123/a/456/details")]
    [InlineData("https://user@classroom.google.com/c/123/a/456/details")]
    [InlineData("https://classroom.google.com:8443/c/123/a/456/details")]
    public void Resolve_RejectsUnrelatedHostsCredentialsAndNonDefaultPorts(string value)
    {
        Assert.Null(ClassroomLinkResolver.Resolve(value));
    }

    [Fact]
    public void Resolve_RejectsWwwSubdomain_NotConfirmedAsOfficialAlternateLinkHost()
    {
        Assert.Null(ClassroomLinkResolver.Resolve(
            "https://www.classroom.google.com/c/123/a/456/details"));
    }
}
