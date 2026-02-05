
using CartonCaps.Referrals.Domain.Entities;

namespace CartonCaps.Referrals.Domain.Exceptions;

public class ExternalServiceException : ReferralException
{
    public string ServiceName { get; }

    public ExternalServiceException(string serviceName)
        : base(ReferralErrorCodes.ExternalServiceError, "External dependency failed.")
    {
        ServiceName = serviceName;
    }
}