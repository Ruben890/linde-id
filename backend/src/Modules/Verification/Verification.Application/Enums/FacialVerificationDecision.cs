namespace Verification.Application.Enums;

public enum FacialVerificationDecision
{
    Ineligible,
    Pending,
    RetryLiveness,
    FaceMismatch,
    Passed
}
