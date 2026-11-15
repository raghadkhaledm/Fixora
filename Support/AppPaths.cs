namespace Fixora.Support;

public static class AppPaths
{
    public static string WebRoot { get; set; } = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");

    public static string ContentRoot { get; set; } = Directory.GetCurrentDirectory();

    public static string PublicPath(string path = "")
    {
        return Path.Combine(WebRoot, path.Replace('/', Path.DirectorySeparatorChar));
    }

    public static string StoragePath(string path = "")
    {
        return Path.Combine(ContentRoot, "storage", path.Replace('/', Path.DirectorySeparatorChar));
    }

    public static string Asset(string path)
    {
        return "/" + path.TrimStart('/');
    }
}
