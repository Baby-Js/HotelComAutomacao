# Hotel Manager — gestão hoteleira com automação de testes

Projeto de estudo em C# para praticar orientação a objetos, persistência de dados e testes de integração.

## Funcionalidades

- Gestão de hóspedes e quartos
- Gerenciamento de reservas
- Registro de pagamentos
- Relatórios por interface de console

## Tecnologias

C# · .NET 9 · MySQL (MySql.Data) · NUnit

## Estrutura

| Arquivos | Responsabilidade |
| --- | --- |
| Program.cs e *View.cs | Interface de console |
| Hospede.cs, Quarto.cs, Reserva.cs, Pagamento.cs | Modelos do domínio |
| Database.cs | Acesso ao banco |
| ReservaService.cs e PagamentoService.cs | Regras de negócio |
| UnitTest1.cs | Testes de integração |

## Configuração e execução

Requisitos: SDK .NET 9 e servidor MySQL. Crie um banco local dedicado com o esquema esperado pelo código e ajuste a conexão antes de executar. Não inclua senhas reais no repositório.

```bash
dotnet restore HotelManager.sln
dotnet run --project HotelManager.csproj
```

## Testes automatizados

A suíte NUnit contém cenários de integração de hóspedes, quartos e reservas.

> **Atenção:** os testes limpam tabelas do banco antes e depois da execução. Configure um banco exclusivo para testes, nunca um banco com dados reais.

Após configurar o ambiente, a execução dos testes pode ser tentada com:

```bash
dotnet test HotelManager.Tests.csproj
```

Projeto acadêmico: a compilação, o esquema do banco e a execução dos testes ainda precisam ser validados no ambiente local.
