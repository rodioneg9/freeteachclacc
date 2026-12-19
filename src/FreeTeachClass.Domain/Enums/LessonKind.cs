namespace FreeTeachClass.Domain.Enums;

/// <summary>The online platform behind a recognized lesson link.</summary>
public enum LessonKind
{
    /// <summary>No link was found or it cannot be classified.</summary>
    Unknown,

    GoogleMeet,

    Zoom,

    MicrosoftTeams,

    Jitsi,

    /// <summary>An online link on a host the app does not recognize reliably.</summary>
    OtherOnline,
}
