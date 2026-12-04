namespace Domain.Enums;

/// <summary>
/// What kind of account a user is (contract M1 §1.1). Set once by the service that creates the
/// account and never changed. Stored as <c>tinyint</c>: never renumber a member.
/// </summary>
public enum UserType : byte
{
    /// <summary>موظف.</summary>
    Employee = 1,

    /// <summary>مندوب.</summary>
    Representative = 2,

    /// <summary>عميل: a merchant, distributor or agent (the kind stays in <c>Distributor_Merchant_Agent.Type</c>).</summary>
    Customer = 3,

    /// <summary>سبّاك (accounts arrive with M5).</summary>
    Plumber = 4
}

/// <summary>Whether an account can sign in (contract M1 §1.1). Stored as <c>tinyint</c>.</summary>
public enum UserStatus : byte
{
    /// <summary>نشط.</summary>
    Active = 1,

    /// <summary>موقوف، with a reason; all sessions are closed.</summary>
    Suspended = 2
}

/// <summary>Where the last successful login came from — shown on screen 10, not a security fact.</summary>
public enum LoginClient : byte
{
    /// <summary>The web app.</summary>
    Web = 1,

    /// <summary>A mobile app.</summary>
    App = 2
}
