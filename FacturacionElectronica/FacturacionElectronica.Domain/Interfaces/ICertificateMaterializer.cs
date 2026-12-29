using System.Security.Cryptography.X509Certificates;
using FacturacionElectronica.Domain.Entities;

namespace FacturacionElectronica.Domain.Interfaces;

public interface ICertificateMaterializer
{
    X509Certificate2 Load(Emisor emisor);
}
