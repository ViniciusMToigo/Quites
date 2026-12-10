namespace Quites.Application.Common.Exceptions;

/// <summary>
/// A wrong, expired or used-up code. Same message in every case, and for an unknown e-mail too, so the
/// response says nothing about which accounts exist.
/// </summary>
public sealed class InvalidCodeException() : Exception("The code is wrong or has expired.");
