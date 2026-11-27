using System.Text.Json.Serialization;

namespace Biblioteca.Api.Models;

public class Cliente
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Cpf { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool Ativo { get; set; } = true;

    // [JsonIgnore] evita referência circular na serialização e duplicação no banco_dados.json;
    // a lista é hidratada pelo BibliotecaRepository ao carregar o arquivo.
    [JsonIgnore]
    public List<Locacao> Locacoes { get; set; } = new();

    public bool PossuiLocacoesAtrasadas() => Locacoes.Any(l => l.EstaAtrasada());

    public bool PodeEmprestar() => Ativo && !PossuiLocacoesAtrasadas();

    public string? Validar()
    {
        if (string.IsNullOrWhiteSpace(Nome))
            return "O nome do cliente é obrigatório.";

        if (string.IsNullOrWhiteSpace(Cpf))
            return "O CPF do cliente é obrigatório.";

        if (string.IsNullOrWhiteSpace(Email) || !Email.Contains('@'))
            return "Informe um e-mail válido para o cliente.";

        return null;
    }
}
