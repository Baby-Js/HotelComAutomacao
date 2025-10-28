using HotelManager.Data;
using HotelManager.Models;
using HotelManager.Services;
using MySql.Data.MySqlClient;


namespace HotelManager.Tests
{
    [TestFixture]
    public class IntegrationTests
    {
        // !!! IMPORTANTE: Use EXATAMENTO a mesma string de conexão do seu projeto principal !!!
        // Recomenda-se usar um banco de dados de TESTE, pois ele será LIMPO.
        private const string connectionString = "Server=127.0.0.1;Database=hotelmanager_db;Uid=root;Pwd=;";

        [SetUp]
        [TearDown]
        public void CleanDatabase()
        {
            // Este método RODA ANTES E DEPOIS de cada teste
            // Isso garante que cada teste comece com o banco limpo e não interfira nos outros
            using (var conn = new MySqlConnection(connectionString))
            {
                conn.Open();
                var query = @"
                    SET FOREIGN_KEY_CHECKS = 0;
                    TRUNCATE TABLE Pagamentos;
                    TRUNCATE TABLE Reservas;
                    TRUNCATE TABLE Hospedes;
                    TRUNCATE TABLE Quartos;
                    TRUNCATE TABLE TipoDeQuarto;
                    SET FOREIGN_KEY_CHECKS = 1;
                ";
                using (var cmd = new MySqlCommand(query, conn))
                {
                    cmd.ExecuteNonQuery();
                }
            }
        }
        [Test]
        public void CT001_CadastrarHospede_DeveSalvarEListarCorretamente()
        {
            // Arrange
            var hospede = new Hospede
            {
                NomeCompleto = "Ana Maria Silva",
                Documento = "111.222.333-44",
                Email = "ana.silva@email.com",
                Telefone = "(11) 98765-4321"
            };

            // Act
            int hospedeId = Database.AddHospede(hospede);
            var hospedesListados = Database.GetAllHospedes();

            // Assert
            Assert.That(hospedeId, Is.GreaterThan(0));
            Assert.That(hospedesListados, Is.Not.Null);
            Assert.That(hospedesListados.Count, Is.EqualTo(1));
            Assert.That(hospedesListados[0].NomeCompleto, Is.EqualTo("Ana Maria Silva"));
            Assert.That(hospedesListados[0].Documento, Is.EqualTo("111.222.333-44"));
        }

        // Caso de Teste 002: Gestão de Quartos
        [Test]
        public void CT002_CadastrarTipoEQuarto_DeveListarComJoinCorretamente()
        {
            // Arrange
            var tipo = new TipoDeQuarto
            {
                NomeTipo = "Deluxe",
                Descricao = "Quarto com vista mar",
                CapacidadeMaxima = 2,
                PrecoDiaria = 350.50m
            };
            int tipoId = Database.AddTipoQuarto(tipo);

            var quarto = new Quarto
            {
                TipoQuartoID = tipoId,
                NumeroQuarto = "201-A",
                Status = QuartoStatus.Disponível
            };

            // Act
            int quartoId = Database.AddQuarto(quarto);
            var quartosListados = Database.GetAllQuartos();

            // Assert
            Assert.That(quartoId, Is.GreaterThan(0));
            Assert.That(quartosListados, Has.Count.EqualTo(1));
            Assert.That(quartosListados[0].NumeroQuarto, Is.EqualTo("201-A"));
            Assert.That(quartosListados[0].Status, Is.EqualTo(QuartoStatus.Disponível));
            Assert.That(quartosListados[0].TipoQuarto, Is.Not.Null); // Testa o JOIN
            Assert.That(quartosListados[0].TipoQuarto?.NomeTipo, Is.EqualTo("Deluxe"));
            Assert.That(quartosListados[0].TipoQuarto?.PrecoDiaria, Is.EqualTo(350.50m));
        }

        // Função auxiliar para popular o banco para testes de reserva
        private (int hospedeId, int quartoId) SetupHospedeEQuarto()
        {
            var hospedeId = Database.AddHospede(new Hospede { NomeCompleto = "Hospede Teste", Documento = "123", Email = "h@t.com" });
            var tipoId = Database.AddTipoQuarto(new TipoDeQuarto { NomeTipo = "Standard", CapacidadeMaxima = 2, PrecoDiaria = 150.00m });
            var quartoId = Database.AddQuarto(new Quarto { TipoQuartoID = tipoId, NumeroQuarto = "101", Status = QuartoStatus.Disponível });
            return (hospedeId, quartoId);
        }

