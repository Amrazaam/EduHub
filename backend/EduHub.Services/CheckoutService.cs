using EduHub.Data;
using Microsoft.EntityFrameworkCore;

namespace EduHub.Services;

public record CheckoutInput(int[] CourseIds, string? Coupon);
public record CheckoutLine(int CourseId, string Title, long OriginalCents, long AmountCents);

// Strategy pattern: the price is calculated on the server, never trusted from React.
public sealed class DiscountPricing(int percent) : IPricingStrategy
{
    public long GetAmount(decimal price) => Rules.Cents(price * (100 - percent) / 100m);
}

public sealed class CheckoutService(IUnitOfWork unit, IPricingStrategy standard)
{
    public async Task<List<CheckoutLine>> Quote(string user, CheckoutInput input)
    {
        var ids = input.CourseIds?.Distinct().ToArray() ?? [];
        if (ids.Length is < 1 or > 20) throw new AppError("Select 1 to 20 courses.");
        IPricingStrategy strategy = standard;
        if (!string.IsNullOrWhiteSpace(input.Coupon))
        {
            var code = input.Coupon.Trim().ToUpperInvariant();
            var coupon = await unit.Repo<Coupon>().Query().SingleOrDefaultAsync(x => x.Code == code && x.Active);
            if (coupon == null || coupon.Percent is < 1 or > 90) throw new AppError("Invalid or inactive coupon.");
            strategy = new DiscountPricing(coupon.Percent);
        }
        var courses = await unit.Repo<Course>().Query().Where(x => ids.Contains(x.Id) && x.Status == "Published").ToListAsync();
        if (courses.Count != ids.Length) throw new AppError("A course is no longer available.");
        var enrolled = await unit.Repo<Enrollment>().Query().Where(x => x.StudentId == user && ids.Contains(x.CourseId)).Select(x => x.CourseId).ToListAsync();
        if (enrolled.Count > 0) throw new AppError("Remove courses you already own from the cart.");
        return courses.Select(x => new CheckoutLine(x.Id, x.Title, standard.GetAmount(x.Price), strategy.GetAmount(x.Price))).ToList();
    }
}
