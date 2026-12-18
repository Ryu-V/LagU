namespace LagU.Services.Abstractions;

public enum ServiceStatus { Ok, NoStall, NotFound }

public readonly record struct ServiceResult(ServiceStatus Status)
{
    public bool IsOk => Status == ServiceStatus.Ok;
    public static ServiceResult Ok() => new(ServiceStatus.Ok);
    public static ServiceResult NoStall() => new(ServiceStatus.NoStall);
    public static ServiceResult NotFound() => new(ServiceStatus.NotFound);
}

public readonly record struct ServiceResult<T>(ServiceStatus Status, T? Value = default)
{
    public bool IsOk => Status == ServiceStatus.Ok;
    public static ServiceResult<T> Ok(T value) => new(ServiceStatus.Ok, value);
    public static ServiceResult<T> NoStall() => new(ServiceStatus.NoStall);
    public static ServiceResult<T> NotFound() => new(ServiceStatus.NotFound);
}

public record OperationResult<T>(bool Succeeded, T? Value, string? ErrorField = null, string? Error = null)
{
    public static OperationResult<T> Ok(T value) => new(true, value);
    public static OperationResult<T> Fail(string? field, string error) => new(false, default, field, error);
}

// Transport-agnostic inputs so services never depend on IFormFile / HttpContext.
public record UploadedFile(Stream Content, string FileName);

public record StallDetailsInput(
    string Name, string Category, string? About, string? Payments, string? SocialUrl, UploadedFile? Cover);

public record DailyPostInput(
    string? CampusLocation, TimeOnly? OpensAt, TimeOnly? ClosesAt, string? DailyMessage);

public record ItemCounts(int Available, int Total);
