using CartonCaps.Referrals.Domain.Entities;

namespace CartonCaps.Referrals.Application.Interfaces;

public interface IReferralRepository
{
    Task AddAsync(Referral referral);
    Task<(List<Referral> Items, int Total)> GetAllAsync(string userId, string? status, int limit, int offset);
    Task<int> CountCreatedTodayAsync(string userId);
    Task<Referral?> GetByIdAsync(Guid id);
    Task<Referral?> UpdateAsync(Referral referral);
    Task<bool> IsUserAlreadyReferred(string refereeUserId);
    Task<bool> SessionIdExistsAsync(string sessionId);
    Task<Referral?> GetReferralBySessionIdAsync(string sessionId);
}