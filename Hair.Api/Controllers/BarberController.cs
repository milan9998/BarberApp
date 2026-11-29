using Hair.Application.Barbers.Commands;
using Hair.Application.Barbers.Queries;
using Hair.Api.Authorization;
using Hair.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hair.Api.Controllers;

[ApiController]
[Route("barber")]
public class BarberController(SalonAccess access) : ApiBaseController
{
    [Authorize]
    [HttpPost("create")]
    public async Task<ActionResult<Barber>> CreateBarberAsync(BarberCreateCommand command)
    {
        if (!await access.CanManageCompanyAsync(User, command.Barber.companyId, HttpContext.RequestAborted))
            return Forbid();
        try
        {
            var result = await Mediator.Send(command);
            return Ok(new { Message = "Barber created", Data = result });
        }
        catch (Exception ex)
        {
            return BadRequest(new { Message = ex.Message });
        }
       
    }
    
    [HttpGet("getAllBarbersByCompanyId")]
    public async Task<ActionResult<Barber>> GetAllBarbersByCompanyIdAsync([FromQuery] GetAllBarbersQuery query)
    {
        var barbers = await Mediator.Send(query);
        if (await access.CanManageCompanyAsync(User, query.companyId, HttpContext.RequestAborted))
            return Ok(barbers);

        return Ok(barbers.Select(barber => new
        {
            barber.BarberId, barber.BarberName, barber.CompanyName, barber.CompanyId,
            barber.IndividualStartTime, barber.IndividualEndTime
        }));
    }
    [Authorize]
    [HttpGet("get-barber-details-by-barber-id")]
    public async Task<IActionResult> GetBarberDetailsByBarberIdAsync([FromQuery] GetBarberDetailsByBarberId query)
    {
        if (!await access.CanAccessBarberAsync(User, query.BarberId, allowBarber: true, HttpContext.RequestAborted))
            return Forbid();
        var result = await Mediator.Send(query);
        return Ok(result);
    }

    [Authorize]
    [HttpPut("update-barber-details")]
    public async Task<IActionResult> UpdateBarberAsync([FromForm] UpdateBarberCommand command)
    {
        if (!await access.CanAccessBarberAsync(User, command.UpdateBarberDto.BarberId, allowBarber: false, HttpContext.RequestAborted))
            return Forbid();
        var result = await Mediator.Send(command);
        return Ok(result);
    }
    
    [Authorize]
    [HttpDelete("delete-barber")]
    public async Task<IActionResult> DeleteBarberAsync([FromQuery] DeleteBarberCommand deleteBarberCommand)
    {
        if (!await access.CanAccessBarberAsync(User, deleteBarberCommand.BarberId, allowBarber: false, HttpContext.RequestAborted))
            return Forbid();
        var result = await Mediator.Send(deleteBarberCommand);
        return Ok(result);
    }
}
