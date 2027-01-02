using Catalogo.Application.Abstractions;

namespace Catalogo.Application.Services;

public sealed class SystemCurrentUserAccessor : ICurrentUserAccessor
{
    public string GetChangedBy() => "sistema";
}
