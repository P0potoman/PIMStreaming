namespace PIMStreaming.Models.Requests
{
    public record LoginRequest(string Email, string Senha);
    public record CommentRequest(string Texto);
}