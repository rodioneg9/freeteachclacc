using FreeTeachClass.Infrastructure.Google;

namespace FreeTeachClass.Infrastructure.Tests;

public sealed class GoogleOAuthScopesTests
{
    [Fact]
    public void All_ContainsEveryScopeNeededByReadOnlyClassroomFeatures()
    {
        Assert.Contains(GoogleOAuthScopes.OpenId, GoogleOAuthScopes.All);
        Assert.Contains(GoogleOAuthScopes.UserInfoProfile, GoogleOAuthScopes.All);
        Assert.Contains(GoogleOAuthScopes.UserInfoEmail, GoogleOAuthScopes.All);
        Assert.Contains(GoogleOAuthScopes.ClassroomCoursesReadonly, GoogleOAuthScopes.All);
        Assert.Contains(GoogleOAuthScopes.ClassroomCourseworkMeReadonly, GoogleOAuthScopes.All);
        Assert.Contains(GoogleOAuthScopes.ClassroomAnnouncementsReadonly, GoogleOAuthScopes.All);
        Assert.Contains(GoogleOAuthScopes.ClassroomTopicsReadonly, GoogleOAuthScopes.All);
    }

    [Fact]
    public void All_HasNoDuplicateScopeValues()
    {
        Assert.Equal(
            GoogleOAuthScopes.All.Count,
            GoogleOAuthScopes.All.Distinct(StringComparer.Ordinal).Count());
    }
}
