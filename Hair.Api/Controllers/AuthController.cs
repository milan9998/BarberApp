using Hair.Application.Auth.Commands;
using Hair.Application.Auth.Queries;
using Hair.Application.Common.Configuration;
using System.Security.Claims;
using Hair.Domain.Entities;
using Hair.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Hair.Api.Controllers;
[ApiController]
[Route("auth")]
public class AuthController : ApiBaseController
{
    private readonly AppUrlSettings _appUrls;

    public AuthController(IOptions<AppUrlSettings> appUrls)
    {
        _appUrls = appUrls.Value;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromForm] LoginCommand loginCommand)
    {
        return Ok(await Mediator.Send(loginCommand));
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout([FromServices] SignInManager<ApplicationUser> signInManager)
    {
        await signInManager.SignOutAsync();
        return NoContent();
    }
    
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromForm] RegisterCommand registerCommand)
    {
        return Ok(await Mediator.Send(registerCommand));
    }

    [HttpGet("verify-email")]
    [AllowAnonymous]
    public async Task<IActionResult> VerifyEmail([FromQuery] string userId, [FromQuery] string token)
    {
        var frontendBase = _appUrls.FrontendBaseUrl.TrimEnd('/');

        try
        {
            var message = await Mediator.Send(new VerifyEmailCommand(userId, token));
            return Redirect($"{frontendBase}/verify-email?status=success&message={Uri.EscapeDataString(message)}");
        }
        catch (Exception ex)
        {
            return Redirect($"{frontendBase}/verify-email?status=error&message={Uri.EscapeDataString(ex.Message)}");
        }
    }

    [Authorize(Roles = nameof(Role.Admin))]
    [HttpPost("createCompanyOwner")]
    public async Task<IActionResult> CreateCompanyOwner([FromForm] CreateCompanyOwnerCommand createCompanyOwnerCommand)
    {
        return Ok(await Mediator.Send(createCompanyOwnerCommand));
    }

    [Authorize(Roles = nameof(Role.Admin))]
    [HttpGet("checkIfCompanyOwnerExists")]
    public async Task<IActionResult> CheckIfCompanyOwnerExists([FromQuery] CheckOwnerExistsQuery query,
        CancellationToken cancellationToken)
    {
        return Ok(await Mediator.Send(query, cancellationToken));
    }

    [Authorize(Roles = nameof(Role.Admin))]
    [HttpGet("get-owners")]
    public async Task<IActionResult> GetOwners([FromQuery] GetAllOwnersQuery query, CancellationToken cancellationToken)
    {
        return Ok(await Mediator.Send(query, cancellationToken));
    }

    [Authorize(Roles = nameof(Role.Admin))]
    [HttpPost("AssignCompanyOwner")]
    public async Task<IActionResult> AssignCompanyOwner([FromForm] AssignCompanyOwnerCommand assignCompanyOwnerCommand)
    {
        return Ok(await Mediator.Send(assignCompanyOwnerCommand));
    }
    [Authorize(Roles = nameof(Role.Admin))]
    [HttpGet("get-companies-by-owner-email")]
    public async Task<IActionResult> GetCompaniesByOwnerEmailAsync([FromQuery] GetCompaniesByOwnerEmailQuery query)
    {
        return Ok(await Mediator.Send(query));
    }
    [Authorize(Roles = nameof(Role.Admin))]
    [HttpGet("get-owner-details")]
    public async Task<IActionResult> GetOwnerDetailsById([FromQuery] GetOwnerDetailsByIdQuery query,
        CancellationToken cancellationToken)
    {
        return Ok(await Mediator.Send(query, cancellationToken));
    }
    [Authorize(Roles = nameof(Role.Admin))]
    [HttpPut("update-owner")]
    public async Task<IActionResult> UpdateCompanyOwner([FromForm] UpdateCompanyOwnerCommand updateCompanyOwnerCommand)
    {
        var result = await Mediator.Send(updateCompanyOwnerCommand);
        return Ok(new { Message = result });
    }
    [Authorize]
    [HttpGet("get-appointments-by-user-id")]
    public async Task<IActionResult> GetAllAppointmentsByUserId([FromQuery] GetAllAppointmentsByUserIdQuery query)
    {
        if (!User.IsInRole(nameof(Role.Admin)) && query.UserId != User.FindFirstValue(ClaimTypes.NameIdentifier))
            return Forbid();
        var result = await Mediator.Send(query);
        return Ok(result);
    }
    
}
