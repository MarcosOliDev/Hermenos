
using System.Security.Claims;
using Hermenos.Controllers;
using Hermenos.Data;
using Hermenos.Helpers;
using Hermenos.Models;
using Hermenos.Services.Usuarios;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace Hermenos.Tests.Controllers;

public sealed class EquipeControllerTests
{
	private static HermenosDbContext CriarContexto()
	{
		var options = new DbContextOptionsBuilder<HermenosDbContext>()
			.UseInMemoryDatabase(Guid.NewGuid().ToString())
			.ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
			.Options;

		return new HermenosDbContext(options);
	}

	private static EquipeController CriarController(
		HermenosDbContext contexto,
		string perfil = Perfis.Admin,
		int idUsuario = 1)
	{
		var environment = new Mock<IWebHostEnvironment>();
		environment.SetupGet(e => e.WebRootPath)
			.Returns(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString()));

		var controller = new EquipeController(
			contexto,
			new GeradorNomeUsuario(contexto),
			new GeradorSenhaTemporaria(),
			environment.Object);

		var claims = new List<Claim>
		{
			new(ClaimTypes.NameIdentifier, idUsuario.ToString()),
			new(ClaimTypes.Role, perfil)
		};

		var identity = new ClaimsIdentity(claims, "TestAuth");

		var httpContext = new DefaultHttpContext
		{
			User = new ClaimsPrincipal(identity)
		};

		controller.ControllerContext = new ControllerContext
		{
			HttpContext = httpContext
		};

		controller.TempData = new TempDataDictionary(
			httpContext,
			Mock.Of<ITempDataProvider>());