        // Caso de Teste 003: Fluxo de Reserva (Happy Path)
        [Test]
        public void CT003_CriarReservaEPagamentoIntegral_DeveConfirmarReserva()
        {
            // Arrange
            var (hospedeId, quartoId) = SetupHospedeEQuarto(); // Preco 150/dia
            var dataEntrada = DateTime.Today.AddDays(3);
            var dataSaida = DateTime.Today.AddDays(5); // 2 diárias -> Total R$ 300,00

            // Act (Parte 1: Criar Reserva)
            var reserva = ReservaService.CriarReserva(hospedeId, quartoId, dataEntrada, dataSaida);

            // Assert (Parte 1)
            Assert.That(reserva, Is.Not.Null);
            Assert.That(reserva.ValorTotalReserva, Is.EqualTo(300.00m));
            Assert.That(reserva.StatusReserva, Is.EqualTo(ReservaStatus.Pendente));

            // Act (Parte 2: Pagar)
            // O serviço de pagamento deve escrever no console, mas podemos ignorar isso
            PagamentoService.RegistrarPagamento(reserva.ReservaID, 300.00m, "Cartão de Crédito");

            // Assert (Parte 2: Verificar Status)
            var reservaAtualizada = Database.GetReservaById(reserva.ReservaID);
            Assert.That(reservaAtualizada, Is.Not.Null); // Garante que não é nulo
            Assert.That(reservaAtualizada!.StatusReserva, Is.EqualTo(ReservaStatus.Confirmada));
        }

        // Caso de Teste 004: Lógica de Disponibilidade (Conflict Path)
        [Test]
        public void CT004_CriarReservaConflitante_DeveLancarExcecao()
        {
            // Arrange
            var (hospedeId, quartoId) = SetupHospedeEQuarto();
            var dataEntrada = DateTime.Today.AddDays(10);
            var dataSaida = DateTime.Today.AddDays(15);

            // Cria a primeira reserva (que causará o conflito)
            ReservaService.CriarReserva(hospedeId, quartoId, dataEntrada, dataSaida);

            // Act
            // Tenta criar uma segunda reserva *sobrepondo* as datas (começa 1 dia antes de terminar a outra)
            var dataEntradaConflito = DateTime.Today.AddDays(14);
            var dataSaidaConflito = DateTime.Today.AddDays(16);

            // Assert
            var ex = Assert.Throws<Exception>(() =>
            {
                ReservaService.CriarReserva(hospedeId, quartoId, dataEntradaConflito, dataSaidaConflito);
            });

            Assert.That(ex?.Message, Is.EqualTo("O quarto não está disponível para as datas selecionadas."));
        }

        // Caso de Teste 005: Lógica de Pagamento Parcial
        [Test]
        public void CT005_RegistrarPagamentoParcial_DeveManterReservaPendente()
        {
            // Arrange
            var (hospedeId, quartoId) = SetupHospedeEQuarto(); // Preco 150/dia
            var dataEntrada = DateTime.Today.AddDays(3);
            var dataSaida = DateTime.Today.AddDays(5); // Total R$ 300,00
            var reserva = ReservaService.CriarReserva(hospedeId, quartoId, dataEntrada, dataSaida);

            // Act
            PagamentoService.RegistrarPagamento(reserva.ReservaID, 100.00m, "PIX");

            // Assert
            var reservaAtualizada = Database.GetReservaById(reserva.ReservaID);
            Assert.That(reservaAtualizada?.StatusReserva, Is.EqualTo(ReservaStatus.Pendente)); // Ainda pendente
            var pagamentos = Database.GetPagamentosByReserva(reserva.ReservaID);

            Assert.That(pagamentos, Has.Count.EqualTo(1));
            Assert.That(pagamentos[0].ValorPago, Is.EqualTo(100.00m));
        }

        // Caso de Teste 006: Relatórios
        [Test]
        public void CT006_GetRelatorioOcupacao_DeveRetornarReservaAtiva()
        {
            // Arrange
            var (hospedeId, quartoId) = SetupHospedeEQuarto();
            var hospede = Database.GetAllHospedes()[0]; // Pega o hospede que foi criado
            var quarto = Database.GetAllQuartos()[0]; // Pega o quarto que foi criado

            var dataBusca = DateTime.Today.AddDays(5);
            // Cria uma reserva que esteja ATIVA na dataBusca (começa antes, termina depois)
            ReservaService.CriarReserva(hospedeId, quartoId, dataBusca.AddDays(-1), dataBusca.AddDays(2));

            // Act
            var relatorioDataAtiva = Database.GetRelatorioOcupacao(dataBusca);
            var relatorioDataInativa = Database.GetRelatorioOcupacao(DateTime.Today.AddYears(-1));

            // Assert
            Assert.That(relatorioDataAtiva, Has.Count.EqualTo(1));
            Assert.That(relatorioDataAtiva[0].Hospede.NomeCompleto, Is.EqualTo(hospede.NomeCompleto));
            Assert.That(relatorioDataAtiva[0].Quarto.NumeroQuarto, Is.EqualTo(quarto.NumeroQuarto));

            Assert.That(relatorioDataInativa, Is.Empty);
        }
    }
}