using System.Collections.Generic;

namespace Application.Services.contract.JwtService;

/// <summary>What an access token carries (D3): the user and their security stamp, nothing else.</summary>
public sealed record TokenGenerationRequest(string UserId, string SecurityStamp);

public sealed record AccessTokenResult(string Token, DateTime ExpiresAtUtc);

public interface IJwtService
{
    AccessTokenResult GenerateToken(TokenGenerationRequest request);
}