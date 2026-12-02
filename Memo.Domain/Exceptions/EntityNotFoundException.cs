namespace Memo.Domain.Exceptions;

public sealed class EntityNotFoundException<TEntity> : Exception
{
    public EntityNotFoundException() 
        : base("O registro solicitado não foi encontrado.") { }
}
