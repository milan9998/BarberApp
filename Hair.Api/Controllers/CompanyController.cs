using System.Net;
using Hair.Application.Barbers.Queries;
using Hair.Application.Common.Dto.Company;
using Hair.Api.Authorization;
using Hair.Application.Companies;
using Hair.Application.Companies.Commands;
using Hair.Application.Companies.Queries;
using Hair.Domain.Entities;
using Hair.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Twilio.TwiML.Messaging;

namespace Hair.Api.Controllers;


[ApiController]
[Route("company")]
public class CompanyController(SalonAccess access): ApiBaseController
{
    [Authorize(Roles = nameof(Role.Admin))]
    [HttpPost("create-company")]
    public async Task<IActionResult> CreateCompany([FromForm] CompanyCreateRequestDto request)
    {
        var command = new CompanyCreateCommand(request.CompanyName, request.Image);
        var result = await Mediator.Send(command);
        return Ok(result);
    }
   

    [HttpGet("getCompanyById")]
    public async Task<ActionResult<Company>> GetCompanyAsync([FromQuery] CompanyDetailsQuery query)
    {
        return Ok(await Mediator.Send(query));
    }

    [HttpGet("getAllCompanies")]
    public async Task<ActionResult<List<Company>>> GetAllCompaniesAsync()
    {
        return Ok(await Mediator.Send(new GetAllCompaniesQuery(CompanyDetailsDto: new CompanyDetailsDto())));
    }
    
    [HttpGet("getCompanyDetailsById")]
    public async Task<ActionResult<Company>> GetCompanyDetailsByIdAsync([FromQuery] CompanyDetailsByIdQuery query)
    {
        return Ok(await Mediator.Send(query));
    }
    
    [Authorize(Roles = nameof(Role.Admin))]
    [HttpPut("update-company")]
    public async Task<IActionResult> UpdateCompanyAsync([FromForm] UpdateCompanyCommand command)
    {
        return Ok(await Mediator.Send(command));
    }

    [Authorize(Roles = nameof(Role.Admin))]
    [HttpDelete("delete-company")]
    public async Task<IActionResult> DeleteCompanyByCompanyIdAsync([FromQuery] DeleteCompanyCommand command)
    {
        return Ok(await Mediator.Send(command));
    }
    
    
    /* Haircuts */
    [Authorize]
    [HttpPost("create-haircut")]
    public async Task<IActionResult> CreateHaircutAsync([FromForm] CreateHaircutCommand command)
    {
        if (!await access.CanManageCompanyAsync(User, command.HaircutDto.CompanyId, HttpContext.RequestAborted))
            return Forbid();
        var result = await Mediator.Send(command);
        return Ok(result );
    }

    [HttpGet("get-all-haircuts-by-companyid")]
    public async Task<IActionResult> GetAllHaircutsByCompanyId([FromQuery] GetAllHaircutsByCompanyIdQuery query)
    {
        return Ok(await Mediator.Send(query));
    }
    
    [HttpGet("get-haircut-details-by-id")]
    public async Task<IActionResult> GetHaircutDetailsByIdAsync([FromQuery] GetHaircutDetailsByIdQuery query)
    {
        var response = await Mediator.Send(query);
        return Ok(response);
    }

    [Authorize]
    [HttpPut("update-haircut")]
    public async Task<IActionResult> UpdateHaircutAsync([FromForm] UpdateHaircutCommand updateHaircutCommand)
    {
        if (!await access.CanManageHaircutAsync(User, updateHaircutCommand.HaircutResponseDto.HaircutId, HttpContext.RequestAborted))
            return Forbid();
        var response = await Mediator.Send(updateHaircutCommand);
        return Ok(response);
    }
    
    [Authorize]
    [HttpDelete("delete-haircut")]
    public async Task<IActionResult> DeleteHaircutAsync([FromQuery] DeleteHaircutCommand deleteHaircutCommand)
    {
        if (!await access.CanManageHaircutAsync(User, deleteHaircutCommand.HaircutId, HttpContext.RequestAborted))
            return Forbid();
        var response = await Mediator.Send(deleteHaircutCommand);
        return Ok(response);
    }
}
