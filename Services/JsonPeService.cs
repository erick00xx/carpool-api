using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using CarpoolApi.DTOs;
using CarpoolApi.Shared;

namespace CarpoolApi.Services;

public class JsonPeService : IJsonPeService
{
    private readonly HttpClient _httpClient;
    private readonly string _baseUrl;
    private readonly string _token;
    private readonly ILogger<JsonPeService> _logger;

    public JsonPeService(HttpClient httpClient, IConfiguration configuration, ILogger<JsonPeService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        _baseUrl = configuration["JsonPe:BaseUrl"]?.TrimEnd('/') ?? "https://api.json.pe/api";
        _token = configuration["JsonPe:Token"] ?? string.Empty;
    }

    public async Task<Result<JsonPeDniData>> ConsultarDniAsync(string dni)
    {
        dni = dni.Trim();
        if (string.IsNullOrWhiteSpace(dni))
            return Result<JsonPeDniData>.Fail("El DNI es obligatorio.");

        try
        {
            var requestBody = new { dni };
            var response = await SendJsonPeRequestAsync($"{_baseUrl}/dni", requestBody);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                var errorMsg = ExtractErrorMessage(errorContent, response.StatusCode.ToString());
                return Result<JsonPeDniData>.Fail($"[Validación json.pe]: {errorMsg}");
            }

            var content = await response.Content.ReadAsStringAsync();
            var parsed = JsonSerializer.Deserialize<JsonPeDniResponse>(content);

            if (parsed == null || parsed.Data == null)
                return Result<JsonPeDniData>.Fail("[Validación json.pe]: No se encontraron datos para el DNI consultado.");

            return Result<JsonPeDniData>.Ok(parsed.Data);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar DNI {Dni} en json.pe", dni);
            return Result<JsonPeDniData>.Fail($"[Validación json.pe]: Error de conexión ({ex.Message})");
        }
    }

    public async Task<Result<JsonPeLicenciaData>> ConsultarLicenciaAsync(string dni)
    {
        dni = dni.Trim();
        if (string.IsNullOrWhiteSpace(dni))
            return Result<JsonPeLicenciaData>.Fail("El DNI es obligatorio.");

        try
        {
            var requestBody = new { dni };
            var response = await SendJsonPeRequestAsync($"{_baseUrl}/licencia", requestBody);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                var errorMsg = ExtractErrorMessage(errorContent, response.StatusCode.ToString());
                return Result<JsonPeLicenciaData>.Fail($"[Validación json.pe]: {errorMsg}");
            }

            var content = await response.Content.ReadAsStringAsync();
            var parsed = JsonSerializer.Deserialize<JsonPeLicenciaResponse>(content);

            if (parsed == null || parsed.Data == null || parsed.Data.Licencia == null)
                return Result<JsonPeLicenciaData>.Fail("[Validación json.pe]: No se encontró registro de licencia de conducir en el MTC.");

            return Result<JsonPeLicenciaData>.Ok(parsed.Data);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar licencia para DNI {Dni} en json.pe", dni);
            return Result<JsonPeLicenciaData>.Fail($"[Validación json.pe]: Error de conexión ({ex.Message})");
        }
    }

    public async Task<LicenseValidationResult> ValidarLicenciaConducirAsync(string dni)
    {
        var licenciaResult = await ConsultarLicenciaAsync(dni);
        if (!licenciaResult.IsSuccess)
        {
            return new LicenseValidationResult
            {
                IsValid = false,
                ErrorMessage = licenciaResult.Error
            };
        }

        var data = licenciaResult.Value;
        var lic = data.Licencia;

        if (lic == null)
        {
            return new LicenseValidationResult
            {
                IsValid = false,
                ErrorMessage = $"[Validación json.pe]: No se encontró licencia de conducir asociada al DNI {dni}."
            };
        }

        // Validar Estado Vigente
        var estado = lic.Estado?.Trim() ?? string.Empty;
        if (!string.Equals(estado, "VIGENTE", StringComparison.OrdinalIgnoreCase))
        {
            return new LicenseValidationResult
            {
                IsValid = false,
                LicenseNumber = lic.Numero,
                Category = lic.Categoria,
                State = estado,
                ExpirationDate = lic.FechaVencimiento,
                FullName = data.NombreCompleto,
                ErrorMessage = $"[Validación json.pe]: La licencia de conducir no se encuentra vigente. Estado actual: '{estado}'."
            };
        }

        // Validar Fecha de Vencimiento
        if (!string.IsNullOrWhiteSpace(lic.FechaVencimiento))
        {
            string[] formats = { "dd/MM/yyyy", "yyyy-MM-dd", "d/M/yyyy" };
            if (DateTime.TryParseExact(lic.FechaVencimiento.Trim(), formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var expirationDate))
            {
                if (expirationDate.Date < DateTime.UtcNow.Date)
                {
                    return new LicenseValidationResult
                    {
                        IsValid = false,
                        LicenseNumber = lic.Numero,
                        Category = lic.Categoria,
                        State = "VENCIDO",
                        ExpirationDate = lic.FechaVencimiento,
                        FullName = data.NombreCompleto,
                        ErrorMessage = $"[Validación json.pe]: La licencia de conducir venció el {lic.FechaVencimiento}."
                    };
                }
            }
        }

        return new LicenseValidationResult
        {
            IsValid = true,
            LicenseNumber = lic.Numero,
            Category = lic.Categoria,
            State = estado,
            ExpirationDate = lic.FechaVencimiento,
            FullName = data.NombreCompleto
        };
    }

    public async Task<Result<JsonPePlacaData>> ConsultarPlacaAsync(string placa)
    {
        placa = placa.Trim().ToUpper();
        if (string.IsNullOrWhiteSpace(placa))
            return Result<JsonPePlacaData>.Fail("La placa es obligatoria.");

        try
        {
            var requestBody = new { placa };
            var response = await SendJsonPeRequestAsync($"{_baseUrl}/placa", requestBody);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                var errorMsg = ExtractErrorMessage(errorContent, response.StatusCode.ToString());
                return Result<JsonPePlacaData>.Fail($"[Validación json.pe]: {errorMsg}");
            }

            var content = await response.Content.ReadAsStringAsync();
            var parsed = JsonSerializer.Deserialize<JsonPePlacaResponse>(content);

            if (parsed == null || parsed.Data == null)
                return Result<JsonPePlacaData>.Fail("[Validación json.pe]: No se encontraron datos para la placa consultada.");

            return Result<JsonPePlacaData>.Ok(parsed.Data);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar placa {Placa} en json.pe", placa);
            return Result<JsonPePlacaData>.Fail($"[Validación json.pe]: Error de conexión ({ex.Message})");
        }
    }

    public async Task<Result<JsonPeSoatData>> ConsultarSoatAsync(string placa)
    {
        placa = placa.Trim().ToUpper();
        if (string.IsNullOrWhiteSpace(placa))
            return Result<JsonPeSoatData>.Fail("La placa es obligatoria.");

        try
        {
            var requestBody = new { placa };
            var response = await SendJsonPeRequestAsync($"{_baseUrl}/soat", requestBody);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                var errorMsg = ExtractErrorMessage(errorContent, response.StatusCode.ToString());
                return Result<JsonPeSoatData>.Fail($"[Validación json.pe]: {errorMsg}");
            }

            var content = await response.Content.ReadAsStringAsync();
            var parsed = JsonSerializer.Deserialize<JsonPeSoatResponse>(content);

            if (parsed == null || parsed.Data == null)
                return Result<JsonPeSoatData>.Fail("[Validación json.pe]: No se encontró registro de SOAT para la placa consultada.");

            return Result<JsonPeSoatData>.Ok(parsed.Data);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar SOAT para placa {Placa} en json.pe", placa);
            return Result<JsonPeSoatData>.Fail($"[Validación json.pe]: Error de conexión ({ex.Message})");
        }
    }

    private async Task<HttpResponseMessage> SendJsonPeRequestAsync(string url, object body)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _token);
        
        var jsonPayload = JsonSerializer.Serialize(body);
        request.Content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

        return await _httpClient.SendAsync(request);
    }

    private static string ExtractErrorMessage(string jsonContent, string statusCode)
    {
        try
        {
            using var doc = JsonDocument.Parse(jsonContent);
            if (doc.RootElement.TryGetProperty("message", out var msgProp))
            {
                var msg = msgProp.GetString();
                if (!string.IsNullOrWhiteSpace(msg))
                    return msg;
            }
        }
        catch
        {
            // Ignorar error al parsear JSON no estructurado
        }

        return $"Error de servicio ({statusCode})";
    }
}
