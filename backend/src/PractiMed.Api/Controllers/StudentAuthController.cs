using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using PractiMed.Api.Data;
using PractiMed.Api.DTOs;
using PractiMed.Api.Entities;
using PractiMed.Api.Filters;
using PractiMed.Api.Services;

namespace PractiMed.Api.Controllers;

/// <summary>
/// Student registration, sign-in and the student's own page. Email and password, then a code sent to
/// that email: the account does not open until the address is proved. The role is decided by the
/// server, never by the request.
/// </summary>
[ApiController]
[Route("api/student/auth")]
public class StudentAuthController : ControllerBase
{
    private readonly PractiMedDbContext _db;
    private readonly IPasswordHasher<User> _hasher;
    private readonly IEmailSender _mail;
    private readonly ILogger<StudentAuthController> _log;

    public StudentAuthController(
        PractiMedDbContext db,
        IPasswordHasher<User> hasher,
        IEmailSender mail,
        ILogger<StudentAuthController> log)
    {
        _db = db;
        _hasher = hasher;
        _mail = mail;
        _log = log;
    }

    /// <summary>Issues the antiforgery token the student pages send back as a header on every write.</summary>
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
    public async Task<ActionResult<PendingAccountDto>> Register(RegisterStudentRequest request, CancellationToken ct)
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

        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var studentRole = await _db.Roles.FirstOrDefaultAsync(r => r.Name == "Student", ct);
        if (studentRole is null)
        {
            _log.LogError("The Student role is missing from the Roles table; registration cannot continue.");
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new ApiErrorResponse(500, "Server Error", "تعذر إنشاء الحساب الآن. أعد المحاولة بعد قليل."));
        }

        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = email,
            PhoneNumber = request.PhoneNumber.Trim(),
            RoleId = studentRole.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            SecurityStamp = Guid.NewGuid().ToString("N")
        };
        user.PasswordHash = _hasher.HashPassword(user, request.Password);

        var profile = new StudentProfile
        {
            University = request.University.Trim(),
            AcademicYear = request.AcademicYear,
            CreatedAt = DateTime.UtcNow,
            User = user
        };

        // One unit of work: an account without its student profile would be a broken page.
        // The in-memory provider used by the tests has no transactions, so it runs without one.
        var transaction = _db.Database.IsRelational() ? await _db.Database.BeginTransactionAsync(ct) : null;
        try
        {
            _db.Users.Add(user);
            _db.StudentProfiles.Add(profile);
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

            _log.LogError(ex, "Student registration failed while saving the account.");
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

        // A new account is not usable until its address is proved: no session is issued here, and
        // login refuses it until the code sent to that address is entered.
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
    /// The code from the email opens the account. It is checked against the stored hash, it expires,
    /// and a wrong code is counted so guessing stops.
    /// </summary>
    [HttpPost("verify-code")]
    [EnableRateLimiting("provider-auth")]
    [AllowAnonymous]
    [RequireAntiforgery]
    public async Task<ActionResult<StudentMeDto>> VerifyCode(VerifyEmailCodeRequest request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Email == email, ct);
        if (user?.Role is null || user.Role.Name != "Student" || !user.IsActive)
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
        await _db.SaveChangesAsync(ct);

        _log.LogInformation("Student account {UserId} confirmed by its email code.", user.Id);
        await SignInAsync(user, user.Role.Name);

        var me = await BuildMeAsync(user.Id, ct);
        return me is null ? Unauthorized() : Ok(me);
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

    [HttpPost("login")]
    [EnableRateLimiting("provider-auth")]
    [AllowAnonymous]
    [RequireAntiforgery]
    public async Task<ActionResult<StudentMeDto>> Login(LoginRequest request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _db.Users
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Email == email, ct);

        // The same answer for an unknown email, a wrong password, a provider account and a
        // deactivated account: a student sign-in never reveals which accounts exist.
        var failure = Unauthorized(new ApiErrorResponse(
            StatusCodes.Status401Unauthorized,
            "Unauthorized",
            "البريد الإلكتروني أو كلمة المرور غير صحيحة."));

        if (user?.PasswordHash is null || user.Role is null || user.Role.Name != "Student" || !user.IsActive)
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

        var me = await BuildMeAsync(user.Id, ct);
        return me is null ? failure : Ok(me);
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

        if (user?.Role is null || user.Role.Name != "Student" || !user.IsActive)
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
    public async Task<ActionResult<StudentMeDto>> ResetPassword(ResetPasswordRequest request, CancellationToken ct)
    {
        if (!string.Equals(request.NewPassword, request.ConfirmPassword, StringComparison.Ordinal))
        {
            ModelState.AddModelError(nameof(request.ConfirmPassword), "كلمتا المرور غير متطابقتين.");
            return ValidationProblem(ModelState);
        }

        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Email == email, ct);
        const string generic = "الكود غير صحيح أو انتهت صلاحيته. اطلب كوداً جديداً.";
        if (user?.Role is null || user.Role.Name != "Student" || !user.IsActive)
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

        _log.LogInformation("Student account {UserId} set a new password with an emailed code.", user.Id);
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

        await _db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Signs a student in with a Google ID token. An existing student account with that verified
    /// email is signed in; a new email gets a student account created on the spot. The token is
    /// verified by Google on the server, so a forged request cannot create an identity.
    /// </summary>
    [HttpPost("google")]
    [EnableRateLimiting("provider-auth")]
    [AllowAnonymous]
    [RequireAntiforgery]
    public async Task<ActionResult<StudentMeDto>> GoogleSignIn(
        GoogleSignInRequest request,
        [FromServices] GoogleIdTokenVerifier verifier,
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
        if (user is not null)
        {
            if (user.Role?.Name != "Student")
            {
                var isProvider = user.Role?.Name == "Provider";
                var message = isProvider
                    ? "هذا البريد مسجل كحساب منشأة. استخدم صفحة دخول مقدمي الخدمة."
                    : "هذا البريد مسجل كحساب إدارة، ولا يدخل صفحات الطلاب.";
                return Conflict(new ApiErrorResponse(
                    StatusCodes.Status409Conflict,
                    "Conflict",
                    message,
                    AccountTypeErrors(isProvider ? "provider" : "admin")));
            }

            if (!user.IsActive)
            {
                return Unauthorized(new ApiErrorResponse(
                    StatusCodes.Status401Unauthorized,
                    "Unauthorized",
                    "هذا الحساب غير مُفعّل."));
            }

            await MarkGoogleVerifiedAsync(user.Id, ct);
            await SignInAsync(user, "Student");
            var existing = await BuildMeAsync(user.Id, ct);
            return existing is null ? Unauthorized() : Ok(existing);
        }

        var studentRole = await _db.Roles.FirstOrDefaultAsync(r => r.Name == "Student", ct);
        if (studentRole is null)
        {
            _log.LogError("The Student role is missing from the Roles table; Google sign-in cannot create the account.");
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new ApiErrorResponse(500, "Server Error", "تعذر إنشاء الحساب الآن. أعد المحاولة بعد قليل."));
        }

        var created = new User
        {
            FullName = identity.FullName,
            Email = identity.Email,
            PhoneNumber = string.Empty,
            RoleId = studentRole.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            SecurityStamp = Guid.NewGuid().ToString("N")
        };

        // The account has no password to guess: Google is the only way in until they set one.
        created.PasswordHash = _hasher.HashPassword(created, Guid.NewGuid().ToString("N") + "!Aa1");

        var studentProfile = new StudentProfile
        {
            University = string.Empty,
            AcademicYear = 0,
            CreatedAt = DateTime.UtcNow,
            User = created
        };

        var transaction = _db.Database.IsRelational() ? await _db.Database.BeginTransactionAsync(ct) : null;
        try
        {
            _db.Users.Add(created);
            _db.StudentProfiles.Add(studentProfile);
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

            _log.LogError(ex, "Creating a student account from Google sign-in failed.");
            return Conflict(new ApiErrorResponse(
                StatusCodes.Status409Conflict,
                "Conflict",
                "تعذر إنشاء الحساب. حاول مرة أخرى."));
        }
        finally
        {
            if (transaction is not null)
            {
                await transaction.DisposeAsync();
            }
        }

        await MarkGoogleVerifiedAsync(created.Id, ct);
        await SignInAsync(created, "Student");
        var me = await BuildMeAsync(created.Id, ct);
        return me is null ? Unauthorized() : Ok(me);
    }

    /// <summary>
    /// The same Google sign-in, reached by Google's redirect instead of a popup: Google posts the
    /// credential here, the account is signed in, and the browser lands on the student page. Used
    /// because a popup is blocked or lost in some browsers and in-app webviews.
    /// </summary>
    [HttpPost("google/redirect")]
    [EnableRateLimiting("provider-auth")]
    [AllowAnonymous]
    public async Task<IActionResult> GoogleRedirect(
        [FromServices] GoogleIdTokenVerifier verifier,
        CancellationToken ct)
    {
        // Google posts a form here. Read it directly: the field name is Google's, not ours.
        var credential = Request.HasFormContentType
            ? (Request.Form["credential"].ToString() is { Length: > 0 } posted ? posted : Request.Form["idToken"].ToString())
            : string.Empty;

        var outcome = await GoogleSignIn(new GoogleSignInRequest { IdToken = credential }, verifier, ct);
        if (outcome.Value is not null)
        {
            return LocalRedirect("/student");
        }

        // Say which door this email belongs to instead of a generic failure: the person is not broken,
        // they are on the wrong tab.
        var accountType = await AccountTypeOfAsync(credential, verifier, ct);
        return accountType is null
            ? LocalRedirect("/student/login?google=failed")
            : LocalRedirect($"/student/login?google=account&as={accountType}");
    }

    /// <summary>Which account type owns a verified Google email, or null when it cannot be read.</summary>
    private async Task<string?> AccountTypeOfAsync(string credential, GoogleIdTokenVerifier verifier, CancellationToken ct)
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
            "Provider" => "provider",
            "Admin" or "SuperAdmin" => "admin",
            "Student" => "student",
            _ => null
        };
    }

    /// <summary>Marks a conflict so the page can send the person to the right sign-in form.</summary>
    private static Dictionary<string, string[]> AccountTypeErrors(string accountType) =>
        new() { ["accountType"] = new[] { accountType } };

    [HttpPost("logout")]
    [EnableRateLimiting("public-api")]
    [Authorize(Policy = "StudentOnly")]
    [RequireAntiforgery]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return NoContent();
    }

    /// <summary>The student's own page: details, the comments received, and the average score.</summary>
    [HttpGet("me")]
    [EnableRateLimiting("public-api")]
    [Authorize(Policy = "StudentOnly")]
    public async Task<ActionResult<StudentMeDto>> Me(CancellationToken ct)
    {
        var id = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var me = await BuildMeAsync(id, ct);
        return me is null ? Unauthorized() : Ok(me);
    }

    /// <summary>
    /// Saves the fields a student owns: name, mobile, university and year of study. The email is the
    /// sign-in identity and is never written here. The profile row is created on the first save, which
    /// is what a Google sign-up needs, since it has no profile row until the student fills one in.
    /// </summary>
    [HttpPut("profile")]
    [EnableRateLimiting("provider-auth")]
    [Authorize(Policy = "StudentOnly")]
    [RequireAntiforgery]
    public async Task<ActionResult<StudentMeDto>> UpdateProfile(UpdateStudentProfileRequest request, CancellationToken ct)
    {
        var id = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var user = await _db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user?.Role is null || user.Role.Name != "Student")
        {
            return Unauthorized();
        }

        var profile = await _db.StudentProfiles.FirstOrDefaultAsync(p => p.UserId == id, ct);
        if (profile is null)
        {
            profile = new StudentProfile { UserId = id, CreatedAt = DateTime.UtcNow };
            _db.StudentProfiles.Add(profile);
        }

        user.FullName = request.FullName.Trim();
        user.PhoneNumber = request.PhoneNumber.Trim();
        profile.University = request.University.Trim();
        profile.AcademicYear = request.AcademicYear;

        await _db.SaveChangesAsync(ct);

        // The name is part of the cookie's claims, so the session is re-issued with the new one.
        await SignInAsync(user, user.Role.Name);

        var me = await BuildMeAsync(user.Id, ct);
        return me is null ? Unauthorized() : Ok(me);
    }

    /// <summary>Changes the signed-in account's password, then re-issues the session cookie.</summary>
    /// <summary>
    /// Closes the student's own account, from inside the site, with no admin involved. Deliberate by
    /// design: the current password and the typed word حذف both have to be right. His comments and
    /// ratings go with him because they are his words, and the comments other people left on his
    /// profile go too because the profile they describe will not exist. The email is free to
    /// register again the moment the row is gone.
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

        // His own words first, then the profile others commented on, then the account itself.
        await _db.Reviews.Where(r => r.AuthorUserId == id).ExecuteDeleteAsync(ct);
        await _db.Reviews
            .Where(r => r.TargetType == Review.TargetStudent && r.StudentUserId == id)
            .ExecuteDeleteAsync(ct);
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

        _log.LogInformation("Student account {UserId} deleted itself.", id);
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return NoContent();
    }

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

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
    }

    private async Task<StudentMeDto?> BuildMeAsync(int userId, CancellationToken ct)
    {
        var user = await _db.Users.AsNoTracking().Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null || user.Role.Name != "Student")
        {
            return null;
        }

        var profile = await _db.StudentProfiles.AsNoTracking()
            .FirstOrDefaultAsync(p => p.UserId == userId, ct);

        var reviews = await _db.Reviews.AsNoTracking()
            .WithDisplayData()
            .Where(r => r.TargetType == Review.TargetStudent && r.StudentUserId == userId)
            .OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id)
            .ToListAsync(ct);

        return new StudentMeDto(
            user.Id,
            user.FullName,
            user.Email,
            user.PhoneNumber,
            profile?.University ?? string.Empty,
            profile?.AcademicYear ?? 0,
            ReviewMapping.AverageRating(reviews),
            reviews.Count,
            reviews.Select(r => r.ToDto(userId)).ToList(),
            await AccountCodes.HasPasswordAsync(_db, userId, ct));
    }
}
