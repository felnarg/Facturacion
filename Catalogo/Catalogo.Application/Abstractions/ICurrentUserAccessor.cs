namespace Catalogo.Application.Abstractions;

public interface ICurrentUserAccessor
{
    string GetChangedBy();
}
