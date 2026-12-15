using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ParcelBox.Application.Interfaces.Policies;
using ParcelBox.Application.Interfaces.Services;
using ParcelBox.Application.Policies;
using ParcelBox.Application.Services;
using ParcelBox.Application.Services.CompartmentSelection;

namespace ParcelBox.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IParcelService, ParcelService>();
        services.AddScoped<IParcelStorageService, ParcelStorageService>();
        services.AddScoped<ICompartmentService, CompartmentService>();
        services.AddScoped<IRecoveryQueryService, RecoveryQueryService>();
        services.AddScoped<IRecoveryService, RecoveryService>();
        services.AddScoped<ILockerService, LockerService>();
        services.AddScoped<IPickupAccessService, PickupAccessService>();
        services.AddScoped<IPickupService, PickupService>();
        services.AddScoped<IPickupCodeReissueService, PickupCodeReissueService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IParcelReturnService, ParcelReturnService>();
        services.TryAddSingleton<IParcelReturnPolicy>(new ParcelReturnPolicy());
        services.AddSingleton(TimeProvider.System);

        services.AddSingleton<ICompartmentSelectionStrategy, CompactCompartmentSelectionStrategy>();
        services.AddSingleton<ICompartmentSelectionStrategy, PreserveLargeCompartmentSelectionStrategy>();
        services.AddSingleton<ICompartmentSelectionStrategy, BalancedCompartmentSelectionStrategy>();

        return services;
    }
}
