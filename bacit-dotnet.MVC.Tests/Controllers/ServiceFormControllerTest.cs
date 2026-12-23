

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;
using Xunit;
using bacit_dotnet.MVC.Controllers;
using bacit_dotnet.MVC.Models.Composite;
using bacit_dotnet.MVC.Repositories;

namespace bacit_dotnet.MVC.Tests.Controllers
{
    public class ServiceFormControllerTests
    {
        [Fact]
        public void Index_GET_ReturnsViewResult()
        {
            // Arrange
            var repositoryMock = new Mock<IServiceFormRepository>();
            var controller = new ServiceFormController(repositoryMock.Object);

            // Act
            var result = controller.Index();

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.Null(viewResult.ViewName); // Verifies that the view result is based on the default view for the action
        }

        // Order pages show customer details for every order, so only admins may open them
        [Theory]
        [InlineData(typeof(ServiceOrderController))]
        [InlineData(typeof(ServiceOrderConnectorController))]
        [InlineData(typeof(FilledOutServiceFormController))]
        [InlineData(typeof(FilledOutCheckListController))]
        [InlineData(typeof(CheckListController))]
        public void OrderPages_RequireAdmin(Type controllerType)
        {
            var attribute = Assert.Single(controllerType.GetCustomAttributes(typeof(AuthorizeAttribute), true));
            Assert.Equal("Admin", ((AuthorizeAttribute)attribute).Roles);
        }

        [Theory]
        [InlineData("Admin", "ServiceOrder")]
        [InlineData("User", "Home")]
        public void Index_POST_WithValidModel_RedirectsByRole(string role, string expectedController)
        {
            // Arrange
            var repositoryMock = new Mock<IServiceFormRepository>();
            var httpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.Role, role) }, "Test"))
            };
            var controller = new ServiceFormController(repositoryMock.Object)
            {
                ControllerContext = new ControllerContext { HttpContext = httpContext },
                TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>())
            };
            var validModel = new ServiceFormViewModel { /* Set valid properties */ };

            // Act
            var result = controller.Index(validModel);

            // Assert
            var redirectToActionResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Index", redirectToActionResult.ActionName);
            Assert.Equal(expectedController, redirectToActionResult.ControllerName);
            repositoryMock.Verify(repo => repo.Insert(validModel), Times.Once);
        }

        [Fact]
        public void Index_POST_WithInvalidModel_ReturnsViewResult()
        {
            // Arrange
            var repositoryMock = new Mock<IServiceFormRepository>();
            var controller = new ServiceFormController(repositoryMock.Object);
            var invalidModel = new ServiceFormViewModel { /* Set invalid properties for triggering model state errors */ };
            controller.ModelState.AddModelError("PropertyName", "Error message"); // Simulate model state error

            // Act
            var result = controller.Index(invalidModel);

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.Equal(invalidModel, viewResult.Model); // Verifies that the controller returns the input model with errors
        }
    }
}