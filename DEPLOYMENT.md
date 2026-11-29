# Deploy to MonsterASP.NET

Use Git deploy with `https://github.com/milan9998/BarberApp.git`, branch `monsterasp`, and the **Build .NET app** deployment type. Select `Hair.Api/Hair.Api.csproj`. The branch includes the Angular production build in `Hair.Api/wwwroot` and serves the site and API at the same address.

Copy the names and settings from `.env.example` into **Scripting → Environment variables**. For `ConnectionStrings__DefaultConnection`, use the PostgreSQL connection string shown under **Local access**. `Database__MigrateOnStartup=true` applies the schema at startup. Remove that setting after the first successful deploy if migrations will be run separately.

Set both `BootstrapAdmin` variables to create the initial administrator and remove the password setting once the account is ready. Remove the email setting at the same time. For SMTP on a plan that supports outbound mail, set the Zoho username and app password in the panel. When the site changes domains, update both `AppUrls` values.

After publishing, verify `/health`, `/companies`, and `/company/getAllCompanies`. An unauthenticated request to `/auth/get-owners` should return `401`.
