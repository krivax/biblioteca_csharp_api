using Biblioteca.Api.Data;
using Microsoft.AspNetCore.Mvc;

namespace Biblioteca.Api.Controllers;

[ApiController]
public class StatusController : ControllerBase
{
    private readonly BibliotecaRepository _repo;

    public StatusController(BibliotecaRepository repo)
    {
        _repo = repo;
    }

    [HttpGet("api")]
    public IActionResult ObterStatus()
    {
        return Ok(new
        {
            mensagem = "API da Biblioteca funcionando!",
            arquitetura = "ASP.NET Core MVC",
            banco = "Data/banco_dados.json"
        });
    }

    [HttpPost("api/resetar")]
    public IActionResult ResetarBanco()
    {
        _repo.ResetarBanco();
        return Ok(new
        {
            mensagem = "Banco de dados fake restaurado para o estado inicial."
        });
    }
}
