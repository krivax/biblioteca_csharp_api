namespace Biblioteca.Api.Models;

public class Locacao
{
    public int Id { get; set; }
    public int IdLivro { get; set; }
    public int IdCliente { get; set; }
    public int IdFuncionario { get; set; }
    public DateTime DataEmprestimo { get; set; }
    public DateTime DataPrevistaDevolucao { get; set; }
    public DateTime? DataDevolucao { get; set; }

    public bool EstaDevolvida() => DataDevolucao.HasValue;

    // Locações já devolvidas não bloqueiam novos empréstimos do cliente.
    public bool EstaAtrasada() => DataDevolucao == null && DateTime.Today > DataPrevistaDevolucao.Date;

    public int DiasDeAtraso(DateTime? dataReferencia = null)
    {
        DateTime referencia = (DataDevolucao ?? dataReferencia ?? DateTime.Today).Date;
        int dias = (referencia - DataPrevistaDevolucao.Date).Days;
        return dias > 0 ? dias : 0;
    }

    public decimal CalcularMulta(decimal valorDiario, DateTime? dataReferencia = null)
    {
        if (valorDiario < 0)
            throw new ArgumentOutOfRangeException(nameof(valorDiario), "O valor diário da multa não pode ser negativo.");

        return DiasDeAtraso(dataReferencia) * valorDiario;
    }

    public void RegistrarDevolucao(DateTime dataDevolucao)
    {
        if (DataDevolucao.HasValue)
            throw new InvalidOperationException("Esta locação já foi devolvida.");

        DataDevolucao = dataDevolucao;
    }
}
