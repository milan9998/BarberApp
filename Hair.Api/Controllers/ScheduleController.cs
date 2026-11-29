using Hair.Application.Common.Interfaces;
using Hair.Api.Authorization;
using Hair.Application.Schedules.Commands;
using Hair.Application.Schedules.Queries;
using Hair.Domain.Entities;
using Hair.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hair.Api.Controllers;
[ApiController]
[Route("schedule")]
public class ScheduleController: ApiBaseController
{
    IHairDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SalonAccess _access;

    public ScheduleController(IHairDbContext dbContext, UserManager<ApplicationUser> userManager, SalonAccess access)
    {
        _dbContext = dbContext;
        _userManager = userManager;
        _access = access;
    }

    /// <summary>
    /// Owner CRM: booking + revenue stats for one company (per barber + recent list + last 6 months).
    /// </summary>
    [Authorize]
    [HttpGet("company-crm")]
    public async Task<IActionResult> GetCompanyCrm([FromQuery] Guid companyId, CancellationToken cancellationToken)
    {
        if (!await _access.CanManageCompanyAsync(User, companyId, cancellationToken))
            return Forbid();

        // Premium London/US chair menu — used to turn bookings into realistic cash inflows.
        var servicePrices = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase)
        {
            ["Heritage Cut"] = 42m,
            ["Hot Towel Shave"] = 38m,
            ["Beard Sculpture"] = 32m,
            ["Executive Grooming"] = 55m,
            ["Signature Finish"] = 48m
        };
        const decimal fallbackPrice = 40m;

        decimal PriceOf(string? haircutName) =>
            !string.IsNullOrWhiteSpace(haircutName) && servicePrices.TryGetValue(haircutName, out var p)
                ? p
                : fallbackPrice;

        var barbers = await _dbContext.Barbers
            .AsNoTracking()
            .Where(b => b.Company != null && b.Company.Id == companyId)
            .Select(b => new { b.BarberId, b.BarberName, b.Email, b.PhoneNumber })
            .ToListAsync(cancellationToken);

        var barberIds = barbers.Select(b => b.BarberId).ToList();
        var now = DateTime.UtcNow;
        var fromMonth = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(-5);

        var appointments = barberIds.Count == 0
            ? new List<Appointment>()
            : await _dbContext.Appointments
                .AsNoTracking()
                .Where(a => barberIds.Contains(a.Barberid))
                .OrderByDescending(a => a.Time)
                .ToListAsync(cancellationToken);

        var completedAppts = appointments.Where(a => a.Time < now).ToList();
        var upcomingAppts = appointments.Where(a => a.Time >= now).ToList();
        var totalRevenue = completedAppts.Sum(a => PriceOf(a.HaircutName));
        var expectedRevenue = upcomingAppts.Sum(a => PriceOf(a.HaircutName));

        var perBarber = barbers.Select(b =>
        {
            var barberAppts = appointments.Where(a => a.Barberid == b.BarberId).ToList();
            var upcoming = barberAppts.Where(a => a.Time >= now).ToList();
            var past = barberAppts.Where(a => a.Time < now).ToList();
            var revenue = past.Sum(a => PriceOf(a.HaircutName));
            var pipeline = upcoming.Sum(a => PriceOf(a.HaircutName));
            return new
            {
                barberId = b.BarberId,
                barberName = b.BarberName,
                email = b.Email,
                phoneNumber = b.PhoneNumber,
                total = barberAppts.Count,
                upcoming = upcoming.Count,
                completed = past.Count,
                revenue,
                expectedRevenue = pipeline
            };
        }).OrderByDescending(x => x.revenue).ThenByDescending(x => x.total).ToList();

        var byMonth = Enumerable.Range(0, 6)
            .Select(offset =>
            {
                var monthStart = fromMonth.AddMonths(offset);
                var monthAppts = appointments
                    .Where(a => a.Time.Year == monthStart.Year && a.Time.Month == monthStart.Month)
                    .ToList();
                // Cash inflows = completed visits in that month (past relative to now).
                var monthRevenue = monthAppts
                    .Where(a => a.Time < now)
                    .Sum(a => PriceOf(a.HaircutName));
                return new
                {
                    year = monthStart.Year,
                    month = monthStart.Month,
                    count = monthAppts.Count,
                    revenue = monthRevenue
                };
            })
            .ToList();

