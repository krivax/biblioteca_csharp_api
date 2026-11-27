using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Biblioteca.Api.Data;

public class BibliotecaRepository
{
    private readonly object _lock = new();
    private readonly string _caminhoArquivo;
    private readonly string _caminhoSeed;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public BibliotecaRepository(IWebHostEnvironment env, IConfiguration configuration)
    {
        string caminhoConfigurado = configuration["BancoDados:CaminhoArquivo"] ?? "Data/banco_dados.json";
        string seedConfigurado = configuration["BancoDados:CaminhoSeed"] ?? "Data/banco_dados.seed.json";

        _caminhoArquivo = Path.IsPathRooted(caminhoConfigurado)
            ? caminhoConfigurado
            : Path.Combine(env.ContentRootPath, caminhoConfigurado);

        _caminhoSeed = Path.IsPathRooted(seedConfigurado)
            ? seedConfigurado
            : Path.Combine(env.ContentRootPath, seedConfigurado);
    }

    public BibliotecaDatabase ObterBanco()
    {
        lock (_lock)
        {
            return CarregarInterno();
        }
    }

    public T ExecutarLeitura<T>(Func<BibliotecaDatabase, T> operacao)
    {
        lock (_lock)
        {
            BibliotecaDatabase db = CarregarInterno();
            return operacao(db);
        }
    }

    public T ExecutarEscrita<T>(Func<BibliotecaDatabase, (T Resultado, bool Salvar)> operacao)
    {
        lock (_lock)
        {
            BibliotecaDatabase db = CarregarInterno();
            var (resultado, salvar) = operacao(db);

            if (salvar)
                SalvarInterno(db);

            return resultado;
        }
    }

    public void Salvar(BibliotecaDatabase db)
    {
        lock (_lock)
        {
            SalvarInterno(db);
        }
    }

    public void ResetarBanco()
    {
        lock (_lock)
        {
            string? diretorio = Path.GetDirectoryName(_caminhoArquivo);
            if (!string.IsNullOrEmpty(diretorio))
                Directory.CreateDirectory(diretorio);

            if (File.Exists(_caminhoSeed))
            {
                File.Copy(_caminhoSeed, _caminhoArquivo, overwrite: true);
                return;
            }

            SalvarInterno(new BibliotecaDatabase());
        }
    }

    public int ProximoId(IEnumerable<int> ids) => ids.Any() ? ids.Max() + 1 : 1;

    private BibliotecaDatabase CarregarInterno()
    {
        string? diretorio = Path.GetDirectoryName(_caminhoArquivo);
        if (!string.IsNullOrEmpty(diretorio))
            Directory.CreateDirectory(diretorio);

        if (!File.Exists(_caminhoArquivo))
        {
            if (File.Exists(_caminhoSeed))
                File.Copy(_caminhoSeed, _caminhoArquivo, overwrite: true);
            else
                SalvarInterno(new BibliotecaDatabase());
        }

        string json = File.ReadAllText(_caminhoArquivo, Encoding.UTF8);
        BibliotecaDatabase db = JsonSerializer.Deserialize<BibliotecaDatabase>(json, JsonOptions)
            ?? new BibliotecaDatabase();

        // Como Cliente.Locacoes usa [JsonIgnore], hidratamos os vínculos em memória
        // para que Cliente.PossuiLocacoesAtrasadas() reflita o estado atual do JSON.
        foreach (var cliente in db.Clientes)
        {
            cliente.Locacoes = db.Locacoes
                .Where(l => l.IdCliente == cliente.Id)
                .ToList();
        }

        return db;
    }

    private void SalvarInterno(BibliotecaDatabase db)
    {
        string json = JsonSerializer.Serialize(db, JsonOptions);
        string arquivoTemp = $"{_caminhoArquivo}.tmp";
        File.WriteAllText(arquivoTemp, json, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        File.Move(arquivoTemp, _caminhoArquivo, overwrite: true);
    }
}
