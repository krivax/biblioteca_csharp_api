# API e Painel de Biblioteca em C# (ASP.NET Core MVC)

Projeto acadêmico em **C# (.NET 10)** estruturado no padrão **Model-View-Controller (MVC)**, com persistência em banco de dados fake em JSON (`Data/banco_dados.json`).

## Estrutura de Pastas

```text
biblioteca/
├── Biblioteca.Api.csproj                  # Projeto Web MVC (.NET 10, sem pacotes externos)
├── Program.cs                             # Registro de AddControllersWithViews, JSON e rotas
├── appsettings.json                       # Caminhos do arquivo JSON e do seed inicial
├── Properties/launchSettings.json         # Porta padrão http://localhost:5216
├── Controllers/
│   ├── StatusController.cs                # GET /api e POST /api/resetar
│   ├── LivrosController.cs                # CRUD REST de livros (/api/livros)
│   ├── ClientesController.cs              # CRUD REST e sub-recurso /api/clientes/{id}/locacoes
│   ├── FuncionariosController.cs          # CRUD REST de funcionários (/api/funcionarios)
│   ├── LocacoesController.cs              # Empréstimo, devolução e cálculo de multa
│   └── PainelController.cs                # Controller MVC que entrega a View Razor em /
├── Models/
│   ├── Livro.cs                           # EstaDisponivel(), Emprestar(), Devolver(), Validar()
│   ├── Cliente.cs                         # [JsonIgnore] Locacoes, PossuiLocacoesAtrasadas(), PodeEmprestar()
│   ├── Funcionario.cs                     # PodeRegistrarLocacao(), AutorizarLocacao(cliente, livro)
│   ├── Locacao.cs                         # EstaAtrasada(), DiasDeAtraso(), CalcularMulta(), RegistrarDevolucao()
│   └── ViewModels/
│       ├── ApiDtos.cs                     # ErroResposta, CriarLocacaoRequest, MultaResposta, DevolucaoResposta
│       └── PainelBibliotecaViewModel.cs   # Dados formatados para a View Razor
├── Views/
│   ├── _ViewImports.cshtml
│   ├── _ViewStart.cshtml
│   ├── Shared/_Layout.cshtml
│   └── Painel/Index.cshtml                # Interface HTML conectada ao PainelController
├── Data/
│   ├── BibliotecaDatabase.cs              # Estrutura raiz do JSON
│   ├── BibliotecaRepository.cs            # Leitura, gravação atômica, lock e hidratação
│   ├── banco_dados.json                   # Banco fake vivo (alterado por API e Painel)
│   └── banco_dados.seed.json              # Cópia limpa para restauração
├── wwwroot/css/site.css
├── Biblioteca.Api.http                    # Requisições de teste no VS Code / Rider
├── Biblioteca.Api.insomnia_collection.json # Coleção nativa Insomnia v4
├── Biblioteca.Api.postman_collection.json # Coleção para Postman
└── Explicacao_MVC_Biblioteca_5min.pdf     # Guia visual e roteiro de apresentação (5 min)
```

## Como Executar

```bash
dotnet run
```

A aplicação sobe em `http://localhost:5216`:
- **Painel MVC (Razor View):** `http://localhost:5216/`
- **API REST (JSON):** `http://localhost:5216/api`

Para restaurar os dados iniciais do banco JSON a qualquer momento:
- Clique em **Restaurar banco JSON** no topo do painel web, ou
- Envie `POST http://localhost:5216/api/resetar`.

## Banco de Dados Fake em JSON

O arquivo `Data/banco_dados.json` inicia com:
- **4 livros:** `#1 O Senhor dos Anéis` (disponível), `#2 1984` (emprestado na locação `#1`), `#3 Código Limpo` (disponível) e `#4 Capitães da Areia` (disponível).
- **3 clientes:** `#1 Ana Paula Souza` (ativa, com locação `#1` atrasada), `#2 Bruno Henrique Lima` (ativo, livre) e `#3 Carlos Eduardo Mendes` (inativo).
- **2 funcionários:** `#1 Fernanda Ribeiro` (ativa) e `#2 Marcos Vinicius Costa` (inativo).
- **2 locações:** `#1` (em aberto e em atraso desde `2026-11-24`) e `#2` (já devolvida no prazo).

