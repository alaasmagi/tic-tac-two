using Base.Application;
using Base.Contracts.DataAccess;
using Base.Contracts.DTO;
using Base.DTO;
using Contracts.Application;
using Contracts.DataAccess;
using Domain;

namespace Application;

public class ConfigurationService(
    IBaseUow serviceUow,
    IConfigurationRepository serviceRepository,
    IMapper<Configuration, Configuration> serviceMapper)
    : BaseService<Configuration, Configuration, IConfigurationRepository>(serviceUow, serviceRepository, serviceMapper),
        IConfigurationService
{
    public Task<IMethodResponse<IEnumerable<Configuration>>> GetAllVisibleAsync(Guid userId) =>
        ServiceRepository.GetAllVisibleAsync(userId);

    // Someone else's configuration is reported as missing, so its existence is not revealed.
    public async Task<IMethodResponse<Configuration>> GetVisibleAsync(Guid id, Guid userId)
    {
        var configuration = await ServiceRepository.GetByIdAsync(id);
        if (configuration.Successful && !configuration.Value!.IsVisibleTo(userId))
        {
            return MethodResponse<Configuration>.Failure(CreateError(NotFoundErrorCode, NotFoundErrorMessage));
        }

        return configuration;
    }

    public async Task<IMethodResponse<Configuration>> CreateOwnedAsync(Configuration configuration, Guid userId)
    {
        configuration.Id = Guid.NewGuid();
        configuration.OwnerUserId = userId;
        var invalid = await ValidateAsync(configuration, userId);
        return invalid ?? await CreateAsync(configuration, userId);
    }

    public async Task<IMethodResponse<Configuration>> UpdateOwnedAsync(Guid id, Configuration configuration, Guid userId,
        string? expectedVersion)
    {
        var existing = await GetVisibleAsync(id, userId);
        if (!existing.Successful)
        {
            return existing;
        }

        if (existing.Value!.OwnerUserId != userId)
        {
            return MethodResponse<Configuration>.Failure(CreateError(ErrorDefaults.Codes.Forbidden,
                ErrorDefaults.Messages.Forbidden));
        }

        configuration.Id = id;
        configuration.OwnerUserId = userId;
        // Only the caller's expected version may pass the concurrency check, never a token carried in the body.
        configuration.ConcurrencyToken = string.Empty;
        var invalid = await ValidateAsync(configuration, userId);
        return invalid ?? await UpdateAsync(id, configuration, expectedVersion, userId);
    }

    public async Task<IMethodResponse<bool>> RemoveOwnedAsync(Guid id, Guid userId, string? expectedVersion)
    {
        var configuration = await GetVisibleAsync(id, userId);
        if (!configuration.Successful)
        {
            return MethodResponse<bool>.Failure(configuration.Error!);
        }

        if (configuration.Value!.OwnerUserId != userId)
        {
            return MethodResponse<bool>.Failure(CreateError(ErrorDefaults.Codes.Forbidden, ErrorDefaults.Messages.Forbidden));
        }

        var removed = await ServiceRepository.RemoveAsync(id, expectedVersion);
        if (!removed.Successful)
        {
            return removed;
        }

        // A configuration that games still use cannot be deleted (foreign key); report it instead of throwing.
        var saved = await ServiceUow.TrySaveChangesAsync();
        return saved.Successful ? removed : MethodResponse<bool>.Failure(saved.Error!);
    }

    private async Task<IMethodResponse<Configuration>?> ValidateAsync(Configuration configuration, Guid userId)
    {
        var rule = configuration.Validate();
        if (rule == null)
        {
            var visible = await ServiceRepository.GetAllVisibleAsync(userId);
            if (visible.Value!.Any(c => c.Id != configuration.Id && c.Name == configuration.Name))
            {
                rule = "A configuration with this name already exists";
            }
        }

        return rule == null
            ? null
            : MethodResponse<Configuration>.Failure(CreateError(GameErrorCodes.ValidationFailed, rule));
    }
}
