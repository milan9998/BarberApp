using Hair.Application.Common.Interfaces;
using Hair.Domain.Entities;
using Hair.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Hair.Infrastructure.Services;

public class AdminSeederService(
    UserManager<ApplicationUser> userManager,
    IHairDbContext dbContext,
    IConfiguration configuration) : IAdminSeederService
{
    public async Task SeedAdminAsync()
    {
        var adminEmail = configuration["BootstrapAdmin:Email"];
        var adminPassword = configuration["BootstrapAdmin:Password"];
        if (string.IsNullOrWhiteSpace(adminEmail) && string.IsNullOrWhiteSpace(adminPassword))
        {
            return;
        }
        if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
        {
            throw new InvalidOperationException("Set both BootstrapAdmin email and password.");
        }

        var adminUser = await userManager.FindByEmailAsync(adminEmail);
        if (adminUser == null)
        {
            adminUser = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true,
                Role = Role.Admin,
                FirstName = "Admin",
                LastName = "Admin",
            };

            var result = await userManager.CreateAsync(adminUser, adminPassword);
            if (!result.Succeeded)
            {
                throw new Exception("Admin kreiranje nije uspelo: " + string.Join(", ", result.Errors.Select(e => e.Description)));
            }
        }

        if (!await userManager.IsInRoleAsync(adminUser, nameof(Role.Admin)))
        {
            await userManager.AddToRoleAsync(adminUser, nameof(Role.Admin));
        }
    }

    public async Task SeedDemoOwnerAsync()
    {
        const string ownerEmail = "owner.truefitt@demo.com";
        var ownerPassword = configuration["DemoData:Password"];
        if (string.IsNullOrWhiteSpace(ownerPassword))
        {
            return;
        }

        var company = await dbContext.Companies
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.CompanyName == "Truefitt & Hill");

        if (company == null)
        {
            return;
        }

        var existingOwner = await userManager.FindByEmailAsync(ownerEmail);
        if (existingOwner == null)
        {
            existingOwner = new ApplicationUser
            {
                UserName = ownerEmail,
                Email = ownerEmail,
                EmailConfirmed = true,
                Role = Role.CompanyOwner,
                FirstName = "James",
                LastName = "Truefitt",
                PhoneNumber = "381601110001"
            };

            var result = await userManager.CreateAsync(existingOwner, ownerPassword);
            if (!result.Succeeded)
            {
                throw new Exception("Demo owner kreiranje nije uspelo: " + string.Join(", ", result.Errors.Select(e => e.Description)));
            }
        }
        else
        {
            existingOwner.Role = Role.CompanyOwner;
            existingOwner.EmailConfirmed = true;
            await userManager.UpdateAsync(existingOwner);
        }

        if (!await userManager.IsInRoleAsync(existingOwner, nameof(Role.CompanyOwner)))
        {
            await userManager.AddToRoleAsync(existingOwner, nameof(Role.CompanyOwner));
        }

        var linkExists = await dbContext.ApplicationUserCompany
            .AnyAsync(x => x.ApplicationUserId == existingOwner.Id && x.CompanyId == company.Id);

        if (!linkExists)
        {
            await dbContext.ApplicationUserCompany.AddAsync(new ApplicationUserCompany
            {
                Id = Guid.NewGuid(),
                ApplicationUserId = existingOwner.Id,
                CompanyId = company.Id
            });
            await dbContext.SaveChangesAsync(CancellationToken.None);
        }
    }

    public async Task SeedDemoCrmAsync()
    {
        var demoPassword = configuration["DemoData:Password"];
        if (string.IsNullOrWhiteSpace(demoPassword))
            return;

        var company = await dbContext.Companies
            .FirstOrDefaultAsync(c => c.CompanyName == "Truefitt & Hill");

        if (company == null)
        {
            return;
        }

        // Unique US-style client names (common American first + last name pairings).
        var demoCustomers = new[]
        {
            ("crm.client1@demo.com", "James", "Smith", "12125550101"),
            ("crm.client2@demo.com", "Michael", "Johnson", "12125550102"),
            ("crm.client3@demo.com", "Robert", "Williams", "13105550103"),
            ("crm.client4@demo.com", "David", "Brown", "13125550104"),
            ("crm.client5@demo.com", "William", "Jones", "14045550105"),
            ("crm.client6@demo.com", "Richard", "Garcia", "17135550106"),
            ("crm.client7@demo.com", "Joseph", "Miller", "16175550107"),
            ("crm.client8@demo.com", "Thomas", "Davis", "12145550108"),
            ("crm.client9@demo.com", "Charles", "Rodriguez", "13055550109"),
            ("crm.client10@demo.com", "Daniel", "Martinez", "14155550110"),
            ("crm.client11@demo.com", "Matthew", "Hernandez", "14695550111"),
            ("crm.client12@demo.com", "Anthony", "Lopez", "15125550112"),
            ("crm.client13@demo.com", "Mark", "Wilson", "16195550113"),
            ("crm.client14@demo.com", "Donald", "Anderson", "17025550114"),
            ("crm.client15@demo.com", "Steven", "Thomas", "17185550115"),
            ("crm.client16@demo.com", "Paul", "Taylor", "18015550116"),
            ("crm.client17@demo.com", "Andrew", "Moore", "19015550117"),
            ("crm.client18@demo.com", "Joshua", "Jackson", "12025550118"),
            ("crm.client19@demo.com", "Kenneth", "Martin", "12155550119"),
            ("crm.client20@demo.com", "Kevin", "Lee", "12535550120"),
            ("crm.client21@demo.com", "Brian", "Perez", "12675550121"),
            ("crm.client22@demo.com", "George", "Thompson", "14015550122"),
            ("crm.client23@demo.com", "Timothy", "White", "15035550123"),
            ("crm.client24@demo.com", "Ronald", "Harris", "16025550124"),
            ("crm.client25@demo.com", "Edward", "Sanchez", "17035550125"),
            ("crm.client26@demo.com", "Jason", "Clark", "17145550126"),
            ("crm.client27@demo.com", "Jeffrey", "Ramirez", "18025550127"),
            ("crm.client28@demo.com", "Ryan", "Lewis", "19165550128"),
            ("crm.client29@demo.com", "Jacob", "Robinson", "12065550129"),
            ("crm.client30@demo.com", "Gary", "Walker", "13145550130"),
            ("crm.client31@demo.com", "Nicholas", "Young", "14085550131"),
            ("crm.client32@demo.com", "Eric", "Allen", "15045550132"),
            ("crm.client33@demo.com", "Jonathan", "King", "16145550133"),
            ("crm.client34@demo.com", "Stephen", "Wright", "17045550134"),
            ("crm.client35@demo.com", "Larry", "Scott", "17605550135"),
            ("crm.client36@demo.com", "Justin", "Torres", "18185550136"),
            ("crm.client37@demo.com", "Scott", "Nguyen", "19175550137"),
            ("crm.client38@demo.com", "Brandon", "Hill", "12015550138"),
            ("crm.client39@demo.com", "Benjamin", "Flores", "13015550139"),
            ("crm.client40@demo.com", "Samuel", "Green", "14095550140"),
            ("crm.client41@demo.com", "Gregory", "Adams", "15135550141"),
            ("crm.client42@demo.com", "Alexander", "Nelson", "16155550142"),
            ("crm.client43@demo.com", "Patrick", "Baker", "17015550143"),
            ("crm.client44@demo.com", "Frank", "Hall", "18035550144"),
            ("crm.client45@demo.com", "Raymond", "Rivera", "19015550145"),
            ("crm.client46@demo.com", "Jack", "Campbell", "12135550146"),
            ("crm.client47@demo.com", "Dennis", "Mitchell", "13195550147"),
            ("crm.client48@demo.com", "Jerry", "Carter", "14155550148"),
            ("crm.client49@demo.com", "Tyler", "Roberts", "14695550149"),
            ("crm.client50@demo.com", "Aaron", "Gomez", "15125550150"),
            ("crm.client51@demo.com", "Jose", "Phillips", "16195550151"),
            ("crm.client52@demo.com", "Adam", "Evans", "17025550152"),
            ("crm.client53@demo.com", "Nathan", "Turner", "17185550153"),
            ("crm.client54@demo.com", "Henry", "Diaz", "18015550154"),
            ("crm.client55@demo.com", "Douglas", "Parker", "19015550155"),
            ("crm.client56@demo.com", "Zachary", "Cruz", "12025550156"),
            ("crm.client57@demo.com", "Peter", "Edwards", "12155550157"),
            ("crm.client58@demo.com", "Kyle", "Collins", "12535550158"),
            ("crm.client59@demo.com", "Walter", "Reyes", "12675550159"),
            ("crm.client60@demo.com", "Ethan", "Stewart", "14015550160"),
            ("crm.client61@demo.com", "Mary", "Morris", "15035550161"),
            ("crm.client62@demo.com", "Patricia", "Morales", "16025550162"),
            ("crm.client63@demo.com", "Jennifer", "Murphy", "17035550163"),
            ("crm.client64@demo.com", "Linda", "Cook", "17145550164"),
            ("crm.client65@demo.com", "Elizabeth", "Rogers", "18025550165"),
            ("crm.client66@demo.com", "Barbara", "Gutierrez", "19165550166"),
            ("crm.client67@demo.com", "Susan", "Ortiz", "12065550167"),
            ("crm.client68@demo.com", "Jessica", "Morgan", "13145550168"),
            ("crm.client69@demo.com", "Sarah", "Cooper", "14085550169"),
            ("crm.client70@demo.com", "Karen", "Peterson", "15045550170"),
            ("crm.client71@demo.com", "Nancy", "Bailey", "16145550171"),
            ("crm.client72@demo.com", "Lisa", "Reed", "17045550172")
        };

        var customerIds = new List<string>();
        foreach (var (email, first, last, phone) in demoCustomers)
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user == null)
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true,
                    Role = Role.RegisteredUser,
                    FirstName = first,
                    LastName = last,
                    PhoneNumber = phone
                };
                var created = await userManager.CreateAsync(user, "Client@123");
                if (!created.Succeeded)
                {
                    continue;
                }
            }
            else
            {
                // Keep screenshot names fresh even if users already existed.
                user.FirstName = first;
                user.LastName = last;
                user.PhoneNumber = phone;
                user.EmailConfirmed = true;
                await userManager.UpdateAsync(user);
            }

            customerIds.Add(user.Id);
        }

        if (customerIds.Count == 0)
        {
            return;
        }

        // Shuffle once so appointments don't walk the list in fixed order every day.
        var shuffleRnd = new Random(4417);
        for (var i = customerIds.Count - 1; i > 0; i--)
        {
            var j = shuffleRnd.Next(i + 1);
            (customerIds[i], customerIds[j]) = (customerIds[j], customerIds[i]);
        }

        var barberSpecs = new[]
        {
            ("Victor Wells", "victor.wells@truefitt.demo", "381601220001", new TimeSpan(9, 0, 0), new TimeSpan(18, 0, 0)),
            ("Henry Clarke", "henry.clarke@truefitt.demo", "381601220002", new TimeSpan(9, 0, 0), new TimeSpan(18, 0, 0)),
            ("Arthur Lane", "arthur.lane@truefitt.demo", "381601220003", new TimeSpan(10, 0, 0), new TimeSpan(19, 0, 0)),
            ("Edward Moss", "edward.moss@truefitt.demo", "381601220004", new TimeSpan(8, 30, 0), new TimeSpan(17, 0, 0))
        };

        var barbers = await dbContext.Barbers
            .Where(b => b.Company != null && b.Company.Id == company.Id)
            .ToListAsync();

        foreach (var (name, email, phone, start, end) in barberSpecs)
        {
            // Prefer exact email; fall back to same display name on this company
            // (older seeds used emails like truefitt.&.hill.barber@demo.com).
            var barber = barbers.FirstOrDefault(b =>
                            string.Equals(b.Email, email, StringComparison.OrdinalIgnoreCase))
                        ?? barbers.FirstOrDefault(b =>
                            string.Equals(b.BarberName, name, StringComparison.OrdinalIgnoreCase));

            var appUser = await userManager.FindByEmailAsync(email);
            if (appUser == null)
            {
                appUser = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true,
                    Role = Role.Barber,
                    FirstName = name.Split(' ')[0],
                    LastName = name.Split(' ').Last(),
                    PhoneNumber = phone
                };
                var created = await userManager.CreateAsync(appUser, demoPassword);
                if (!created.Succeeded)
                {
                    continue;
                }
            }
            else
            {
                appUser.EmailConfirmed = true;
                appUser.Role = Role.Barber;
                appUser.FirstName = name.Split(' ')[0];
                appUser.LastName = name.Split(' ').Last();
                appUser.PhoneNumber = phone;
                await userManager.UpdateAsync(appUser);
            }

            if (!await userManager.IsInRoleAsync(appUser, nameof(Role.Barber)))
            {
                await userManager.AddToRoleAsync(appUser, nameof(Role.Barber));
            }

            if (barber == null)
            {
                barber = new Barber(name, phone, email, start, end).AddBarberCompany(company);
                barber.SetApplicationUserId(appUser.Id);
                dbContext.Barbers.Add(barber);
                barbers.Add(barber);
            }
            else
            {
                barber.UpdateBarberEmail(email);
                barber.UpdateBarberPhoneNumber(phone);
                barber.UpdateIndividualStartTime(start);
                barber.UpdateIndividualEndTime(end);
                barber.SetApplicationUserId(appUser.Id);
            }
        }

        await dbContext.SaveChangesAsync(CancellationToken.None);

        barbers = await dbContext.Barbers
            .Where(b => b.Company != null && b.Company.Id == company.Id)
            .ToListAsync();

        if (barbers.Count == 0)
        {
            return;
        }

        var barberIds = barbers.Select(b => b.BarberId).ToList();
        var services = new[]
        {
            "Heritage Cut",
            "Hot Towel Shave",
            "Beard Sculpture",
            "Executive Grooming",
            "Signature Finish"
        };

        var now = DateTime.UtcNow;
        var toAdd = new List<Appointment>();

        // Full refresh for demo CRM — similar chairs, not identical clones.
        var allCompanyAppts = await dbContext.Appointments
            .Where(a => barberIds.Contains(a.Barberid))
            .ToListAsync();
        if (allCompanyAppts.Count > 0)
        {
            dbContext.Appointments.RemoveRange(allCompanyAppts);
            await dbContext.SaveChangesAsync(CancellationToken.None);
        }

        // Relative productivity — close band so revenue looks natural, not skewed.
        var shareByEmail = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase)
        {
            ["victor.wells@truefitt.demo"] = 1.08,
            ["henry.clarke@truefitt.demo"] = 1.02,
            ["arthur.lane@truefitt.demo"] = 0.97,
            ["edward.moss@truefitt.demo"] = 0.93
        };

        double ShareOf(Barber b) =>
            shareByEmail.TryGetValue(b.Email ?? "", out var s) ? s : 1.0;

        var existingKeys = new HashSet<string>();
        var histRnd = new Random(1805);
        // Shop monthly totals — modest growth (realistic mid-size chair volume).
        var monthWeights = new[] { 22, 26, 30, 34, 38, 42 };

        for (var monthOffset = 5; monthOffset >= 0; monthOffset--)
        {
            var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(-monthOffset);
            var shopTotal = monthWeights[5 - monthOffset];
            var shareSum = barbers.Sum(ShareOf);

            foreach (var barber in barbers)
            {
                var target = (int)Math.Round(shopTotal * (ShareOf(barber) / shareSum));
                // ±1 jitter so chairs aren't carbon copies.
                target = Math.Max(3, target + histRnd.Next(-1, 2));

                for (var i = 0; i < target; i++)
                {
                    var day = 1 + histRnd.Next(Math.Min(27, DateTime.DaysInMonth(monthStart.Year, monthStart.Month)));
                    var hour = 9 + histRnd.Next(8);
                    var minute = histRnd.Next(2) * 30;
                    var time = new DateTime(monthStart.Year, monthStart.Month, day, hour, minute, 0, DateTimeKind.Utc);
                    if (monthOffset == 0 && time >= now.Date)
                    {
                        time = now.AddDays(-(1 + histRnd.Next(12))).Date.AddHours(hour).AddMinutes(minute);
                        time = DateTime.SpecifyKind(time, DateTimeKind.Utc);
                    }

                    var key = $"{barber.BarberId:N}|{time:yyyyMMddHHmm}";
                    if (!existingKeys.Add(key))
                    {
                        // Nudge 30 min if slot taken.
                        time = time.AddMinutes(30);
                        key = $"{barber.BarberId:N}|{time:yyyyMMddHHmm}";
                        if (!existingKeys.Add(key))
                        {
                            continue;
                        }
                    }

                    var appt = new Appointment(time, barber.BarberId)
                        .SetHaircutName(services[histRnd.Next(services.Length)]);
                    appt.ApplicationUserId = customerIds[histRnd.Next(customerIds.Count)];
                    toAdd.Add(appt);
                }
            }
        }

        // One client should not appear twice on the same barber/day.
        var usedClientByBarberDay = new HashSet<string>(StringComparer.Ordinal);

        // Similar weekly density — slight variance only.
        var loadByEmail = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase)
        {
            ["victor.wells@truefitt.demo"] = 0.28,
            ["henry.clarke@truefitt.demo"] = 0.26,
            ["arthur.lane@truefitt.demo"] = 0.25,
            ["edward.moss@truefitt.demo"] = 0.24
        };

        var slotRnd = new Random(9042);
        var customerCursor = 0;

        string NextUniqueClient(Guid barberId, DateTime day)
        {
            var dayKey = day.ToString("yyyyMMdd");
            for (var attempt = 0; attempt < customerIds.Count; attempt++)
            {
                var customerId = customerIds[customerCursor % customerIds.Count];
                customerCursor++;
                var guard = $"{barberId:N}|{dayKey}|{customerId}";
                if (usedClientByBarberDay.Add(guard))
                {
                    return customerId;
                }
            }

            return customerIds[slotRnd.Next(customerIds.Count)];
        }

        void TryAdd(Guid barberId, DateTime timeUtc)
        {
            var key = $"{barberId:N}|{timeUtc:yyyyMMddHHmm}";
            if (!existingKeys.Add(key))
            {
                return;
            }

            var appt = new Appointment(timeUtc, barberId)
                .SetHaircutName(services[slotRnd.Next(services.Length)]);
            appt.ApplicationUserId = NextUniqueClient(barberId, timeUtc.Date);
            toAdd.Add(appt);
        }

        for (var day = 0; day < 14; day++)
        {
            var date = now.Date.AddDays(day);
            if (date.DayOfWeek is DayOfWeek.Sunday)
            {
                continue;
            }

            var dayBias = date.DayOfWeek switch
            {
                DayOfWeek.Monday => 0.88,
                DayOfWeek.Tuesday => 0.96,
                DayOfWeek.Wednesday => 1.0,
                DayOfWeek.Thursday => 1.04,
                DayOfWeek.Friday => 1.12,
                DayOfWeek.Saturday => 1.08,
                _ => 1.0
            };

            foreach (var barber in barbers)
            {
                var baseLoad = loadByEmail.TryGetValue(barber.Email ?? "", out var configured)
                    ? configured
                    : 0.31;
                var dayLoad = Math.Clamp(baseLoad * dayBias * (0.92 + slotRnd.NextDouble() * 0.16), 0.18, 0.38);

                var startHour = barber.IndividualStartTime.Hours;
                var endHour = barber.IndividualEndTime.Hours;
                if (endHour <= startHour)
                {
                    startHour = 9;
                    endHour = 18;
                }

                for (var hour = startHour; hour < endHour; hour++)
                {
                    foreach (var minute in new[] { 0, 30 })
                    {
                        var slot = DateTime.SpecifyKind(date.AddHours(hour).AddMinutes(minute), DateTimeKind.Utc);
                        if (slot <= now)
                        {
                            continue;
                        }

                        var lunchPenalty = hour is 12 or 13 ? 0.55 : 1.0;
                        if (slotRnd.NextDouble() > dayLoad * lunchPenalty)
                        {
                            continue;
                        }

                        TryAdd(barber.BarberId, slot);
                    }
                }
            }
        }

        if (toAdd.Count == 0)
        {
            return;
        }

        await dbContext.Appointments.AddRangeAsync(toAdd);
        await dbContext.SaveChangesAsync(CancellationToken.None);
    }

    public static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager)
    {
        foreach (var role in Enum.GetNames(typeof(Role)))
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }
    }
}
