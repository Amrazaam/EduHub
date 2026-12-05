using System.ComponentModel.DataAnnotations;
namespace EduHub.Services;
public sealed class AppError(string message,int status=400):Exception(message){public int Status {get;}=status;}
public record CourseInput([Required,StringLength(150,MinimumLength=3)] string Title,[Required,StringLength(4000,MinimumLength=10)] string Description,int CategoryId,[Required,RegularExpression("Beginner|Intermediate|Advanced")] string Level,[Range(0,10000)] decimal Price,[StringLength(1000)] string? ThumbnailUrl);
public record SectionInput([Required,StringLength(150)]string Title,[Range(0,10000)]int SortOrder);
public record LessonInput([Required,StringLength(150)]string Title,[StringLength(1000)]string? VideoUrl,[Range(0,86400)]int DurationSeconds,[Range(0,10000)]int SortOrder);
public record QuestionInput([Required,StringLength(500)] string Text,[StringLength(300)] string? OptionA,[StringLength(300)] string? OptionB,[StringLength(300)] string? OptionC,[StringLength(300)] string? OptionD,[Range(0,3)] int CorrectOption, string Kind="Choice", [StringLength(300)] string? CorrectText=null, [StringLength(1000)] string? Explanation=null);
public record QuizInput([Range(1,100)]int PassPercent,[Required,MinLength(1),MaxLength(50)]List<QuestionInput> Questions);
public record QuizSubmission([Required]Dictionary<int,System.Text.Json.JsonElement> Answers);
public record ReviewInput([Range(1,5)]int Rating,[Required,StringLength(1000)]string Comment);
public record CategoryInput([Required,StringLength(100,MinimumLength=2)]string Name);
public static class Rules {
 public static int Percent(int done,int total)=>total==0?0:Math.Clamp((int)(100L*done/total),0,100);
 public static string HttpsUrl(string? value){if(string.IsNullOrWhiteSpace(value))return "";if(!Uri.TryCreate(value,UriKind.Absolute,out var u)||u.Scheme!="https")throw new AppError("Use an HTTPS URL.");return value.Trim();}
 public static long Cents(decimal value)=>checked((long)Math.Round(value*100,MidpointRounding.AwayFromZero));
}
public interface IPricingStrategy { long GetAmount(decimal price); }
public sealed class StandardPricing:IPricingStrategy { public long GetAmount(decimal price)=>Rules.Cents(price); }
