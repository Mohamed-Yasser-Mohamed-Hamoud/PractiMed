using System.Linq.Expressions;
using System.Reflection;

namespace PractiMed.Api.Search;

/// <summary>
/// Builds an EF Core translatable predicate for a free-text query: every token must match at least
/// one of the supplied text fields, and each token matches any of its Arabic spelling variants.
/// The whole predicate is translated to SQL, so filtering, counting and paging stay on the server.
/// </summary>
public static class SearchPredicates
{
    /// <summary>
    /// Ceiling on LIKE terms per query, so a query with many tokens and many fields stays well under
    /// the database's parameter limit (SQL Server allows 2100 parameters per statement).
    /// </summary>
    private const int MaxLikeTermsPerQuery = 1800;

    private static readonly MethodInfo ContainsMethod =
        typeof(string).GetMethod(nameof(string.Contains), new[] { typeof(string) })!;

    public static Expression<Func<T, bool>>? Build<T>(string? rawQuery, params Expression<Func<T, string?>>[] fields)
    {
        var tokens = ArabicSearch.Tokenize(rawQuery);
        if (tokens.Count == 0 || fields.Length == 0)
        {
            return null;
        }

        var parameter = fields[0].Parameters[0];
        Expression? allTokens = null;
        var variantsPerToken = Math.Clamp(
            MaxLikeTermsPerQuery / (fields.Length * tokens.Count),
            4,
            ArabicSearch.MaxVariantsPerToken);

        foreach (var token in tokens)
        {
            Expression? anyField = null;
            var variants = ArabicSearch.ExpandVariants(token, variantsPerToken);

            foreach (var field in fields)
            {
                var body = ReplaceParameter(field.Body, field.Parameters[0], parameter);
                var notNull = Expression.NotEqual(body, Expression.Constant(null, typeof(string)));

                foreach (var variant in variants)
                {
                    var contains = Expression.Call(body, ContainsMethod, Expression.Constant(variant, typeof(string)));
                    var match = Expression.AndAlso(notNull, contains);
                    anyField = anyField is null ? match : Expression.OrElse(anyField, match);
                }
            }

            allTokens = allTokens is null ? anyField : Expression.AndAlso(allTokens, anyField!);
        }

        return Expression.Lambda<Func<T, bool>>(allTokens!, parameter);
    }

    private static Expression ReplaceParameter(Expression body, ParameterExpression from, ParameterExpression to) =>
        new ParameterReplacer(from, to).Visit(body)!;

    private sealed class ParameterReplacer : ExpressionVisitor
    {
        private readonly ParameterExpression _from;
        private readonly ParameterExpression _to;

        public ParameterReplacer(ParameterExpression from, ParameterExpression to)
        {
            _from = from;
            _to = to;
        }

        protected override Expression VisitParameter(ParameterExpression node) =>
            node == _from ? _to : base.VisitParameter(node);
    }
}
