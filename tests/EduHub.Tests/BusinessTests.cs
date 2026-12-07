// Verify business rules using automated tests.
using EduHub.Data;
using EduHub.Services;
using System.Text.Json;
using Xunit;

// Define the business tests type.
public class BusinessTests
{
    [Theory]
    [InlineData(0,0,0)] [InlineData(1,4,25)] [InlineData(4,4,100)]
    // Handle progress is calculated.
    public void ProgressIsCalculated(int done,int total,int expected) => Assert.Equal(expected,Rules.Percent(done,total));
    [Fact] public void PricingStrategyAppliesDiscount() => Assert.Equal(8000L,new DiscountPricing(20).GetAmount(100m));
    [Fact] public void TextAnswerIgnoresCaseAndOuterSpaces()
    {
        // Create question for this operation.
        var question = new Question { Kind="Text", CorrectText="Python" };
        Assert.True(QuizGrading.Correct(question,JsonSerializer.SerializeToElement(" python ")));
        Assert.False(QuizGrading.Correct(question,JsonSerializer.SerializeToElement("Java")));
    }
    [Fact] public void BooleanRejectsInvalidOption()
    {
        // Create question for this operation.
        var question = new Question { Kind="Boolean", CorrectOption=0 };
        Assert.True(QuizGrading.Correct(question,JsonSerializer.SerializeToElement(0)));
        Assert.False(QuizGrading.Valid(question,JsonSerializer.SerializeToElement(3)));
    }
    [Fact] public void HttpUrlIsRejected() => Assert.Throws<AppError>(()=>Rules.HttpsUrl("http://example.com"));
}
