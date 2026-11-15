using Fixora.Support.Http;

namespace Fixora.Support.Services;

public class SmsService
{
    private static readonly object Gate = new();

    private static void Log(string phone, string text)
    {
        var line = "[" + Clock.Now().Format("Y-m-d H:i:s") + "] production.INFO: SMS to " + Phone.Masked(phone) + " (" + phone + "): " + text + Environment.NewLine;
        var path = AppPaths.StoragePath("logs/sms.log");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        lock (Gate)
        {
            File.AppendAllText(path, line);
        }
    }

    public void Send(string phone, string text)
    {
        Log(phone, text);

        if (FixoraConfig.Current.SmsToast && Current.HasContext)
        {
            SessionStore.Flash("fx_sms", new Dictionary<string, string> { ["to"] = Phone.Masked(phone), ["text"] = text });
        }
    }

    public void SendQuiet(string phone, string text)
    {
        Log(phone, text);
    }
}
