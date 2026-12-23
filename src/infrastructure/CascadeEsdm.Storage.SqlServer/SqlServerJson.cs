using System.Text.Json;
using CascadeEsdm.Contracts.Serialisation;

namespace CascadeEsdm.Storage.SqlServer;

internal static class SqlServerJson
{
    public static readonly JsonSerializerOptions Options = DefaultSerialisationSettings.UsingTypeQualifiedName();
}
