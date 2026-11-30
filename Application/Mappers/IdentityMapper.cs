using Base.Contracts.DTO;

namespace Application.Mappers;

/// <summary>Application services work on domain entities directly, so their App⇄Domain mapper passes values through.</summary>
public class IdentityMapper<TEntity> : IMapper<TEntity, TEntity> where TEntity : class
{
    public TEntity? Map(TEntity? entity) => entity;
    public IEnumerable<TEntity>? Map(IEnumerable<TEntity>? entities) => entities;
}
