using EduHub.Data;
using System.Text.Json;

namespace EduHub.Services;

// One place for validation and grading, so the controller never exposes the answer key.
public static class QuizGrading
{
    public static Question CreateQuestion(QuestionInput x)
    {
        var q = new Question { Text = x.Text.Trim(), Kind = x.Kind, Explanation = x.Explanation ?? "", CorrectOption = x.CorrectOption };
        switch (x.Kind)
        {
            case "Choice":
                if (new[] { x.OptionA, x.OptionB, x.OptionC, x.OptionD }.Any(string.IsNullOrWhiteSpace)) throw new AppError("Enter four choices.");
                q.OptionA = x.OptionA!; q.OptionB = x.OptionB!; q.OptionC = x.OptionC!; q.OptionD = x.OptionD!;
                break;
            case "Boolean":
                if (x.CorrectOption > 1) throw new AppError("Select true or false.");
                q.OptionA = "صح"; q.OptionB = "خطأ";
                break;
            case "Text":
                if (string.IsNullOrWhiteSpace(x.CorrectText)) throw new AppError("Enter a correct answer.");
                q.CorrectText = x.CorrectText.Trim();
                break;
            default: throw new AppError("Unknown question type.");
        }
        return q;
    }
    public static bool Valid(Question q, JsonElement answer) => q.Kind == "Text"
        ? answer.ValueKind == JsonValueKind.String && answer.GetString() is { Length: > 0 and <= 300 } text && !string.IsNullOrWhiteSpace(text)
        : answer.ValueKind == JsonValueKind.Number && answer.TryGetInt32(out var n) && n >= 0 && n < (q.Kind == "Boolean" ? 2 : 4);
    public static bool Correct(Question q, JsonElement answer) => Valid(q, answer) && (q.Kind == "Text"
        ? string.Equals(answer.GetString()?.Trim(), q.CorrectText.Trim(), StringComparison.OrdinalIgnoreCase)
        : answer.GetInt32() == q.CorrectOption);
}
