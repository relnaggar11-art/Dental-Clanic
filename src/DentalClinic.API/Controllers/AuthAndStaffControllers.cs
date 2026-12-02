using DentalClinic.Application.Common;
using DentalClinic.Application.DTOs;
using DentalClinic.Application.Features;
using DentalClinic.Application.Interfaces;
using DentalClinic.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DentalClinic.API.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IIdentityAuthService _authService;
    private readonly ICurrentUserService _currentUser;

    public AuthController(IIdentityAuthService authService, ICurrentUserService currentUser)
    {
        _authService = authService;
        _currentUser = currentUser;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<AuthResponseDto>> Login([FromBody] LoginRequestDto request, CancellationToken ct) =>
        Ok(await _authService.LoginAsync(request, ct));

    [HttpPost("refresh-token")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<AuthResponseDto>> RefreshToken([FromBody] RefreshTokenRequestDto request, CancellationToken ct) =>
        Ok(await _authService.RefreshTokenAsync(request, ct));

    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout([FromBody] LogoutRequestDto request, CancellationToken ct)
    {
        await _authService.LogoutAsync(request.RefreshToken, _currentUser.UserId!.Value, ct);
        return NoContent();
    }

    [HttpPost("change-password")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequestDto request, CancellationToken ct)
    {
        await _authService.ChangePasswordAsync(_currentUser.UserId!.Value, request, ct);
        return NoContent();
    }
}

[ApiController]
[Route("api/users")]
[Authorize(Roles = ClinicRoles.Admin)]
public sealed class UsersController : ControllerBase
{
    private readonly IIdentityAuthService _authService;
    private readonly ICurrentUserService _currentUser;

    public UsersController(IIdentityAuthService authService, ICurrentUserService currentUser)
    {
        _authService = authService;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<UserSummaryDto>>> GetUsers(
        [FromQuery] PaginationParams pagination,
        [FromQuery] string? role,
        [FromQuery] bool? isActive,
        CancellationToken ct) =>
        Ok(await _authService.GetUsersAsync(pagination, role, isActive, ct));

    [HttpPost]
    public async Task<ActionResult<UserSummaryDto>> CreateUser([FromBody] CreateUserRequestDto request, CancellationToken ct)
    {
        var created = await _authService.CreateUserAsync(request, ct);
        return CreatedAtAction(nameof(GetUsers), new { id = created.Id }, created);
    }

    [HttpPatch("{id:guid}/status")]
    public async Task<ActionResult<UserSummaryDto>> UpdateStatus(Guid id, [FromBody] UpdateUserStatusRequestDto request, CancellationToken ct) =>
        Ok(await _authService.SetUserActiveStatusAsync(id, request.IsActive, _currentUser.UserId!.Value, ct));

    [HttpPost("{id:guid}/reset-password")]
    public async Task<IActionResult> ResetPassword(Guid id, [FromBody] ResetPasswordRequestDto request, CancellationToken ct)
    {
        await _authService.ResetUserPasswordAsync(id, request.NewPassword, ct);
        return NoContent();
    }
}

[ApiController]
[Route("api/employees")]
[Authorize(Roles = ClinicRoles.Admin)]
public sealed class EmployeesController : ControllerBase
{
    private readonly IEmployeeService _employeeService;

    public EmployeesController(IEmployeeService employeeService) => _employeeService = employeeService;

    [HttpGet]
    public async Task<ActionResult<PagedResult<EmployeeDto>>> GetAll([FromQuery] PaginationParams pagination, [FromQuery] bool? isActive, CancellationToken ct) =>
        Ok(await _employeeService.GetAllAsync(pagination, isActive, ct));

    [HttpPost]
    public async Task<ActionResult<EmployeeDto>> Create([FromBody] CreateEmployeeRequestDto request, CancellationToken ct)
    {
        var created = await _employeeService.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetAll), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<EmployeeDto>> Update(Guid id, [FromBody] UpdateEmployeeRequestDto request, CancellationToken ct) =>
        Ok(await _employeeService.UpdateAsync(id, request, ct));
}

[ApiController]
[Route("api/clinic-settings")]
public sealed class ClinicSettingsController : ControllerBase
{
    private readonly IClinicSettingsService _service;

    public ClinicSettingsController(IClinicSettingsService service) => _service = service;

    [HttpGet]
    [Authorize]
    public async Task<ActionResult<ClinicSettingsDto>> Get(CancellationToken ct) => Ok(await _service.GetAsync(ct));

    [HttpPut]
    [Authorize(Roles = ClinicRoles.Admin)]
    public async Task<ActionResult<ClinicSettingsDto>> Update([FromBody] UpdateClinicSettingsDto request, CancellationToken ct) =>
        Ok(await _service.UpdateAsync(request, ct));
}
