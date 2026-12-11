using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Quites.Application.Auth;
using Quites.Application.Balances;
using Quites.Application.Expenses;
using Quites.Application.Groups;
using Quites.Application.Settlements;

namespace Quites.Application;

public static class DependencyInjection
{
    /// <summary>Registers use-case services and every validator in this assembly.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        services.AddScoped<EmailCodes>();
        services.AddScoped<RefreshTokens>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IAccountDeletionService, AccountDeletionService>();
        services.AddScoped<IGroupService, GroupService>();
        services.AddScoped<IExpenseService, ExpenseService>();
        services.AddScoped<IReceiptService, ReceiptService>();
        services.AddScoped<Photos.IPhotoService, Photos.PhotoService>();
        services.AddScoped<IBalanceService, BalanceService>();
        services.AddScoped<ISettlementService, SettlementService>();

        return services;
    }
}
