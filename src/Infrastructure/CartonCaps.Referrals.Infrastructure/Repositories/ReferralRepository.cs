using CartonCaps.Referrals.Application.Interfaces;
using CartonCaps.Referrals.Domain.Entities;
using CartonCaps.Referrals.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;


namespace CartonCaps.Referrals.Infrastructure.Repositories;


public class ReferralRepository : IReferralRepository
{
    private readonly ReferralDbContext _context;


    public ReferralRepository(ReferralDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(Referral referral)
    {
        _context.Referrals.Add(referral);
        await _context.SaveChangesAsync();
    }

    public async Task<Referral?> UpdateAsync(Referral referral)
    {
        _context.Referrals.Update(referral);
        await _context.SaveChangesAsync();
        return referral;
    }

    public async Task<(List<Referral> Items, int Total)> GetAllAsync(
        string userId,
        string? status,
        int limit,
        int offset)
    {
        IQueryable<Referral> query = _context.Referrals
            .Where(r => r.ReferrerUserId == userId);

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(r => r.Status.ToString() == status);
        }

        int total = await query.CountAsync();

        List<Referral> items = await query
            .OrderByDescending(r => r.CreatedAt)
            .Skip(offset)
            .Take(limit)
            .ToListAsync();

        return (items, total);
    }

    public async Task<int> CountCreatedTodayAsync(string userId)
    {
        var todayStartUtc = DateTime.UtcNow.Date;
        var tomorrowStartUtc = todayStartUtc.AddDays(1);

        return await _context.Referrals
            .Where(r => r.ReferrerUserId == userId &&
                        r.CreatedAt >= todayStartUtc &&
                        r.CreatedAt < tomorrowStartUtc)
            .CountAsync();
    }

    public async Task<Referral?> GetByIdAsync(Guid id)
    {
        return await _context.Referrals.FindAsync(id);
    }

    public async Task<bool> IsUserAlreadyReferred(string refereeUserId)
    {
        return await _context.Referrals.AnyAsync(r => r.RefereeUserId == refereeUserId);
    }

    public async Task<bool> SessionIdExistsAsync(string sessionId)
    {
        return await _context.Referrals.AnyAsync(r => r.SessionId == sessionId);
    }

    public async Task<Referral?> GetReferralBySessionIdAsync(string sessionId)
    {
        return await _context.Referrals.FirstOrDefaultAsync(r => r.SessionId == sessionId);
    }

}