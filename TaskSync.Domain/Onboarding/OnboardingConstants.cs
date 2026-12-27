namespace TaskSync.Domain.Onboarding;

public static class OnboardingConstants
{
    public const string ResultCodeUserAlreadyExists = "USER_ALREADY_EXISTS";
    public const string ResultCodeTooManyCodesRequested = "TOO_MANY_CODES_REQUESTED";
    public const string ResultCodeTooManyFailedCodeVerifications = "TOO_MANY_FAILED_CODE_VERIFICATIONS";
    public const string ResultCodeInvalidCode = "EMAIL_VERIFICATION_CODE_INVALID";
    public const string ResultCodeEmailVerificationCodeAlreadyVerified = "EMAIL_VERIFICATION_CODE_ALREADY_VERIFIED";
    public const string ResultCodeNoCodesFound = "NO_CODES_FOUND";
    public const string ResultCodeEmailVerificationCodeAlreadyExpired = "EMAIL_VERIFICATION_CODE_ALREADY_EXPIRED";
}