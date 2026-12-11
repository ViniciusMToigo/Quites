namespace Quites.Application.Common.Exceptions;

/// <summary>The refresh token is unknown, expired or no longer valid: the app must log in again.</summary>
public sealed class InvalidRefreshTokenException() : Exception("The session has ended. Log in again.");
