
using Hermenos.Controllers;
using Hermenos.Data;
using Hermenos.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using System.Security.Claims;

namespace Hermenos.Tests.Controllers;

public sealed class ContaControllerTests
{
	private readonly HermenosDbContext _context;
	private readonly Mock<IAuthenticationService> _autenticacao;
	private readonly ContaController _controller;
	private readonly PasswordHasher<Usuario> _hasher = new();
	private readonly string _webRootPath;

	public ContaControllerTests()
	{
		var options = new DbContextOptionsBuilder<HermenosDbContext>()
			.UseInMemoryDatabase(Guid.NewGuid().ToString())
			.ConfigureWarnings(w =>
				w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
			.Options;

		_context = new HermenosDbContext(options);

		_autenticacao = new Mock<IAuthenticationService>();

		_autenticacao
			.Setup(a => a.AuthenticateAsync(
				It.IsAny<HttpContext>(),
				CookieAuthenticationDefaults.AuthenticationScheme))
			.ReturnsAsync(AuthenticateResult.NoResult());

		_autenticacao
			.Setup(a => a.SignInAsync(
				It.IsAny<HttpContext>(),
				CookieAuthenticationDefaults.AuthenticationScheme,
				It.IsAny<ClaimsPrincipal>(),
				It.IsAny<AuthenticationProperties>()))
			.Returns(Task.CompletedTask);

		_autenticacao
			.Setup(a => a.SignOutAsync(
				It.IsAny<HttpContext>(),
				CookieAuthenticationDefaults.AuthenticationScheme,
				It.IsAny<AuthenticationProperties>()))
			.Returns(Task.CompletedTask);

		var urlHelper = new Mock<IUrlHelper>();

		urlHelper
			.Setup(u => u.Action(It.IsAny<UrlActionContext>()))
			.Returns("/");

		var urlHelperFactory = new Mock<IUrlHelperFactory>();

		urlHelperFactory
			.Setup(f => f.GetUrlHelper(It.IsAny<ActionContext>()))
			.Returns(urlHelper.Object);

		var services = new ServiceCollection()
			.AddSingleton(_autenticacao.Object)
			.AddSingleton(urlHelperFactory.Object)
			.BuildServiceProvider();

		var httpContext = new DefaultHttpContext
		{
			RequestServices = services
		};

		_webRootPath = Path.Combine(
			Path.GetTempPath(),
			"HermenosTests",
			Guid.NewGuid().ToString("N")
		);

		Directory.CreateDirectory(_webRootPath);

		var environment = Mock.Of<IWebHostEnvironment>(
			e => e.WebRootPath == _webRootPath
		);

		_controller = new ContaController(_context, environment)
		{
			ControllerContext = new ControllerContext
			{
				HttpContext = httpContext
			}
		};

		_controller.TempData = new TempDataDictionary(
			httpContext,
			Mock.Of<ITempDataProvider>()
		);
	}

	private Usuario CriarUsuario(
		string nomeUsuario = "marcos",
		string senha = "SenhaValida123!",
		bool deveAlterarSenha = false)
	{
		var usuario = new Usuario
		{
			Nome = "Marcos Oliveira",
			Email = "marcos@email.com",
			NomeUsuario = nomeUsuario,
			Perfil = Perfis.ContadorJunior,
			Ativo = true,
			DeveAlterarSenha = deveAlterarSenha
		};

		usuario.SenhaHash = _hasher.HashPassword(usuario, senha);

		_context.Usuarios.Add(usuario);
		_context.SaveChanges();

		return usuario;
	}

	private void ConfigurarUsuarioAutenticado(int idUsuario)
	{
		var identidade = new ClaimsIdentity(
			new[]
			{
				new Claim(
					ClaimTypes.NameIdentifier,
					idUsuario.ToString())
			},
			"TestAuth"
		);

		_controller.ControllerContext.HttpContext.User =
			new ClaimsPrincipal(identidade);
	}

	// ENTRAR E SAIR

	[Fact]
	public async Task Entrar_ModelStateInvalido_RetornaView()
	{
		var modelo = new EntrarViewModel();

		_controller.ModelState.AddModelError(
			"Nome",
			"Campo obrigatório."
		);

		var resultado = await _controller.Entrar(modelo);

		Assert.IsType<ViewResult>(resultado);

		_autenticacao.Verify(
			a => a.SignInAsync(
				It.IsAny<HttpContext>(),
				It.IsAny<string?>(),
				It.IsAny<ClaimsPrincipal>(),
				It.IsAny<AuthenticationProperties>()),
			Times.Never);
	}

	[Fact]
	public async Task Entrar_UsuarioInexistente_RetornaViewComErro()
	{
		var modelo = new EntrarViewModel
		{
			Nome = "inexistente",
			Senha = "SenhaValida123!"
		};

		var resultado = await _controller.Entrar(modelo);

		Assert.IsType<ViewResult>(resultado);
		Assert.False(_controller.ModelState.IsValid);

		Assert.Contains(
			_controller.ModelState.Values.SelectMany(v => v.Errors),
			erro => erro.ErrorMessage ==
				"Nome de usuário ou senha incorretos."
		);
	}

	[Fact]
	public async Task Entrar_SenhaIncorreta_RetornaViewComErro()
	{
		CriarUsuario();

		var modelo = new EntrarViewModel
		{
			Nome = "marcos",
			Senha = "SenhaErrada123!"
		};

		var resultado = await _controller.Entrar(modelo);

		Assert.IsType<ViewResult>(resultado);
		Assert.False(_controller.ModelState.IsValid);
	}

	[Fact]
	public async Task Entrar_CredenciaisValidas_RedirecionaParaPainel()
	{
		CriarUsuario();

		var modelo = new EntrarViewModel
		{
			Nome = "marcos",
			Senha = "SenhaValida123!",
			Lembrar = true
		};

		var resultado = await _controller.Entrar(modelo);

		var redirect = Assert.IsType<RedirectToActionResult>(resultado);

		Assert.Equal("Index", redirect.ActionName);
		Assert.Equal("Painel", redirect.ControllerName);

		_autenticacao.Verify(
			a => a.SignInAsync(
				It.IsAny<HttpContext>(),
				CookieAuthenticationDefaults.AuthenticationScheme,
				It.IsAny<ClaimsPrincipal>(),
				It.Is<AuthenticationProperties>(p => p.IsPersistent)),
			Times.Once);
	}

	[Fact]
	public async Task Entrar_UsuarioDeveAlterarSenha_RedirecionaParaAlteracaoObrigatoria()
	{
		CriarUsuario(deveAlterarSenha: true);

		var modelo = new EntrarViewModel
		{
			Nome = "marcos",
			Senha = "SenhaValida123!"
		};

		var resultado = await _controller.Entrar(modelo);

		var redirect = Assert.IsType<RedirectToActionResult>(resultado);

		Assert.Equal("AlterarSenhaObrigatoria", redirect.ActionName);
	}

	[Fact]
	public async Task Sair_EncerraSessaoERedirecionaParaEntrar()
	{
		var resultado = await _controller.Sair();

		var redirect = Assert.IsType<RedirectToActionResult>(resultado);

		Assert.Equal("Entrar", redirect.ActionName);

		_autenticacao.Verify(
			a => a.SignOutAsync(
				It.IsAny<HttpContext>(),
				CookieAuthenticationDefaults.AuthenticationScheme,
				It.IsAny<AuthenticationProperties>()),
			Times.Once);
	}

	// PERFIL E FOTO

	[Fact]
	public async Task Perfil_UsuarioInexistente_RetornaNotFound()
	{
		ConfigurarUsuarioAutenticado(999);

		var resultado = await _controller.Perfil();

		Assert.IsType<NotFoundResult>(resultado);
	}

	[Fact]
	public async Task Perfil_UsuarioExistente_RetornaViewComDados()
	{
		var usuario = CriarUsuario();

		ConfigurarUsuarioAutenticado(usuario.IdUsuario);

		var resultado = await _controller.Perfil();

		Assert.IsType<ViewResult>(resultado);

		Assert.Equal(usuario.FotoPerfil, _controller.ViewBag.FotoPerfil);
		Assert.Equal(usuario.NomeUsuario, _controller.ViewBag.NomeUsuario);
	}

	[Fact]
	public async Task AtualizarFoto_UsuarioInexistente_RetornaNotFound()
	{
		ConfigurarUsuarioAutenticado(999);

		var resultado = await _controller.AtualizarFoto(null);

		Assert.IsType<NotFoundResult>(resultado);
	}

	[Fact]
	public async Task AtualizarFoto_SemArquivo_RedirecionaComErro()
	{
		var usuario = CriarUsuario();

		ConfigurarUsuarioAutenticado(usuario.IdUsuario);

		var resultado = await _controller.AtualizarFoto(null);

		var redirect = Assert.IsType<RedirectToActionResult>(resultado);

		Assert.Equal("Perfil", redirect.ActionName);
		Assert.NotNull(_controller.TempData["Erro"]);
	}

	[Fact]
	public async Task AtualizarFoto_ArquivoInvalido_RedirecionaComErro()
	{
		var usuario = CriarUsuario();

		ConfigurarUsuarioAutenticado(usuario.IdUsuario);

		var arquivo = new Mock<IFormFile>();

		arquivo.Setup(f => f.Length).Returns(100);
		arquivo.Setup(f => f.ContentType).Returns("application/pdf");

		var resultado = await _controller.AtualizarFoto(arquivo.Object);

		Assert.IsType<RedirectToActionResult>(resultado);
		Assert.NotNull(_controller.TempData["Erro"]);
	}

	[Fact]
	public async Task AtualizarFoto_RemoverFoto_LimpaFotoDoUsuario()
	{
		var usuario = CriarUsuario();

		usuario.FotoPerfil = null;

		await _context.SaveChangesAsync();

		ConfigurarUsuarioAutenticado(usuario.IdUsuario);

		var resultado = await _controller.AtualizarFoto(
			null,
			remover: true
		);

		Assert.IsType<RedirectToActionResult>(resultado);

		var usuarioAtualizado =
			await _context.Usuarios.FindAsync(usuario.IdUsuario);

		Assert.Null(usuarioAtualizado!.FotoPerfil);

		Assert.Equal(
			"Foto de perfil atualizada.",
			_controller.TempData["Aviso"]
		);
	}

	[Fact]
	public async Task AtualizarFoto_ArquivoValido_SalvaFotoEAtualizaUsuario()
	{
		var usuario = CriarUsuario();

		ConfigurarUsuarioAutenticado(usuario.IdUsuario);

		var conteudo = new byte[]
		{
			0xFF, 0xD8, 0xFF, 0xE0
		};

		await using var stream = new MemoryStream(conteudo);

		var arquivo = new FormFile(
			stream,
			0,
			conteudo.Length,
			"foto",
			"perfil.jpg")
		{
			Headers = new HeaderDictionary(),
			ContentType = "image/jpeg"
		};

		var resultado = await _controller.AtualizarFoto(arquivo);

		Assert.IsType<RedirectToActionResult>(resultado);

		var atualizado =
			await _context.Usuarios.FindAsync(usuario.IdUsuario);

		Assert.NotNull(atualizado);

		Assert.StartsWith(
			"/uploads/perfis/",
			atualizado!.FotoPerfil
		);

		var caminhoArquivo = Path.Combine(
			_webRootPath,
			atualizado.FotoPerfil!.TrimStart('/')
				.Replace('/', Path.DirectorySeparatorChar)
		);

		Assert.True(File.Exists(caminhoArquivo));

		Assert.Equal(
			"Foto de perfil atualizada.",
			_controller.TempData["Aviso"]
		);
	}

	// ALTERAÇÃO DE SENHA

	[Fact]
	public async Task AlterarSenha_UsuarioInexistente_RetornaNotFound()
	{
		ConfigurarUsuarioAutenticado(999);

		var modelo = new AlterarSenhaViewModel
		{
			SenhaAtual = "SenhaValida123!",
			NovaSenha = "NovaSenha123!",
			ConfirmarSenha = "NovaSenha123!"
		};

		var resultado = await _controller.AlterarSenha(modelo);

		Assert.IsType<NotFoundResult>(resultado);
	}

	[Fact]
	public async Task AlterarSenha_SenhaAtualIncorreta_RedirecionaComErro()
	{
		var usuario = CriarUsuario();

		ConfigurarUsuarioAutenticado(usuario.IdUsuario);

		var modelo = new AlterarSenhaViewModel
		{
			SenhaAtual = "SenhaErrada123!",
			NovaSenha = "NovaSenha123!",
			ConfirmarSenha = "NovaSenha123!"
		};

		var resultado = await _controller.AlterarSenha(modelo);

		Assert.IsType<RedirectToActionResult>(resultado);

		Assert.Equal(
			"A senha atual está incorreta.",
			_controller.TempData["Erro"]
		);
	}

	[Fact]
	public async Task AlterarSenha_ModelStateInvalido_RedirecionaComErro()
	{
		var modelo = new AlterarSenhaViewModel();

		_controller.ModelState.AddModelError(
			"NovaSenha",
			"Senha inválida."
		);

		var resultado = await _controller.AlterarSenha(modelo);

		var redirect = Assert.IsType<RedirectToActionResult>(resultado);

		Assert.Equal("Perfil", redirect.ActionName);

		Assert.Equal(
			"Confira os campos da nova senha.",
			_controller.TempData["Erro"]
		);
	}

	[Fact]
	public async Task AlterarSenha_DadosValidos_AtualizaHash()
	{
		var usuario = CriarUsuario();

		ConfigurarUsuarioAutenticado(usuario.IdUsuario);

		var modelo = new AlterarSenhaViewModel
		{
			SenhaAtual = "SenhaValida123!",
			NovaSenha = "NovaSenha123!",
			ConfirmarSenha = "NovaSenha123!"
		};

		var resultado = await _controller.AlterarSenha(modelo);

		Assert.IsType<RedirectToActionResult>(resultado);

		var atualizado =
			await _context.Usuarios.FindAsync(usuario.IdUsuario);

		Assert.NotNull(atualizado);

		Assert.Equal(
			PasswordVerificationResult.Success,
			_hasher.VerifyHashedPassword(
				atualizado!,
				atualizado.SenhaHash,
				"NovaSenha123!")
		);

		Assert.Equal(
			"Senha alterada com sucesso.",
			_controller.TempData["Aviso"]
		);
	}

	// PRIMEIRO ACESSO

	[Fact]
	public async Task AlterarSenhaObrigatoria_UsuarioNaoPrecisaAlterar_RedirecionaPainel()
	{
		var usuario = CriarUsuario();

		ConfigurarUsuarioAutenticado(usuario.IdUsuario);

		var resultado = await _controller.AlterarSenhaObrigatoria();

		var redirect = Assert.IsType<RedirectToActionResult>(resultado);

		Assert.Equal("Index", redirect.ActionName);
		Assert.Equal("Painel", redirect.ControllerName);
	}

	[Fact]
	public async Task AlterarSenhaObrigatoria_UsuarioInexistente_RetornaNotFound()
	{
		ConfigurarUsuarioAutenticado(999);

		var resultado = await _controller.AlterarSenhaObrigatoria();

		Assert.IsType<NotFoundResult>(resultado);
	}

	[Fact]
	public async Task AlterarSenhaObrigatoria_UsuarioPendente_RetornaView()
	{
		var usuario = CriarUsuario(deveAlterarSenha: true);

		ConfigurarUsuarioAutenticado(usuario.IdUsuario);

		var resultado = await _controller.AlterarSenhaObrigatoria();

		Assert.IsType<ViewResult>(resultado);
	}

	[Fact]
	public async Task AlterarSenhaObrigatoria_ModelStateInvalido_RetornaView()
	{
		var usuario = CriarUsuario(deveAlterarSenha: true);

		ConfigurarUsuarioAutenticado(usuario.IdUsuario);

		var modelo = new PrimeiroAcessoSenhaViewModel();

		_controller.ModelState.AddModelError(
			"NovaSenha",
			"Senha inválida."
		);

		var resultado = await _controller.AlterarSenhaObrigatoria(modelo);

		Assert.IsType<ViewResult>(resultado);
	}

	[Fact]
	public async Task AlterarSenhaObrigatoria_DadosValidos_AtualizaSenhaERemoveObrigatoriedade()
	{
		var usuario = CriarUsuario(deveAlterarSenha: true);

		ConfigurarUsuarioAutenticado(usuario.IdUsuario);

		var modelo = new PrimeiroAcessoSenhaViewModel
		{
			NovaSenha = "NovaSenha123!",
			ConfirmarNovaSenha = "NovaSenha123!"
		};

		var resultado = await _controller.AlterarSenhaObrigatoria(modelo);

		var redirect = Assert.IsType<RedirectToActionResult>(resultado);

		Assert.Equal("Index", redirect.ActionName);
		Assert.Equal("Painel", redirect.ControllerName);

		var atualizado =
			await _context.Usuarios.FindAsync(usuario.IdUsuario);

		Assert.NotNull(atualizado);
		Assert.False(atualizado!.DeveAlterarSenha);

		Assert.Equal(
			PasswordVerificationResult.Success,
			_hasher.VerifyHashedPassword(
				atualizado,
				atualizado.SenhaHash,
				"NovaSenha123!")
		);
	}
}
