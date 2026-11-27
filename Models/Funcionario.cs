namespace Biblioteca.Api.Models;

public class Funcionario
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Matricula { get; set; } = string.Empty;
    public string Cargo { get; set; } = string.Empty;
    public bool Ativo { get; set; } = true;

    public bool PodeRegistrarLocacao() => Ativo;

    public bool AutorizarLocacao(Cliente cliente, Livro livro) =>
        PodeRegistrarLocacao() && cliente.PodeEmprestar() && livro.EstaDisponivel();

    public string? Validar()
    {
        if (string.IsNullOrWhiteSpace(Nome))
            return "O nome do funcionário é obrigatório.";

        if (string.IsNullOrWhiteSpace(Matricula))
            return "A matrícula do funcionário é obrigatória.";

        if (string.IsNullOrWhiteSpace(Cargo))
            return "O cargo do funcionário é obrigatório.";

        return null;
    }
}
