using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using UNClient.Models;

namespace UNClient.Services;

/// <summary>
/// Типизированный клиент к backend API. К каждому запросу добавляет
/// Bearer-токен, если пользователь аутентифицирован.
/// </summary>
public class ApiClient
{
    private readonly HttpClient _http;
    private readonly JwtAuthStateProvider _auth;

    public ApiClient(HttpClient http, JwtAuthStateProvider auth)
    {
        _http = http;
        _auth = auth;
    }

    // --- Auth ---
    public Task<AuthResponse> RegisterAsync(RegisterRequest request) =>
        SendAsync<AuthResponse>(HttpMethod.Post, "api/auth/register", request);

    public Task<AuthResponse> LoginAsync(LoginRequest request) =>
        SendAsync<AuthResponse>(HttpMethod.Post, "api/auth/login", request);

    public Task<AuthResponse> GetMeAsync() =>
        SendAsync<AuthResponse>(HttpMethod.Get, "api/auth/me");

    public Task<AuthResponse> UpdateProfileAsync(UpdateProfileRequest request) =>
        SendAsync<AuthResponse>(HttpMethod.Put, "api/auth/profile", request);

    public Task ChangePasswordAsync(ChangePasswordRequest request) =>
        SendAsync(HttpMethod.Put, "api/auth/password", request);

    // --- Events ---
    public Task<List<EventResponse>> GetEventsAsync(string? search = null)
    {
        var uri = string.IsNullOrWhiteSpace(search)
            ? "api/events"
            : $"api/events?search={Uri.EscapeDataString(search)}";
        return SendAsync<List<EventResponse>>(HttpMethod.Get, uri);
    }

    public Task<EventResponse> GetEventAsync(Guid id) =>
        SendAsync<EventResponse>(HttpMethod.Get, $"api/events/{id}");

    public Task<EventResponse> CreateEventAsync(EventFormModel model) =>
        SendAsync<EventResponse>(HttpMethod.Post, "api/events", model);

    public Task<EventResponse> UpdateEventAsync(Guid id, EventFormModel model) =>
        SendAsync<EventResponse>(HttpMethod.Put, $"api/events/{id}", model);

    public Task DeleteEventAsync(Guid id) =>
        SendAsync(HttpMethod.Delete, $"api/events/{id}");

    public Task<List<ParticipantResponse>> GetParticipantsAsync(Guid eventId) =>
        SendAsync<List<ParticipantResponse>>(HttpMethod.Get, $"api/events/{eventId}/participants");

    // --- Registrations ---
    public Task<RegistrationResponse> RegisterForEventAsync(Guid eventId) =>
        SendAsync<RegistrationResponse>(HttpMethod.Post, $"api/events/{eventId}/registrations");

    public Task<List<RegistrationResponse>> GetMyRegistrationsAsync() =>
        SendAsync<List<RegistrationResponse>>(HttpMethod.Get, "api/registrations/me");

    public Task CancelRegistrationAsync(Guid registrationId) =>
        SendAsync(HttpMethod.Delete, $"api/registrations/{registrationId}");

    // --- Внутренние помощники ---
    private async Task<T> SendAsync<T>(HttpMethod method, string uri, object? body = null)
    {
        using var response = await SendCoreAsync(method, uri, body);
        var result = await response.Content.ReadFromJsonAsync<T>();
        return result ?? throw new ApiException((int)response.StatusCode, "Пустой ответ сервера.");
    }

    private async Task SendAsync(HttpMethod method, string uri, object? body = null)
    {
        using var _ = await SendCoreAsync(method, uri, body);
    }

    private async Task<HttpResponseMessage> SendCoreAsync(HttpMethod method, string uri, object? body)
    {
        using var request = new HttpRequestMessage(method, uri);

        var token = await _auth.GetTokenAsync();
        if (!string.IsNullOrEmpty(token))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        if (body is not null)
            request.Content = JsonContent.Create(body, body.GetType());

        var response = await _http.SendAsync(request);
        if (response.IsSuccessStatusCode) return response;

        throw new ApiException((int)response.StatusCode, await ExtractErrorAsync(response));
    }

    private static async Task<string> ExtractErrorAsync(HttpResponseMessage response)
    {
        if (response.StatusCode == HttpStatusCode.Unauthorized)
            return "Требуется вход в систему.";
        if (response.StatusCode == HttpStatusCode.Forbidden)
            return "Недостаточно прав для этого действия.";

        try
        {
            var content = await response.Content.ReadAsStringAsync();
            if (!string.IsNullOrWhiteSpace(content))
            {
                using var doc = JsonDocument.Parse(content);
                if (doc.RootElement.TryGetProperty("message", out var message))
                    return message.GetString() ?? content;
            }
        }
        catch (JsonException) { /* тело не JSON — отдадим общий текст ниже */ }

        return $"Ошибка запроса ({(int)response.StatusCode}).";
    }
}
