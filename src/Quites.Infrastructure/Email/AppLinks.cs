using Microsoft.Extensions.Options;
using Quites.Application.Abstractions.Email;

namespace Quites.Infrastructure.Email;

/// <summary>"App" settings: where the web app is published, for links in e-mails.</summary>
public sealed class AppOptions
{
    public const string SectionName = "App";

    public string WebUrl { get; set; } = "http://localhost:4200";
}

public sealed class AppLinks(IOptions<AppOptions> options) : IAppLinks
{
    public string SignUp(string email) =>
        $"{options.Value.WebUrl.TrimEnd('/')}/register?email={Uri.EscapeDataString(email)}";
}
