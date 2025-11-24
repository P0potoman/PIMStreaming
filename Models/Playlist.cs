namespace PIMStreaming.Models
{
    public class Playlist
    {
        public int Id { get; set; }
        public string Nome { get; set; } = "";
        public Usuario? Usuario { get; set; }
        public List<Conteudo> Conteudos { get; set; } = new();
    }
}