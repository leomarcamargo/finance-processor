using System.Text.Json;
using System.Text.Json.Serialization;

namespace FinanceProcessor.Infrastructure.Core.Messaging;

/// <summary>The JSON format of every message, shared by the producer and the consumer.</summary>
public static class MessagingJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };
}
