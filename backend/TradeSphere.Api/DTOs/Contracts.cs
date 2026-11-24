using System.ComponentModel.DataAnnotations;
using TradeSphere.Api.Models;
namespace TradeSphere.Api.DTOs;

// Controllers trim display names before persistence; validate the same value here.
public class TrimmedMinLengthAttribute(int minimumLength) : ValidationAttribute
{
    public override bool IsValid(object? value) => value is null || value is string text && text.Trim().Length >= minimumLength;
    public override string FormatErrorMessage(string name) => $"{name} must contain at least {minimumLength} characters after trimming surrounding whitespace.";
}
public class DecimalScaleAttribute(int scale) : ValidationAttribute
{
    public override bool IsValid(object? value) => value is decimal d && decimal.Round(d, scale) == d;
    public override string FormatErrorMessage(string name) => $"{name} supports at most {scale} decimal places.";
}
// Property-based request contracts keep MVC validation and Swagger metadata in one place.
public record RegisterRequest
{
    [Required, EmailAddress, MaxLength(256)] public required string Email { get; init; }
    [Required, StringLength(100, MinimumLength = 2), TrimmedMinLength(2)] public required string FullName { get; init; }
    [Required, StringLength(128, MinimumLength = 10)] public required string Password { get; init; }
}
public record LoginRequest
{
    [Required, EmailAddress, MaxLength(256)] public required string Email { get; init; }
    [Required, MaxLength(128)] public required string Password { get; init; }
}
public record ProfileRequest
{
    [Required, StringLength(100, MinimumLength = 2), TrimmedMinLength(2)] public required string FullName { get; init; }
}
public record UserDto(string Id, string Email, string FullName, string Role, bool IsActive, DateTime CreatedAt);
public record AuthResponse(UserDto User);
public record AssetRequest
{
    [Required, RegularExpression(@"^[A-Z0-9.\-]{1,12}$")] public required string Symbol { get; init; }
    [Required, StringLength(100, MinimumLength = 2), TrimmedMinLength(2)] public required string Name { get; init; }
    [Required, MaxLength(2000)] public required string Description { get; init; }
    [Required, Range(typeof(decimal), "0.0001", "1000000000", ParseLimitsInInvariantCulture = true), DecimalScale(4)] public required decimal CurrentPrice { get; init; }
    [Required, Range(1, int.MaxValue)] public required int CategoryId { get; init; }
}
public record CategoryRequest
{
    [Required, StringLength(50, MinimumLength = 2), TrimmedMinLength(2)] public required string Name { get; init; }
    [Required, MaxLength(500)] public required string Description { get; init; }
}
public record TradeRequest
{
    [Required, Range(1, int.MaxValue)] public required int AssetId { get; init; }
    [Required, Range(typeof(decimal), "0.00000001", "1000000000", ParseLimitsInInvariantCulture = true), DecimalScale(8)] public required decimal Quantity { get; init; }
    [Required, EnumDataType(typeof(TradeType))] public required TradeType Type { get; init; }
}
public record ManageUserRequest
{
    [Required, RegularExpression("^(Admin|User)$")] public required string Role { get; init; }
    [Required] public required bool IsActive { get; init; }
}
public record AssetDto(int Id, string Symbol, string Name, string Description, decimal CurrentPrice, int CategoryId, string Category, DateTime CreatedAt, string PriceSource = "Manual", DateTime? PriceUpdatedAt = null, string? LiveProvider = null);
public record HoldingDto(int AssetId, string Symbol, string Name, string Category, decimal Quantity, decimal AveragePurchasePrice, decimal CurrentPrice, decimal Value, decimal CostBasis, decimal ProfitLoss);
public record TransactionDto(long Id, int AssetId, string Symbol, string AssetName, TradeType Type, decimal Quantity, decimal UnitPrice, decimal TotalAmount, DateTime CreatedAt);
public record PageResult<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize)
{
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
}
public class PageQuery
{
    [Range(1, 1000000)] public int Page { get; set; } = 1;
    [Range(1, 100)] public int PageSize { get; set; } = 10;
    [RegularExpression("^(asc|desc)$")] public string Direction { get; set; } = "asc";
}
public class AssetQuery : PageQuery
{
    [MaxLength(100)] public string? Search { get; set; }
    [Range(1, int.MaxValue)] public int? CategoryId { get; set; }
    [RegularExpression("^(name|price|date)$")] public string SortBy { get; set; } = "name";
}
public class TransactionQuery : PageQuery, IValidatableObject
{
    [EnumDataType(typeof(TradeType))] public TradeType? Type { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    [RegularExpression("^(date|amount)$")] public string SortBy { get; set; } = "date";
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (From.HasValue && To.HasValue && From > To) yield return new("From must precede To.", [nameof(From), nameof(To)]);
    }
}
