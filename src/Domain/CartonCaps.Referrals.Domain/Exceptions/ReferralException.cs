
namespace CartonCaps.Referrals.Domain.Exceptions;

public abstract class ReferralException : Exception
{
    public string Code { get; }

    protected ReferralException(string code, string message) : base(message)
    {
        Code = code;
    }
}