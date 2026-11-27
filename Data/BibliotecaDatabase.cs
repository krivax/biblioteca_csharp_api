using Biblioteca.Api.Models;

namespace Biblioteca.Api.Data;

public class BibliotecaDatabase
{
    public List<Livro> Livros { get; set; } = new();
    public List<Cliente> Clientes { get; set; } = new();
    public List<Funcionario> Funcionarios { get; set; } = new();
    public List<Locacao> Locacoes { get; set; } = new();
}
