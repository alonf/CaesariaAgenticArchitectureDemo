using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Microsoft.Agents.AI;

namespace SecurityAgent.Api.Services;

/// <summary>
/// The only thing the Security Agent's model is asked to produce: two selections from closed sets.
/// Agent Framework turns this type into the JSON schema it sends with the request
/// (<c>RunAsync&lt;SecurityClassification&gt;</c>) and deserializes the reply back into it. It is
/// not the result that crosses the boundary - <see cref="SecurityAssessmentSanitizer"/> builds that
/// from the records and keeps only the parts of this classification the records permit.
/// </summary>
/// <param name="ReasonCode">What the agent says the records show about the area.</param>
/// <param name="Recommendation">What the agent advises the asking domain to do.</param>
public sealed record SecurityClassification(
    [property: Description("What the security operations show about the area.")] SecurityLightingReason ReasonCode,
    [property: Description("What the asking domain should do.")] SecurityLightingRecommendation Recommendation)
{
    /// <summary>
    /// Gets the serializer options the JSON schema sent to the model is generated from: enums as
    /// their names, never numbers, and both selections required. Pass them to
    /// <c>RunAsync&lt;SecurityClassification&gt;</c>, and read the reply with <see cref="TryRead"/>.
    /// </summary>
    public static JsonSerializerOptions SchemaOptions { get; } = CreateOptions(new JsonStringEnumConverter(allowIntegerValues: false));

    // Reading is stricter than the schema's own converter: JsonStringEnumConverter also accepts a
    // comma-separated combination, and "ContactSecurityDesk, NoActionRequired" ORs to
    // ContactSecurityDesk - a selection the model never made. A reply may select exactly one name.
    private static readonly JsonSerializerOptions ReadOptions = CreateOptions(
        new ExactEnumNameConverter<SecurityLightingReason>(),
        new ExactEnumNameConverter<SecurityLightingRecommendation>());

    /// <summary>
    /// Reads the classification from the agent's reply, or returns <see langword="null"/> when the
    /// reply is empty, a refusal, not JSON, or outside the closed sets. A model reply is untrusted
    /// input: one that cannot be read is a missing classification, which the sanitizer answers from
    /// the records - never an error that could cross the boundary as "no answer".
    /// </summary>
    /// <param name="response">The response returned by the agent run.</param>
    /// <returns>The classification, or <see langword="null"/> when the reply could not be read.</returns>
    public static SecurityClassification? TryRead(AgentResponse response)
    {
        ArgumentNullException.ThrowIfNull(response);

        try
        {
            return new AgentResponse<SecurityClassification>(response, ReadOptions).Result;
        }
        catch (JsonException)
        {
            return null;
        }
        catch (InvalidOperationException)
        {
            // Agent Framework's signal for a reply with no JSON at all (empty, or a refusal).
            return null;
        }
    }

    private static JsonSerializerOptions CreateOptions(params JsonConverter[] converters)
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            TypeInfoResolver = new DefaultJsonTypeInfoResolver(),
            RespectRequiredConstructorParameters = true
        };

        foreach (var converter in converters)
        {
            options.Converters.Add(converter);
        }

        options.MakeReadOnly();
        return options;
    }

    private sealed class ExactEnumNameConverter<TEnum> : JsonConverter<TEnum>
        where TEnum : struct, Enum
    {
        public override TEnum Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var claimed = reader.TokenType == JsonTokenType.String ? reader.GetString() : null;

            return Enum.GetNames<TEnum>().FirstOrDefault(name => string.Equals(name, claimed, StringComparison.OrdinalIgnoreCase)) is { } match
                ? Enum.Parse<TEnum>(match)
                : throw new JsonException($"Expected exactly one {typeof(TEnum).Name} name.");
        }

        public override void Write(Utf8JsonWriter writer, TEnum value, JsonSerializerOptions options) =>
            writer.WriteStringValue(value.ToString());
    }
}
