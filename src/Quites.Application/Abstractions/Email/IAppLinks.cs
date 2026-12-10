namespace Quites.Application.Abstractions.Email;

/// <summary>Links to the web app, for e-mails.</summary>
public interface IAppLinks
{
    /// <summary>The sign-up page with the e-mail already filled in.</summary>
    string SignUp(string email);
}
