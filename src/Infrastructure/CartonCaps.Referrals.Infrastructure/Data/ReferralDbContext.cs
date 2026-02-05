using CartonCaps.Referrals.Domain.Entities;
using Microsoft.EntityFrameworkCore;


namespace CartonCaps.Referrals.Infrastructure.Data;


public class ReferralDbContext : DbContext
{
    public ReferralDbContext(DbContextOptions<ReferralDbContext> options) : base(options)
    {
    }

    public DbSet<Referral> Referrals => Set<Referral>();
}