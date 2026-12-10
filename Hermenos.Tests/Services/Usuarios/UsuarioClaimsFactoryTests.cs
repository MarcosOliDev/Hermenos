
using System.Security.Claims;
using Hermenos.Models;
using Hermenos.Services.Usuarios;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Hermenos.Tests.Services.Usuarios;

public class UsuarioClaimsFactoryTests
{
	private static Usuario CriarUsuario() => new()
	{
		IdUsuario = 1,
		Nome = "Marcos Oliveira",
		Email = "marcos@email.com",
		Perfil = Perfis.Admin,
		NomeUsuario = "marcos.oliveira",
		FotoPerfil = "perfil.png"
	};

	[Fact]
	public void Criar_DeveRetornarClaimsPrincipal()
	{
		var usuario = CriarUsuario();

		var resultado = UsuarioClaimsFactory.Criar(usuario);

		Assert.NotNull(resultado);
		Assert.True(resultado.Identity?.IsAuthenticated);
	}

	[Fact]
	public void Criar_DeveUtilizarEsquemaDeAutenticacaoPorCookie()
	{
		var usuario = CriarUsuario();

		var resultado = UsuarioClaimsFactory.Criar(usuario);

		Assert.Equal(
			CookieAuthenticationDefaults.AuthenticationScheme,
			resultado.Identity?.AuthenticationType);
	}

	[Fact]
	public void Criar_DeveAdicionarClaimsCorretamente()
	{
		var usuario = CriarUsuario();

		var resultado = UsuarioClaimsFactory.Criar(usuario);

		Assert.Equal("1", resultado.FindFirst(ClaimTypes.NameIdentifier)?.Value);
		Assert.Equal("Marcos Oliveira", resultado.FindFirst(ClaimTypes.Name)?.Value);
		Assert.Equal("marcos@email.com", resultado.FindFirst(ClaimTypes.Email)?.Value);
		Assert.Equal(Perfis.Admin, resultado.FindFirst(ClaimTypes.Role)?.Value);
		Assert.Equal("marcos.oliveira", resultado.FindFirst("NomeUsuario")?.Value);
		Assert.Equal("perfil.png", resultado.FindFirst("FotoPerfil")?.Value);
	}

	[Fact]
	public void Criar_DeveUtilizarStringVaziaQuandoFotoForNula()
	{
		var usuario = CriarUsuario();
		usuario.FotoPerfil = null;

		var resultado = UsuarioClaimsFactory.Criar(usuario);

		Assert.Equal(
			string.Empty,
			resultado.FindFirst("FotoPerfil")?.Value);
	}
}
