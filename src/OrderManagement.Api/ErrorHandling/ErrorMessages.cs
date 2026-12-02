namespace OrderManagement.Api.ErrorHandling;

/// <summary>Messages shown to API clients (Portuguese, constitution principle V).</summary>
internal static class ErrorMessages
{
    public const string ValidationTitle = "Um ou mais campos são inválidos.";
    public const string MalformedBody = "O corpo da requisição é inválido ou está mal formatado.";
    public const string InvalidParameters = "Um ou mais parâmetros da requisição são inválidos.";
    public const string UnsupportedMediaType = "Tipo de conteúdo não suportado. Envie o corpo como application/json.";
    public const string Unexpected = "Ocorreu um erro inesperado.";
    public const string NotFoundTitle = "Recurso não encontrado.";
    public const string BusinessRuleTitle = "A operação não pôde ser concluída.";
    public const string MethodNotAllowed = "Método HTTP não permitido para este recurso.";
}
