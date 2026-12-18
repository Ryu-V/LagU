using LagU.Services.Abstractions;

namespace LagU.Infrastructure;

public class LocalCoverImageStorage : ICoverImageStorage
{
    private readonly IWebHostEnvironment _env;

    public LocalCoverImageStorage(IWebHostEnvironment env) => _env = env;

    public async Task<string> SaveAsync(UploadedFile file)
    {
        var dir = Path.Combine(_env.WebRootPath, "images", "stalls");
        Directory.CreateDirectory(dir);

        var fileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
        await using var target = new FileStream(Path.Combine(dir, fileName), FileMode.Create);
        await file.Content.CopyToAsync(target);

        return $"/images/stalls/{fileName}";
    }
}
