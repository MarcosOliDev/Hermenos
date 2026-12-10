
using Hermenos.Data;
using Hermenos.Enums;
using Hermenos.Models;
using Hermenos.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;

namespace Hermenos.Tests.Services;

public class ConciliacaoServiceTests
{
	private static HermenosDbContext CriarContexto()
	{
		var options = new DbContextOptionsBuilder<HermenosDbContext>()
			.UseInMemoryDatabase(Guid.NewGuid().ToString())
			.Options;

		return new HermenosDbContext(options);
	}

	private static ConciliacaoService CriarServico(HermenosDbContext context)
	{
		var dados = new DadosHermenos(context);
		var logger = Mock.Of<ILogger<ConciliacaoService>>();

		return new ConciliacaoService(dados, logger);
	}

	private static async Task AdicionarEmpresaAsync(
		HermenosDbContext context,
		int id,
		string nome)
	{
		context.Empresas.Add(new Empresa
		{
			IdEmpresa = id,
			Nome = nome,
			Cnpj = $"{id:00000000000000}"
		});

		await context.SaveChangesAsync();
	}

	[Fact]
	public async Task ObterEmpresas_DeveRetornarTodasAsEmpresas()
	{
		using var context = CriarContexto();

		await AdicionarEmpresaAsync(context, 1, "Mercado Central");
		await AdicionarEmpresaAsync(context, 2, "Supermercado Avenida");

		var servico = CriarServico(context);

		var resultado = servico.ObterEmpresas();

		Assert.Equal(2, resultado.Count);
	}

	[Fact]
	public async Task EmpresaExiste_DeveRetornarVerdadeiroQuandoExistir()
	{
		using var context = CriarContexto();
		await AdicionarEmpresaAsync(context, 1, "Mercado Central");

		var servico = CriarServico(context);

		Assert.True(servico.EmpresaExiste(1));
	}

	[Fact]
	public void EmpresaExiste_DeveRetornarFalsoQuandoNaoExistir()
	{
		using var context = CriarContexto();
		var servico = CriarServico(context);

		Assert.False(servico.EmpresaExiste(999));
	}

	[Fact]
	public async Task ObterNomeEmpresa_DeveRetornarNomeCorreto()
	{
		using var context = CriarContexto();
		await AdicionarEmpresaAsync(context, 1, "Mercado Central");

		var servico = CriarServico(context);

		var resultado = servico.ObterNomeEmpresa(1);

		Assert.Equal("Mercado Central", resultado);
	}

	[Fact]
	public async Task ObterNomeEmpresa_DeveLancarExcecaoQuandoNaoExistir()
	{
		using var context = CriarContexto();
		var servico = CriarServico(context);

		Assert.Throws<InvalidOperationException>(
			() => servico.ObterNomeEmpresa(999));
	}

	[Fact]
	public async Task ObterNumeroDocumento_DeveRetornarNumeroCorreto()
	{
		using var context = CriarContexto();
		await AdicionarEmpresaAsync(context, 1, "Mercado Central");

		context.DocumentosFiscais.Add(new DocumentoFiscal
		{
			Id = 10,
			EmpresaId = 1,
			Numero = "NF-100",
			Tipo = "NF-e"
		});

		await context.SaveChangesAsync();

		var servico = CriarServico(context);

		var resultado = servico.ObterNumeroDocumento(10);

		Assert.Equal("NF-100", resultado);
	}

	[Fact]
	public void ObterNumeroDocumento_DeveLancarExcecaoQuandoNaoExistir()
	{
		using var context = CriarContexto();
		var servico = CriarServico(context);

		Assert.Throws<InvalidOperationException>(
			() => servico.ObterNumeroDocumento(999));
	}

	[Fact]
	public async Task ObterDocumentos_DeveFiltrarPorEmpresa()
	{
		using var context = CriarContexto();

		await AdicionarEmpresaAsync(context, 1, "Mercado Central");
		await AdicionarEmpresaAsync(context, 2, "Supermercado Avenida");

		context.DocumentosFiscais.AddRange(
			new DocumentoFiscal
			{
				Id = 10,
				EmpresaId = 1,
				Numero = "NF-100",
				Tipo = "NF-e"
			},
			new DocumentoFiscal
			{
				Id = 20,
				EmpresaId = 2,
				Numero = "NF-200",
				Tipo = "NF-e"
			});

		await context.SaveChangesAsync();

		var servico = CriarServico(context);

		var resultado = servico.ObterDocumentos(1, null, null);

		Assert.Single(resultado);
		Assert.Equal("NF-100", resultado[0].Numero);
	}

