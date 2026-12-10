
using Hermenos.Controllers;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace Hermenos.Tests.Controllers;

public sealed class HomeControllerTests
{
	[Fact]
	public void Controller_DeveHerdarDeController()
	{
		var controller = new HomeController();

		Assert.IsAssignableFrom<Controller>(controller);
	}

	[Fact]
	public void Controller_NaoDevePossuirAcoesPublicasProprias()
	{
		var metodos = typeof(HomeController)
			.GetMethods()
			.Where(m => m.DeclaringType == typeof(HomeController))
			.ToList();

		Assert.Empty(metodos);
	}
}
