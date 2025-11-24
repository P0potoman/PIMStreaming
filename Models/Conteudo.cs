using System;
using System.Collections.Generic;
using System.Text;

namespace PIMStreaming.Models
{
    public class Conteudo
    {
        public int Id { get; set; }
        public string Titulo { get; set; } = "";
        public string Tipo { get; set; } = ""; // "audio" ou "video"
        public Criador? Criador { get; set; }
    }
}
