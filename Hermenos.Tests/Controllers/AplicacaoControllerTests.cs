
using Hermenos.Controllers;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace Hermenos.Tests.Controllers;

public sealed class AplicacaoControllerTests
{
	[Fact]
	public void Index_DeveRetornarView()
	{
		var controller = new AplicacaoController();

		var resultado = controller.Index();

		Assert.IsType<ViewResult>(resultado);
	}

	[Fact]
	public void Index_DeveRetornarViewSemNomeEspecifico()
	{
		var controller = new AplicacaoController();

		var resultado = Assert.IsType<ViewResult>(controller.Index());

		Assert.Null(resultado.ViewName);
	}
}
