using System.Security.Claims;
using Hair.Application.Common.Interfaces;
using Hair.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Hair.Api.Authorization;

public sealed class SalonAccess(IHairDbContext db)
{
    public Task<bool> CanManageCompanyAsync(ClaimsPrincipal user, Guid companyId, CancellationToken ct)
    {
        if (user.IsInRole(nameof(Role.Admin)))
            return Task.FromResult(true);

        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return userId is null
            ? Task.FromResult(false)
            : db.ApplicationUserCompany.AnyAsync(link => link.ApplicationUserId == userId && link.CompanyId == companyId, ct);
    }

    public Task<bool> CanAccessBarberAsync(ClaimsPrincipal user, Guid barberId, bool allowBarber, CancellationToken ct)
    {
        if (user.IsInRole(nameof(Role.Admin)))
            return Task.FromResult(true);

        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return userId is null
            ? Task.FromResult(false)
            : db.Barbers.AnyAsync(barber => barber.BarberId == barberId &&
                ((allowBarber && barber.ApplicationUserId == userId) ||
                 db.ApplicationUserCompany.Any(link => link.ApplicationUserId == userId && link.CompanyId == barber.Company.Id)), ct);
    }

    public async Task<bool> CanManageHaircutAsync(ClaimsPrincipal user, Guid haircutId, CancellationToken ct)
    {
        var companyId = await db.Haircuts.Where(haircut => haircut.Id == haircutId)
            .Select(haircut => (Guid?)haircut.CompanyId).SingleOrDefaultAsync(ct);
        return companyId.HasValue && await CanManageCompanyAsync(user, companyId.Value, ct);
    }

    public async Task<bool> CanDeleteAppointmentAsync(ClaimsPrincipal user, Guid appointmentId, CancellationToken ct)
    {
        var appointment = await db.Appointments.Where(item => item.Id == appointmentId)
            .Select(item => new { item.ApplicationUserId, item.Barberid }).SingleOrDefaultAsync(ct);
        return appointment is not null &&
            (appointment.ApplicationUserId == user.FindFirstValue(ClaimTypes.NameIdentifier) ||
             await CanAccessBarberAsync(user, appointment.Barberid, allowBarber: true, ct));
    }
}
