
using Hermenos.Data;
using Hermenos.Enums;
using Hermenos.Models;
using Hermenos.Services.Importacao;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace Hermenos.Tests.Services.Importacao;

public sealed class MotorConciliacaoTests
{
	private static (MotorConciliacao Motor, HermenosDbContext Contexto) CriarServico(
		bool importarXml = true,
		bool importarErp = true)
	{
		var options = new DbContextOptionsBuilder<HermenosDbContext>()
			.UseInMemoryDatabase(Guid.NewGuid().ToString())
			.Options;

		var contexto = new HermenosDbContext(options);

		contexto.Empresas.Add(new Empresa
		{
			IdEmpresa = 1,
			Nome = "Empresa Teste",
			Cnpj = "12345678000190",
			Status = StatusEmpresa.Ativa
		});

		if (importarXml)
		{
			contexto.LotesImportacao.Add(new LoteImportacao
			{
				IdEmpresa = 1,
				Competencia = new DateOnly(2026, 10, 1),
				NomeArquivo = "notas.xml",
				Formato = "XML",
				Origem = "Teste",
				RecebidoEm = DateTimeOffset.UtcNow,
				Status = StatusLoteImportacao.Concluido
			});
		}

		if (importarErp)
		{
			contexto.LotesImportacao.Add(new LoteImportacao
			{
				IdEmpresa = 1,
				Competencia = new DateOnly(2026, 10, 1),
				NomeArquivo = "registros.json",
				Formato = "JSON",
				Origem = "Teste",
				RecebidoEm = DateTimeOffset.UtcNow,
				Status = StatusLoteImportacao.Concluido
			});
		}

		contexto.DocumentosFiscais.Add(new DocumentoFiscal
		{
			Id = 1,
			EmpresaId = 1,
			Numero = "1001",
			Tipo = "NF-e",
			DataEmissao = new DateTime(2026, 10, 15),
			ValorDocumento = 100m,
			QuantidadeItens = 2m,
			Status = StatusDocumento.AguardandoConciliacao
		});

		contexto.SaveChanges();

		var motor = new MotorConciliacao(
			contexto,
			Mock.Of<ILogger<MotorConciliacao>>());

		return (motor, contexto);
	}

	private static RegistroERP CriarRegistro(
		int id = 1,
		decimal? valor = 100m,
		decimal? quantidade = 2m,
		StatusDocumento status = StatusDocumento.AguardandoConciliacao,
		int documentoId = 1)
	{
		return new RegistroERP
		{
			RegERPId = id,
			EmpresaId = 1,
			DocumentoFiscalId = documentoId,
			NumeroDocumento = "1001",
			Fornecedor = "Fornecedor Teste",
			DataEmissao = new DateTime(2026, 10, 15),
			ValorDocumento = valor,
			QuantidadeItens = quantidade,
			Status = status
		};
	}

	[Fact]
	public async Task ExecutarAsync_DeveConciliarDocumentoSemDivergencias()
	{
		var (motor, contexto) = CriarServico();

		await using (contexto)
		{
			contexto.RegistrosERP.Add(CriarRegistro());
			await contexto.SaveChangesAsync();

			await motor.ExecutarAsync(1, CancellationToken.None);

			var documento = await contexto.DocumentosFiscais.SingleAsync();
			var conciliacao = await contexto.Conciliacoes.SingleAsync();

			Assert.Equal(StatusDocumento.Conciliado, documento.Status);
			Assert.Equal(StatusDocumento.Conciliado, conciliacao.Status);
			Assert.Equal("Valor, quantidade e situação conferem entre XML e ERP",
				conciliacao.RegraAplicada);
			Assert.Empty(await contexto.Divergencias.ToListAsync());
		}
	}

	[Fact]
	public async Task ExecutarAsync_DeveIdentificarDiferencasDeValorEQuantidade()
	{
		var (motor, contexto) = CriarServico();

		await using (contexto)
		{
			contexto.RegistrosERP.Add(CriarRegistro(valor: 90m, quantidade: 3m));
			await contexto.SaveChangesAsync();

			await motor.ExecutarAsync(1, CancellationToken.None);

			var documento = await contexto.DocumentosFiscais.SingleAsync();
			var divergencias = await contexto.Divergencias.ToListAsync();

			Assert.Equal(StatusDocumento.Divergente, documento.Status);
			Assert.Equal(2, divergencias.Count);

			Assert.Contains(divergencias,
				d => d.Categoria == MotorConciliacao.CategoriaValor);

			Assert.Contains(divergencias,
				d => d.Categoria == MotorConciliacao.CategoriaQuantidade);

			Assert.All(divergencias,
				d => Assert.Equal(StatusDivergencia.Pendente, d.Status));
		}
	}

