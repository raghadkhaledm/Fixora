using Fixora.Models.Concerns;

namespace Fixora.Support.Services;

public class VerificationService
{
    private readonly CodeService _codes;

    public VerificationService(CodeService codes)
    {
        _codes = codes;
    }

    public string Key(FixoraAccount user, string guard)
    {
        return "verify:" + guard + ":" + user.GetKey() + ":" + user.Phone_Number;
    }

    public void Send(FixoraAccount user, string guard)
    {
        _codes.Issue(
            Key(user, guard),
            user.Phone_Number,
            "Your Fixora verification code is {code}. It expires in 10 minutes.",
            FixoraConfig.Current.VerifyCodeMinutes
        );
    }

    public int ResendIn(FixoraAccount user, string guard)
    {
        return _codes.ResendIn(Key(user, guard));
    }

    public bool Has(FixoraAccount user, string guard)
    {
        return _codes.Get(Key(user, guard)) != null;
    }

    public string Check(FixoraAccount user, string guard, string code)
    {
        return _codes.Check(Key(user, guard), code, FixoraConfig.Current.VerifyMaxTries);
    }
}