		return controller;
	}

	private static Usuario CriarUsuario(
		int id,
		string nome,
		string perfil = Perfis.ContadorJunior,
		bool ativo = true)
	{
		return new Usuario
		{
			IdUsuario = id,
			Nome = nome,
			Email = $"{nome.Replace(" ", "").ToLowerInvariant()}@teste.com",
			NomeUsuario = nome.Replace(" ", ".").ToLowerInvariant(),
			SenhaHash = "hash",
			Perfil = perfil,
			Ativo = ativo,
			DataCadastro = DateTime.UtcNow,
			CriadoEm = DateTimeOffset.UtcNow
		};
	}

	private static CadastroEquipeViewModel CriarModelo(
		string perfil = Perfis.ContadorJunior)
	{
		return new CadastroEquipeViewModel
		{
			Nome = "João da Silva",
			Email = "joao@teste.com",
			Perfil = perfil
		};
	}

	private static FormFile CriarFoto(
		string contentType = "image/png",
		string nomeArquivo = "foto.png")
	{
		var conteudo = new byte[] { 1, 2, 3, 4, 5 };
		var stream = new MemoryStream(conteudo);

		return new FormFile(stream, 0, conteudo.Length, "foto", nomeArquivo)
		{
			Headers = new HeaderDictionary(),
			ContentType = contentType
		};
	}

	[Fact]
	public async Task Index_DeveRetornarSomentePerfisPermitidos()
	{
		using var contexto = CriarContexto();

		contexto.Usuarios.AddRange(
			CriarUsuario(1, "Administrador", Perfis.Admin),
			CriarUsuario(2, "Gerente", Perfis.Gerente),
			CriarUsuario(3, "Senior", Perfis.ContadorSenior),
			CriarUsuario(4, "Pleno", Perfis.ContadorPleno),
			CriarUsuario(5, "Junior", Perfis.ContadorJunior));

		await contexto.SaveChangesAsync();

		var controller = CriarController(contexto, Perfis.Admin);

		var resultado = await controller.Index();

		var view = Assert.IsType<ViewResult>(resultado);
		var usuarios = Assert.IsAssignableFrom<List<EquipeItemViewModel>>(view.Model);

		Assert.Equal(4, usuarios.Count);
		Assert.DoesNotContain(usuarios, u => u.Perfil == Perfis.Admin);
		Assert.Equal(
			usuarios.OrderBy(u => u.Nome).Select(u => u.Nome),
			usuarios.Select(u => u.Nome));
	}

	[Fact]
	public async Task Index_DeveRetornarListaVaziaQuandoNaoExistiremUsuarios()
	{
		using var contexto = CriarContexto();

		var controller = CriarController(contexto);

		var resultado = await controller.Index();

		var view = Assert.IsType<ViewResult>(resultado);
		var usuarios = Assert.IsAssignableFrom<List<EquipeItemViewModel>>(view.Model);

		Assert.Empty(usuarios);
	}

	[Fact]
	public void CreateGet_AdminDeveReceberPerfisPermitidos()
	{
		using var contexto = CriarContexto();

		var controller = CriarController(contexto, Perfis.Admin);

		var resultado = controller.Create();

		var view = Assert.IsType<ViewResult>(resultado);
		var modelo = Assert.IsType<CadastroEquipeViewModel>(view.Model);

		Assert.Contains(Perfis.Gerente, modelo.PerfisPermitidos);
		Assert.Contains(Perfis.ContadorSenior, modelo.PerfisPermitidos);
		Assert.Contains(Perfis.ContadorPleno, modelo.PerfisPermitidos);
		Assert.Contains(Perfis.ContadorJunior, modelo.PerfisPermitidos);
		Assert.Equal(Perfis.Gerente, modelo.Perfil);
	}

	[Fact]
	public void CreateGet_GerenteNaoDeveReceberPermissaoParaCadastrarGerente()
	{
		using var contexto = CriarContexto();

		var controller = CriarController(contexto, Perfis.Gerente);

		var resultado = controller.Create();

		var view = Assert.IsType<ViewResult>(resultado);
		var modelo = Assert.IsType<CadastroEquipeViewModel>(view.Model);

		Assert.DoesNotContain(Perfis.Gerente, modelo.PerfisPermitidos);
		Assert.Contains(Perfis.ContadorSenior, modelo.PerfisPermitidos);
	}

	[Fact]
	public void CreateGet_PerfilSemPermissaoDeveRetornarForbid()
	{
		using var contexto = CriarContexto();

		var controller = CriarController(contexto, Perfis.ContadorJunior);

		var resultado = controller.Create();

		Assert.IsType<ForbidResult>(resultado);
	}

	[Fact]
	public async Task CreatePost_PerfilNaoPermitidoDeveRetornarView()
	{
		using var contexto = CriarContexto();

		var controller = CriarController(contexto, Perfis.Gerente);
		var modelo = CriarModelo(Perfis.Gerente);

		var resultado = await controller.Create(modelo, null);

		var view = Assert.IsType<ViewResult>(resultado);

		Assert.Same(modelo, view.Model);
		Assert.Contains(
			controller.ModelState.Values.SelectMany(v => v.Errors),
			e => e.ErrorMessage == "Você não pode atribuir esse perfil.");

		Assert.Empty(contexto.Usuarios);
	}

	[Fact]
	public async Task CreatePost_EmailDuplicadoDeveRetornarView()
	{
		using var contexto = CriarContexto();

		contexto.Usuarios.Add(CriarUsuario(1, "Outro Usuario"));
		await contexto.SaveChangesAsync();

		var controller = CriarController(contexto);
		var modelo = CriarModelo();

		modelo.Email = "OUTROUSUARIO@TESTE.COM";

		var resultado = await controller.Create(modelo, null);

		Assert.IsType<ViewResult>(resultado);
		Assert.Contains(
			controller.ModelState.Values.SelectMany(v => v.Errors),
			e => e.ErrorMessage == "Já existe um usuário com esse e-mail.");

		Assert.Single(contexto.Usuarios);
	}

	[Fact]
	public async Task CreatePost_FotoInvalidaDeveRetornarView()
	{
		using var contexto = CriarContexto();

		var controller = CriarController(contexto);
		var modelo = CriarModelo();
		var foto = CriarFoto("application/pdf", "arquivo.pdf");

		var resultado = await controller.Create(modelo, foto);

		Assert.IsType<ViewResult>(resultado);
		Assert.Contains(
			controller.ModelState.Values.SelectMany(v => v.Errors),
			e => e.ErrorMessage == "Envie uma imagem JPG, PNG ou WEBP de até 2 MB.");

		Assert.Empty(contexto.Usuarios);
	}

	[Fact]
	public async Task CreatePost_CadastroValidoDeveCriarUsuario()
	{
		using var contexto = CriarContexto();

		var controller = CriarController(contexto);
		var modelo = CriarModelo();

		var resultado = await controller.Create(modelo, null);

		var redirect = Assert.IsType<RedirectToActionResult>(resultado);
		var usuario = await contexto.Usuarios.SingleAsync();

		Assert.Equal(nameof(EquipeController.Index), redirect.ActionName);
		Assert.Equal("João da Silva", usuario.Nome);
		Assert.Equal("joao@teste.com", usuario.Email);
		Assert.Equal(Perfis.ContadorJunior, usuario.Perfil);
		Assert.True(usuario.Ativo);
		Assert.True(usuario.DeveAlterarSenha);
		Assert.NotEmpty(usuario.NomeUsuario);
		Assert.NotEmpty(usuario.SenhaHash);
		Assert.Null(usuario.FotoPerfil);

		Assert.Equal(usuario.NomeUsuario, controller.TempData["LoginGerado"]);
		Assert.NotNull(controller.TempData["SenhaTemporaria"]);
		Assert.Equal(
			"Usuário cadastrado com sucesso. Entregue as credenciais ao funcionário.",
			controller.TempData["Aviso"]);

		var hasher = new PasswordHasher<Usuario>();
		var resultadoSenha = hasher.VerifyHashedPassword(
			usuario,
			usuario.SenhaHash,
			controller.TempData["SenhaTemporaria"]!.ToString()!);

		Assert.Equal(PasswordVerificationResult.Success, resultadoSenha);
	}

	[Fact]
	public async Task CreatePost_DeveNormalizarEmailENome()
	{
		using var contexto = CriarContexto();

		var controller = CriarController(contexto);
		var modelo = CriarModelo();

		modelo.Nome = "  João da Silva  ";
		modelo.Email = "  JOAO@TESTE.COM  ";

		await controller.Create(modelo, null);

		var usuario = await contexto.Usuarios.SingleAsync();

		Assert.Equal("João da Silva", usuario.Nome);
		Assert.Equal("joao@teste.com", usuario.Email);
	}

	[Fact]
	public async Task CreatePost_FotoValidaDeveSalvarArquivo()
	{
		using var contexto = CriarContexto();

		var controller = CriarController(contexto);
		var modelo = CriarModelo();
		var foto = CriarFoto();

		var resultado = await controller.Create(modelo, foto);

		Assert.IsType<RedirectToActionResult>(resultado);

		var usuario = await contexto.Usuarios.SingleAsync();

		Assert.NotNull(usuario.FotoPerfil);
		Assert.StartsWith("/uploads/perfis/", usuario.FotoPerfil);

		var caminho = Path.Combine(
			Path.GetTempPath(),
			"nao-utilizado");

		Assert.EndsWith(".png", usuario.FotoPerfil);
	}

	[Fact]
	public async Task Desativar_UsuarioInexistenteDeveRetornarNotFound()
	{
		using var contexto = CriarContexto();

		var controller = CriarController(contexto);

		var resultado = await controller.Desativar(99);

		Assert.IsType<NotFoundResult>(resultado);
	}

	[Fact]
	public async Task Desativar_ProprioUsuarioDeveRetornarForbid()
	{
		using var contexto = CriarContexto();

		contexto.Usuarios.Add(CriarUsuario(1, "Administrador", Perfis.Admin));
		await contexto.SaveChangesAsync();

		var controller = CriarController(contexto, Perfis.Admin, 1);

		var resultado = await controller.Desativar(1);

		Assert.IsType<ForbidResult>(resultado);
		Assert.True((await contexto.Usuarios.FindAsync(1))!.Ativo);
	}

	[Fact]
	public async Task Desativar_GerenteNaoPodeDesativarOutroGerente()
	{
		using var contexto = CriarContexto();

		contexto.Usuarios.Add(CriarUsuario(2, "Outro Gerente", Perfis.Gerente));
		await contexto.SaveChangesAsync();

		var controller = CriarController(contexto, Perfis.Gerente, 1);

		var resultado = await controller.Desativar(2);

		Assert.IsType<ForbidResult>(resultado);
		Assert.True((await contexto.Usuarios.FindAsync(2))!.Ativo);
	}

	[Fact]
	public async Task Desativar_AdminDeveDesativarGerente()
	{
		using var contexto = CriarContexto();

		contexto.Usuarios.Add(CriarUsuario(2, "Gerente", Perfis.Gerente));
		await contexto.SaveChangesAsync();

		var controller = CriarController(contexto, Perfis.Admin);

		var resultado = await controller.Desativar(2);

		Assert.IsType<RedirectToActionResult>(resultado);
		Assert.False((await contexto.Usuarios.FindAsync(2))!.Ativo);
		Assert.Equal("Gerente desativado.", controller.TempData["Aviso"]);
	}

	[Fact]
	public async Task Reativar_UsuarioInexistenteDeveRetornarNotFound()
	{
		using var contexto = CriarContexto();

		var controller = CriarController(contexto);

		var resultado = await controller.Reativar(99);

		Assert.IsType<NotFoundResult>(resultado);
	}

	[Fact]
	public async Task Reativar_ProprioUsuarioDeveRetornarForbid()
	{
		using var contexto = CriarContexto();

		contexto.Usuarios.Add(CriarUsuario(1, "Administrador", Perfis.Admin, false));
		await contexto.SaveChangesAsync();

		var controller = CriarController(contexto, Perfis.Admin, 1);

		var resultado = await controller.Reativar(1);

		Assert.IsType<ForbidResult>(resultado);
		Assert.False((await contexto.Usuarios.FindAsync(1))!.Ativo);
	}

	[Fact]
	public async Task Reativar_AdminDeveReativarContador()
	{
		using var contexto = CriarContexto();

		contexto.Usuarios.Add(CriarUsuario(2, "Contador", Perfis.ContadorJunior, false));
		await contexto.SaveChangesAsync();

		var controller = CriarController(contexto, Perfis.Admin);

		var resultado = await controller.Reativar(2);

		Assert.IsType<RedirectToActionResult>(resultado);
		Assert.True((await contexto.Usuarios.FindAsync(2))!.Ativo);
		Assert.Equal("Contador reativado.", controller.TempData["Aviso"]);
	}

	[Fact]
	public async Task Reativar_GerenteNaoPodeGerenciarPerfilSuperior()
	{
		using var contexto = CriarContexto();

		contexto.Usuarios.Add(CriarUsuario(2, "Administrador", Perfis.Admin, false));
		await contexto.SaveChangesAsync();

		var controller = CriarController(contexto, Perfis.Gerente);

		var resultado = await controller.Reativar(2);

		Assert.IsType<ForbidResult>(resultado);
		Assert.False((await contexto.Usuarios.FindAsync(2))!.Ativo);
	}
}
