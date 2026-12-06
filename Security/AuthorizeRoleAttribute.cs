namespace MDMS_Project_RazorPages.Security;

/// <summary>
/// Restricts access to a Razor PageModel to users whose session role matches one of the allowed roles.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = true, AllowMultiple = false)]
public sealed class AuthorizeRoleAttribute : Attribute
{
    /// <summary>
    /// Initializes the attribute with one or more allowed role identifiers.
    /// </summary>
    public AuthorizeRoleAttribute(params string[] roles)
    {
        Roles = roles;
    }

    public string[] Roles { get; }
}
