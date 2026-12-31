namespace CoreX.Aegis.Identity;

/// <summary>Identifies the kind of entity represented by a principal.</summary>
public enum IdentityType
{
    /// <summary>A human user identity.</summary>
    User,

    /// <summary>A service identity.</summary>
    Service,

    /// <summary>An application identity.</summary>
    Application,

    /// <summary>An unauthenticated identity.</summary>
    Anonymous
}
