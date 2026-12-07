// Calculate checkout prices and discounts on the server.
using EduHub.Data;
using Microsoft.EntityFrameworkCore;
namespace EduHub.Services;
// Define the checkout input request model.
public record CheckoutInput(int[] CourseIds, string? Coupon);
// Define the checkout line request model.
public record CheckoutLine(int CourseId, string Title, long OriginalCents, long AmountCents);
// Strategy pattern: the price is calculated on the server, never trusted from React.
public sealed class DiscountPricing(int percent) : IPricingStrategy
{
    // Handle get amount.
    public long GetAmount(decimal price) => Rules.Cents(price * (100 - percent) / 100m);
}
// Define the checkout service type.
public sealed class CheckoutService(IUnitOfWork unit, IPricingStrategy standard)
{
    // Handle quote.
    public async Task<List<CheckoutLine>> Quote(string user, CheckoutInput input)
    {
        // Prepare the ids value.
        var ids = input.CourseIds?.Distinct().ToArray() ?? [];
        // Reject the request when this validation fails.
        if (ids.Length is < 1 or > 20)
            throw new AppError("Select 1 to 20 courses.");
        IPricingStrategy strategy = standard;
        // Check this condition before running the next operation.
        if (!string.IsNullOrWhiteSpace(input.Coupon))
        {
            // Prepare the code value.
            var code = input.Coupon.Trim().ToUpperInvariant();
            // Load coupon from the asynchronous operation.
            var coupon = await unit.Repo<Coupon>().Query().SingleOrDefaultAsync(x => x.Code == code && x.Active);
            // Reject the request when this validation fails.
            if (coupon == null || coupon.Percent is < 1 or > 90)
                throw new AppError("Invalid or inactive coupon.");
            strategy = new DiscountPricing(coupon.Percent);
        }
        // Load courses from the asynchronous operation.
        var courses = await unit.Repo<Course>().Query().Where(x => ids.Contains(x.Id) && x.Status == "Published").ToListAsync();
        // Reject the request when this validation fails.
        if (courses.Count != ids.Length)
            throw new AppError("A course is no longer available.");
        // Load enrolled from the asynchronous operation.
        var enrolled = await unit.Repo<Enrollment>().Query().Where(x => x.StudentId == user && ids.Contains(x.CourseId)).Select(x => x.CourseId).ToListAsync();
        // Reject the request when this validation fails.
        if (enrolled.Count > 0)
            throw new AppError("Remove courses you already own from the cart.");
        // Return the result to the caller.
        return courses.Select(x => new CheckoutLine(x.Id, x.Title, standard.GetAmount(x.Price), strategy.GetAmount(x.Price))).ToList();
    }
}
