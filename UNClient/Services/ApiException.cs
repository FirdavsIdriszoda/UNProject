namespace UNClient.Services;

/// <summary>Ошибка вызова API с человекочитаемым сообщением (из тела ответа, если есть).</summary>
public class ApiException : Exception
{
    public int StatusCode { get; }

    public ApiException(int statusCode, string message) : base(message) => StatusCode = statusCode;
}
