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

    public async Task<IMethodResponse<bool>> RemoveOwnedAsync(Guid id, Guid userId)
    {
        var configuration = await ServiceRepository.GetByIdAsync(id);
        if (!configuration.Successful)
        {
            return MethodResponse<bool>.Failure(configuration.Error!);
        }

        if (configuration.Value!.OwnerUserId != userId)
        {
            return MethodResponse<bool>.Failure(CreateError(ErrorDefaults.Codes.Forbidden, ErrorDefaults.Messages.Forbidden));
        }

        var removed = await ServiceRepository.RemoveAsync(id);
        if (!removed.Successful)
        {
            return removed;
        }

        // A configuration that games still use cannot be deleted (foreign key); report it instead of throwing.
        var saved = await ServiceUow.TrySaveChangesAsync();
        return saved.Successful ? removed : MethodResponse<bool>.Failure(saved.Error!);
    }
}
