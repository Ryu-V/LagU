using System.Linq.Expressions;
using LagU.Models;
using LagU.Services.Abstractions;

namespace LagU.Services.Search;

public class StallSearchFilter : IStallSearchFilter
{
    private readonly IEnumerable<IStallSearchCriterion> _criteria;

    public StallSearchFilter(IEnumerable<IStallSearchCriterion> criteria) => _criteria = criteria;

    public IQueryable<Stall> Apply(IQueryable<Stall> stalls, string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return stalls;

        var term = text.Trim().ToLower();
        Expression<Func<Stall, bool>>? combined = null;

        foreach (var criterion in _criteria)
        {
            var next = criterion.Matches(term);
            combined = combined is null ? next : combined.Or(next);
        }

        return combined is null ? stalls : stalls.Where(combined);
    }
}

public class StallNameCriterion : IStallSearchCriterion
{
    public Expression<Func<Stall, bool>> Matches(string t) => s => s.Name.ToLower().Contains(t);
}

public class SellerNameCriterion : IStallSearchCriterion
{
    public Expression<Func<Stall, bool>> Matches(string t) => s => s.Seller.FullName.ToLower().Contains(t);
}

public class CategoryCriterion : IStallSearchCriterion
{
    public Expression<Func<Stall, bool>> Matches(string t) => s => s.Category.ToLower().Contains(t);
}

public class SpotNameCriterion : IStallSearchCriterion
{
    public Expression<Func<Stall, bool>> Matches(string t) => s => s.SpotName.ToLower().Contains(t);
}

public class LocationNoteCriterion : IStallSearchCriterion
{
    public Expression<Func<Stall, bool>> Matches(string t) =>
        s => s.LocationNote != null && s.LocationNote.ToLower().Contains(t);
}

public class MenuItemCriterion : IStallSearchCriterion
{
    public Expression<Func<Stall, bool>> Matches(string t) =>
        s => s.Items.Any(i => i.Name.ToLower().Contains(t));
}

internal static class ExpressionExtensions
{
    public static Expression<Func<T, bool>> Or<T>(this Expression<Func<T, bool>> left, Expression<Func<T, bool>> right)
    {
        var parameter = left.Parameters[0];
        var rightBody = new ParameterReplacer(right.Parameters[0], parameter).Visit(right.Body)!;
        return Expression.Lambda<Func<T, bool>>(Expression.OrElse(left.Body, rightBody), parameter);
    }

    private sealed class ParameterReplacer : ExpressionVisitor
    {
        private readonly ParameterExpression _from, _to;
        public ParameterReplacer(ParameterExpression from, ParameterExpression to) { _from = from; _to = to; }
        protected override Expression VisitParameter(ParameterExpression node) => node == _from ? _to : node;
    }
}
