using CartonCaps.Referrals.Application.Interfaces;
using CartonCaps.Referrals.Application.UseCases;
using CartonCaps.Referrals.Application.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CartonCaps.Referrals.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReferralsController : ControllerBase
{
    private readonly CreateReferralUseCase _create;
    private readonly GetReferralsUseCase _getAll;
    private readonly TrackInstalledUseCase _trackInstalled;
    private readonly ValidateSessionUseCase _validateSession;
    private readonly CompleteReferralUseCase _completeReferral;
    private readonly ICurrentUserService _currentUserService;

    public ReferralsController(CreateReferralUseCase create,
                               GetReferralsUseCase getAll,
                               TrackInstalledUseCase trackInstalled,
                               ValidateSessionUseCase validateSession,
                               CompleteReferralUseCase completeReferral,
                               ICurrentUserService currentUserService)
    {
        _create = create;
        _getAll = getAll;
        _trackInstalled = trackInstalled;
        _validateSession = validateSession;
        _completeReferral = completeReferral;
        _currentUserService = currentUserService;
    }

    [HttpPost]
    public async Task<IActionResult> Create()
    {
        string? userId = _currentUserService.UserId;

        var result = await _create.ExecuteAsync(userId);

        return Ok(result);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? status, [FromQuery] int limit = 20, [FromQuery] int offset = 0)
    {
        string? userId = _currentUserService.UserId;

        var result = await _getAll.ExecuteAsync(new GetReferralsQuery
        {
            UserId = userId,
            Status = status,
            Limit = limit,
            Offset = offset
        });

        return Ok(result);
    }

    [HttpPost("track-install")]
    [AllowAnonymous]
    public async Task<IActionResult> TrackInstalled([FromBody] TrackInstallRequest request, [FromHeader(Name = "X-Vendor-API-Key")] string vendorApiKey)
    {

        if (string.IsNullOrEmpty(vendorApiKey) || vendorApiKey != "mock_vendor_key_12345")
        {
            return Unauthorized(new
            {
                error = "Invalid vendor API key",
                hint = "Use header: X-Vendor-API-Key: mock_vendor_key_12345"
            });
        }

        var result = await _trackInstalled.ExecuteAsync(request);

        if (!result.Success)
            return Conflict(result);

        return Ok(result);
    }

    [HttpGet("validate-session/{sessionId}")]
    [AllowAnonymous]
    public async Task<IActionResult> ValidateSession(string sessionId)
    {
        var result = await _validateSession.ExecuteAsync(sessionId);

        if (!result.IsValid)
            return Conflict(result);

        return Ok(result);
    }

    [HttpPost("complete-referral/{sessionId}")]
    public async Task<IActionResult> CompleteReferral(string sessionId)
    {
        string? refereeUserId = _currentUserService.UserId;

        var result = await _completeReferral.ExecuteAsync(sessionId, refereeUserId);

        if (!result.Success)
            return Conflict(result);

        return Ok(result);
    }
}