	[Fact]
	public async Task ExecutarAsync_DeveIdentificarPossivelDuplicidade()
	{
		var (motor, contexto) = CriarServico();

		await using (contexto)
		{
			contexto.RegistrosERP.AddRange(
				CriarRegistro(id: 1),
				CriarRegistro(id: 2));

			await contexto.SaveChangesAsync();

			await motor.ExecutarAsync(1, CancellationToken.None);

			var divergencia = await contexto.Divergencias.SingleAsync();

			Assert.Equal(
				MotorConciliacao.CategoriaDuplicidade,
				divergencia.Categoria);

			Assert.Equal("1 ocorrência", divergencia.ValorFonteXml);
			Assert.Equal("2 registros no ERP", divergencia.ValorFonteERP);
		}
	}

	[Fact]
	public async Task ExecutarAsync_DeveIdentificarDocumentoAusenteNoErp()
	{
		var (motor, contexto) = CriarServico(importarXml: true, importarErp: true);

		await using (contexto)
		{
			await motor.ExecutarAsync(1, CancellationToken.None);

			var divergencia = await contexto.Divergencias.SingleAsync();

			Assert.Equal(
				MotorConciliacao.CategoriaAusente,
				divergencia.Categoria);

			Assert.Equal("Localizado no XML", divergencia.ValorFonteXml);
			Assert.Equal("Não localizado", divergencia.ValorFonteERP);
		}
	}

	[Fact]
	public async Task ExecutarAsync_DeveAguardarQuandoOutraFonteNaoFoiImportada()
	{
		var (motor, contexto) = CriarServico(importarXml: true, importarErp: false);

		await using (contexto)
		{
			await motor.ExecutarAsync(1, CancellationToken.None);

			var documento = await contexto.DocumentosFiscais.SingleAsync();
			var conciliacao = await contexto.Conciliacoes.SingleAsync();

			Assert.Equal(
				StatusDocumento.AguardandoConciliacao,
				documento.Status);

			Assert.Equal(
				"Aguardando a outra fonte de dados",
				conciliacao.RegraAplicada);

			Assert.Empty(await contexto.Divergencias.ToListAsync());
		}
	}

	[Fact]
	public async Task ExecutarAsync_DeveIdentificarDocumentoAusenteNoXml()
	{
		var (motor, contexto) = CriarServico(importarXml: true, importarErp: true);

		await using (contexto)
		{
			contexto.DocumentosFiscais.Add(new DocumentoFiscal
			{
				Id = 2,
				EmpresaId = 1,
				Numero = "1002",
				Tipo = DocumentoFiscal.TipoSomenteErp,
				DataEmissao = new DateTime(2026, 10, 15),
				Status = StatusDocumento.AguardandoConciliacao
			});

			contexto.RegistrosERP.Add(CriarRegistro(id: 2, documentoId: 2));

			await contexto.SaveChangesAsync();

			await motor.ExecutarAsync(1, CancellationToken.None);

			var divergencia = await contexto.Divergencias.SingleAsync(
				d => d.IdDocumentoFiscal == 2);

			Assert.Equal(
				MotorConciliacao.CategoriaAusente,
				divergencia.Categoria);

			Assert.Equal("Não localizado", divergencia.ValorFonteXml);
			Assert.Equal("Localizado no ERP", divergencia.ValorFonteERP);
		}
	}

	[Fact]
	public async Task ExecutarAsync_DevePreservarDivergenciaTratada()
	{
		var (motor, contexto) = CriarServico();

		await using (contexto)
		{
			contexto.RegistrosERP.Add(CriarRegistro(valor: 90m));

			contexto.Divergencias.Add(new Divergencia
			{
				IdEmpresa = 1,
				IdDocumentoFiscal = 1,
				Categoria = MotorConciliacao.CategoriaValor,
				CampoAfetado = "Valor total",
				ValorFonteXml = "100",
				ValorFonteERP = "95",
				IdentificadaEm = DateTime.UtcNow.AddDays(-2),
				Status = StatusDivergencia.Tratada
			});

			await contexto.SaveChangesAsync();

			await motor.ExecutarAsync(1, CancellationToken.None);

			var divergencia = await contexto.Divergencias.SingleAsync();

			Assert.Equal(StatusDivergencia.Tratada, divergencia.Status);
			Assert.Equal("R$ 100,00", divergencia.ValorFonteXml);
			Assert.Equal("R$ 90,00", divergencia.ValorFonteERP);
		}
	}

	[Fact]
	public async Task ExecutarAsync_NaoDeveCriarDuplicidadeDeConciliacaoAoExecutarNovamente()
	{
		var (motor, contexto) = CriarServico();

		await using (contexto)
		{
			contexto.RegistrosERP.Add(CriarRegistro());
			await contexto.SaveChangesAsync();

			await motor.ExecutarAsync(1, CancellationToken.None);
			await motor.ExecutarAsync(1, CancellationToken.None);

			Assert.Single(await contexto.Conciliacoes.ToListAsync());
		}
	}
}
