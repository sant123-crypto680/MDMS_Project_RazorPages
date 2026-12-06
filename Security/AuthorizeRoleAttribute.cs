namespace MDMS_Project_RazorPages.Security;

[AttributeUsage(AttributeTargets.Class, Inherited = true, AllowMultiple = false)]
public sealed class AuthorizeRoleAttribute : Attribute
{
    public AuthorizeRoleAttribute(params string[] roles)
    {
        Roles = roles;
    }

    public string[] Roles { get; }
}
