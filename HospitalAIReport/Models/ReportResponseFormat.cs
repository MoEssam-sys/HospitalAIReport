using System.Text.Json;

namespace HospitalAIReport.Models;

public static class ReportResponseFormat
{
    public static JsonElement GetFormat()
    {
        return JsonSerializer.Deserialize<JsonElement>(
            """
            {
              "type": "json_schema",
              "json_schema": {
                "name": "report_definition",
                "strict": true,
                "schema": {
                  "type": "object",
                  "properties": {
                    "status": {
                      "type": "string",
                      "enum": ["report", "clarify", "rejected"]
                    },
                    "title": {
                      "type": "string"
                    },
                    "sql": {
                      "type": "string"
                    },
                    "parameters": {
                      "type": "array",
                      "items": {
                        "type": "object",
                        "properties": {
                          "name": {
                            "type": "string"
                          },
                          "sqlType": {
                            "type": "string",
                            "enum": [
                              "nvarchar",
                              "varchar",
                              "int",
                              "bigint",
                              "decimal",
                              "date",
                              "datetime2",
                              "bit"
                            ]
                          },
                          "value": {
                            "type": "string"
                          }
                        },
                        "required": [
                          "name",
                          "sqlType",
                          "value"
                        ],
                        "additionalProperties": false
                      }
                    },
                    "columns": {
                      "type": "array",
                      "items": {
                        "type": "object",
                        "properties": {
                          "name": {
                            "type": "string"
                          },
                          "title": {
                            "type": "string"
                          }
                        },
                        "required": ["name", "title"],
                        "additionalProperties": false
                      }
                    },
                    "message": {
                      "type": "string"
                    }
                  },
                  "required": [
                    "status",
                    "title",
                    "sql",
                    "parameters",
                    "columns",
                    "message"
                  ],
                  "additionalProperties": false
                }
              }
            }
            """
        );
    }
}