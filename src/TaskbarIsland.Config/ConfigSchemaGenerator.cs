using System.Text.Json;
using System.Text.Json.Nodes;

namespace TaskbarIsland.Config;

public static class JsonSchemaGenerator
{
    private static readonly HashSet<Type> _visitedTypes = new();

    public static JsonNode Generate(Type type)
    {
        _visitedTypes.Clear();

        var schema = new JsonObject
        {
            ["$schema"] = "https://json-schema.org/draft/2020-12/schema",
            ["type"] = "object",
            ["title"] = "TaskbarIsland Configuration",
            ["description"] = "Configuration schema for TaskbarIsland Dock & Dynamic Island",
            ["additionalProperties"] = false,
            ["properties"] = new JsonObject(),
            ["required"] = new JsonArray()
        };

        var properties = (JsonObject)schema["properties"]!;
        var required = (JsonArray)schema["required"]!;

        GenerateProperties(type, properties, required, string.Empty);

        return schema;
    }

    private static void GenerateProperties(Type type, JsonObject properties, JsonArray required, string prefix)
    {
        if (!_visitedTypes.Add(type))
        {
            return; // Cycle detected, skip
        }

        foreach (var prop in type.GetProperties())
        {
            var jsonName = GetJsonPropertyName(prop);
            var fullName = string.IsNullOrEmpty(prefix) ? jsonName : $"{prefix}.{jsonName}";

            var propSchema = GeneratePropertySchema(prop.PropertyType, fullName);
            properties[jsonName] = propSchema;

            if (IsRequired(prop))
            {
                required.Add(jsonName);
            }
        }

        _visitedTypes.Remove(type);
    }

