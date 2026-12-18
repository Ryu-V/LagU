using LagU.Infrastructure;
using LagU.Models;
using LagU.Services.Abstractions;
using LagU.Services.Search;
using Microsoft.AspNetCore.Identity;

namespace LagU.Services;

public static class ServiceCollectionExtensions
{
    // In Program.cs:  builder.Services.AddLagUServices();
    public static IServiceCollection AddLagUServices(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();

        // infrastructure
        services.AddScoped<ICurrentUser, CurrentUser>();
        services.AddScoped<IAuthSession, CookieAuthSession>();
        services.AddScoped<ICoverImageStorage, LocalCoverImageStorage>();
        services.AddScoped<IPasswordHasher<AppUser>, PasswordHasher<AppUser>>();

        // account
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<ISellerOnboardingService, SellerOnboardingService>();
        services.AddScoped<IPasswordResetService, PasswordResetService>();
        services.AddScoped<IEmailSender, SmtpEmailSender>();

        // buyer
        services.AddScoped<IStallBrowsingService, StallBrowsingService>();
        services.AddScoped<IStallLikeService, StallLikeService>();
        services.AddScoped<IStallCommentService, StallCommentService>();
        services.AddScoped<IBuyerMessagingService, BuyerMessagingService>();
        services.AddScoped<IUnreadMessageCounter, UnreadMessageCounter>();

        // search: to add a searchable field, write a criterion and register it here (no other file changes)
        services.AddScoped<IStallSearchFilter, StallSearchFilter>();
        services.AddScoped<IStallSearchCriterion, StallNameCriterion>();
        services.AddScoped<IStallSearchCriterion, SellerNameCriterion>();
        services.AddScoped<IStallSearchCriterion, CategoryCriterion>();
        services.AddScoped<IStallSearchCriterion, SpotNameCriterion>();
        services.AddScoped<IStallSearchCriterion, LocationNoteCriterion>();
        services.AddScoped<IStallSearchCriterion, MenuItemCriterion>();

        // seller
        services.AddScoped<IStallLookup, StallLookup>();
        services.AddScoped<IStallProfileService, StallProfileService>();
        services.AddScoped<IStallStatusService, StallStatusService>();
        services.AddScoped<IMenuService, MenuService>();
        services.AddScoped<ISellerDashboardService, SellerDashboardService>();
        services.AddScoped<ISellerCommentService, SellerCommentService>();
        services.AddScoped<ISellerMessagingService, SellerMessagingService>();

        return services;
    }
}
