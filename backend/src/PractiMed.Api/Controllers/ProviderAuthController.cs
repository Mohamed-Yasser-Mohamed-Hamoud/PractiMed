using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using PractiMed.Api.Data;
using PractiMed.Api.DTOs;
using PractiMed.Api.Entities;
using PractiMed.Api.Filters;
using PractiMed.Api.Payments;

using PractiMed.Api.Services;

namespace PractiMed.Api.Controllers;

/// <summary>
/// Provider registration, sign-in and the current-user endpoint. Cookie authentication with an
/// antiforgery header on every state-changing call; the public site never requires an account.
/// </summary>
[ApiController]
[Route("api/provider/auth")]
public class ProviderAuthController : ControllerBase
{
    private readonly PractiMedDbContext _db;
    private readonly IPasswordHasher<User> _hasher;
    private readonly IEmailSender _mail;
    private readonly ILogger<ProviderAuthController> _log;

    public ProviderAuthController(
        PractiMedDbContext db,
        IPasswordHasher<User> hasher,
        IEmailSender mail,
        ILogger<ProviderAuthController> log)
    {
        _db = db;
        _hasher = hasher;
        _mail = mail;
        _log = log;
    }

    /// <summary>Issues the antiforgery token the portal sends back as a header on every write.</summary>
    [HttpGet("csrf")]
    [EnableRateLimiting("public-api")]
    [AllowAnonymous]
    public IActionResult Csrf([FromServices] Microsoft.AspNetCore.Antiforgery.IAntiforgery antiforgery)
    {
        var tokens = antiforgery.GetAndStoreTokens(HttpContext);
        return Ok(new { token = tokens.RequestToken });
    }

