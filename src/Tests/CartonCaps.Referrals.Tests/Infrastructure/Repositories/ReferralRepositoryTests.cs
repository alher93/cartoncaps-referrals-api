using Xunit;
using Microsoft.EntityFrameworkCore;
using CartonCaps.Referrals.Infrastructure.Data;
using CartonCaps.Referrals.Infrastructure.Repositories;
using CartonCaps.Referrals.Domain.Entities;

namespace CartonCaps.Referrals.Tests.Infrastructure.Repositories;

public class ReferralRepositoryTests : IAsyncLifetime
{
    private readonly DbContextOptions<ReferralDbContext> _options;
    private ReferralDbContext _context = null!;
    private ReferralRepository _repository = null!;

    public ReferralRepositoryTests()
    {
        _options = new DbContextOptionsBuilder<ReferralDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
    }

    public async Task InitializeAsync()
    {
        _context = new ReferralDbContext(_options);
        _repository = new ReferralRepository(_context);
        await _context.Database.EnsureCreatedAsync();
    }

    public async Task DisposeAsync()
    {
        await _context.Database.EnsureDeletedAsync();
        await _context.DisposeAsync();
    }

    [Fact]
    public async Task AddAsync_ShouldPersistReferral()
    {
        // Arrange
        var referral = new Referral(
            Guid.NewGuid(),
            "user-1",
            "REF-001",
            "https://link.com",
            DateTime.UtcNow.AddDays(30)
        );

        // Act
        await _repository.AddAsync(referral);

        // Assert
        var stored = await _context.Referrals.FindAsync(referral.ReferralId);
        Assert.NotNull(stored);
        Assert.Equal(referral.ReferralId, stored.ReferralId);
        Assert.Equal(referral.ReferrerUserId, stored.ReferrerUserId);
    }

    [Fact]
    public async Task GetByIdAsync_WithExistingId_ShouldReturnReferral()
    {
        // Arrange
        var referral = new Referral(
            Guid.NewGuid(),
            "user-1",
            "REF-001",
            "https://link.com",
            DateTime.UtcNow.AddDays(30)
        );
        await _repository.AddAsync(referral);

        // Act
        var result = await _repository.GetByIdAsync(referral.ReferralId);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(referral.ReferralId, result.ReferralId);
    }

