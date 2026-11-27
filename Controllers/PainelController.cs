using Biblioteca.Api.Data;
using Biblioteca.Api.Models;
using Biblioteca.Api.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Biblioteca.Api.Controllers;

public class PainelController : Controller
{
    private readonly BibliotecaRepository _repo;

    public PainelController(BibliotecaRepository repo)
    {
        _repo = repo;
    }

    [HttpGet("")]
    [HttpGet("painel")]
    public IActionResult Index()
    {
        var viewModel = _repo.ExecutarLeitura(db => new PainelBibliotecaViewModel
        {
            Livros = db.Livros.OrderBy(l => l.Id).ToList(),
            Clientes = db.Clientes.OrderBy(c => c.Id).ToList(),
            Funcionarios = db.Funcionarios.OrderBy(f => f.Id).ToList(),
            Locacoes = db.Locacoes
                .OrderByDescending(l => l.Id)
                .Select(l => new LocacaoResumoViewModel
                {
                    Id = l.Id,
                    TituloLivro = db.Livros.FirstOrDefault(x => x.Id == l.IdLivro)?.Titulo ?? $"Livro #{l.IdLivro}",
                    NomeCliente = db.Clientes.FirstOrDefault(x => x.Id == l.IdCliente)?.Nome ?? $"Cliente #{l.IdCliente}",
                    NomeFuncionario = db.Funcionarios.FirstOrDefault(x => x.Id == l.IdFuncionario)?.Nome ?? $"Funcionário #{l.IdFuncionario}",
                    DataEmprestimo = l.DataEmprestimo,
                    DataPrevistaDevolucao = l.DataPrevistaDevolucao,
                    DataDevolucao = l.DataDevolucao,
                    EstaAtrasada = l.EstaAtrasada(),
                    EstaDevolvida = l.EstaDevolvida(),
                    DiasAtraso = l.DiasDeAtraso(),
                    MultaAtual = l.CalcularMulta(2.50m)
                })
                .ToList(),
            MensagemSucesso = TempData["Sucesso"] as string,
            MensagemErro = TempData["Erro"] as string
        });

        return View("Index", viewModel);
    }

    [HttpPost("painel/livros")]
    [ValidateAntiForgeryToken]
    public IActionResult CriarLivro([FromForm] Livro novoLivro)
    {
        string? erro = novoLivro.Validar();
        if (erro is not null)
        {
            TempData["Erro"] = erro;
            return RedirectToAction(nameof(Index));
        }

        _repo.ExecutarEscrita(db =>
        {
            novoLivro.Id = _repo.ProximoId(db.Livros.Select(l => l.Id));
            novoLivro.Titulo = novoLivro.Titulo.Trim();
            novoLivro.Autor = novoLivro.Autor.Trim();
            novoLivro.Isbn = novoLivro.Isbn.Trim();
            novoLivro.Disponivel = true;

            db.Livros.Add(novoLivro);
            return (novoLivro.Id, true);
        });

        TempData["Sucesso"] = $"Livro \"{novoLivro.Titulo}\" cadastrado com ID #{novoLivro.Id}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("painel/locacoes")]
    [ValidateAntiForgeryToken]
    public IActionResult CriarLocacao([FromForm] CriarLocacaoRequest req)
    {
        var (sucesso, mensagem) = _repo.ExecutarEscrita<(bool Sucesso, string Mensagem)>(db =>
        {
            var livro = db.Livros.FirstOrDefault(l => l.Id == req.IdLivro);
            var cliente = db.Clientes.FirstOrDefault(c => c.Id == req.IdCliente);
            var funcionario = db.Funcionarios.FirstOrDefault(f => f.Id == req.IdFuncionario);

            if (livro is null || cliente is null || funcionario is null)
                return ((false, "Selecione um livro, um cliente e um funcionário válidos."), false);

            if (!funcionario.PodeRegistrarLocacao())
                return ((false, $"Funcionário {funcionario.Nome} está inativo e não pode registrar locação."), false);

            if (!cliente.Ativo)
                return ((false, $"Cliente {cliente.Nome} está inativo no sistema."), false);

            if (cliente.PossuiLocacoesAtrasadas())
                return ((false, $"Cliente {cliente.Nome} possui locação atrasada e está bloqueado."), false);

            if (!livro.EstaDisponivel())
                return ((false, $"O livro \"{livro.Titulo}\" já está emprestado."), false);

            if (!funcionario.AutorizarLocacao(cliente, livro))
                return ((false, "Locação negada pelas regras do domínio."), false);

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
            return ((true, $"Locação #{novaLocacao.Id} registrada: \"{livro.Titulo}\" emprestado para {cliente.Nome}."), true);
        });

        TempData[sucesso ? "Sucesso" : "Erro"] = mensagem;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("painel/locacoes/{id:int}/devolucao")]
    [ValidateAntiForgeryToken]
    public IActionResult DevolverLocacao(int id)
    {
        var (sucesso, mensagem) = _repo.ExecutarEscrita<(bool Sucesso, string Mensagem)>(db =>
        {
            var locacao = db.Locacoes.FirstOrDefault(l => l.Id == id);
            if (locacao is null)
                return ((false, "Locação não encontrada."), false);

            if (locacao.EstaDevolvida())
                return ((false, "Esta locação já foi devolvida."), false);

            locacao.RegistrarDevolucao(DateTime.Today);
            decimal multa = locacao.CalcularMulta(2.50m);

            var livro = db.Livros.FirstOrDefault(l => l.Id == locacao.IdLivro);
            livro?.Devolver();

            string msg = multa > 0
                ? $"Devolução da locação #{locacao.Id} concluída com multa de R$ {multa:F2}."
                : $"Devolução da locação #{locacao.Id} concluída no prazo (sem multa).";

            return ((true, msg), true);
        });

        TempData[sucesso ? "Sucesso" : "Erro"] = mensagem;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("painel/resetar")]
    [ValidateAntiForgeryToken]
    public IActionResult Resetar()
    {
        _repo.ResetarBanco();
        TempData["Sucesso"] = "Banco JSON restaurado para o estado inicial.";
        return RedirectToAction(nameof(Index));
    }
}
