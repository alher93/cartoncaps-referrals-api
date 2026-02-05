using System;
using Moq;
using Xunit;
using CartonCaps.Referrals.Application.UseCases;
using CartonCaps.Referrals.Application.Interfaces;
using CartonCaps.Referrals.Application.DTOs;
using CartonCaps.Referrals.Domain.Exceptions;
using CartonCaps.Referrals.Domain.Entities;
using CartonCaps.Referrals.Domain.Enums;

namespace CartonCaps.Referrals.Tests.UseCases;

public class GetReferralsUseCaseTests
{
    private readonly Mock<IReferralRepository> _repositoryMock;
    private readonly GetReferralsUseCase _useCase;

    public GetReferralsUseCaseTests()
    {
        _repositoryMock = new Mock<IReferralRepository>();
        _useCase = new GetReferralsUseCase(_repositoryMock.Object);
    }

    [Fact]
    public async Task ExecuteAsync_WithValidQuery_ShouldReturnPagedResult()
    {
        // Arrange
        var userId = "user-123";
        var query = new GetReferralsQuery { UserId = userId, Limit = 10, Offset = 0 };

        var referrals = new List<Referral>
        {
            new Referral(Guid.NewGuid(), userId, "REF-001", "https://link1.com", DateTime.UtcNow.AddDays(30)),
            new Referral(Guid.NewGuid(), userId, "REF-002", "https://link2.com", DateTime.UtcNow.AddDays(30))
        };

        _repositoryMock
            .Setup(repository => repository.GetAllAsync(userId, null, 10, 0))
            .ReturnsAsync((referrals, 2));

        // Act
        var result = await _useCase.ExecuteAsync(query);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(2, result.Total);
        Assert.Equal(2, result.Items.Count);
    }

    [Fact]
    public async Task ExecuteAsync_WithInvalidLimit_ShouldThrowInvalidQueryParamsException()
    {
        // Arrange
        var query = new GetReferralsQuery { UserId = "user-123", Limit = 0, Offset = 0 };

        // Act & Assert
        var exception = await Assert.ThrowsAsync<InvalidQueryParamsException>(
            () => _useCase.ExecuteAsync(query)
        );

        Assert.Contains("Limit must be between 1 and 100", exception.Message);
    }

    [Fact]
    public async Task ExecuteAsync_WithLimitExceeds100_ShouldThrowInvalidQueryParamsException()
    {
        // Arrange
        var query = new GetReferralsQuery { UserId = "user-123", Limit = 101, Offset = 0 };

        // Act & Assert
        var exception = await Assert.ThrowsAsync<InvalidQueryParamsException>(
            () => _useCase.ExecuteAsync(query)
        );

        Assert.Contains("Limit must be between 1 and 100", exception.Message);
    }

    [Fact]
    public async Task ExecuteAsync_WithNegativeOffset_ShouldThrowInvalidQueryParamsException()
    {
        // Arrange
        var query = new GetReferralsQuery { UserId = "user-123", Limit = 10, Offset = -1 };

        // Act & Assert
        var exception = await Assert.ThrowsAsync<InvalidQueryParamsException>(
            () => _useCase.ExecuteAsync(query)
        );

        Assert.Contains("Offset must be 0 or greater", exception.Message);
    }

    [Fact]
    public async Task ExecuteAsync_WithValidStatus_ShouldReturnFilteredResults()
    {
        // Arrange
        var userId = "user-123";
        var query = new GetReferralsQuery
        {
            UserId = userId,
            Limit = 10,
            Offset = 0,
            Status = "Pending"
        };

        var referrals = new List<Referral>
        {
            new Referral(Guid.NewGuid(), userId, "REF-001", "https://link1.com", DateTime.UtcNow.AddDays(30))
        };

        _repositoryMock
            .Setup(repository => repository.GetAllAsync(userId, "Pending", 10, 0))
            .ReturnsAsync((referrals, 1));

        // Act
        var result = await _useCase.ExecuteAsync(query);

        // Assert
        Assert.NotNull(result);
        Assert.Single(result.Items);
    }

    [Fact]
    public async Task ExecuteAsync_WithInvalidStatus_ShouldThrowInvalidQueryParamsException()
    {
        // Arrange
        var query = new GetReferralsQuery
        {
            UserId = "user-123",
            Limit = 10,
            Offset = 0,
            Status = "InvalidStatus"
        };

        // Act & Assert
        var exception = await Assert.ThrowsAsync<InvalidQueryParamsException>(
            () => _useCase.ExecuteAsync(query)
        );

        Assert.Contains("Invalid status value", exception.Message);
    }

    [Fact]
    public async Task ExecuteAsync_WithPaginationOffset_ShouldCallRepositoryWithCorrectParameters()
    {
        // Arrange
        var userId = "user-123";
        var query = new GetReferralsQuery { UserId = userId, Limit = 20, Offset = 40 };

        _repositoryMock
            .Setup(repository => repository.GetAllAsync(userId, null, 20, 40))
            .ReturnsAsync((new List<Referral>(), 100));

        // Act
        await _useCase.ExecuteAsync(query);

        // Assert
        _repositoryMock.Verify(repository => repository.GetAllAsync(userId, null, 20, 40), Times.Once);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(50)]
    [InlineData(100)]
    public async Task ExecuteAsync_WithValidLimitValues_ShouldSucceed(int limit)
    {
        // Arrange
        var userId = "user-123";
        var query = new GetReferralsQuery { UserId = userId, Limit = limit, Offset = 0 };

        _repositoryMock
            .Setup(repository => repository.GetAllAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<int>(), It.IsAny<int>()))
            .ReturnsAsync((new List<Referral>(), 0));

        // Act
        var result = await _useCase.ExecuteAsync(query);

        // Assert
        Assert.NotNull(result);
    }
}
