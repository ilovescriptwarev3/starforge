// (c) Meta Platforms, Inc. and affiliates. Confidential and proprietary.

using System;
using System.Globalization;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine.Scripting;

/// Implemented by generated list types whose "summary" block carries package-specific fields.
internal interface ISummaryFieldsReader
{
    void ReadSummaryFields(JToken summary, JsonSerializer serializer);
}

/// Reads a summary field as a nullable 64-bit integer from a JSON integer, an integral float, or a
/// numeric string such as "-10". Anything else (absent, null, boolean, fraction, object, garbage)
/// reads as null instead of a default or a coerced value.
internal class LenientNullableInt64Converter : JsonConverter
{
    [Preserve]
    public LenientNullableInt64Converter() { }

    public override bool CanConvert(Type objectType)
    {
        return objectType == typeof(long?);
    }

    public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
    {
        JToken token = JToken.Load(reader);
        switch (token.Type)
        {
            case JTokenType.Integer:
                try
                {
                    return token.Value<long>();
                }
                catch (OverflowException)
                {
                    return null;
                }
            case JTokenType.Float:
                double number = token.Value<double>();
                // 2^63 is exactly representable; casting outside [-2^63, 2^63) overflows.
                const double twoTo63 = 9223372036854775808.0;
                if (Math.Truncate(number) == number && number >= -twoTo63 && number < twoTo63)
                {
                    return (long)number;
                }
                return null;
            case JTokenType.String:
                long parsed;
                if (long.TryParse(token.Value<string>(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out parsed))
                {
                    return parsed;
                }
                return null;
            default:
                return null;
        }
    }

    public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
    {
        serializer.Serialize(writer, value);
    }
}

/// Custom JSON converter that handles both array and object formats when deserializing DeserializableList.
/// Supports both direct array format [] and object format with data/paging properties.
public class DeserializableListConverter : JsonConverter
{
    [Preserve]
    public DeserializableListConverter() { }
    public override bool CanConvert(Type objectType)
    {
        Type type = objectType;
        while (type != null)
        {
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(DeserializableList<>))
                return true;
            type = type.BaseType;
        }
        return false;
    }

    public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
    {
        JToken token = JToken.Load(reader);

        object result = Activator.CreateInstance(objectType);
        var dataProperty = objectType.GetProperty("Data");
        var pagingProperty = objectType.GetProperty("Paging");
        var summaryProperty = objectType.GetProperty("Summary");

        if (token.Type == JTokenType.Array)
        {
            var listData = token.ToObject(dataProperty.PropertyType, serializer);
            dataProperty.SetValue(result, listData);
            pagingProperty.SetValue(result, new PagingJSON());
            summaryProperty.SetValue(result, new SummaryJSON());
        }
        else if (token.Type == JTokenType.Object)
        {
            var dataToken = token["data"];
            var pagingToken = token["paging"];
            var summaryToken = token["summary"];

            if (dataProperty != null && dataToken != null)
            {
                var listData = dataToken.ToObject(dataProperty.PropertyType, serializer);
                dataProperty.SetValue(result, listData);
            }

            if (pagingProperty != null && pagingToken != null)
            {
                var paging = pagingToken.ToObject<PagingJSON>(serializer);
                pagingProperty.SetValue(result, paging);
            }

            if (summaryProperty != null && summaryToken != null)
            {
                var summary = summaryToken.ToObject<SummaryJSON>(serializer);
                summaryProperty.SetValue(result, summary);
            }

            if (summaryToken != null && result is ISummaryFieldsReader summaryFieldsReader)
            {
                summaryFieldsReader.ReadSummaryFields(summaryToken, serializer);
            }
        }

        return result;
    }

    public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
    {
        Type objectType = value.GetType();
        var dataProperty = objectType.GetProperty("Data");
        var pagingProperty = objectType.GetProperty("Paging");
        var summaryProperty = objectType.GetProperty("Summary");

        var data = dataProperty.GetValue(value);
        var paging = pagingProperty.GetValue(value);
        var summary = summaryProperty.GetValue(value);

        writer.WriteStartObject();

        writer.WritePropertyName("data");
        serializer.Serialize(writer, data);

        writer.WritePropertyName("paging");
        serializer.Serialize(writer, paging);

        writer.WritePropertyName("summary");
        serializer.Serialize(writer, summary);

        writer.WriteEndObject();
    }
}