    [HttpPost("register")]
    [EnableRateLimiting("provider-auth")]
    [AllowAnonymous]
    [RequireAntiforgery]
    public async Task<ActionResult<PendingAccountDto>> Register(RegisterProviderRequest request, CancellationToken ct)
    {
        if (!string.Equals(request.Password, request.ConfirmPassword, StringComparison.Ordinal))
        {
            ModelState.AddModelError(nameof(request.ConfirmPassword), "كلمتا المرور غير متطابقتين.");
            return ValidationProblem(ModelState);
        }

        var email = request.Email.Trim().ToLowerInvariant();

        if (await _db.Users.AnyAsync(u => u.Email == email, ct))
        {
            return Conflict(new ApiErrorResponse(
                StatusCodes.Status409Conflict,
                "Conflict",
                "هذا البريد الإلكتروني مسجل بالفعل. جرّب تسجيل الدخول أو استخدم بريداً آخر."));
        }

        if (!await _db.FacilityTypes.AnyAsync(t => t.Id == request.FacilityTypeId, ct))
        {
            ModelState.AddModelError(nameof(request.FacilityTypeId), "نوع المنشأة غير صحيح.");
        }

        if (!await _db.Governorates.AnyAsync(g => g.Id == request.GovernorateId, ct))
        {
            ModelState.AddModelError(nameof(request.GovernorateId), "المحافظة غير صحيحة.");
        }

        var specialtyIds = request.SpecialtyIds.Distinct().ToArray();
        var knownSpecialties = await _db.Specialties
            .Where(s => specialtyIds.Contains(s.Id))
            .Select(s => s.Id)
            .ToListAsync(ct);
        if (specialtyIds.Length == 0 || specialtyIds.Except(knownSpecialties).Any())
        {
            ModelState.AddModelError(nameof(request.SpecialtyIds), "أحد التخصصات المختارة غير صحيح.");
        }

        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        // The role is decided by the server. A request can never choose to become an admin.
        var providerRole = await _db.Roles.FirstOrDefaultAsync(r => r.Name == "Provider", ct);
        if (providerRole is null)
        {
            _log.LogError("The Provider role is missing from the Roles table; registration cannot continue.");
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new ApiErrorResponse(500, "Server Error", "تعذر إنشاء الحساب الآن. أعد المحاولة بعد قليل."));
        }

        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = email,
            PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim(),
            RoleId = providerRole.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            SecurityStamp = Guid.NewGuid().ToString("N")
        };
        user.PasswordHash = _hasher.HashPassword(user, request.Password);

        var facility = new Facility
        {
            NameAr = request.FacilityNameAr.Trim(),
            DescriptionAr = request.DescriptionAr.Trim(),
            FacilityTypeId = request.FacilityTypeId,
            GovernorateId = request.GovernorateId,
            CityArea = request.CityArea.Trim(),
            Address = request.Address.Trim(),
            // A new facility is never public until an administrator approves it in a later phase.
            ApprovalStatus = "Pending",
            IsActive = true,
            IsDemoData = false,
            CreatedAt = DateTime.UtcNow,
            OwnerUser = user,
            Contact = new FacilityContact
            {
                PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim(),
                Email = string.IsNullOrWhiteSpace(request.ContactEmail) ? email : request.ContactEmail.Trim(),
                Website = string.IsNullOrWhiteSpace(request.Website) ? null : request.Website.Trim()
            }
        };

        // One transaction: a half-registered provider would own a facility nobody can complete.
        // The in-memory provider used by the tests has no transactions, so it runs without one.
        var transaction = _db.Database.IsRelational() ? await _db.Database.BeginTransactionAsync(ct) : null;
        try
        {
            facility.Specialties = specialtyIds
                .Select(id => new FacilitySpecialty { SpecialtyId = id })
                .ToList();

            _db.Users.Add(user);
            _db.Facilities.Add(facility);
            await _db.SaveChangesAsync(ct);
            if (transaction is not null)
            {
                await transaction.CommitAsync(ct);
            }
        }
        catch (DbUpdateException ex)
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync(ct);
            }

            _log.LogError(ex, "Provider registration failed while saving the account.");
            return Conflict(new ApiErrorResponse(
                StatusCodes.Status409Conflict,
                "Conflict",
                "تعذر إتمام التسجيل. تأكد من البيانات وحاول مرة أخرى."));
        }
        finally
        {
            if (transaction is not null)
            {
                await transaction.DisposeAsync();
            }
        }

        // No session at sign-up: the account waits for the code sent to its email before it can sign in.
        var code = VerificationCodes.Create();
        _db.AccountConfirmations.Add(new AccountConfirmation
        {
            UserId = user.Id,
            CreatedAt = DateTime.UtcNow,
            CodeHash = VerificationCodes.Hash(user.Id, code),
            CodeExpiresAt = DateTime.UtcNow.AddMinutes(VerificationCodes.LifetimeMinutes),
            CodeSentAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync(ct);

        var sent = await SendCodeAsync(user, code, ct);

        return CreatedAtAction(nameof(Me), null, new PendingAccountDto(user.Id, user.FullName, user.Email, sent));
    }

    /// <summary>
    /// The code from the email opens the facility account. Checked against the stored hash, expiring,
    /// with a wrong-code count so guessing stops.
    /// </summary>
    [HttpPost("verify-code")]
    [EnableRateLimiting("provider-auth")]
    [AllowAnonymous]
    [RequireAntiforgery]
    public async Task<ActionResult<ProviderMeDto>> VerifyCode(VerifyEmailCodeRequest request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Email == email, ct);
        if (user?.Role is null || user.Role.Name != "Provider" || !user.IsActive)
        {
            return BadRequest(CodeProblem("الكود غير صحيح أو انتهت صلاحيته. اطلب كوداً جديداً."));
        }

        var row = await _db.AccountConfirmations.FirstOrDefaultAsync(c => c.UserId == user.Id, ct);
        if (row is null || row.ConfirmedAt is not null)
        {
            return Conflict(new ApiErrorResponse(
                StatusCodes.Status409Conflict,
                "Conflict",
                "هذا الحساب مؤكد بالفعل. سجّل الدخول ببريدك وكلمة المرور."));
        }

        if (row.Attempts >= VerificationCodes.MaxAttempts)
        {
            return BadRequest(CodeProblem("محاولات كثيرة على هذا الكود. اطلب كوداً جديداً."));
        }

        row.Attempts++;
        row.LastAttemptAt = DateTime.UtcNow;

        var code = VerificationCodes.Normalize(request.Code);
        var usable = row.CodeExpiresAt is not null && row.CodeExpiresAt >= DateTime.UtcNow;
        if (!usable || !VerificationCodes.Matches(user.Id, row.CodeHash, code))
        {
            await _db.SaveChangesAsync(ct);
            return BadRequest(CodeProblem("الكود غير صحيح أو انتهت صلاحيته. اطلب كوداً جديداً."));
        }

        row.ConfirmedAt = DateTime.UtcNow;
        row.CodeHash = null;
        row.CodeExpiresAt = null;
        row.Note = "email-code";
        await ApproveFacilityForAsync(user.Id, ct);
        await _db.SaveChangesAsync(ct);

        _log.LogInformation("Provider account {UserId} confirmed by its email code.", user.Id);
        await SignInAsync(user, "Provider");

        return Ok(await BuildMeAsync(user.Id, ct));
    }

    /// <summary>A fresh code on the same address, at most one a minute.</summary>
    [HttpPost("resend-code")]
    [EnableRateLimiting("provider-auth")]
    [AllowAnonymous]
    [RequireAntiforgery]
    public async Task<IActionResult> ResendCode(ResendEmailCodeRequest request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);
        var row = user is null
            ? null
            : await _db.AccountConfirmations.FirstOrDefaultAsync(c => c.UserId == user.Id, ct);

        // The same answer whether or not the address has an account: this never says who is registered.
        if (user is null || row is null || row.ConfirmedAt is not null)
        {
            return Ok(new { sent = false });
        }

        if (row.CodeSentAt is not null &&
            row.CodeSentAt.Value.AddSeconds(VerificationCodes.ResendCooldownSeconds) > DateTime.UtcNow)
        {
            return StatusCode(StatusCodes.Status429TooManyRequests, new ApiErrorResponse(
                StatusCodes.Status429TooManyRequests,
                "Too Many Requests",
                "انتظر دقيقة قبل طلب كود جديد."));
        }

        var code = VerificationCodes.Create();
        row.CodeHash = VerificationCodes.Hash(user.Id, code);
        row.CodeExpiresAt = DateTime.UtcNow.AddMinutes(VerificationCodes.LifetimeMinutes);
        row.CodeSentAt = DateTime.UtcNow;
        row.Attempts = 0;
        await _db.SaveChangesAsync(ct);

        var sent = await SendCodeAsync(user, code, ct);
        return Ok(new { sent });
    }

    /// <summary>
    /// Forgotten password, step one: mail a code to that address. The answer does not say whether an
    /// address has an account, with one honest exception: a Google-only account has no password to
    /// reset, so it is told to use the Google button instead of waiting for a code that changes nothing.
    /// </summary>
    [HttpPost("forgot-password")]
    [EnableRateLimiting("provider-auth")]
    [AllowAnonymous]
    [RequireAntiforgery]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Email == email, ct);

        if (user?.Role is null || user.Role.Name != "Provider" || !user.IsActive)
        {
            return Ok(new { sent = false });
        }

        if (!await AccountCodes.HasPasswordAsync(_db, user.Id, ct))
        {
            return Ok(new { sent = false, googleOnly = true });
        }

        var (sent, error) = await AccountCodes.IssueAsync(_db, _mail, user, EmailCodeRequest.PasswordReset, ct);
        return Ok(new { sent, message = error });
    }

    /// <summary>
    /// Forgotten password, step two: the code sets a new password. Every session issued with the old
    /// password stops working, the per-account lock is cleared, and the person lands signed in.
    /// </summary>
    [HttpPost("reset-password")]
    [EnableRateLimiting("provider-auth")]
    [AllowAnonymous]
    [RequireAntiforgery]
    public async Task<ActionResult<ProviderMeDto>> ResetPassword(ResetPasswordRequest request, CancellationToken ct)
    {
        if (!string.Equals(request.NewPassword, request.ConfirmPassword, StringComparison.Ordinal))
        {
            ModelState.AddModelError(nameof(request.ConfirmPassword), "كلمتا المرور غير متطابقتين.");
            return ValidationProblem(ModelState);
        }

        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Email == email, ct);
        const string generic = "الكود غير صحيح أو انتهت صلاحيته. اطلب كوداً جديداً.";
        if (user?.Role is null || user.Role.Name != "Provider" || !user.IsActive)
        {
            return BadRequest(CodeProblem(generic));
        }

        var problem = await AccountCodes.VerifyAsync(_db, user.Id, EmailCodeRequest.PasswordReset, request.Code, ct);
        if (problem is not null)
        {
            return BadRequest(CodeProblem(problem));
        }

        user.PasswordHash = _hasher.HashPassword(user, request.NewPassword);
        user.SecurityStamp = Guid.NewGuid().ToString("N");

        // An account that came through Google and has just chosen a password is no longer Google-only.
        var confirmation = await _db.AccountConfirmations.FirstOrDefaultAsync(c => c.UserId == user.Id, ct);
        if (confirmation is not null && string.Equals(confirmation.Note, "google", StringComparison.OrdinalIgnoreCase))
        {
            confirmation.Note = "email-code";
        }

        await _db.SaveChangesAsync(ct);
        await AccountSecurity.ClearFailuresAsync(_db, user.Id, ct);

        _log.LogInformation("Provider account {UserId} set a new password with an emailed code.", user.Id);
        await SignInAsync(user, user.Role.Name);

        var me = await BuildMeAsync(user.Id, ct);
        return me is null ? Unauthorized() : Ok(me);
    }

    /// <summary>
    /// Sends the code that confirms an account deletion, for an account with no password to type.
    /// Signed-in only, and the code is bound to the account and to this purpose.
    /// </summary>
    [HttpPost("delete-code")]
    [EnableRateLimiting("provider-auth")]
    [Authorize]
    [RequireAntiforgery]
    public async Task<IActionResult> DeleteCode(CancellationToken ct)
    {
        var id = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user is null)
        {
            return Unauthorized();
        }

        var (sent, error) = await AccountCodes.IssueAsync(_db, _mail, user, EmailCodeRequest.AccountDelete, ct);
        return Ok(new { sent, message = error });
    }

    /// <summary>The code email, and whether the mail server took it.</summary>
    private async Task<bool> SendCodeAsync(User user, string code, CancellationToken ct)
    {
        var (html, text) = AccountMail.VerificationCode(user.FullName, code, VerificationCodes.LifetimeMinutes);
        return await _mail.SendAsync(user.Email, AccountMail.CodeSubject, html, text, ct);
    }

    /// <summary>A field error under the code box, so the page can show it where the person typed.</summary>
    private static Dictionary<string, string[]> CodeProblem(string message) =>
        new() { ["code"] = new[] { message } };

    /// <summary>
    /// Google has already proved this address, so an account it signs in is confirmed: a code would
    /// make the same person prove the same mailbox twice.
    /// </summary>
    private async Task MarkGoogleVerifiedAsync(int userId, CancellationToken ct)
    {
        var row = await _db.AccountConfirmations.FirstOrDefaultAsync(c => c.UserId == userId, ct);
        if (row is null)
        {
            _db.AccountConfirmations.Add(new AccountConfirmation
            {
                UserId = userId,
                CreatedAt = DateTime.UtcNow,
                ConfirmedAt = DateTime.UtcNow,
                Note = "google"
            });
        }
        else if (row.ConfirmedAt is null)
        {
            row.ConfirmedAt = DateTime.UtcNow;
            row.Note = "google";
            row.CodeHash = null;
            row.CodeExpiresAt = null;
        }

        await ApproveFacilityForAsync(userId, ct);
        await _db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// A provider's facility goes live the moment its email is proved: the confirmation is the only
    /// gate, so nobody waits on an administrator. Suspending an account is still the admin's call.
    /// </summary>
    private async Task ApproveFacilityForAsync(int userId, CancellationToken ct)
    {
        var facilities = await _db.Facilities
            .Where(f => f.OwnerUserId == userId && f.ApprovalStatus != "Approved")
            .ToListAsync(ct);
        foreach (var facility in facilities)
        {
            facility.ApprovalStatus = "Approved";
        }
    }

    [HttpPost("login")]
    [EnableRateLimiting("provider-auth")]
    [AllowAnonymous]
    [RequireAntiforgery]
    public async Task<ActionResult<ProviderMeDto>> Login(LoginRequest request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _db.Users
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Email == email, ct);

        // The same answer for an unknown email, a wrong password and a deactivated account.
        var failure = Unauthorized(new ApiErrorResponse(
            StatusCodes.Status401Unauthorized,
            "Unauthorized",
            "البريد الإلكتروني أو كلمة المرور غير صحيحة."));

        if (user?.PasswordHash is null || user.Role is null || user.Role.Name != "Provider" || !user.IsActive)
        {
            return failure;
        }

        var lockedUntil = await AccountSecurity.LockedUntilAsync(_db, user.Id, ct);
        if (lockedUntil is not null)
        {
            return StatusCode(StatusCodes.Status429TooManyRequests, new ApiErrorResponse(
                StatusCodes.Status429TooManyRequests, "Too Many Requests", AccountSecurity.LockedMessage(lockedUntil.Value)));
        }

        var result = _hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (result == PasswordVerificationResult.Failed)
        {
            var locked = await AccountSecurity.RecordFailureAsync(_db, user.Id, ct);
            if (locked is not null)
            {
                return StatusCode(StatusCodes.Status429TooManyRequests, new ApiErrorResponse(
                    StatusCodes.Status429TooManyRequests, "Too Many Requests", AccountSecurity.LockedMessage(locked.Value)));
            }

            return failure;
        }

        await AccountSecurity.ClearFailuresAsync(_db, user.Id, ct);

        var confirmed = await _db.AccountConfirmations
            .AnyAsync(c => c.UserId == user.Id && c.ConfirmedAt != null, ct);
        if (!confirmed)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new ApiErrorResponse(
                StatusCodes.Status403Forbidden,
                "Forbidden",
                "حسابك لم يُفعَّل بعد. أدخل الكود الذي أرسلناه إلى بريدك الإلكتروني، أو اطلب كوداً جديداً.",
                new Dictionary<string, string[]> { ["emailVerification"] = new[] { "pending" } }));
        }

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = _hasher.HashPassword(user, request.Password);
            await _db.SaveChangesAsync(ct);
        }

        await SignInAsync(user, user.Role.Name);

        return Ok(await BuildMeAsync(user.Id, ct));
    }

    /// <summary>
    /// Signs a provider in with a Google ID token. A facility account must already exist for that
    /// verified email: a facility is created through registration, never from a Google button.
    /// </summary>
    [HttpPost("google")]
    [EnableRateLimiting("provider-auth")]
    [AllowAnonymous]
    [RequireAntiforgery]
    public async Task<ActionResult<ProviderMeDto>> GoogleSignIn(
        GoogleSignInRequest request,
        [FromServices] PractiMed.Api.Services.GoogleIdTokenVerifier verifier,
        CancellationToken ct)
    {
        var identity = await verifier.VerifyAsync(request.IdToken, ct);
        if (identity is null)
        {
            return Unauthorized(new ApiErrorResponse(
                StatusCodes.Status401Unauthorized,
                "Unauthorized",
                "تعذّر التحقق من حساب جوجل. حاول مرة أخرى."));
        }

        var user = await _db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Email == identity.Email, ct);
        if (user is null)
        {
            return BadRequest(new ApiErrorResponse(
                StatusCodes.Status400BadRequest,
                "Bad Request",
                "لا يوجد حساب منشأة بهذا البريد. أنشئ حساب المنشأة أولاً بنفس البريد، ثم استخدم جوجل للدخول."));
        }

        if (user.Role?.Name != "Provider")
        {
            // Say which door this email belongs to, instead of assuming it is a student.
            var isStudent = user.Role?.Name == "Student";
            var message = isStudent
                ? "هذا البريد مسجل كحساب طالب. استخدم صفحة دخول الطلاب."
                : "هذا البريد مسجل كحساب إدارة، ولا يدخل لوحة المنشأة.";
            return Conflict(new ApiErrorResponse(
                StatusCodes.Status409Conflict,
                "Conflict",
                message,
                AccountTypeErrors(isStudent ? "student" : "admin")));
        }

        if (!user.IsActive)
        {
            return Unauthorized(new ApiErrorResponse(
                StatusCodes.Status401Unauthorized,
                "Unauthorized",
                "هذا الحساب غير مُفعّل."));
        }

        await MarkGoogleVerifiedAsync(user.Id, ct);
        await SignInAsync(user, "Provider");
        return Ok(await BuildMeAsync(user.Id, ct));
    }

    /// <summary>
    /// The same Google sign-in, reached by Google's redirect instead of a popup: Google posts the
    /// credential here, the account is signed in, and the browser lands on the provider dashboard.
    /// </summary>
    [HttpPost("google/redirect")]
    [EnableRateLimiting("provider-auth")]
    [AllowAnonymous]
    public async Task<IActionResult> GoogleRedirect(
        [FromServices] PractiMed.Api.Services.GoogleIdTokenVerifier verifier,
        CancellationToken ct)
    {
        // Google posts a form here. Read it directly: the field name is Google's, not ours.
        var credential = Request.HasFormContentType
            ? (Request.Form["credential"].ToString() is { Length: > 0 } posted ? posted : Request.Form["idToken"].ToString())
            : string.Empty;

        var outcome = await GoogleSignIn(new GoogleSignInRequest { IdToken = credential }, verifier, ct);
        if (outcome.Value is not null)
        {
            return LocalRedirect("/provider");
        }

        // A verified email that belongs to another account type is not a failure: send the person to
        // the right sign-in form instead of a generic error.
        var accountType = await AccountTypeOfAsync(credential, verifier, ct);
        if (accountType is not null)
        {
            return LocalRedirect($"/provider/login?google=account&as={accountType}");
        }

        var reason = credential.Length == 0
            ? (Request.HasFormContentType ? "no-field" : "no-form")
            : $"s{(outcome.Result as ObjectResult)?.StatusCode ?? 0}-{verifier.LastFailure}";
        return LocalRedirect($"/provider/login?google=failed&why={reason}");
    }

    /// <summary>Which account type owns a verified Google email, or null when it cannot be read.</summary>
    private async Task<string?> AccountTypeOfAsync(string credential, PractiMed.Api.Services.GoogleIdTokenVerifier verifier, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(credential))
        {
            return null;
        }

        var identity = await verifier.VerifyAsync(credential, ct);
        if (identity is null)
        {
            return null;
        }

        var role = await _db.Users.AsNoTracking()
            .Where(u => u.Email == identity.Email)
            .Select(u => u.Role.Name)
            .FirstOrDefaultAsync(ct);

        return role switch
        {
            "Student" => "student",
            "Admin" or "SuperAdmin" => "admin",
            "Provider" => "provider",
            _ => null
        };
    }

    /// <summary>Marks a conflict so the page can send the person to the right sign-in form.</summary>
    private static Dictionary<string, string[]> AccountTypeErrors(string accountType) =>
        new() { ["accountType"] = new[] { accountType } };

    [HttpPost("logout")]
    [EnableRateLimiting("public-api")]
    [Authorize(Policy = "ProviderOnly")]
    [RequireAntiforgery]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return NoContent();
    }

    [HttpGet("me")]
    [EnableRateLimiting("public-api")]
    [Authorize(Policy = "ProviderOnly")]
    public async Task<ActionResult<ProviderMeDto>> Me(CancellationToken ct)
    {
        var id = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var me = await BuildMeAsync(id, ct);
        return me is null ? Unauthorized() : Ok(me);
    }

    /// <summary>Changes the signed-in account's password, then re-issues the session cookie.</summary>
    [HttpPost("change-password")]
    [EnableRateLimiting("provider-auth")]
    [Authorize]
    [RequireAntiforgery]
    public async Task<ActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken ct)
    {
        var id = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var user = await _db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user?.Role is null)
        {
            return Unauthorized();
        }

        if (user.PasswordHash is null ||
            _hasher.VerifyHashedPassword(user, user.PasswordHash, request.CurrentPassword) == PasswordVerificationResult.Failed)
        {
            return BadRequest(new ApiErrorResponse(
                StatusCodes.Status400BadRequest,
                "Bad Request",
                "كلمة المرور الحالية غير صحيحة."));
        }

        user.PasswordHash = _hasher.HashPassword(user, request.NewPassword);
        user.SecurityStamp = Guid.NewGuid().ToString("N");
        await _db.SaveChangesAsync(ct);

        // The rotated stamp invalidates the old cookie, so this browser gets a fresh one.
        await SignInAsync(user, user.Role.Name);
        return NoContent();
    }

    /// <summary>
    /// Every role this account holds: the one on its row plus any active grant. A student who adds a
    /// facility signs in once and reaches both areas; no second account, no second cookie.
    /// </summary>
    /// <summary>
    /// Closes the facility owner's own account, from inside the site, with no admin involved. The
    /// current password and the typed word حذف both have to be right.
    ///
    /// What goes with him: the facility and everything that belongs to it, meaning its contact row,
    /// specialties, images, equipment with their images, training opportunities with their images,
    /// articles, plan history and daily metrics; his comments and ratings; and the comments and
    /// ratings other people left on that facility, because they describe a profile that will not
    /// exist. His payment requests and their receipt images go too. The platform's admin audit log
    /// stays, because it records what staff did, not who he is. His email is free to register again
    /// the moment the row is gone.
    /// </summary>
    [HttpPost("delete-account")]
    [EnableRateLimiting("provider-auth")]
    [Authorize]
    [RequireAntiforgery]
    public async Task<ActionResult> DeleteAccount(DeleteAccountRequest request, CancellationToken ct)
    {
        var id = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var user = await _db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user?.Role is null)
        {
            return Unauthorized();
        }

        // The typed phrase is the first lock. The second is how this account signs in: a password
        // account gives its current password back, a Google account proves the mailbox with a code.
        if (!DeleteConfirmation.Matches(request.ConfirmText))
        {
            return BadRequest(new ApiErrorResponse(
                StatusCodes.Status400BadRequest,
                "Bad Request",
                "اكتب كلمة «حذف» في خانة التأكيد (أو DELETE بالإنكليزية) لتأكيد الحذف."));
        }

        var signsInWithPassword = await AccountCodes.HasPasswordAsync(_db, user.Id, ct);
        if (signsInWithPassword)
        {
            if (string.IsNullOrEmpty(request.CurrentPassword) ||
                user.PasswordHash is null ||
                _hasher.VerifyHashedPassword(user, user.PasswordHash, request.CurrentPassword) == PasswordVerificationResult.Failed)
            {
                return BadRequest(new ApiErrorResponse(
                    StatusCodes.Status400BadRequest,
                    "Bad Request",
                    "كلمة المرور الحالية غير صحيحة. اكتبها لتأكيد حذف الحساب.",
                    new Dictionary<string, string[]> { ["currentPassword"] = new[] { "كلمة المرور الحالية غير صحيحة." } }));
            }
        }
        else
        {
            if (string.IsNullOrWhiteSpace(request.Code))
            {
                return BadRequest(new ApiErrorResponse(
                    StatusCodes.Status400BadRequest,
                    "Bad Request",
                    "أرسل كوداً إلى بريدك واكتبه هنا لتأكيد حذف الحساب.",
                    new Dictionary<string, string[]> { ["code"] = new[] { "الكود مطلوب." } }));
            }

            var codeProblem = await AccountCodes.VerifyAsync(_db, user.Id, EmailCodeRequest.AccountDelete, request.Code, ct);
            if (codeProblem is not null)
            {
                return BadRequest(new ApiErrorResponse(
                    StatusCodes.Status400BadRequest, "Bad Request", codeProblem,
                    new Dictionary<string, string[]> { ["code"] = new[] { codeProblem } }));
            }
        }

        await using var transaction = _db.Database.IsRelational()
            ? await _db.Database.BeginTransactionAsync(ct)
            : null;

        // Comments he wrote point at other people's profiles, and the author link is restrictive,
        // so they go first. So does anything written about him while he was a student.
        await _db.Reviews.Where(r => r.AuthorUserId == id).ExecuteDeleteAsync(ct);
        await _db.Reviews
            .Where(r => r.TargetType == Review.TargetStudent && r.StudentUserId == id)
            .ExecuteDeleteAsync(ct);

        var facilityIds = await _db.Facilities
            .Where(f => f.OwnerUserId == id)
            .Select(f => f.Id)
            .ToListAsync(ct);

        // A payment still under review is money in flight. Deleting the account out from under it
        // would strand the transfer with nobody able to answer for it, so the account waits.
        var openRequests = await _db.PaymentRequests
            .CountAsync(
                p => p.FacilityId != null && facilityIds.Contains(p.FacilityId.Value)
                     && p.Status == PaymentStatus.Pending,
                ct);
        if (openRequests > 0)
        {
            return Conflict(new ApiErrorResponse(
                StatusCodes.Status409Conflict,
                "Conflict",
                "لا يمكن حذف الحساب الآن: لديك طلب دفع قيد المراجعة. بعد أن يُحسم الطلب يمكنك حذف الحساب."));
        }

        foreach (var facilityId in facilityIds)
        {
            // Money records outlive the account: a refund or a dispute a year later needs the
            // amount, the date and the receipt. They stay, with the facility link and the person
            // cut out of them, so the admin payment list still shows the money and nothing about him.
            await _db.PaymentRequests
                .Where(p => p.FacilityId == facilityId)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(p => p.FacilityId, (int?)null)
                        .SetProperty(p => p.SubmittedByUserId, (int?)null),
                    ct);

            await _db.FacilityMetricTotals.Where(m => m.FacilityId == facilityId).ExecuteDeleteAsync(ct);

            // The rest of the facility's own rows cascade in the database: contact, specialties,
            // images, equipment, training, articles, plan history, metrics and its reviews.
            await _db.Facilities.Where(f => f.Id == facilityId).ExecuteDeleteAsync(ct);
        }

        await _db.StudentProfiles.Where(p => p.UserId == id).ExecuteDeleteAsync(ct);
        // The account's own records: the sign-up confirmation, the codes it was sent, and its
        // wrong-password counter. The confirmation's foreign key is restrictive, so it goes first.
        await _db.EmailCodeRequests.Where(c => c.UserId == id).ExecuteDeleteAsync(ct);
        await _db.LoginThrottles.Where(t => t.UserId == id).ExecuteDeleteAsync(ct);
        await _db.AccountConfirmations.Where(c => c.UserId == id).ExecuteDeleteAsync(ct);
        await _db.Users.Where(u => u.Id == id).ExecuteDeleteAsync(ct);

        if (transaction is not null)
        {
            await transaction.CommitAsync(ct);
        }

        _log.LogInformation(
            "Provider account {UserId} deleted itself, with {FacilityCount} facility row(s).",
            id,
            facilityIds.Count);

        await HttpContext.SignOutAsync(
            Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme);
        return NoContent();
    }

    private async Task<List<string>> RolesForAsync(User user, string baseRole)
    {
        var roles = new List<string> { baseRole };
        var granted = await _db.UserRoleGrants
            .AsNoTracking()
            .Where(g => g.UserId == user.Id && g.RevokedAt == null)
            .Select(g => g.Role.Name)
            .ToListAsync();
        foreach (var role in granted)
        {
            if (!roles.Contains(role))
            {
                roles.Add(role);
            }
        }
        return roles;
    }

    private async Task SignInAsync(User user, string roleName)
    {
        var roles = await RolesForAsync(user, roleName);
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email),
            new("sstamp", user.SecurityStamp ?? string.Empty)
        };
        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var identity = new ClaimsIdentity(claims, Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));
    }

    private async Task<ProviderMeDto?> BuildMeAsync(int userId, CancellationToken ct)
    {
        var user = await _db.Users.AsNoTracking().Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null)
        {
            return null;
        }

        var facility = await _db.Facilities
            .AsNoTracking()
            .Where(f => f.OwnerUserId == userId)
            .OrderBy(f => f.Id)
            .Select(f => new ProviderFacilityDto(
                f.Id,
                f.NameAr,
                f.FacilityType.NameAr,
                f.Governorate.NameAr,
                f.CityArea,
                f.Address,
                f.ApprovalStatus,
                f.IsActive,
                f.Equipment.Count,
                f.TrainingOpportunities.Count,
                f.IsDemoData))
            .FirstOrDefaultAsync(ct);

        var hasPassword = await AccountCodes.HasPasswordAsync(_db, user.Id, ct);
        return new ProviderMeDto(user.Id, user.FullName, user.Email, user.Role.Name, facility, hasPassword);
    }
}
