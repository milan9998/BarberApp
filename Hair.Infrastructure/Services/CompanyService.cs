
using Hair.Application.Common.Dto.Barber;
using Hair.Application.Common.Dto.Company;
using Hair.Application.Common.Interfaces;
using Hair.Application.Common.Mappers;
using Hair.Application.Companies.Queries;
using Hair.Domain.Entities;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Hair.Infrastructure.Services;

public class CompanyService(IHairDbContext dbContext,IWebHostEnvironment hostEnvironment,ILogger<CompanyService> _logger) : ICompanyService
{
    private const string ImageUrlPrefix = "/images/companies/";
    private string ImageFolder => Path.Combine(hostEnvironment.WebRootPath, "images", "companies");
    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg", ".webp", ".gif", ".avif"
    };

    private void DeleteLocalImage(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return;

        var path = url.StartsWith("http://localhost:5045/", StringComparison.OrdinalIgnoreCase)
            ? new Uri(url).AbsolutePath
            : url;
        if (!path.StartsWith(ImageUrlPrefix, StringComparison.OrdinalIgnoreCase))
            return;

        var fileName = path[ImageUrlPrefix.Length..];
        if (Guid.TryParse(Path.GetFileNameWithoutExtension(fileName), out _) &&
            fileName == Path.GetFileName(fileName) && ImageExtensions.Contains(Path.GetExtension(fileName)))
        {
            File.Delete(Path.Combine(ImageFolder, fileName));
        }
    }

    public async Task<List<string>> UploadImageAsync([FromForm] IList<IFormFile> image)
    {
        try
        {
            var urls = new List<string>();

            if (image == null || image.Count == 0)
                throw new ArgumentException("Image file is empty.");

            var extensions = image.Select(file => Path.GetExtension(file.FileName)).ToArray();
            if (extensions.Any(extension => !ImageExtensions.Contains(extension)))
                throw new ArgumentException("Unsupported image type.");

            Directory.CreateDirectory(ImageFolder);
            for (int i = 0; i < image.Count; i++)
            {
                var uniqueFileName = $"{Guid.NewGuid()}{extensions[i]}";
                var filePath = Path.Combine(ImageFolder, uniqueFileName);
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await image[i].CopyToAsync(stream);
                }

                urls.Add($"{ImageUrlPrefix}{uniqueFileName}");
            }




            return urls;
        }
       catch(Exception exception)

        {
            _logger.LogError("Greska koja se dogodila u Company Servisu");
            throw exception;
        }
    }

    public async Task<CompanyDetailsDto> GetCompanyDetailsById(Guid CompanyId, CancellationToken cancellationToken)
    {

        var company = await dbContext.Companies.Where(c => c.Id == CompanyId).FirstOrDefaultAsync(cancellationToken);
        var toReturnCompanyDetails = new CompanyDetailsDto(company.Id, company.CompanyName, company.ImageUrl);
        return toReturnCompanyDetails;

    }

    public async Task<CompanyCreateDto> CreateCompanyAsync(string companyName, IList<IFormFile?> images,
        CancellationToken cancellationToken)
    {
        try
        {
            var companyExists = await dbContext.Companies.Where(c => c.CompanyName == companyName)
                .FirstOrDefaultAsync();
            if (companyExists is not null)
            {
                throw new Exception($"Company {companyName} already exists");
            }

            var imageUrl = await UploadImageAsync(images.OfType<IFormFile>().ToList());

            Company company = new Company(companyName);
            company.AddImage(imageUrl);
            dbContext.Companies.Add(company);

            await dbContext.SaveChangesAsync(cancellationToken);
            return new CompanyCreateDto(company.CompanyName, company.ImageUrl);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex.Message);
            throw ex;
        }
      
    }

    public async Task<List<BarberFullDetailsDto>> CompanyDetailsByIdAsync(Guid companyId,
        CancellationToken cancellationToken)
    {
        var barbers = await dbContext.Barbers.Include(x => x.Company)
            .Where(x => x.Company.Id == companyId)
            .ToListAsync(cancellationToken);


        if (barbers == null || barbers.Count == 0)
        {
            return new List<BarberFullDetailsDto>();
        }


        return barbers.Select(barber =>
            new BarberFullDetailsDto(barber.BarberId, barber.BarberName, barber.Company.CompanyName)).ToList();
    }

    public async Task<List<CompanyDetailsDto>> GetAllCompaniesAsync(CompanyDetailsDto companyDetailsDto,
        CancellationToken cancellationToken)
    {
        var companies = await dbContext.Companies.ToListAsync(cancellationToken);

        var result = companies.Select(x => new CompanyDetailsDto()
        {
            CompanyId = x.Id,
            CompanyName = x.CompanyName,
            ImageUrl = x.ImageUrl,
        }).ToList();
        return result;
    }
     public async Task<string> UpdateCompanyAsync(UpdateCompanyDto updateCompanyDto, CancellationToken cancellationToken)
    {
        try
        {
            var companyToUpdate = await dbContext.Companies.Where(c => c.Id == updateCompanyDto.CompanyId)
                .FirstOrDefaultAsync(cancellationToken);
            if (companyToUpdate is null)
            {
                throw new Exception($"Company {updateCompanyDto.CompanyName} does not exist");
            }
            companyToUpdate.UpdateCompanyName(updateCompanyDto.CompanyName);
            var currentImageUrls = companyToUpdate.ImageUrl.ToList();
            var removedImages = currentImageUrls.Intersect(updateCompanyDto.ImagesToDelete ?? []).ToArray();
            currentImageUrls.RemoveAll(removedImages.Contains);

            if (updateCompanyDto.NewImages != null && updateCompanyDto.NewImages.Any())
            {
                var newUploadedImages = await UploadImageAsync(updateCompanyDto.NewImages);
                foreach (var newUrl in newUploadedImages)
                {
                    if (!string.IsNullOrWhiteSpace(newUrl) && !currentImageUrls.Contains(newUrl))
                    {
                        currentImageUrls.Add(newUrl);
                    }
                }
                //keptImages.AddRange(newUploadedImages.Where(url => !string.IsNullOrWhiteSpace(url)));
            }
            //IList<string?> newImageUrls = null;
            //newImageUrls = await UploadImageAsync(updateCompanyDto.NewImages);
            companyToUpdate.AddImage(currentImageUrls);
            if (!companyToUpdate.ImageUrl.Any())
            {
                throw new Exception("Kompanija mora imati barem jednu sliku.");
            }
            await dbContext.SaveChangesAsync(cancellationToken);
            foreach (var image in removedImages)
                DeleteLocalImage(image);
            return "Uspešno izmenjeni podaci kompanije.";
        }
        catch (Exception e)
        {
            _logger.LogError(e.Message);
            throw new Exception($"Error updating company {updateCompanyDto.CompanyName} ", e);
        }
    }
    public async Task<string> DeleteCompanyByCompanyIdAsync(Guid companyId, CancellationToken cancellationToken)
    {
        try
        {
            var companyToDelete = await dbContext.Companies.Where(c => c.Id == companyId).FirstOrDefaultAsync(cancellationToken);
        
            if (companyToDelete == null)
            {
                throw new Exception($"Company {companyId} does not exist");
            }

            dbContext.Companies.Remove(companyToDelete);
            await dbContext.SaveChangesAsync(cancellationToken);
            foreach (var image in companyToDelete.ImageUrl ?? [])
                DeleteLocalImage(image);
            return $"Successfully deleted company with {companyId}";
        }
        catch (Exception e)
        {
            _logger.LogError("Greska koja se dogodila u Company Servisu");
            throw new Exception($"Failed to delete company {companyId}", e);
        }
        
    }
}
