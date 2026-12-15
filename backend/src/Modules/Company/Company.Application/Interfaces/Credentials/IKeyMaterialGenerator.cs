using Company.Application.DTOs.Credentials;
namespace Company.Application.Interfaces.Credentials;

public interface IKeyMaterialGenerator
{
    KeyMaterial Generate();
}
