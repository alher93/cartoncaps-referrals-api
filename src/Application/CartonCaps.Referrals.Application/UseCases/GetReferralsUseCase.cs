using CartonCaps.Referrals.Application.DTOs;
using CartonCaps.Referrals.Application.Interfaces;
using CartonCaps.Referrals.Domain.Exceptions;
using CartonCaps.Referrals.Domain.Enums;

namespace CartonCaps.Referrals.Application.UseCases;

public class GetReferralsUseCase
{
    private readonly IReferralRepository _repository;

    public GetReferralsUseCase(IReferralRepository repository)
    {
        _repository = repository;
    }

    public async Task<PagedResult<ReferralResponse>> ExecuteAsync(GetReferralsQuery query)
    {
        if (query.Limit is < 1 or > 100)
        {
            throw new InvalidQueryParamsException("Limit must be between 1 and 100");
        }

        if (query.Offset < 0)
        {
            throw new InvalidQueryParamsException("Offset must be 0 or greater");
        }

        if (query.Status != null && !Enum.IsDefined(typeof(ReferralStatus), query.Status))
        {
            throw new InvalidQueryParamsException("Invalid status value");
        }

        var (items, total) = await _repository.GetAllAsync(
            query.UserId,
            query.Status,
            query.Limit,
            query.Offset);

        return new PagedResult<ReferralResponse>
        {
            Total = total,
            Items = items.Select(referral => ReferralResponse.From(referral)).ToList()
        };
    }
}