	[Fact]
	public async Task ObterDocumentos_DeveBuscarPorNumero()
	{
		using var context = CriarContexto();
		await AdicionarEmpresaAsync(context, 1, "Mercado Central");

		context.DocumentosFiscais.Add(new DocumentoFiscal
		{
			Id = 10,
			EmpresaId = 1,
			Numero = "NF-ABC-123",
			Tipo = "NF-e"
		});

		await context.SaveChangesAsync();

		var servico = CriarServico(context);

		var resultado = servico.ObterDocumentos(null, "abc-123", null);

		Assert.Single(resultado);
	}

	[Fact]
	public async Task ObterDocumentos_DeveFiltrarPorSituacao()
	{
		using var context = CriarContexto();
		await AdicionarEmpresaAsync(context, 1, "Mercado Central");

		context.DocumentosFiscais.Add(new DocumentoFiscal
		{
			Id = 10,
			EmpresaId = 1,
			Numero = "NF-100",
			Tipo = "NF-e",
			Status = StatusDocumento.AguardandoConciliacao
		});

		await context.SaveChangesAsync();

		var servico = CriarServico(context);

		var resultado = servico.ObterDocumentos(
			null, null, "Aguardando conciliação");

		Assert.Single(resultado);
	}

	[Fact]
	public async Task ObterDivergencias_DeveFiltrarPorEmpresa()
	{
		using var context = CriarContexto();

		await AdicionarEmpresaAsync(context, 1, "Mercado Central");
		await AdicionarEmpresaAsync(context, 2, "Supermercado Avenida");

		context.DocumentosFiscais.AddRange(
			new DocumentoFiscal { Id = 10, EmpresaId = 1, Numero = "NF-100", Tipo = "NF-e" },
			new DocumentoFiscal { Id = 20, EmpresaId = 2, Numero = "NF-200", Tipo = "NF-e" });

		context.Divergencias.AddRange(
			new Divergencia
			{
				IdDivergencia = 1,
				IdEmpresa = 1,
				IdDocumentoFiscal = 10,
				Categoria = "Diferença de valor"
			},
			new Divergencia
			{
				IdDivergencia = 2,
				IdEmpresa = 2,
				IdDocumentoFiscal = 20,
				Categoria = "Diferença de quantidade"
			});

		await context.SaveChangesAsync();

		var servico = CriarServico(context);

		var resultado = servico.ObterDivergencias(1, null, null);

		Assert.Single(resultado);
		Assert.Equal(1, resultado[0].IdEmpresa);
	}

	[Fact]
	public async Task ObterDivergencias_DeveFiltrarPorSituacaoECategoria()
	{
		using var context = CriarContexto();
		await AdicionarEmpresaAsync(context, 1, "Mercado Central");

		context.DocumentosFiscais.Add(new DocumentoFiscal
		{
			Id = 10,
			EmpresaId = 1,
			Numero = "NF-100",
			Tipo = "NF-e"
		});

		context.Divergencias.AddRange(
			new Divergencia
			{
				IdDivergencia = 1,
				IdEmpresa = 1,
				IdDocumentoFiscal = 10,
				Categoria = "Diferença de valor",
				Status = StatusDivergencia.Pendente
			},
			new Divergencia
			{
				IdDivergencia = 2,
				IdEmpresa = 1,
				IdDocumentoFiscal = 10,
				Categoria = "Diferença de quantidade",
				Status = StatusDivergencia.Pendente
			});

		await context.SaveChangesAsync();

		var servico = CriarServico(context);

		var resultado = servico.ObterDivergencias(
			1, "Pendente", "Diferença de valor");

		Assert.Single(resultado);
		Assert.Equal("Diferença de valor", resultado[0].Categoria);
	}

	[Fact]
	public async Task ObterLinhasDivergencias_DeveBuscarIgnorandoAcentos()
	{
		using var context = CriarContexto();

		await AdicionarEmpresaAsync(context, 1, "Contabilidade São João");

		context.DocumentosFiscais.Add(new DocumentoFiscal
		{
			Id = 10,
			EmpresaId = 1,
			Numero = "NF-100",
			Tipo = "NF-e"
		});

		context.Divergencias.Add(new Divergencia
		{
			IdDivergencia = 1,
			IdEmpresa = 1,
			IdDocumentoFiscal = 10,
			Categoria = "Diferença de valor",
			CampoAfetado = "Valor total"
		});

		await context.SaveChangesAsync();

		var servico = CriarServico(context);

		var resultado = servico.ObterLinhasDivergencias(
			null, null, null, "diferenca");

		Assert.Single(resultado);
		Assert.Equal("Contabilidade São João", resultado[0].Empresa);
		Assert.Equal("NF-100", resultado[0].Documento);
	}
}
