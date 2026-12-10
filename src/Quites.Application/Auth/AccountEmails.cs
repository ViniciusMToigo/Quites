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
        string VerifySubject, string VerifyIntro, string ResetSubject, string ResetIntro, string Expires, string Ignore,
        string InviteSubject, string InviteIntro, string InviteAction, string InviteButton);

    private static readonly Texts English = new(
        "Your Quites code: {0}",
        "Hi {0}! Use this code to confirm your email:",
        "Reset your Quites password: {0}",
        "Hi {0}! Use this code to choose a new password:",
        "The code expires in {0} minutes.",
        "If it wasn't you, just ignore this email.",
        "{0} added you to \"{1}\" on Quites",
        "{0} added you to the group \"{1}\" on Quites, an app to split bills with friends.",
        "Create your account with this email to see the expenses and who owes whom:",
        "Create my account");

    private static readonly Texts Portuguese = new(
        "Seu código do Quites: {0}",
        "Olá, {0}! Use este código para confirmar seu e-mail:",
        "Redefinir sua senha do Quites: {0}",
        "Olá, {0}! Use este código para escolher uma nova senha:",
        "O código vale por {0} minutos.",
        "Se não foi você, é só ignorar este e-mail.",
        "{0} adicionou você em \"{1}\" no Quites",
        "{0} adicionou você ao grupo \"{1}\" no Quites, um app para dividir contas com os amigos.",
        "Crie sua conta com este e-mail para ver as despesas e quem deve para quem:",
        "Criar minha conta");

    private static readonly Texts Spanish = new(
        "Tu código de Quites: {0}",
        "¡Hola, {0}! Usa este código para confirmar tu correo:",
        "Restablece tu contraseña de Quites: {0}",
        "¡Hola, {0}! Usa este código para elegir una nueva contraseña:",
        "El código vence en {0} minutos.",
        "Si no fuiste tú, ignora este correo.",
        "{0} te agregó a \"{1}\" en Quites",
        "{0} te agregó al grupo \"{1}\" en Quites, una app para dividir cuentas con amigos.",
        "Crea tu cuenta con este correo para ver los gastos y quién le debe a quién:",
        "Crear mi cuenta");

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

    public static EmailMessage Invitation(User invited, string inviterName, string groupName, string signUpUrl, string? language)
    {
        var texts = For(language);
        var subject = string.Format(texts.InviteSubject, inviterName, groupName);
        var intro = string.Format(texts.InviteIntro, inviterName, groupName);

        var text = $"{intro}\n\n{texts.InviteAction}\n{signUpUrl}\n";
        var url = WebUtility.HtmlEncode(signUpUrl);
        var html = $"""
            <div style="font-family:Arial,Helvetica,sans-serif;max-width:480px;margin:0 auto;padding:24px;color:#1b1c18">
              <div style="font-size:22px;font-weight:bold;color:#0f7a52;margin-bottom:16px">Quites</div>
              <p style="font-size:16px;margin:0 0 16px">{WebUtility.HtmlEncode(intro)}</p>
              <p style="font-size:16px;margin:0 0 24px">{WebUtility.HtmlEncode(texts.InviteAction)}</p>
              <p style="text-align:center;margin:0 0 24px"><a href="{url}" style="display:inline-block;padding:12px 24px;border-radius:24px;background:#0f7a52;color:#ffffff;font-weight:bold;text-decoration:none">{WebUtility.HtmlEncode(texts.InviteButton)}</a></p>
              <p style="font-size:12px;color:#55594f;margin:0;word-break:break-all">{url}</p>
            </div>
            """;

        return new EmailMessage(invited.Email, invited.Name, subject, html, text);
    }
}
