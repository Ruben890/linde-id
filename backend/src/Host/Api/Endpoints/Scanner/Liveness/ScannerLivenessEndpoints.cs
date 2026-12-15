using Commons.Application.DTOs.Results;
using System.Net;
using Verification.Application.DTOs.Liveness;
using Verification.Application.Enums;
using Verification.Application.Interfaces.Repositories;
using Verification.Application.Services.Liveness;
using Verification.Domain.ValueObjects;
using Verification.Infrastructure.Liveness.Rekognition;
using Verification.Presentation.Mapping.Requests;

namespace LindeId.Api.Endpoints.Scanner.Liveness;

internal static class ScannerLivenessEndpoints
{
    public static void MapScannerLiveness(this RouteGroupBuilder session)
    {
        session.MapPost("/liveness", Begin).RequireRateLimiting("scanner-liveness-start");
        session.MapPost("/liveness/result", Complete);
    }

    private static async Task<Result<object>> Begin(Guid verificationId, HttpContext context,
        IVerificationSessionRepository sessions, FaceLivenessChallengeService liveness, ScannerLivenessToken tokens,
        RekognitionStreamingGrantIssuer streaming, CancellationToken token)
    {
        var caller = SessionHttpRequestMapper.Caller(context);
        if (!Guid.TryParse(SessionHttpRequestMapper.Key(context), out var operation))
        {
            return Result<object>.Failure(HttpStatusCode.BadRequest, "LIVENESS_REQUEST_INVALID");
        }

        var verification = await sessions.FindAsync(new TenantId(caller.TenantId), new VerificationId(verificationId), token);
        var challenge = verification is null ? null : await liveness.CreateAsync(verification, operation, token);
        if (challenge is null)
        {
            return Result<object>.Failure(HttpStatusCode.Conflict, "LIVENESS_NOT_READY");
        }

        var grant = await streaming.IssueAsync(token);
        return Result<object>.Success(new
        {
            sessionId = challenge.ProviderSessionId,
            challenge = tokens.Issue(challenge),
            region = grant.Region,
            movementOnly = grant.MovementOnly,
            credentials = grant.Credentials
        });
    }

    private static async Task<Result<object>> Complete(Guid verificationId, ScannerLivenessResultRequest request,
        HttpContext context, IVerificationSessionRepository sessions, FacialVerificationEvaluator evaluator,
        ScannerLivenessToken tokens, IServiceScopeFactory scopeFactory, ILogger<ScannerLivenessToken> logger,
        CancellationToken token)
    {
        var caller = SessionHttpRequestMapper.Caller(context);
        var challenge = tokens.Read(request.Challenge);
        if (challenge is null || challenge.TenantId != caller.TenantId || challenge.VerificationId != verificationId)
        {
            return Result<object>.Failure(HttpStatusCode.Conflict, "LIVENESS_CHALLENGE_INVALID");
        }

        var verification = await sessions.FindAsync(new TenantId(caller.TenantId), new VerificationId(verificationId), token);
        if (verification is null)
        {
            return Result<object>.Failure(HttpStatusCode.NotFound, "SESSION_NOT_FOUND");
        }

        var decision = await evaluator.EvaluateAsync(verification, challenge, token);
        logger.LogInformation("face.liveness.evaluated {Decision} {VerificationId} {AttemptNumber}",
            decision, verificationId, challenge.AttemptNumber);
        if (decision is FacialVerificationDecision.Passed or FacialVerificationDecision.FaceMismatch)
        {
            await using var writeScope = scopeFactory.CreateAsyncScope();
            var results = writeScope.ServiceProvider.GetRequiredService<LivenessResultService>();
            var result = await results.ConfirmChallengeAsync(challenge, decision == FacialVerificationDecision.Passed,
                caller.CorrelationId, token);
            if (!result.IsSuccess)
            {
                return Result<object>.Failure(HttpStatusCode.Conflict, "LIVENESS_CHALLENGE_INVALID");
            }
        }

        return Result<object>.Success(new { decision = decision.ToString() });
    }
}