        var userIds = appointments.Take(25)
            .Select(a => a.ApplicationUserId)
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct()
            .ToList();
        var users = await _userManager.Users
            .AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .Select(u => new { u.Id, u.FirstName, u.LastName })
            .ToListAsync(cancellationToken);
        var userMap = users.ToDictionary(u => u.Id, u => $"{u.FirstName} {u.LastName}".Trim());

        var recentWithClients = appointments.Take(25).Select(a =>
        {
            var barber = barbers.FirstOrDefault(b => b.BarberId == a.Barberid);
            userMap.TryGetValue(a.ApplicationUserId ?? "", out var clientName);
            var price = PriceOf(a.HaircutName);
            return new
            {
                appointmentId = a.Id,
                barberId = a.Barberid,
                barberName = barber?.BarberName ?? "—",
                clientName = string.IsNullOrWhiteSpace(clientName) ? "—" : clientName,
                time = a.Time,
                haircutName = a.HaircutName,
                price,
                isUpcoming = a.Time >= now
            };
        }).ToList();

        return Ok(new
        {
            companyId,
            currency = "USD",
            totalAppointments = appointments.Count,
            upcomingAppointments = upcomingAppts.Count,
            completedAppointments = completedAppts.Count,
            totalRevenue,
            expectedRevenue,
            barberCount = barbers.Count,
            perBarber,
            byMonth,
            recent = recentWithClients
        });
    }
    
    [Authorize(Roles = nameof(Role.Admin))]
    [HttpGet("appointments-per-month")]
    public IActionResult GetAppointmentsPerMonth()
    {
        var result = _dbContext.Appointments
            .GroupBy(a => new { Month = a.Time.Month, Year = a.Time.Year })  
            .Select(g => new 
            { 
                Year = g.Key.Year, 
                Month = g.Key.Month, 
                Count = g.Count() 
            })
            .OrderBy(g => g.Year)
            .ThenBy(g => g.Month)
            .ToList();

        return Ok(result);

    }
    [Authorize(Roles = nameof(Role.Admin))]
    [HttpGet("appointments-per-barber")]
    public IActionResult GetAppointmentsPerBarber()
    {
        var result = _dbContext.Appointments
            .GroupBy(a => new { barberId = a.Barberid })  
            .Select(g => new 
            { 
               
                barberId = g.Key.barberId, 
                Count = g.Count() 
            })
            
            .OrderBy(g => g.barberId)
            .ToList();

        return Ok(result);

    }

    [HttpPost ("CreateAppointment")]
    public async Task<ActionResult<Appointment>> CreateAppointmentAsync([FromForm]ScheduleAppointmentCommand command)
    {
       
            var result = await Mediator.Send(command);
            
            return Ok(new { Message = "Successfully scheduled appointment.", Data = result });
        
      
      
        
    }
    
    [Authorize]
    [HttpGet ("GetAllUsedAppointments")]
    public async Task<ActionResult<Appointment>> GetAllUsedAppointmentsAsync([FromQuery]GetAllScheduledAppointments query)
    {
        if (!await _access.CanAccessBarberAsync(User, query.barberId, allowBarber: true, HttpContext.RequestAborted))
            return Forbid();
        return Ok(await Mediator.Send(query));
    }

    
    [HttpGet ("GetAllFreeAppointments")]
    public async Task<ActionResult<Appointment>> GetAllFreeAppointmentsAsync([FromQuery]GetAllFreeAppointmentsQuery query)
    {
        return Ok(await Mediator.Send(query));
    }

    [Authorize]
    [HttpDelete("DeleteAppointment")]
    public async Task<ActionResult<Appointment>> DeleteAppointmentAsync([FromQuery] DeleteAppointmentCommand command)
    {
        if (!await _access.CanDeleteAppointmentAsync(User, command.AppointmentId, HttpContext.RequestAborted))
            return Forbid();
        return Ok(await Mediator.Send(command));
    }

    
}
