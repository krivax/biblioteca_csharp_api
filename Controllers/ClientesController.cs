using Biblioteca.Api.Data;
using Biblioteca.Api.Models;
using Biblioteca.Api.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Biblioteca.Api.Controllers;

[ApiController]
[Route("api/clientes")]
public class ClientesController : ControllerBase
{
    private readonly BibliotecaRepository _repo;

    public ClientesController(BibliotecaRepository repo)
    {
        _repo = repo;
    }

    [HttpGet]
    public ActionResult<IEnumerable<Cliente>> Listar(
        [FromQuery] string? nome,
        [FromQuery] bool? ativo)
    {
        var clientes = _repo.ExecutarLeitura(db =>
        {
            IEnumerable<Cliente> query = db.Clientes;

            if (!string.IsNullOrWhiteSpace(nome))
                query = query.Where(c => c.Nome.Contains(nome.Trim(), StringComparison.OrdinalIgnoreCase));

            if (ativo.HasValue)
                query = query.Where(c => c.Ativo == ativo.Value);

            return query.ToList();
        });

        return Ok(clientes);
    }

    [HttpGet("{id:int}")]
    public ActionResult<Cliente> ObterPorId(int id)
    {
        var cliente = _repo.ExecutarLeitura(db => db.Clientes.FirstOrDefault(c => c.Id == id));
        if (cliente is null)
            return NotFound(new ErroResposta("Cliente não encontrado."));

        return Ok(cliente);
    }

    [HttpGet("{id:int}/locacoes")]
    public ActionResult<IEnumerable<Locacao>> ListarLocacoesDoCliente(int id)
    {
        var locacoes = _repo.ExecutarLeitura<List<Locacao>?>(db =>
        {
            bool clienteExiste = db.Clientes.Any(c => c.Id == id);
            if (!clienteExiste)
                return null;

            return db.Locacoes.Where(l => l.IdCliente == id).ToList();
        });

        if (locacoes is null)
            return NotFound(new ErroResposta("Cliente não encontrado."));

        return Ok(locacoes);
    }

    [HttpPost]
    public ActionResult<Cliente> Criar([FromBody] Cliente novoCliente)
    {
        string? erro = novoCliente.Validar();
        if (erro is not null)
            return BadRequest(new ErroResposta(erro));

        var resultado = _repo.ExecutarEscrita<(Cliente? Criado, ErroResposta? Erro)>(db =>
        {
            string cpfNormalizado = NormalizarCpf(novoCliente.Cpf);
            bool cpfDuplicado = db.Clientes.Any(c => NormalizarCpf(c.Cpf) == cpfNormalizado);
            if (cpfDuplicado)
                return ((null, new ErroResposta("Já existe um cliente cadastrado com este CPF.")), false);

            novoCliente.Id = _repo.ProximoId(db.Clientes.Select(c => c.Id));
            novoCliente.Nome = novoCliente.Nome.Trim();
            novoCliente.Cpf = novoCliente.Cpf.Trim();
            novoCliente.Email = novoCliente.Email.Trim();

            db.Clientes.Add(novoCliente);
            return ((novoCliente, null), true);
        });

        if (resultado.Erro is not null)
            return Conflict(resultado.Erro);

        return CreatedAtAction(nameof(ObterPorId), new { id = resultado.Criado!.Id }, resultado.Criado);
    }

    [HttpPut("{id:int}")]
    public ActionResult<Cliente> Atualizar(int id, [FromBody] Cliente dadosAtualizados)
    {
        string? erro = dadosAtualizados.Validar();
        if (erro is not null)
            return BadRequest(new ErroResposta(erro));

        var resultado = _repo.ExecutarEscrita<ActionResult>(db =>
        {
            var existente = db.Clientes.FirstOrDefault(c => c.Id == id);
            if (existente is null)
                return (NotFound(new ErroResposta("Cliente não encontrado.")), false);

            string cpfNormalizado = NormalizarCpf(dadosAtualizados.Cpf);
            bool cpfDuplicado = db.Clientes.Any(c => c.Id != id && NormalizarCpf(c.Cpf) == cpfNormalizado);
            if (cpfDuplicado)
                return (Conflict(new ErroResposta("Já existe outro cliente cadastrado com este CPF.")), false);

            existente.Nome = dadosAtualizados.Nome.Trim();
            existente.Cpf = dadosAtualizados.Cpf.Trim();
            existente.Email = dadosAtualizados.Email.Trim();
            existente.Ativo = dadosAtualizados.Ativo;

            return (Ok(existente), true);
        });

        return resultado;
    }

    [HttpDelete("{id:int}")]
    public IActionResult Excluir(int id)
    {
        var resultado = _repo.ExecutarEscrita<ActionResult>(db =>
        {
            var existente = db.Clientes.FirstOrDefault(c => c.Id == id);
            if (existente is null)
                return (NotFound(new ErroResposta("Cliente não encontrado.")), false);

            bool possuiLocacoes = db.Locacoes.Any(l => l.IdCliente == id);
            if (possuiLocacoes)
                return (Conflict(new ErroResposta("Não é possível excluir um cliente que possui locações vinculadas.")), false);

            db.Clientes.Remove(existente);
            return (NoContent(), true);
        });

        return resultado;
    }

    private static string NormalizarCpf(string cpf) =>
        new(cpf.Where(char.IsLetterOrDigit).ToArray());
}
