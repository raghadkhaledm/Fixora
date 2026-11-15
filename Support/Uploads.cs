using Fixora.Support.Http;

namespace Fixora.Support;

public static class Uploads
{
    public static string TmpDir()
    {
        return "uploads/tmp/" + Current.SessionId();
    }

    public static int CleanTmp(int hours = 24)
    {
        var root = AppPaths.PublicPath("uploads/tmp");
        if (!Directory.Exists(root))
        {
            return 0;
        }
        var n = 0;
        foreach (var dir in Directory.GetDirectories(root))
        {
            if (Directory.GetLastWriteTime(dir) < DateTime.Now.AddHours(-hours))
            {
                Directory.Delete(dir, true);
                n++;
            }
        }

        return n;
    }
}
