// Grade quiz answers and calculate the result.
using EduHub.Data;
using System.Text.Json;
namespace EduHub.Services;
// One place for validation and grading, so the controller never exposes the answer key.
public static class QuizGrading
{
    // Handle create question.
    public static Question CreateQuestion(QuestionInput x)
    {
        // Create q for this operation.
        var q = new Question
        {
            Text = x.Text.Trim(),
            Kind = x.Kind,
            Explanation = x.Explanation ?? "",
            CorrectOption = x.CorrectOption
        };
        switch (x.Kind)
        {
            case "Choice":
            // Check this condition before running the next operation.
            if (new[]
            {
                x.OptionA,
                x.OptionB,
                x.OptionC,
                x.OptionD
            }.Any(string.IsNullOrWhiteSpace)) throw new AppError("Enter four choices.");
            // Set option a.
            q.OptionA = x.OptionA!;
            // Set option b.
            q.OptionB = x.OptionB!;
            // Set option c.
            q.OptionC = x.OptionC!;
            // Set option d.
            q.OptionD = x.OptionD!;
            break;
            case "Boolean":
            // Reject the request when this validation fails.
            if (x.CorrectOption > 1)
                throw new AppError("Select true or false.");
            // Set option a.
            q.OptionA = "صح";
            // Set option b.
            q.OptionB = "خطأ";
            break;
            case "Text":
            // Reject the request when this validation fails.
            if (string.IsNullOrWhiteSpace(x.CorrectText))
                throw new AppError("Enter a correct answer.");
            // Set correct text.
            q.CorrectText = x.CorrectText.Trim();
            break;
            default: throw new AppError("Unknown question type.");
        }
        // Return the result to the caller.
        return q;
    }
    // Handle valid.
    public static bool Valid(Question q, JsonElement answer) => q.Kind == "Text"
    ? answer.ValueKind == JsonValueKind.String && answer.GetString() is
    {
        Length: > 0 and <= 300
    }
    text && !string.IsNullOrWhiteSpace(text)
    : answer.ValueKind == JsonValueKind.Number && answer.TryGetInt32(out var n) && n >= 0 && n < (q.Kind == "Boolean" ? 2 : 4);
    // Handle correct.
    public static bool Correct(Question q, JsonElement answer) => Valid(q, answer) && (q.Kind == "Text"
    ? string.Equals(answer.GetString()?.Trim(), q.CorrectText.Trim(), StringComparison.OrdinalIgnoreCase)
    : answer.GetInt32() == q.CorrectOption);
}
