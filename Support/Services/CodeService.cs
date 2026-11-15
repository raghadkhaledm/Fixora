using Fixora.Support.Http;

namespace Fixora.Support.Services;

public class CodeService
{
    private readonly SmsService _sms;

    public CodeService(SmsService sms)
    {
        _sms = sms;
    }

    public string Issue(string key, string phone, string text, int minutes)
    {
        var code = Php.StrPadLeft(Php.RandomInt(0, 999999).ToString(), 6, "0");
        CacheStore.Put("code:" + key, new CodeEntry
        {
            Hash = Support.Hash.Make(code),
            Expires = new DateTimeOffset(Clock.Now().AddMinutes(minutes)).ToUnixTimeSeconds(),
            Sent = Clock.Timestamp(),
            Tries = 0,
        }, TimeSpan.FromMinutes(minutes + 30));
        _sms.Send(phone, text.Replace("{code}", code));

        return code;
    }

    public CodeEntry? Get(string key)
    {
        return CacheStore.Get<CodeEntry>("code:" + key);
    }

    public int ResendIn(string key)
    {
        var c = Get(key);
        if (c == null)
        {
            return 0;
        }

        return (int)Math.Max(0, FixoraConfig.Current.VerifyResendSeconds - (Clock.Timestamp() - c.Sent));
    }

    public string Check(string key, string code, int maxTries = 5)
    {
        var c = Get(key);
        if (c == null)
        {
            return "missing";
        }
        if (c.Expires < Clock.Timestamp())
        {
            return "expired";
        }
        if (c.Tries >= maxTries)
        {
            return "locked";
        }
        if (!Support.Hash.Check(code, c.Hash))
        {
            c.Tries++;
            CacheStore.Put("code:" + key, c, TimeSpan.FromMinutes(40));

            return c.Tries >= maxTries ? "locked" : "wrong";
        }
        CacheStore.Forget("code:" + key);

        return "ok";
    }

    public void Forget(string key)
    {
        CacheStore.Forget("code:" + key);
    }
}
