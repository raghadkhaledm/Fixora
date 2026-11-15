namespace Fixora.Support;

public static class Hash
{
    public static string Make(string value)
    {
        return BCrypt.Net.BCrypt.HashPassword(value, 12);
    }

    public static bool Check(string? value, string? hashed)
    {
        if (string.IsNullOrEmpty(value) || string.IsNullOrEmpty(hashed))
        {
            return false;
        }

        try
        {
            return BCrypt.Net.BCrypt.Verify(value, hashed);
        }
        catch (BCrypt.Net.SaltParseException)
        {
            return false;
        }
    }
}
