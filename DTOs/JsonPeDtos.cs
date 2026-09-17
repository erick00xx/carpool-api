using System.Text.Json.Serialization;

namespace CarpoolApi.DTOs;

// --- DNI ---
public class JsonPeDniResponse
{
    [JsonPropertyName("success")]
    public bool Success { get; set; }

    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;

    [JsonPropertyName("data")]
    public JsonPeDniData? Data { get; set; }
}

public class JsonPeDniData
{
    [JsonPropertyName("numero")]
    public string Numero { get; set; } = string.Empty;

    [JsonPropertyName("nombre_completo")]
    public string NombreCompleto { get; set; } = string.Empty;

    [JsonPropertyName("nombres")]
    public string Nombres { get; set; } = string.Empty;

    [JsonPropertyName("apellido_paterno")]
    public string ApellidoPaterno { get; set; } = string.Empty;

    [JsonPropertyName("apellido_materno")]
    public string ApellidoMaterno { get; set; } = string.Empty;
}

// --- Licencia de Conducir ---
public class JsonPeLicenciaResponse
{
    [JsonPropertyName("success")]
    public bool? Success { get; set; }

    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;

    [JsonPropertyName("data")]
    public JsonPeLicenciaData? Data { get; set; }
}

public class JsonPeLicenciaData
{
    [JsonPropertyName("numero_documento")]
    public string NumeroDocumento { get; set; } = string.Empty;

    [JsonPropertyName("nombre_completo")]
    public string NombreCompleto { get; set; } = string.Empty;

    [JsonPropertyName("licencia")]
    public JsonPeLicenciaDetail? Licencia { get; set; }
}

public class JsonPeLicenciaDetail
{
    [JsonPropertyName("numero")]
    public string Numero { get; set; } = string.Empty;

    [JsonPropertyName("categoria")]
    public string Categoria { get; set; } = string.Empty;

    [JsonPropertyName("fecha_expedicion")]
    public string? FechaExpedicion { get; set; }

    [JsonPropertyName("fecha_vencimiento")]
    public string? FechaVencimiento { get; set; }

    [JsonPropertyName("estado")]
    public string Estado { get; set; } = string.Empty;

    [JsonPropertyName("restricciones")]
    public string? Restricciones { get; set; }
}

// --- Placa ---
public class JsonPePlacaResponse
{
    [JsonPropertyName("success")]
    public bool Success { get; set; }

    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;

    [JsonPropertyName("data")]
    public JsonPePlacaData? Data { get; set; }
}

public class JsonPePlacaData
{
    [JsonPropertyName("placa")]
    public string Placa { get; set; } = string.Empty;

    [JsonPropertyName("marca")]
    public string Marca { get; set; } = string.Empty;

    [JsonPropertyName("modelo")]
    public string Modelo { get; set; } = string.Empty;

    [JsonPropertyName("serie")]
    public string? Serie { get; set; }

    [JsonPropertyName("color")]
    public string Color { get; set; } = string.Empty;

    [JsonPropertyName("motor")]
    public string? Motor { get; set; }

    [JsonPropertyName("vin")]
    public string? Vin { get; set; }
}

// --- SOAT ---
public class JsonPeSoatResponse
{
    [JsonPropertyName("success")]
    public bool Success { get; set; }

    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;

    [JsonPropertyName("data")]
    public JsonPeSoatData? Data { get; set; }
}

public class JsonPeSoatData
{
    [JsonPropertyName("placa")]
    public string Placa { get; set; } = string.Empty;

    [JsonPropertyName("nombre_compania")]
    public string NombreCompania { get; set; } = string.Empty;

    [JsonPropertyName("fecha_inicio")]
    public string? FechaInicio { get; set; }

    [JsonPropertyName("fecha_fin")]
    public string? FechaFin { get; set; }

    [JsonPropertyName("estado")]
    public string Estado { get; set; } = string.Empty;

    [JsonPropertyName("numero_poliza")]
    public string? NumeroPoliza { get; set; }
}

// --- Resultado de Validación Interno ---
public class LicenseValidationResult
{
    public bool IsValid { get; set; }
    public string? LicenseNumber { get; set; }
    public string? Category { get; set; }
    public string? State { get; set; }
    public string? ExpirationDate { get; set; }
    public string? FullName { get; set; }
    public string? ErrorMessage { get; set; }
}