## Tabela de Endpoints da API

| Método | Rota | Descrição | Sucesso | Erros comuns |
| :--- | :--- | :--- | :--- | :--- |
| `GET` | `/api` | Status do servidor | `200 OK` | — |
| `POST` | `/api/resetar` | Restaura `banco_dados.json` a partir do seed | `200 OK` | — |
| `GET` | `/api/livros` | Lista livros (filtros `autor`, `titulo`, `disponivel`) | `200 OK` | — |
| `GET` | `/api/livros/{id}` | Busca livro por ID | `200 OK` | `404 Not Found` |
| `POST` | `/api/livros` | Cadastra novo livro | `201 Created` (`Location`) | `400 Bad Request` |
| `PUT` | `/api/livros/{id}` | Atualiza dados cadastrais do livro | `200 OK` | `400`, `404` |
| `DELETE` | `/api/livros/{id}` | Remove livro sem locações vinculadas | `204 No Content` | `404`, `409 Conflict` |
| `GET` | `/api/clientes` | Lista clientes (filtros `nome`, `ativo`) | `200 OK` | — |
| `GET` | `/api/clientes/{id}` | Busca cliente por ID | `200 OK` | `404 Not Found` |
| `GET` | `/api/clientes/{id}/locacoes` | Sub-recurso com locações do cliente | `200 OK` | `404 Not Found` |
| `POST` | `/api/clientes` | Cadastra cliente validando CPF único | `201 Created` (`Location`) | `400`, `409 Conflict` |
| `PUT` | `/api/clientes/{id}` | Atualiza cliente | `200 OK` | `400`, `404`, `409` |
| `DELETE` | `/api/clientes/{id}` | Remove cliente sem locações | `204 No Content` | `404`, `409 Conflict` |
| `GET` | `/api/funcionarios` | Lista funcionários (filtros `nome`, `ativo`) | `200 OK` | — |
| `GET` | `/api/funcionarios/{id}` | Busca funcionário por ID | `200 OK` | `404 Not Found` |
| `POST` | `/api/funcionarios` | Cadastra funcionário com matrícula única | `201 Created` | `400`, `409 Conflict` |
| `PUT` | `/api/funcionarios/{id}` | Atualiza funcionário | `200 OK` | `400`, `404`, `409` |
| `DELETE` | `/api/funcionarios/{id}` | Remove funcionário sem locações | `204 No Content` | `404`, `409 Conflict` |
| `GET` | `/api/locacoes` | Lista locações (filtros `atrasadas`, `emAberto`) | `200 OK` | — |
| `GET` | `/api/locacoes/{id}` | Busca locação por ID | `200 OK` | `404 Not Found` |
| `GET` | `/api/locacoes/{id}/multa?valorDiario=2.50` | Calcula atraso e multa pelo Model `Locacao` | `200 OK` | `400`, `404` |
| `POST` | `/api/locacoes` | Registra empréstimo aplicando regras UML | `201 Created` (`Location`) | `400`, `404`, `409 Conflict` |
| `PUT` | `/api/locacoes/{id}/devolucao?valorDiario=2.50` | Registra devolução, calcula multa e libera livro | `200 OK` | `400`, `404`, `409 Conflict` |

### Exemplos de Corpo JSON

**`POST /api/livros`**
```json
{
  "titulo": "Dom Casmurro",
  "autor": "Machado de Assis",
  "isbn": "978-8535902778",
  "anoPublicacao": 1899
}
```

**`POST /api/locacoes`**
```json
{
  "idLivro": 1,
  "idCliente": 2,
  "idFuncionario": 1,
  "prazoDias": 7
}
```

## Material de Apresentação

Veja o arquivo `Explicacao_MVC_Biblioteca_5min.pdf` (e o código-fonte em `docs/explicacao_mvc.html`) para o diagrama de fluxo entre Model, View e Controller, explicação linha a linha e roteiro cronometrado para apresentação de até 5 minutos.
