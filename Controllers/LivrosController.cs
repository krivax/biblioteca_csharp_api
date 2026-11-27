using Biblioteca.Api.Data;
using Biblioteca.Api.Models;
using Biblioteca.Api.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Biblioteca.Api.Controllers;

[ApiController]
[Route("api/livros")]
public class LivrosController : ControllerBase
{
    private readonly BibliotecaRepository _repo;

    public LivrosController(BibliotecaRepository repo)
    {
        _repo = repo;
    }

    [HttpGet]
    public ActionResult<IEnumerable<Livro>> Listar(
        [FromQuery] string? autor,
        [FromQuery] string? titulo,
        [FromQuery] bool? disponivel)
    {
        var livros = _repo.ExecutarLeitura(db =>
        {
            IEnumerable<Livro> query = db.Livros;

            if (!string.IsNullOrWhiteSpace(autor))
                query = query.Where(l => l.Autor.Contains(autor.Trim(), StringComparison.OrdinalIgnoreCase));

            if (!string.IsNullOrWhiteSpace(titulo))
                query = query.Where(l => l.Titulo.Contains(titulo.Trim(), StringComparison.OrdinalIgnoreCase));

            if (disponivel.HasValue)
                query = query.Where(l => l.Disponivel == disponivel.Value);

            return query.ToList();
        });

        return Ok(livros);
    }

    [HttpGet("{id:int}")]
    public ActionResult<Livro> ObterPorId(int id)
    {
        var livro = _repo.ExecutarLeitura(db => db.Livros.FirstOrDefault(l => l.Id == id));
        if (livro is null)
            return NotFound(new ErroResposta("Livro não encontrado."));

        return Ok(livro);
    }

    [HttpPost]
    public ActionResult<Livro> Criar([FromBody] Livro novoLivro)
    {
        string? erro = novoLivro.Validar();
        if (erro is not null)
            return BadRequest(new ErroResposta(erro));

        var criado = _repo.ExecutarEscrita(db =>
        {
            novoLivro.Id = _repo.ProximoId(db.Livros.Select(l => l.Id));
            novoLivro.Titulo = novoLivro.Titulo.Trim();
            novoLivro.Autor = novoLivro.Autor.Trim();
            novoLivro.Isbn = novoLivro.Isbn.Trim();
            novoLivro.Disponivel = true;

            db.Livros.Add(novoLivro);
            return (novoLivro, true);
        });

        return CreatedAtAction(nameof(ObterPorId), new { id = criado.Id }, criado);
    }

    [HttpPut("{id:int}")]
    public ActionResult<Livro> Atualizar(int id, [FromBody] Livro dadosAtualizados)
    {
        string? erro = dadosAtualizados.Validar();
        if (erro is not null)
            return BadRequest(new ErroResposta(erro));

        var atualizado = _repo.ExecutarEscrita<Livro?>(db =>
        {
            var existente = db.Livros.FirstOrDefault(l => l.Id == id);
            if (existente is null)
                return (null, false);

            existente.Titulo = dadosAtualizados.Titulo.Trim();
            existente.Autor = dadosAtualizados.Autor.Trim();
            existente.Isbn = dadosAtualizados.Isbn.Trim();
            existente.AnoPublicacao = dadosAtualizados.AnoPublicacao;
            // Preserva Disponivel atual para não corromper empréstimo em aberto via PUT.
            return (existente, true);
        });

        if (atualizado is null)
            return NotFound(new ErroResposta("Livro não encontrado."));

        return Ok(atualizado);
    }

    [HttpDelete("{id:int}")]
    public IActionResult Excluir(int id)
    {
        var resultado = _repo.ExecutarEscrita<IActionResult>(db =>
        {
            var existente = db.Livros.FirstOrDefault(l => l.Id == id);
            if (existente is null)
                return (NotFound(new ErroResposta("Livro não encontrado.")), false);

            bool possuiLocacoes = db.Locacoes.Any(l => l.IdLivro == id);
            if (possuiLocacoes)
                return (Conflict(new ErroResposta("Não é possível excluir um livro que possui locações vinculadas.")), false);

            db.Livros.Remove(existente);
            return (NoContent(), true);
        });

        return resultado;
    }
}
