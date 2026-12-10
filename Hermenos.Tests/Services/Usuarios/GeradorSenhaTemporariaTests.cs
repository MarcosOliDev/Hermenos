
using Hermenos.Services.Usuarios;

namespace Hermenos.Tests.Services.Usuarios;

public class GeradorSenhaTemporariaTests
{
	private readonly GeradorSenhaTemporaria _gerador = new();

	[Fact]
	public void Gerar_DeveRetornarSenhaCom16Caracteres()
	{
		var resultado = _gerador.Gerar();

		Assert.Equal(16, resultado.Length);
	}

	[Fact]
	public void Gerar_DeveUtilizarApenasCaracteresPermitidos()
	{
		const string caracteresPermitidos =
			"ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789!@#$%";

		var resultado = _gerador.Gerar();

		Assert.All(resultado, caractere =>
			Assert.Contains(caractere, caracteresPermitidos));
	}

	[Fact]
	public void Gerar_DeveGerarSenhasDiferentes()
	{
		var primeiraSenha = _gerador.Gerar();
		var segundaSenha = _gerador.Gerar();

		Assert.NotEqual(primeiraSenha, segundaSenha);
	}

	[Fact]
	public void Gerar_DeveRetornarSenhaNaoVazia()
	{
		var resultado = _gerador.Gerar();

		Assert.False(string.IsNullOrWhiteSpace(resultado));
	}
}
