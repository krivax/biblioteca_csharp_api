using Biblioteca.Api.Data;
using Biblioteca.Api.Models;
using Biblioteca.Api.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Biblioteca.Api.Controllers;

[ApiController]
[Route("api/locacoes")]
public class LocacoesController : ControllerBase
{
    private readonly BibliotecaRepository _repo;

    public LocacoesController(BibliotecaRepository repo)
    {
        _repo = repo;
    }

    [HttpGet]
    public ActionResult<IEnumerable<Locacao>> Listar(
        [FromQuery] bool? atrasadas,
        [FromQuery] bool? emAberto)
    {
        var locacoes = _repo.ExecutarLeitura(db =>
        {
            IEnumerable<Locacao> query = db.Locacoes;

            if (atrasadas.HasValue)
                query = query.Where(l => l.EstaAtrasada() == atrasadas.Value);

            if (emAberto.HasValue)
                query = query.Where(l => (!l.EstaDevolvida()) == emAberto.Value);

            return query.ToList();
        });

        return Ok(locacoes);
    }

    [HttpGet("{id:int}")]
    public ActionResult<Locacao> ObterPorId(int id)
    {
        var locacao = _repo.ExecutarLeitura(db => db.Locacoes.FirstOrDefault(l => l.Id == id));
        if (locacao is null)
            return NotFound(new ErroResposta("Locação não encontrada."));

        return Ok(locacao);
    }

    [HttpGet("{id:int}/multa")]
    public ActionResult<MultaResposta> ConsultarMulta(int id, [FromQuery] decimal valorDiario = 2.50m)
    {
        if (valorDiario < 0)
            return BadRequest(new ErroResposta("O valor diário da multa não pode ser negativo."));

        var locacao = _repo.ExecutarLeitura(db => db.Locacoes.FirstOrDefault(l => l.Id == id));
        if (locacao is null)
            return NotFound(new ErroResposta("Locação não encontrada."));

        var resposta = new MultaResposta(
            IdLocacao: locacao.Id,
            Atrasada: locacao.EstaAtrasada(),
            DiasAtraso: locacao.DiasDeAtraso(),
            ValorDiario: valorDiario,
            Multa: locacao.CalcularMulta(valorDiario),
            Devolvida: locacao.EstaDevolvida());

        return Ok(resposta);
    }

    [HttpPost]
    public ActionResult<Locacao> Criar([FromBody] CriarLocacaoRequest req)
    {
        var resultado = _repo.ExecutarEscrita<(Locacao? Criada, ActionResult? Erro)>(db =>
        {
            var livro = db.Livros.FirstOrDefault(l => l.Id == req.IdLivro);
            if (livro is null)
                return ((null, NotFound(new ErroResposta("Livro não encontrado."))), false);

            var cliente = db.Clientes.FirstOrDefault(c => c.Id == req.IdCliente);
            if (cliente is null)
                return ((null, NotFound(new ErroResposta("Cliente não encontrado."))), false);

            var funcionario = db.Funcionarios.FirstOrDefault(f => f.Id == req.IdFuncionario);
            if (funcionario is null)
                return ((null, NotFound(new ErroResposta("Funcionário não encontrado."))), false);

            if (!funcionario.PodeRegistrarLocacao())
                return ((null, BadRequest(new ErroResposta("Funcionário inativo não pode registrar locação."))), false);

            if (!cliente.Ativo)
                return ((null, BadRequest(new ErroResposta("Cliente inativo não pode realizar locação."))), false);

            if (cliente.PossuiLocacoesAtrasadas())
                return ((null, Conflict(new ErroResposta("Cliente possui locações em atraso e não pode realizar novo empréstimo."))), false);

            if (!livro.EstaDisponivel())
                return ((null, Conflict(new ErroResposta("O livro selecionado já está emprestado e indisponível."))), false);

            if (!funcionario.AutorizarLocacao(cliente, livro))
                return ((null, Conflict(new ErroResposta("A locação não foi autorizada pelas regras da biblioteca."))), false);

            livro.Emprestar();

            int prazo = req.PrazoDias > 0 ? req.PrazoDias : 7;
            var novaLocacao = new Locacao
            {
                Id = _repo.ProximoId(db.Locacoes.Select(l => l.Id)),
                IdLivro = livro.Id,
                IdCliente = cliente.Id,
                IdFuncionario = funcionario.Id,
                DataEmprestimo = DateTime.Today,
                DataPrevistaDevolucao = DateTime.Today.AddDays(prazo),
                DataDevolucao = null
            };

            db.Locacoes.Add(novaLocacao);
            return ((novaLocacao, null), true);
        });

        if (resultado.Erro is not null)
            return resultado.Erro;

        return CreatedAtAction(nameof(ObterPorId), new { id = resultado.Criada!.Id }, resultado.Criada);
    }

    [HttpPut("{id:int}/devolucao")]
    public ActionResult<DevolucaoResposta> RegistrarDevolucao(int id, [FromQuery] decimal valorDiario = 2.50m)
    {
        if (valorDiario < 0)
            return BadRequest(new ErroResposta("O valor diário da multa não pode ser negativo."));

        var resultado = _repo.ExecutarEscrita<ActionResult>(db =>
        {
            var locacao = db.Locacoes.FirstOrDefault(l => l.Id == id);
            if (locacao is null)
                return (NotFound(new ErroResposta("Locação não encontrada.")), false);

            if (locacao.EstaDevolvida())
                return (Conflict(new ErroResposta("Esta locação já foi devolvida anteriormente.")), false);

            locacao.RegistrarDevolucao(DateTime.Today);
            int diasAtraso = locacao.DiasDeAtraso();
            decimal multa = locacao.CalcularMulta(valorDiario);

            var livro = db.Livros.FirstOrDefault(l => l.Id == locacao.IdLivro);
            livro?.Devolver();

            var resposta = new DevolucaoResposta(
                Mensagem: "Devolução registrada com sucesso.",
                Locacao: locacao,
                DiasAtraso: diasAtraso,
                Multa: multa);

            return (Ok(resposta), true);
        });

        return resultado;
    }
}
