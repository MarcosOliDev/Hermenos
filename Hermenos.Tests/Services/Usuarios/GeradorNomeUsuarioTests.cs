
using Hermenos.Data;
using Hermenos.Models;
using Hermenos.Services.Usuarios;
using Microsoft.EntityFrameworkCore;

namespace Hermenos.Tests.Services.Usuarios;

public class GeradorNomeUsuarioTests
{
	private static HermenosDbContext CriarContexto()
	{
		var options = new DbContextOptionsBuilder<HermenosDbContext>()
			.UseInMemoryDatabase(Guid.NewGuid().ToString())
			.Options;

		return new HermenosDbContext(options);
	}

	[Fact]
	public async Task GerarAsync_DeveGerarNomeComPrimeiroEUltimoNome()
	{
		using var context = CriarContexto();
		var gerador = new GeradorNomeUsuario(context);

		var resultado = await gerador.GerarAsync(
			"Marcos Oliveira",
			"marcos@email.com");

		Assert.Equal("marcos.oliveira", resultado);
	}

	[Fact]
	public async Task GerarAsync_DeveRemoverAcentos()
	{
		using var context = CriarContexto();
		var gerador = new GeradorNomeUsuario(context);

		var resultado = await gerador.GerarAsync(
			"João Gonçalves",
			"joao@email.com");

		Assert.Equal("joao.goncalves", resultado);
	}

	[Fact]
	public async Task GerarAsync_DeveGerarAlternativaQuandoNomeExiste()
	{
		using var context = CriarContexto();

		context.Usuarios.Add(new Usuario
		{
			NomeUsuario = "marcos.oliveira"
		});

		await context.SaveChangesAsync();

		var gerador = new GeradorNomeUsuario(context);

		var resultado = await gerador.GerarAsync(
			"Marcos Oliveira",
			"marcos@email.com");

		Assert.NotEqual("marcos.oliveira", resultado);
		Assert.DoesNotContain(resultado, char.IsDigit);
	}

	[Fact]
	public async Task GerarAsync_DeveIgnorarProprioUsuarioNaEdicao()
	{
		using var context = CriarContexto();

		context.Usuarios.Add(new Usuario
		{
			IdUsuario = 1,
			NomeUsuario = "marcos.oliveira"
		});

		await context.SaveChangesAsync();

		var gerador = new GeradorNomeUsuario(context);

		var resultado = await gerador.GerarAsync(
			"Marcos Oliveira",
			"marcos@email.com",
			ignorarId: 1);

		Assert.Equal("marcos.oliveira", resultado);
	}

	[Fact]
	public async Task GerarAsync_DeveUtilizarEmailComoAlternativa()
	{
		using var context = CriarContexto();

		var nomesOcupados = new[]
		{
	"marcos.oliveira",
	"marcos.oliv",
	"marcos.olive",
	"marcos.olivei",
	"marcos.oliveir",
	"marcos",
};

		foreach (var nomeUsuario in nomesOcupados)
		{
			context.Usuarios.Add(new Usuario
			{
				NomeUsuario = nomeUsuario
			});
		}

		await context.SaveChangesAsync();

		var gerador = new GeradorNomeUsuario(context);

		var resultado = await gerador.GerarAsync(
			"Marcos Oliveira",
			"marcos.alternativo@email.com");

		Assert.Equal("marcos.alternativo", resultado);
	}
}
