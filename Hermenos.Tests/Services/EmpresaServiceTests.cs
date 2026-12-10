
using Hermenos.Data;
using Hermenos.Enums;
using Hermenos.Models;
using Hermenos.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;

namespace Hermenos.Tests.Services;

public class EmpresaServiceTests
{
	private static HermenosDbContext CriarContexto()
	{
		var options = new DbContextOptionsBuilder<HermenosDbContext>()
			.UseInMemoryDatabase(Guid.NewGuid().ToString())
			.Options;

		return new HermenosDbContext(options);
	}

	private static EmpresaService CriarServico(
		HermenosDbContext context)
	{
		var dados = new DadosHermenos(context);
		var logger = Mock.Of<ILogger<EmpresaService>>();

		return new EmpresaService(dados, logger);
	}

	[Fact]
	public async Task ObterEmpresas_DeveRetornarTodasAsEmpresas()
	{
		using var context = CriarContexto();

		context.Empresas.AddRange(
			new Empresa { IdEmpresa = 1, Nome = "Mercado Central", Cnpj = "11111111000111" },
			new Empresa { IdEmpresa = 2, Nome = "Supermercado Avenida", Cnpj = "22222222000122" }
		);

		await context.SaveChangesAsync();

		var servico = CriarServico(context);

		var resultado = servico.ObterEmpresas(null, null);

		Assert.Equal(2, resultado.Count);
	}

	[Fact]
	public async Task ObterEmpresas_DeveFiltrarPorNome()
	{
		using var context = CriarContexto();

		context.Empresas.AddRange(
			new Empresa { IdEmpresa = 1, Nome = "Mercado Central", Cnpj = "11111111000111" },
			new Empresa { IdEmpresa = 2, Nome = "Supermercado Avenida", Cnpj = "22222222000122" }
		);

		await context.SaveChangesAsync();

		var servico = CriarServico(context);

		var resultado = servico.ObterEmpresas("Central", null);

		Assert.Single(resultado);
		Assert.Equal("Mercado Central", resultado[0].Nome);
	}

	[Fact]
	public async Task ObterEmpresas_DeveIgnorarAcentosNaBusca()
	{
		using var context = CriarContexto();

		context.Empresas.Add(new Empresa
		{
			IdEmpresa = 1,
			Nome = "Contabilidade São João",
			Cnpj = "11111111000111"
		});

		await context.SaveChangesAsync();

		var servico = CriarServico(context);

		var resultado = servico.ObterEmpresas("Sao Joao", null);

		Assert.Single(resultado);
	}

	[Fact]
	public async Task ObterEmpresas_DeveFiltrarPorCnpj()
	{
		using var context = CriarContexto();

		context.Empresas.Add(new Empresa
		{
			IdEmpresa = 1,
			Nome = "Mercado Central",
			Cnpj = "12.345.678/0001-90"
		});

		await context.SaveChangesAsync();

		var servico = CriarServico(context);

		var resultado = servico.ObterEmpresas("12345678000190", null);

		Assert.Single(resultado);
	}

	[Fact]
	public async Task ObterEmpresas_DeveRetornarListaVaziaQuandoNaoEncontrar()
	{
		using var context = CriarContexto();

		var servico = CriarServico(context);

		var resultado = servico.ObterEmpresas("Empresa inexistente", null);

		Assert.Empty(resultado);
	}

	[Fact]
	public async Task ObterEmpresaPorId_DeveRetornarEmpresaExistente()
	{
		using var context = CriarContexto();

		context.Empresas.Add(new Empresa
		{
			IdEmpresa = 1,
			Nome = "Mercado Central",
			Cnpj = "11111111000111"
		});

		await context.SaveChangesAsync();

		var servico = CriarServico(context);

		var resultado = servico.ObterEmpresaPorId(1);

		Assert.NotNull(resultado);
		Assert.Equal("Mercado Central", resultado.Empresa.Nome);
	}

	[Fact]
	public async Task ObterEmpresaPorId_DeveRetornarNuloQuandoNaoEncontrar()
	{
		using var context = CriarContexto();

		var servico = CriarServico(context);

		var resultado = servico.ObterEmpresaPorId(999);

		Assert.Null(resultado);
	}
}
