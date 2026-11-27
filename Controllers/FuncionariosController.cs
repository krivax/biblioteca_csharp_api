using Biblioteca.Api.Data;
using Biblioteca.Api.Models;
using Biblioteca.Api.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Biblioteca.Api.Controllers;

[ApiController]
[Route("api/funcionarios")]
public class FuncionariosController : ControllerBase
{
    private readonly BibliotecaRepository _repo;

    public FuncionariosController(BibliotecaRepository repo)
    {
        _repo = repo;
    }

    [HttpGet]
    public ActionResult<IEnumerable<Funcionario>> Listar(
        [FromQuery] string? nome,
        [FromQuery] bool? ativo)
    {
        var funcionarios = _repo.ExecutarLeitura(db =>
        {
            IEnumerable<Funcionario> query = db.Funcionarios;

            if (!string.IsNullOrWhiteSpace(nome))
                query = query.Where(f => f.Nome.Contains(nome.Trim(), StringComparison.OrdinalIgnoreCase));

            if (ativo.HasValue)
                query = query.Where(f => f.Ativo == ativo.Value);

            return query.ToList();
        });

        return Ok(funcionarios);
    }

    [HttpGet("{id:int}")]
    public ActionResult<Funcionario> ObterPorId(int id)
    {
        var funcionario = _repo.ExecutarLeitura(db => db.Funcionarios.FirstOrDefault(f => f.Id == id));
        if (funcionario is null)
            return NotFound(new ErroResposta("Funcionário não encontrado."));

        return Ok(funcionario);
    }

    [HttpPost]
    public ActionResult<Funcionario> Criar([FromBody] Funcionario novoFuncionario)
    {
        string? erro = novoFuncionario.Validar();
        if (erro is not null)
            return BadRequest(new ErroResposta(erro));

        var resultado = _repo.ExecutarEscrita<(Funcionario? Criado, ErroResposta? Erro)>(db =>
        {
            string matricula = novoFuncionario.Matricula.Trim();
            bool matriculaDuplicada = db.Funcionarios.Any(f =>
                string.Equals(f.Matricula.Trim(), matricula, StringComparison.OrdinalIgnoreCase));

            if (matriculaDuplicada)
                return ((null, new ErroResposta("Já existe um funcionário cadastrado com esta matrícula.")), false);

            novoFuncionario.Id = _repo.ProximoId(db.Funcionarios.Select(f => f.Id));
            novoFuncionario.Nome = novoFuncionario.Nome.Trim();
            novoFuncionario.Matricula = matricula;
            novoFuncionario.Cargo = novoFuncionario.Cargo.Trim();

            db.Funcionarios.Add(novoFuncionario);
            return ((novoFuncionario, null), true);
        });

        if (resultado.Erro is not null)
            return Conflict(resultado.Erro);

        return CreatedAtAction(nameof(ObterPorId), new { id = resultado.Criado!.Id }, resultado.Criado);
    }

    [HttpPut("{id:int}")]
    public ActionResult<Funcionario> Atualizar(int id, [FromBody] Funcionario dadosAtualizados)
    {
        string? erro = dadosAtualizados.Validar();
        if (erro is not null)
            return BadRequest(new ErroResposta(erro));

        var resultado = _repo.ExecutarEscrita<ActionResult>(db =>
        {
            var existente = db.Funcionarios.FirstOrDefault(f => f.Id == id);
            if (existente is null)
                return (NotFound(new ErroResposta("Funcionário não encontrado.")), false);

            string matricula = dadosAtualizados.Matricula.Trim();
            bool matriculaDuplicada = db.Funcionarios.Any(f =>
                f.Id != id && string.Equals(f.Matricula.Trim(), matricula, StringComparison.OrdinalIgnoreCase));

            if (matriculaDuplicada)
                return (Conflict(new ErroResposta("Já existe outro funcionário cadastrado com esta matrícula.")), false);

            existente.Nome = dadosAtualizados.Nome.Trim();
            existente.Matricula = matricula;
            existente.Cargo = dadosAtualizados.Cargo.Trim();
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
            var existente = db.Funcionarios.FirstOrDefault(f => f.Id == id);
            if (existente is null)
                return (NotFound(new ErroResposta("Funcionário não encontrado.")), false);

            bool possuiLocacoes = db.Locacoes.Any(l => l.IdFuncionario == id);
            if (possuiLocacoes)
                return (Conflict(new ErroResposta("Não é possível excluir um funcionário que possui locações vinculadas.")), false);

            db.Funcionarios.Remove(existente);
            return (NoContent(), true);
        });

        return resultado;
    }
}
