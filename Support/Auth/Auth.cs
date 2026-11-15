namespace Fixora.Support.Authentication;

public static class Auth
{
    public static readonly string[] Guards = { "homeowner", "technician", "admin" };

    public static AuthGuard Guard(string name)
    {
        return new AuthGuard(name);
    }
}