    [Fact]
    public async Task GetByIdAsync_WithNonExistingId_ShouldReturnNull()
    {
        // Act
        var result = await _repository.GetByIdAsync(Guid.NewGuid());

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task UpdateAsync_ShouldUpdateReferral()
    {
        // Arrange
        var referral = new Referral(
            Guid.NewGuid(),
            "user-1",
            "REF-001",
            "https://link.com",
            DateTime.UtcNow.AddDays(30)
        );
        await _repository.AddAsync(referral);

        referral.TrackInstallation("session-123");

        // Act
        var updated = await _repository.UpdateAsync(referral);

        // Assert
        Assert.NotNull(updated);
        var stored = await _repository.GetByIdAsync(referral.ReferralId);
        Assert.NotNull(stored);
        Assert.Equal("session-123", stored.SessionId);
    }

    [Fact]
    public async Task CountCreatedTodayAsync_WithTodayReferrals_ShouldReturnCorrectCount()
    {
        // Arrange
        var userId = "user-1";
        var now = DateTime.UtcNow;

        for (int i = 0; i < 3; i++)
        {
            var referral = new Referral(
                Guid.NewGuid(),
                userId,
                $"REF-{i}",
                "https://link.com",
                DateTime.UtcNow.AddDays(30)
            );
            await _repository.AddAsync(referral);
        }

        // Act
        var count = await _repository.CountCreatedTodayAsync(userId);

        // Assert
        Assert.Equal(3, count);
    }

    [Fact]
    public async Task CountCreatedTodayAsync_WithOldReferrals_ShouldNotCount()
    {
        // Arrange
        var userId = "user-1";
        var oldReferral = new Referral(
            Guid.NewGuid(),
            userId,
            "REF-OLD",
            "https://link.com",
            DateTime.UtcNow.AddDays(30)
        );
        _context.Referrals.Add(oldReferral);

        // Manually set CreatedAt to yesterday
        oldReferral.GetType().GetProperty("CreatedAt")
            ?.SetValue(oldReferral, DateTime.UtcNow.AddDays(-1));

        await _context.SaveChangesAsync();

        // Act
        var count = await _repository.CountCreatedTodayAsync(userId);

        // Assert
        Assert.Equal(0, count);
    }

    [Fact]
    public async Task GetAllAsync_ShouldReturnReferralsForUser()
    {
        // Arrange
        var userId = "user-1";
        var otherUserId = "user-2";

        var referral1 = new Referral(Guid.NewGuid(), userId, "REF-001", "https://link1.com", DateTime.UtcNow.AddDays(30));
        var referral2 = new Referral(Guid.NewGuid(), userId, "REF-002", "https://link2.com", DateTime.UtcNow.AddDays(30));
        var referral3 = new Referral(Guid.NewGuid(), otherUserId, "REF-003", "https://link3.com", DateTime.UtcNow.AddDays(30));

        await _repository.AddAsync(referral1);
        await _repository.AddAsync(referral2);
        await _repository.AddAsync(referral3);

        // Act
        var (items, total) = await _repository.GetAllAsync(userId, null, 10, 0);

        // Assert
        Assert.Equal(2, total);
        Assert.Equal(2, items.Count);
        Assert.All(items, r => Assert.Equal(userId, r.ReferrerUserId));
    }

    [Fact]
    public async Task GetAllAsync_WithStatusFilter_ShouldReturnFilteredResults()
    {
        // Arrange
        var userId = "user-1";
        var referral1 = new Referral(Guid.NewGuid(), userId, "REF-001", "https://link1.com", DateTime.UtcNow.AddDays(30));
        var referral2 = new Referral(Guid.NewGuid(), userId, "REF-002", "https://link2.com", DateTime.UtcNow.AddDays(30));

        await _repository.AddAsync(referral1);
        await _repository.AddAsync(referral2);

        referral2.TrackInstallation("session-123");
        await _repository.UpdateAsync(referral2);

        // Act
        var (items, total) = await _repository.GetAllAsync(userId, "Pending", 10, 0);

        // Assert
        Assert.Equal(1, total);
        Assert.Single(items);
        Assert.Equal("Pending", items[0].Status.ToString());
    }

    [Fact]
    public async Task GetAllAsync_WithPagination_ShouldApplyLimitAndOffset()
    {
        // Arrange
        var userId = "user-1";
        for (int i = 0; i < 5; i++)
        {
            var referral = new Referral(
                Guid.NewGuid(),
                userId,
                $"REF-{i}",
                "https://link.com",
                DateTime.UtcNow.AddDays(30)
            );
            await _repository.AddAsync(referral);
        }

        // Act
        var (items, total) = await _repository.GetAllAsync(userId, null, 2, 1);

        // Assert
        Assert.Equal(5, total);
        Assert.Equal(2, items.Count);
    }

    [Fact]
    public async Task IsUserAlreadyReferred_WithReferredUser_ShouldReturnTrue()
    {
        // Arrange
        var refereeUserId = "referee-1";
        var referral = new Referral(
            Guid.NewGuid(),
            "referrer-1",
            "REF-001",
            "https://link.com",
            DateTime.UtcNow.AddDays(30)
        );
        referral.TrackInstallation("session-123");
        referral.CompleteReferral(refereeUserId);

        await _repository.AddAsync(referral);

        // Act
        var result = await _repository.IsUserAlreadyReferred(refereeUserId);

        // Assert
        Assert.True(result);
    }

    [Fact]
    public async Task IsUserAlreadyReferred_WithNonReferredUser_ShouldReturnFalse()
    {
        // Act
        var result = await _repository.IsUserAlreadyReferred("non-existent");

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task SessionIdExistsAsync_WithExistingSessionId_ShouldReturnTrue()
    {
        // Arrange
        var sessionId = "session-123";
        var referral = new Referral(
            Guid.NewGuid(),
            "referrer-1",
            "REF-001",
            "https://link.com",
            DateTime.UtcNow.AddDays(30)
        );
        referral.TrackInstallation(sessionId);
        await _repository.AddAsync(referral);

        // Act
        var result = await _repository.SessionIdExistsAsync(sessionId);

        // Assert
        Assert.True(result);
    }

    [Fact]
    public async Task SessionIdExistsAsync_WithNonExistingSessionId_ShouldReturnFalse()
    {
        // Act
        var result = await _repository.SessionIdExistsAsync("non-existent");

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task GetReferralBySessionIdAsync_WithExistingSessionId_ShouldReturnReferral()
    {
        // Arrange
        var sessionId = "session-123";
        var referral = new Referral(
            Guid.NewGuid(),
            "referrer-1",
            "REF-001",
            "https://link.com",
            DateTime.UtcNow.AddDays(30)
        );
        referral.TrackInstallation(sessionId);
        await _repository.AddAsync(referral);

        // Act
        var result = await _repository.GetReferralBySessionIdAsync(sessionId);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(sessionId, result.SessionId);
        Assert.Equal(referral.ReferralId, result.ReferralId);
    }

    [Fact]
    public async Task GetReferralBySessionIdAsync_WithNonExistingSessionId_ShouldReturnNull()
    {
        // Act
        var result = await _repository.GetReferralBySessionIdAsync("non-existent");

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetAllAsync_ShouldOrderByCreatedAtDescending()
    {
        // Arrange
        var userId = "user-1";
        var referral1 = new Referral(Guid.NewGuid(), userId, "REF-001", "https://link1.com", DateTime.UtcNow.AddDays(30));
        var referral2 = new Referral(Guid.NewGuid(), userId, "REF-002", "https://link2.com", DateTime.UtcNow.AddDays(30));

        await _repository.AddAsync(referral1);
        await Task.Delay(100); // Ensure different timestamps
        await _repository.AddAsync(referral2);

        // Act
        var (items, total) = await _repository.GetAllAsync(userId, null, 10, 0);

        // Assert
        Assert.Equal(2, items.Count);
        Assert.Equal(referral2.ReferralId, items[0].ReferralId); // Most recent first
        Assert.Equal(referral1.ReferralId, items[1].ReferralId);
    }
}
