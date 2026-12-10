using System.Net;
using Quites.Application.Abstractions.Email;
using Quites.Domain.Users;

namespace Quites.Application.Auth;

/// <summary>
/// The texts of the e-mails with a code, in the app's three languages. The language comes from the
/// request (the app sends its current one in Accept-Language); anything else gets English.
/// </summary>
public static class AccountEmails
{
    private sealed record Texts(
        string VerifySubject, string VerifyIntro, string ResetSubject, string ResetIntro, string Expires, string Ignore);

    private static readonly Texts English = new(
        "Your Quites code: {0}",
        "Hi {0}! Use this code to confirm your email:",
        "Reset your Quites password: {0}",
        "Hi {0}! Use this code to choose a new password:",
        "The code expires in {0} minutes.",
        "If it wasn't you, just ignore this email.");

    private static readonly Texts Portuguese = new(
        "Seu código do Quites: {0}",
        "Olá, {0}! Use este código para confirmar seu e-mail:",
        "Redefinir sua senha do Quites: {0}",
        "Olá, {0}! Use este código para escolher uma nova senha:",
        "O código vale por {0} minutos.",
        "Se não foi você, é só ignorar este e-mail.");

    private static readonly Texts Spanish = new(
        "Tu código de Quites: {0}",
        "¡Hola, {0}! Usa este código para confirmar tu correo:",
        "Restablece tu contraseña de Quites: {0}",
        "¡Hola, {0}! Usa este código para elegir una nueva contraseña:",
        "El código vence en {0} minutos.",
        "Si no fuiste tú, ignora este correo.");

    /// <summary>"pt-BR,pt;q=0.9" → Portuguese, "es" → Spanish, anything else → English.</summary>
    private static Texts For(string? language)
    {
        var tag = language?.Trim().ToLowerInvariant() ?? string.Empty;
        return tag.StartsWith("pt", StringComparison.Ordinal) ? Portuguese
            : tag.StartsWith("es", StringComparison.Ordinal) ? Spanish
            : English;
    }

    public static EmailMessage WithCode(User user, OneTimeCodePurpose purpose, string code, TimeSpan lifetime, string? language)
    {
        var texts = For(language);
        var verifying = purpose == OneTimeCodePurpose.EmailVerification;
        var subject = string.Format(verifying ? texts.VerifySubject : texts.ResetSubject, code);
        var intro = string.Format(verifying ? texts.VerifyIntro : texts.ResetIntro, user.Name);
        var expires = string.Format(texts.Expires, (int)lifetime.TotalMinutes);

        var text = $"{intro}\n\n{code}\n\n{expires}\n{texts.Ignore}\n";
        var html = $"""
            <div style="font-family:Arial,Helvetica,sans-serif;max-width:480px;margin:0 auto;padding:24px;color:#1b1c18">
              <div style="font-size:22px;font-weight:bold;color:#0f7a52;margin-bottom:16px">Quites</div>
              <p style="font-size:16px;margin:0 0 16px">{WebUtility.HtmlEncode(intro)}</p>
              <div style="font-size:32px;font-weight:bold;letter-spacing:8px;text-align:center;padding:16px;border-radius:12px;background:#e6f4ec;color:#0f7a52">{code}</div>
              <p style="font-size:14px;color:#55594f;margin:16px 0 4px">{WebUtility.HtmlEncode(expires)}</p>
              <p style="font-size:14px;color:#55594f;margin:0">{WebUtility.HtmlEncode(texts.Ignore)}</p>
            </div>
            """;

        return new EmailMessage(user.Email, user.Name, subject, html, text);
    }
}
