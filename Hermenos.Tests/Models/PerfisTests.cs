
using Hermenos.Models;

namespace Hermenos.Tests.Models;

public class PerfisTests
{
	[Theory]
	[InlineData(Perfis.Admin, 0)]
	[InlineData(Perfis.Gerente, 1)]
	[InlineData(Perfis.ContadorSenior, 2)]
	[InlineData(Perfis.ContadorPleno, 3)]
	[InlineData(Perfis.ContadorJunior, 4)]
	public void Nivel_DeveRetornarNivelCorreto(string perfil, int nivel)
	{
		var resultado = Perfis.Nivel(perfil);

		Assert.Equal(nivel, resultado);
	}

	[Theory]
	[InlineData(Perfis.Admin, "Administrador")]
	[InlineData(Perfis.Gerente, "Gerente")]
	[InlineData(Perfis.ContadorSenior, "Contador Sênior")]
	[InlineData(Perfis.ContadorPleno, "Contador Pleno")]
	[InlineData(Perfis.ContadorJunior, "Contador Júnior")]
	public void Rotulo_DeveRetornarNomeCorreto(string perfil, string rotulo)
	{
		var resultado = Perfis.Rotulo(perfil);

		Assert.Equal(rotulo, resultado);
	}

	[Theory]
	[InlineData(Perfis.Admin)]
	[InlineData(Perfis.Gerente)]
	public void EhGestao_DeveRetornarTrueParaGestores(string perfil)
	{
		Assert.True(Perfis.EhGestao(perfil));
	}

	[Theory]
	[InlineData(Perfis.ContadorSenior)]
	[InlineData(Perfis.ContadorPleno)]
	[InlineData(Perfis.ContadorJunior)]
	public void EhGestao_DeveRetornarFalseParaContadores(string perfil)
	{
		Assert.False(Perfis.EhGestao(perfil));
	}

	[Theory]
	[InlineData(Perfis.Admin, Perfis.Gerente)]
	[InlineData(Perfis.Admin, Perfis.ContadorSenior)]
	[InlineData(Perfis.Admin, Perfis.ContadorPleno)]
	[InlineData(Perfis.Admin, Perfis.ContadorJunior)]
	[InlineData(Perfis.Gerente, Perfis.ContadorSenior)]
	[InlineData(Perfis.Gerente, Perfis.ContadorPleno)]
	[InlineData(Perfis.Gerente, Perfis.ContadorJunior)]
	public void PodeGerenciar_DevePermitirGerenciamentoHierarquico(
		string ator, string alvo)
	{
		Assert.True(Perfis.PodeGerenciar(ator, alvo));
	}

	[Theory]
	[InlineData(Perfis.Admin, Perfis.Admin)]
	[InlineData(Perfis.Gerente, Perfis.Gerente)]
	[InlineData(Perfis.Gerente, Perfis.Admin)]
	[InlineData(Perfis.ContadorSenior, Perfis.ContadorJunior)]
	[InlineData(Perfis.ContadorPleno, Perfis.ContadorJunior)]
	[InlineData(Perfis.ContadorJunior, Perfis.ContadorPleno)]
	public void PodeGerenciar_DeveNegarGerenciamentoNaoPermitido(
		string ator, string alvo)
	{
		Assert.False(Perfis.PodeGerenciar(ator, alvo));
	}

	[Theory]
	[InlineData(Perfis.Admin, "PerfilInvalido")]
	[InlineData(Perfis.Gerente, "PerfilInvalido")]
	[InlineData(Perfis.Admin, "")]
	[InlineData(Perfis.Gerente, "")]
	public void PodeGerenciar_DeveNegarPerfilAlvoInvalido(
	string ator, string alvo)
	{
		Assert.False(Perfis.PodeGerenciar(ator, alvo));
	}

	[Theory]
	[InlineData("PerfilInvalido", Perfis.ContadorJunior)]
	[InlineData("", Perfis.ContadorJunior)]
	public void PodeGerenciar_DeveNegarAtorInvalido(
	string ator, string alvo)
	{
		Assert.False(Perfis.PodeGerenciar(ator, alvo));
	}

	[Fact]
	public void PerfisQuePodeCadastrar_AdminDeveReceberQuatroPerfis()
	{
		var resultado = Perfis.PerfisQuePodeCadastrar(Perfis.Admin);

		Assert.Equal(
			new[]
			{
				Perfis.Gerente,
				Perfis.ContadorSenior,
				Perfis.ContadorPleno,
				Perfis.ContadorJunior
			},
			resultado);
	}

	[Fact]
	public void PerfisQuePodeCadastrar_GerenteDeveReceberTresPerfis()
	{
		var resultado = Perfis.PerfisQuePodeCadastrar(Perfis.Gerente);

		Assert.Equal(
			new[]
			{
				Perfis.ContadorSenior,
				Perfis.ContadorPleno,
				Perfis.ContadorJunior
			},
			resultado);
	}

	[Theory]
	[InlineData(Perfis.ContadorSenior)]
	[InlineData(Perfis.ContadorPleno)]
	[InlineData(Perfis.ContadorJunior)]
	public void PerfisQuePodeCadastrar_ContadorDeveReceberListaVazia(string perfil)
	{
		var resultado = Perfis.PerfisQuePodeCadastrar(perfil);

		Assert.Empty(resultado);
	}
}
