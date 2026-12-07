// Define request models, validation rules and pricing contracts.
using System.ComponentModel.DataAnnotations;
namespace EduHub.Services;
// Define the app error type.
public sealed class AppError(string message, int status = 400):Exception(message)
{
    // Current state of this record.
    public int Status { get; } = status;
}
// Define the course input request model.
public record CourseInput([Required, StringLength(150, MinimumLength = 3)] string Title, [Required, StringLength(4000, MinimumLength = 10)] string Description, int CategoryId, [Required, RegularExpression("Beginner|Intermediate|Advanced")] string Level, [Range(0, 10000)] decimal Price, [StringLength(1000)] string? ThumbnailUrl);
// Define the section input request model.
public record SectionInput([Required, StringLength(150)]string Title, [Range(0, 10000)]int SortOrder);
// Define the lesson input request model.
public record LessonInput([Required, StringLength(150)]string Title, [StringLength(1000)]string? VideoUrl, [Range(0, 86400)]int DurationSeconds, [Range(0, 10000)]int SortOrder);
// Define the question input request model.
public record QuestionInput([Required, StringLength(500)] string Text, [StringLength(300)] string? OptionA, [StringLength(300)] string? OptionB, [StringLength(300)] string? OptionC, [StringLength(300)] string? OptionD, [Range(0, 3)] int CorrectOption, string Kind = "Choice", [StringLength(300)] string? CorrectText = null, [StringLength(1000)] string? Explanation = null);
// Define the quiz input request model.
public record QuizInput([Range(1, 100)]int PassPercent, [Required, MinLength(1), MaxLength(50)]List<QuestionInput> Questions);
// Define the quiz submission request model.
public record QuizSubmission([Required]Dictionary<int, System.Text.Json.JsonElement> Answers);
// Define the review input request model.
public record ReviewInput([Range(1, 5)]int Rating, [Required, StringLength(1000)]string Comment);
// Define the category input request model.
public record CategoryInput([Required, StringLength(100, MinimumLength = 2)]string Name);
// Define the rules type.
public static class Rules
{
    // Calculate a bounded completion percentage.
    public static int Percent(int done, int total) => total == 0?0:Math.Clamp((int)(100L*done/total), 0, 100);
    // Validate and normalize an optional HTTPS URL.
    public static string HttpsUrl(string? value)
    {
        // Stop here if this condition is met.
        if (string.IsNullOrWhiteSpace(value))return "";
        // Reject the request when this validation fails.
        if (!Uri.TryCreate(value, UriKind.Absolute, out var u) || u.Scheme != "https")throw new AppError("Use an HTTPS URL.");
        // Return the result to the caller.
        return value.Trim();
    }
    // Convert a currency amount to its smallest unit.
    public static long Cents(decimal value) => checked((long)Math.Round(value*100, MidpointRounding.AwayFromZero));
}
// Define the ipricing strategy contract.
public interface IPricingStrategy
{
    long GetAmount(decimal price);
}
// Define the standard pricing type.
public sealed class StandardPricing:IPricingStrategy
{
    // Handle get amount.
    public long GetAmount(decimal price) => Rules.Cents(price);
}
