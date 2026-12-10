using Microsoft.EntityFrameworkCore;
using PractiMed.Api.DTOs;
using PractiMed.Api.Entities;

namespace PractiMed.Api.Services;

/// <summary>
/// A seeded account is recognised by its address: every demo account the platform creates uses
/// the demo domain, so a chip can say so without a column of its own on Users or Reviews.
/// </summary>
public static class DemoAccounts
{
    public const string EmailDomain = "@practimed-demo.com";

    public static bool IsDemo(string? email) =>
        !string.IsNullOrWhiteSpace(email) &&
        email.EndsWith(EmailDomain, StringComparison.OrdinalIgnoreCase);
}

/// <summary>One place that decides what a review looks like on the way out.</summary>
public static class ReviewMapping
{
    /// <summary>
    /// Everything a review needs to render: who wrote it, which facility they speak for, and the
    /// profile it sits on. Contact details are not included, so a comment can never leak them.
    /// </summary>
    public static IQueryable<Review> WithDisplayData(this IQueryable<Review> query) => query
        .Include(r => r.Author).ThenInclude(a => a.Role)
        .Include(r => r.Author).ThenInclude(a => a.OwnedFacilities)
        .Include(r => r.Student)
        .Include(r => r.Facility);

    public static ReviewDto ToDto(this Review review, int currentUserId) => new(
        review.Id,
        review.TargetType,
        review.TargetType == Review.TargetStudent ? review.StudentUserId ?? 0 : review.FacilityId ?? 0,
        review.TargetType == Review.TargetStudent
            ? review.Student?.FullName ?? string.Empty
            : review.Facility?.NameAr ?? string.Empty,
        review.AuthorUserId,
        review.Author?.FullName ?? string.Empty,
        review.Author?.Role?.Name ?? string.Empty,
        review.Author?.OwnedFacilities?.Select(f => f.NameAr).FirstOrDefault(),
        review.Rating,
        review.Note,
        review.CreatedAt,
        review.UpdatedAt,
        review.AuthorUserId == currentUserId,
        DemoAccounts.IsDemo(review.Author?.Email));

    /// <summary>Average of the scores a profile received, rounded to one decimal, or null when unrated.</summary>
    public static double? AverageRating(IEnumerable<Review> reviews)
    {
        var scores = reviews.Where(r => r.Rating.HasValue).Select(r => r.Rating!.Value).ToArray();
        return scores.Length == 0 ? null : Math.Round(scores.Average(), 1);
    }
}
