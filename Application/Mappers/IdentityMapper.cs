using Base.Contracts.DTO;

namespace Application.Mappers;

public class IdentityMapper<TEntity> : IMapper<TEntity, TEntity> where TEntity : class
{
    public TEntity? Map(TEntity? entity) => entity;
    public IEnumerable<TEntity>? Map(IEnumerable<TEntity>? entities) => entities;
}
