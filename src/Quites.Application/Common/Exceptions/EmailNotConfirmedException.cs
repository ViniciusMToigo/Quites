namespace Quites.Application.Common.Exceptions;

/// <summary>
/// The password is right but the e-mail was never confirmed. A new code has been sent, so the app can
/// show the "type the code" screen.
/// </summary>
public sealed class EmailNotConfirmedException()
    : Exception("Confirm your email first. We sent a code to it.");
