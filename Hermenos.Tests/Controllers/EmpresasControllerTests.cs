
using Hermenos.Controllers;
using Hermenos.Data;
using Hermenos.Enums;
using Hermenos.Models;
using Hermenos.Services.Interfaces;
using Hermenos.ViewModels.Empresa;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace Hermenos.Tests.Controllers;

public class EmpresasControllerTests
{
	private readonly Mock<IEmpresaService> _service;
	private readonly HermenosDbContext _db;
	private readonly EmpresasController _controller;

	public EmpresasControllerTests()
	{
		_service = new Mock<IEmpresaService>();

		var options = new DbContextOptionsBuilder<HermenosDbContext>()
			.UseInMemoryDatabase(Guid.NewGuid().ToString())
			.Options;

		_db = new HermenosDbContext(options);

		_controller = new EmpresasController(
			_service.Object,
			_db,
			Mock.Of<ILogger<EmpresasController>>());
	}

	[Fact]
	public void Index_DeveRetornarViewComEmpresas()
	{
		var empresas = Array.Empty<Hermenos.ViewModels.Empresa.EmpresaLinhaViewModel>();

		_service.Setup(s => s.ObterEmpresas("teste", "Ativa"))
			.Returns(empresas);

		var resultado = _controller.Index("teste", "Ativa");

		var view = Assert.IsType<ViewResult>(resultado);

		Assert.Same(empresas, view.Model);
		Assert.Equal("teste", _controller.ViewBag.Busca);
		Assert.Equal("Ativa", _controller.ViewBag.Situacao);
	}

	[Fact]
	public void Detalhes_ComIdInvalido_DeveRetornarBadRequest()
	{
		var resultado = _controller.Detalhes(0);

		Assert.IsType<BadRequestResult>(resultado);
	}

	[Fact]
	public void Detalhes_ComEmpresaInexistente_DeveRetornarNotFound()
	{
		_service.Setup(s => s.ObterEmpresaPorId(10))
			.Returns((Hermenos.ViewModels.Empresa.EmpresaDetalhesViewModel?)null);

		var resultado = _controller.Detalhes(10);

		Assert.IsType<NotFoundResult>(resultado);
	}

	[Fact]
	public async Task Cadastrar_ComModelStateInvalido_DeveRetornarBadRequest()
	{
		var modelo = CriarModeloValido();

		_controller.ModelState.AddModelError("Nome", "Nome inválido.");

		var resultado = await _controller.Cadastrar(
			modelo, CancellationToken.None);

		Assert.IsType<BadRequestObjectResult>(resultado);
		Assert.Empty(_db.Empresas);
	}

	[Fact]
	public async Task Cadastrar_ComCnpjInvalido_DeveRetornarBadRequest()
	{
		var modelo = CriarModeloValido();
		modelo.Cnpj = "123456";

		var resultado = await _controller.Cadastrar(
			modelo, CancellationToken.None);

		Assert.IsType<BadRequestObjectResult>(resultado);
		Assert.Empty(_db.Empresas);
	}

	[Fact]
	public async Task Cadastrar_ComCnpjDuplicado_DeveRetornarConflict()
	{
		_db.Empresas.Add(new Empresa
		{
			Nome = "Empresa Existente",
			Cnpj = "12345678000199",
			DataInscricaoEmpresa = new DateOnly(2020, 1, 1),
			Status = StatusEmpresa.Ativa,
			CriadoEm = DateTimeOffset.UtcNow
		});

		await _db.SaveChangesAsync();

		var modelo = CriarModeloValido();
		modelo.Cnpj = "12.345.678/0001-99";

		var resultado = await _controller.Cadastrar(
			modelo, CancellationToken.None);

		Assert.IsType<ConflictObjectResult>(resultado);
		Assert.Single(_db.Empresas);
	}

	[Fact]
	public async Task Cadastrar_ComDadosValidos_DeveSalvarEmpresa()
	{
		var modelo = CriarModeloValido();

		var resultado = await _controller.Cadastrar(
			modelo, CancellationToken.None);

		Assert.IsType<OkObjectResult>(resultado);

		var empresa = await _db.Empresas.SingleAsync();

		Assert.Equal("Empresa Teste", empresa.Nome);
		Assert.Equal("12345678000199", empresa.Cnpj);
		Assert.Equal(new DateOnly(2020, 1, 1), empresa.DataInscricaoEmpresa);
		Assert.Equal(StatusEmpresa.Ativa, empresa.Status);
	}

	private static EmpresaCadastroViewModel CriarModeloValido()
	{
		return new EmpresaCadastroViewModel
		{
			Nome = " Empresa Teste ",
			Cnpj = "12345678000199",
			DataInscricaoEmpresa = new DateOnly(2020, 1, 1)
		};
	}
}
