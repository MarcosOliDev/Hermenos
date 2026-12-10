
using System.Text;
using Hermenos.Data;
using Hermenos.Enums;
using Hermenos.Models;
using Hermenos.Services.Importacao;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace Hermenos.Tests.Services.Importacao;

public sealed class ImportacaoServiceTests
{
	private static async Task<(ImportacaoService Service, HermenosDbContext Context)> CriarServico(
		bool cadastrarEmpresa = true)
	{
		var options = new DbContextOptionsBuilder<HermenosDbContext>()
			.UseInMemoryDatabase(Guid.NewGuid().ToString())
			.ConfigureWarnings(w =>
				w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
			.Options;

		var contexto = new HermenosDbContext(options);

		if (cadastrarEmpresa)
		{
			contexto.Empresas.Add(new Empresa
			{
				IdEmpresa = 1,
				Nome = "Empresa Teste",
				Cnpj = "12345678000190",
				Status = StatusEmpresa.Ativa
			});

			await contexto.SaveChangesAsync();
		}

		var motor = new MotorConciliacao(
			contexto,
			Mock.Of<ILogger<MotorConciliacao>>());

		var service = new ImportacaoService(
			contexto,
			motor,
			Mock.Of<ILogger<ImportacaoService>>());

		return (service, contexto);
	}

	private static MemoryStream CriarStream(string conteudo)
	{
		return new MemoryStream(Encoding.UTF8.GetBytes(conteudo));
	}

	private const string ChaveValida =
		"12345678901234567890123456789012345678901234";

	[Fact]
	public async Task ImportarAsync_DeveRecusarEmpresaInexistente()
	{
		var (service, contexto) = await CriarServico(cadastrarEmpresa: false);

		await using (contexto)
		await using (var stream = CriarStream("numero;valor\n123;100"))
		{
			var resultado = await service.ImportarAsync(
				99,
				new DateOnly(2026, 10, 15),
				"dados.csv",
				stream);

			Assert.False(resultado.Sucesso);
			Assert.Contains(resultado.Mensagens,
				mensagem => mensagem.Contains("Empresa não encontrada"));

			Assert.Empty(await contexto.LotesImportacao.ToListAsync());
		}
	}

	[Fact]
	public async Task ImportarAsync_DeveRecusarFormatoNaoSuportado()
	{
		var (service, contexto) = await CriarServico();

		await using (contexto)
		await using (var stream = CriarStream("conteudo"))
		{
			var resultado = await service.ImportarAsync(
				1,
				new DateOnly(2026, 10, 15),
				"arquivo.pdf",
				stream);

			Assert.False(resultado.Sucesso);
			Assert.Contains(resultado.Mensagens,
				mensagem => mensagem.Contains("Formato não suportado"));

			Assert.Empty(await contexto.LotesImportacao.ToListAsync());
		}
	}

	[Fact]
	public async Task ImportarAsync_DeveRecusarPlanilhaExcel()
	{
		var (service, contexto) = await CriarServico();

		await using (contexto)
		await using (var stream = CriarStream("conteudo"))
		{
			var resultado = await service.ImportarAsync(
				1,
				new DateOnly(2026, 10, 15),
				"dados.xlsx",
				stream);

			Assert.False(resultado.Sucesso);
			Assert.Contains(resultado.Mensagens,
				mensagem => mensagem.Contains("Planilhas Excel ainda não são lidas"));

			Assert.Empty(await contexto.LotesImportacao.ToListAsync());
		}
	}

	[Fact]
	public async Task ImportarAsync_DeveImportarArquivoCsvComSucesso()
	{
		var (service, contexto) = await CriarServico();

		await using (contexto)
		await using (var stream = CriarStream("""
            numero;fornecedor;emissao;valor;quantidade;situacao
            1001;Fornecedor Teste;2026-10-15;150.50;3;Ativo
            """))
		{
			var resultado = await service.ImportarAsync(
				1,
				new DateOnly(2026, 10, 15),
				"registros.csv",
				stream);

			var lote = await contexto.LotesImportacao.SingleAsync();
			var documento = await contexto.DocumentosFiscais.SingleAsync();
			var registro = await contexto.RegistrosERP.SingleAsync();

			Assert.True(resultado.Sucesso);

			Assert.Equal(StatusLoteImportacao.Concluido, lote.Status);
			Assert.Equal(1, lote.RegistrosEncontrados);
			Assert.Equal(1, lote.RegistrosValidos);
			Assert.Equal(0, lote.RegistrosRejeitados);

			Assert.Equal("1001", documento.Numero);
			Assert.Equal(DocumentoFiscal.TipoSomenteErp, documento.Tipo);
			Assert.Equal(150.50m, registro.ValorDocumento);
			Assert.Equal(3m, registro.QuantidadeItens);

			Assert.Single(await contexto.Conciliacoes.ToListAsync());
		}
	}

	[Fact]
	public async Task ImportarAsync_DeveImportarArquivoXmlComSucesso()
	{
		var (service, contexto) = await CriarServico();

		var xml = $"""
        <nfeProc>
            <infNFe Id="NFe{ChaveValida}">
                <ide>
                    <nNF>1001</nNF>
                    <mod>55</mod>
                    <dhEmi>2026-10-15T10:30:00-03:00</dhEmi>
                </ide>
                <emit>
                    <CNPJ>98765432000110</CNPJ>
                    <xNome>Fornecedor Teste</xNome>
                </emit>
                <dest>
                    <CNPJ>12345678000190</CNPJ>
                    <xNome>Empresa Teste</xNome>
                </dest>
                <det nItem="1">
                    <prod><cProd>001</cProd></prod>
                </det>
                <total>
                    <ICMSTot><vNF>150.50</vNF></ICMSTot>
                </total>
            </infNFe>
        </nfeProc>
        """;

		await using (contexto)
		await using (var stream = CriarStream(xml))
		{
			var resultado = await service.ImportarAsync(
				1,
				new DateOnly(2026, 10, 15),
				"notas.xml",
				stream);

			var lote = await contexto.LotesImportacao.SingleAsync();
			var documento = await contexto.DocumentosFiscais.SingleAsync();
			var fornecedor = await contexto.Fornecedores.SingleAsync();

			Assert.True(resultado.Sucesso);

			Assert.Equal(StatusLoteImportacao.Concluido, lote.Status);
			Assert.Equal("XML", lote.Formato);

			Assert.Equal("1001", documento.Numero);
			Assert.Equal(ChaveValida, documento.ChaveAcesso);
			Assert.Equal(150.50m, documento.ValorDocumento);

			Assert.Equal("Fornecedor Teste", fornecedor.NomeRazaoSocial);
			Assert.Equal("98.765.432/0001-10", fornecedor.DocumentoFiscal);
		}
	}

	[Fact]
	public async Task ImportarAsync_DeveMarcarLoteComFalhaQuandoCsvForInvalido()
	{
		var (service, contexto) = await CriarServico();

		await using (contexto)
		await using (var stream = CriarStream("""
            fornecedor;valor
            Fornecedor Teste;150.00
            """))
		{
			var resultado = await service.ImportarAsync(
				1,
				new DateOnly(2026, 10, 15),
				"invalido.csv",
				stream);

			var lote = await contexto.LotesImportacao.SingleAsync();

			Assert.False(resultado.Sucesso);
			Assert.Equal(
				StatusLoteImportacao.FalhaNoProcessamento,
				lote.Status);

			Assert.Equal(1, lote.RegistrosEncontrados);
			Assert.Equal(1, lote.RegistrosRejeitados);
			Assert.Empty(await contexto.DocumentosFiscais.ToListAsync());
		}
	}

	[Fact]
	public async Task ImportarAsync_DeveNormalizarCompetenciaDoLote()
	{
		var (service, contexto) = await CriarServico();

		await using (contexto)
		await using (var stream = CriarStream("""
            numero;valor
            1001;100.00
            """))
		{
			await service.ImportarAsync(
				1,
				new DateOnly(2026, 10, 25),
				"registros.csv",
				stream);

			var lote = await contexto.LotesImportacao.SingleAsync();

			Assert.Equal(new DateOnly(2026, 10, 1), lote.Competencia);
		}
	}
	[Fact]
	public async Task ImportarAsync_DeveIdentificarXmlJaImportado()
	{
		var (service, contexto) = await CriarServico();

		var xml = $"""
    <nfeProc>
        <infNFe Id="NFe{ChaveValida}">
            <ide>
                <nNF>1001</nNF>
                <mod>55</mod>
                <dhEmi>2026-10-15T10:30:00-03:00</dhEmi>
            </ide>
            <emit>
                <CNPJ>98765432000110</CNPJ>
                <xNome>Fornecedor Teste</xNome>
            </emit>
            <dest>
                <CNPJ>12345678000190</CNPJ>
                <xNome>Empresa Teste</xNome>
            </dest>
            <det nItem="1">
                <prod><cProd>001</cProd></prod>
            </det>
            <total>
                <ICMSTot><vNF>150.50</vNF></ICMSTot>
            </total>
        </infNFe>
    </nfeProc>
    """;

		await using (contexto)
		{
			await using (var primeiro = CriarStream(xml))
			{
				var resultado = await service.ImportarAsync(
					1, new DateOnly(2026, 10, 15), "nota.xml", primeiro);

				Assert.True(resultado.Sucesso);
			}

			await using (var segundo = CriarStream(xml))
			{
				var resultado = await service.ImportarAsync(
					1, new DateOnly(2026, 10, 15), "nota.xml", segundo);

				Assert.True(resultado.Sucesso);
				Assert.Equal(1, resultado.Duplicados);
				Assert.Equal(0, resultado.Validos);
			}

			Assert.Single(await contexto.DocumentosFiscais.ToListAsync());
			Assert.Equal(2, await contexto.LotesImportacao.CountAsync());
		}
	}
	[Fact]
	public async Task ImportarAsync_DeveIdentificarRegistroErpDuplicado()
	{
		var (service, contexto) = await CriarServico();

		const string csv = """
    numero;fornecedor;emissao;valor;quantidade;situacao
    1001;Fornecedor Teste;2026-10-15;150.50;3;Ativo
    """;

		await using (contexto)
		{
			await using (var primeiro = CriarStream(csv))
			{
				var resultado = await service.ImportarAsync(
					1, new DateOnly(2026, 10, 15), "registros.csv", primeiro);

				Assert.True(resultado.Sucesso);
			}

			await using (var segundo = CriarStream(csv))
			{
				var resultado = await service.ImportarAsync(
					1, new DateOnly(2026, 10, 15), "registros.csv", segundo);

				Assert.True(resultado.Sucesso);
				Assert.Equal(1, resultado.Duplicados);
				Assert.Equal(0, resultado.Validos);
			}

			var lote = await contexto.LotesImportacao
				.OrderByDescending(l => l.LoteImpId)
				.FirstAsync();

			Assert.Equal(
				StatusLoteImportacao.ConcluidoComAlertas,
				lote.Status);

			Assert.Equal(2, await contexto.RegistrosERP.CountAsync());
			Assert.Single(await contexto.DocumentosFiscais.ToListAsync());
		}
	}
	[Fact]
	public async Task ImportarAsync_DeveRejeitarChaveRegistradaEmOutraEmpresa()
	{
		var (service, contexto) = await CriarServico();

		contexto.Empresas.Add(new Empresa
		{
			IdEmpresa = 2,
			Nome = "Segunda Empresa",
			Cnpj = "11222333000181",
			Status = StatusEmpresa.Ativa
		});

		contexto.DocumentosFiscais.Add(new DocumentoFiscal
		{
			EmpresaId = 2,
			Numero = "1001",
			Tipo = "NF-e",
			ChaveAcesso = ChaveValida,
			DataEmissao = new DateTime(2026, 10, 15),
			ValorDocumento = 150.50m,
			Status = StatusDocumento.AguardandoConciliacao
		});

		await contexto.SaveChangesAsync();

		var xml = $"""
    <nfeProc>
        <infNFe Id="NFe{ChaveValida}">
            <ide>
                <nNF>1001</nNF>
                <mod>55</mod>
                <dhEmi>2026-10-15T10:30:00-03:00</dhEmi>
            </ide>
            <emit>
                <CNPJ>98765432000110</CNPJ>
                <xNome>Fornecedor Teste</xNome>
            </emit>
            <dest>
                <CNPJ>12345678000190</CNPJ>
                <xNome>Empresa Teste</xNome>
            </dest>
            <det nItem="1">
                <prod><cProd>001</cProd></prod>
            </det>
            <total>
                <ICMSTot><vNF>150.50</vNF></ICMSTot>
            </total>
        </infNFe>
    </nfeProc>
    """;

		await using (contexto)
		await using (var stream = CriarStream(xml))
		{
			var resultado = await service.ImportarAsync(
				1, new DateOnly(2026, 10, 15), "nota.xml", stream);

			Assert.False(resultado.Sucesso);
			Assert.Equal(1, resultado.Rejeitados);

			var documento = await contexto.DocumentosFiscais.SingleAsync();

			Assert.Equal(2, documento.EmpresaId);
			Assert.Equal(ChaveValida, documento.ChaveAcesso);
		}
	}
	[Fact]
	public async Task ImportarAsync_DeveLimitarNomeEExtrairApenasArquivo()
	{
		var (service, contexto) = await CriarServico();

		var nomeArquivo = new string('A', 300) + ".csv";

		await using (contexto)
		await using (var stream = CriarStream("""
        numero;valor
        1001;100.00
        """))
		{
			var resultado = await service.ImportarAsync(
				1,
				new DateOnly(2026, 10, 15),
				@"C:\Arquivos\Importacoes\" + nomeArquivo,
				stream);

			Assert.False(resultado.Sucesso);
			Assert.Equal("Recusado", resultado.Situacao);

			Assert.Empty(await contexto.LotesImportacao.ToListAsync());
		}
	}
	[Fact]
	public async Task ImportarAsync_DeveCancelarDocumentoPorEventoXml()
	{
		var (service, contexto) = await CriarServico();

		contexto.DocumentosFiscais.Add(new DocumentoFiscal
		{
			EmpresaId = 1,
			Numero = "1001",
			Tipo = "NF-e",
			ChaveAcesso = ChaveValida,
			DataEmissao = new DateTime(2026, 10, 15),
			ValorDocumento = 150.50m,
			Status = StatusDocumento.AguardandoConciliacao
		});

		await contexto.SaveChangesAsync();

		var xml = $"""
    <procEventoNFe>
        <evento>
            <infEvento>
                <chNFe>{ChaveValida}</chNFe>
                <tpEvento>110111</tpEvento>
            </infEvento>
        </evento>
    </procEventoNFe>
    """;

		await using (contexto)
		await using (var stream = CriarStream(xml))
		{
			var resultado = await service.ImportarAsync(
				1,
				new DateOnly(2026, 10, 15),
				"cancelamento.xml",
				stream);

			var documento = await contexto.DocumentosFiscais.SingleAsync();

			Assert.True(resultado.Sucesso);
			Assert.Equal(1, resultado.Encontrados);
			Assert.Equal(1, resultado.Validos);
			Assert.Equal(StatusDocumento.Cancelado, documento.Status);
			Assert.Single(await contexto.DocumentosFiscais.ToListAsync());
		}
	}
	[Fact]
	public async Task ImportarAsync_DeveRejeitarCancelamentoSemNfeCadastrada()
	{
		var (service, contexto) = await CriarServico();

		var xml = $"""
    <procEventoNFe>
        <evento>
            <infEvento>
                <chNFe>{ChaveValida}</chNFe>
                <tpEvento>110111</tpEvento>
            </infEvento>
        </evento>
    </procEventoNFe>
    """;

		await using (contexto)
		await using (var stream = CriarStream(xml))
		{
			var resultado = await service.ImportarAsync(
				1,
				new DateOnly(2026, 10, 15),
				"cancelamento.xml",
				stream);

			var lote = await contexto.LotesImportacao.SingleAsync();

			Assert.False(resultado.Sucesso);
			Assert.Equal(1, resultado.Encontrados);
			Assert.Equal(1, resultado.Rejeitados);

			Assert.Equal(
				StatusLoteImportacao.FalhaNoProcessamento,
				lote.Status);

			Assert.Contains(resultado.Mensagens,
				mensagem => mensagem.Contains("sem NF-e registrada"));

			Assert.Empty(await contexto.DocumentosFiscais.ToListAsync());
		}
	}
}