    private static JsonNode GeneratePropertySchema(Type type, string fullName)
    {
        var underlyingType = Nullable.GetUnderlyingType(type);
        var isNullable = underlyingType != null;
        var actualType = underlyingType ?? type;

        if (actualType.IsEnum)
        {
            var enumSchema = new JsonObject
            {
                ["type"] = "string",
                ["title"] = fullName,
                ["enum"] = new JsonArray(),
                ["description"] = GetDescription(actualType)
            };

            var enumValues = Enum.GetNames(actualType);
            foreach (var value in enumValues)
            {
                enumSchema["enum"]!.AsArray().Add(value);
            }

            if (isNullable)
            {
                return new JsonObject
                {
                    ["anyOf"] = new JsonArray { enumSchema, new JsonObject { ["type"] = "null" } }
                };
            }

            return enumSchema;
        }

        if (actualType == typeof(string))
        {
            var strSchema = new JsonObject
            {
                ["type"] = "string",
                ["title"] = fullName,
                ["description"] = GetDescription(actualType)
            };

            if (isNullable)
            {
                return new JsonObject
                {
                    ["anyOf"] = new JsonArray { strSchema, new JsonObject { ["type"] = "null" } }
                };
            }

            return strSchema;
        }

        if (actualType == typeof(int) || actualType == typeof(long) || actualType == typeof(short) || actualType == typeof(byte))
        {
            var intSchema = new JsonObject
            {
                ["type"] = "integer",
                ["title"] = fullName,
                ["description"] = GetDescription(actualType)
            };

            var rangeAttr = type.GetCustomAttributes(typeof(System.ComponentModel.DataAnnotations.RangeAttribute), false).FirstOrDefault() as System.ComponentModel.DataAnnotations.RangeAttribute;
            if (rangeAttr != null)
            {
                intSchema["minimum"] = Convert.ToDouble(rangeAttr.Minimum);
                intSchema["maximum"] = Convert.ToDouble(rangeAttr.Maximum);
            }

            if (isNullable)
            {
                return new JsonObject
                {
                    ["anyOf"] = new JsonArray { intSchema, new JsonObject { ["type"] = "null" } }
                };
            }

            return intSchema;
        }

        if (actualType == typeof(double) || actualType == typeof(float) || actualType == typeof(decimal))
        {
            var numSchema = new JsonObject
            {
                ["type"] = "number",
                ["title"] = fullName,
                ["description"] = GetDescription(actualType)
            };

            var rangeAttr = type.GetCustomAttributes(typeof(System.ComponentModel.DataAnnotations.RangeAttribute), false).FirstOrDefault() as System.ComponentModel.DataAnnotations.RangeAttribute;
            if (rangeAttr != null)
            {
                numSchema["minimum"] = Convert.ToDouble(rangeAttr.Minimum);
                numSchema["maximum"] = Convert.ToDouble(rangeAttr.Maximum);
            }

            if (isNullable)
            {
                return new JsonObject
                {
                    ["anyOf"] = new JsonArray { numSchema, new JsonObject { ["type"] = "null" } }
                };
            }

            return numSchema;
        }

        if (actualType == typeof(bool))
        {
            var boolSchema = new JsonObject
            {
                ["type"] = "boolean",
                ["title"] = fullName,
                ["description"] = GetDescription(actualType)
            };

            if (isNullable)
            {
                return new JsonObject
                {
                    ["anyOf"] = new JsonArray { boolSchema, new JsonObject { ["type"] = "null" } }
                };
            }

            return boolSchema;
        }

        if (actualType.IsGenericType && actualType.GetGenericTypeDefinition() == typeof(List<>))
        {
            var elementType = actualType.GetGenericArguments()[0];
            var arraySchema = new JsonObject
            {
                ["type"] = "array",
                ["title"] = fullName,
                ["description"] = GetDescription(actualType),
                ["items"] = GeneratePropertySchema(elementType, $"{fullName}[]")
            };

            if (isNullable)
            {
                return new JsonObject
                {
                    ["anyOf"] = new JsonArray { arraySchema, new JsonObject { ["type"] = "null" } }
                };
            }

            return arraySchema;
        }

        if (actualType.IsClass || actualType.IsValueType)
        {
            if (!_visitedTypes.Add(actualType))
            {
                return new JsonObject
                {
                    ["type"] = "object",
                    ["title"] = fullName,
                    ["description"] = "Circular reference detected"
                };
            }

            var objSchema = new JsonObject
            {
                ["type"] = "object",
                ["title"] = fullName,
                ["description"] = GetDescription(actualType),
                ["additionalProperties"] = false,
                ["properties"] = new JsonObject(),
                ["required"] = new JsonArray()
            };

            var properties = (JsonObject)objSchema["properties"]!;
            var required = (JsonArray)objSchema["required"]!;

            GenerateProperties(actualType, properties, required, fullName);

            _visitedTypes.Remove(actualType);

            if (isNullable)
            {
                return new JsonObject
                {
                    ["anyOf"] = new JsonArray { objSchema, new JsonObject { ["type"] = "null" } }
                };
            }

            return objSchema;
        }

        return new JsonObject { ["type"] = "string", ["title"] = fullName };
    }

    private static string GetJsonPropertyName(System.Reflection.PropertyInfo prop)
    {
        var attr = prop.GetCustomAttributes(typeof(System.Text.Json.Serialization.JsonPropertyNameAttribute), false).FirstOrDefault();
        if (attr is System.Text.Json.Serialization.JsonPropertyNameAttribute jsonAttr)
        {
            return jsonAttr.Name;
        }
        return char.ToLowerInvariant(prop.Name[0]) + prop.Name[1..];
    }

    private static bool IsRequired(System.Reflection.PropertyInfo prop)
    {
        return prop.GetCustomAttributes(typeof(System.ComponentModel.DataAnnotations.RequiredAttribute), false).Any();
    }

    private static string GetDescription(Type type)
    {
        var attr = type.GetCustomAttributes(typeof(System.ComponentModel.DescriptionAttribute), false).FirstOrDefault();
        return attr is System.ComponentModel.DescriptionAttribute desc ? desc.Description : string.Empty;
    }
}