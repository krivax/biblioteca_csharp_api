namespace Biblioteca.Api.Models.ViewModels;

public class PainelBibliotecaViewModel
{
    public List<Livro> Livros { get; set; } = new();
    public List<Cliente> Clientes { get; set; } = new();
    public List<Funcionario> Funcionarios { get; set; } = new();
    public List<LocacaoResumoViewModel> Locacoes { get; set; } = new();
    public string? MensagemSucesso { get; set; }
    public string? MensagemErro { get; set; }
    public decimal ValorMultaDiariaPadrao { get; set; } = 2.50m;
}

public class LocacaoResumoViewModel
{
    public int Id { get; set; }
    public string TituloLivro { get; set; } = string.Empty;
    public string NomeCliente { get; set; } = string.Empty;
    public string NomeFuncionario { get; set; } = string.Empty;
    public DateTime DataEmprestimo { get; set; }
    public DateTime DataPrevistaDevolucao { get; set; }
    public DateTime? DataDevolucao { get; set; }
    public bool EstaAtrasada { get; set; }
    public bool EstaDevolvida { get; set; }
    public int DiasAtraso { get; set; }
    public decimal MultaAtual { get; set; }
}
