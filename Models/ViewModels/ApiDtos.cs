namespace Biblioteca.Api.Models.ViewModels;

public record ErroResposta(string Mensagem);

public class CriarLocacaoRequest
{
    public int IdLivro { get; set; }
    public int IdCliente { get; set; }
    public int IdFuncionario { get; set; }
    public int PrazoDias { get; set; } = 7;
}

public record MultaResposta(
    int IdLocacao,
    bool Atrasada,
    int DiasAtraso,
    decimal ValorDiario,
    decimal Multa,
    bool Devolvida);

public record DevolucaoResposta(
    string Mensagem,
    Locacao Locacao,
    int DiasAtraso,
    decimal Multa);
