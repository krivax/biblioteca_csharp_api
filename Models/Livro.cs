namespace Biblioteca.Api.Models;

public class Livro
{
    public int Id { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string Autor { get; set; } = string.Empty;
    public string Isbn { get; set; } = string.Empty;
    public int AnoPublicacao { get; set; }
    public bool Disponivel { get; set; } = true;

    public bool EstaDisponivel() => Disponivel;

    public void Emprestar()
    {
        if (!Disponivel)
            throw new InvalidOperationException("O livro não está disponível para empréstimo.");

        Disponivel = false;
    }

    public void Devolver()
    {
        Disponivel = true;
    }

    public string? Validar()
    {
        if (string.IsNullOrWhiteSpace(Titulo))
            return "O título do livro é obrigatório.";

        if (string.IsNullOrWhiteSpace(Autor))
            return "O autor do livro é obrigatório.";

        if (string.IsNullOrWhiteSpace(Isbn))
            return "O ISBN do livro é obrigatório.";

        int anoMaximo = DateTime.Today.Year + 1;
        if (AnoPublicacao < 1000 || AnoPublicacao > anoMaximo)
            return $"O ano de publicação deve estar entre 1000 e {anoMaximo}.";

        return null;
    }
}
