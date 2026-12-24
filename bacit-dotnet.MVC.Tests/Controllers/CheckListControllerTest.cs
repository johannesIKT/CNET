using System.Collections.Generic;
using bacit_dotnet.MVC.Controllers;
using bacit_dotnet.MVC.Models.Composite;
using bacit_dotnet.MVC.Repositories;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace bacit_dotnet.MVC.Tests.Controllers
{

    public class CheckListControllerTest
    {
        // Test to check if the Index method for HTTP GET returns a view.
        [Fact]
        public void Index_Get_ReturnsView()
        {
            // Arrange
            var repositoryMock = new Mock<ICheckListRepository>();
            var controller = new CheckListController(repositoryMock.Object, ServiceFormExists(5));

            // Act
            var result = controller.Index(5);

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.Equal(5, Assert.IsType<CheckListViewModel>(viewResult.Model).ServiceFormId);
        }

        // Test to check if the Index method for HTTP POST with valid model state redirects to FilledOutCheckList.
        [Fact]
        public void Index_Post_ValidModelState_RedirectsToFilledOutCheckList()
        {
            // Arrange
            var repositoryMock = new Mock<ICheckListRepository>();
            repositoryMock.Setup(repo => repo.Insert(It.IsAny<CheckListViewModel>()))
                .Returns(1);

            var controller = new CheckListController(repositoryMock.Object, ServiceFormExists(5));
            var validModel = new CheckListViewModel { ServiceFormId = 5 };

            // Act
            var result = controller.Index(validModel) as RedirectToActionResult;

            // Assert
            Assert.NotNull(result);
            Assert.Equal("Index", result.ActionName);
            Assert.Equal("FilledOutCheckList", result.ControllerName);
            Assert.Equal(1, result.RouteValues["id"]);
        }

        // Test to check if the Index method for HTTP POST with invalid model state returns view with model.
        [Fact]
        public void Index_Post_InvalidModelState_ReturnsViewWithModel()
        {
            // Arrange
            var repositoryMock = new Mock<ICheckListRepository>();
            var controller = new CheckListController(repositoryMock.Object, ServiceFormExists(5));
            controller.ModelState.AddModelError("PropertyName", "Error Message");
            var invalidModel = new CheckListViewModel { ServiceFormId = 5 };

            // Act
            var result = controller.Index(invalidModel) as ViewResult;

            // Assert
            Assert.NotNull(result);
            Assert.IsType<CheckListViewModel>(result.Model);
        }

        // A checklist cannot be saved without an existing service form.
        [Fact]
        public void Index_Post_UnknownServiceForm_DoesNotInsert()
        {
            var repositoryMock = new Mock<ICheckListRepository>();
            var controller = new CheckListController(repositoryMock.Object, ServiceFormExists(5));

            var result = controller.Index(new CheckListViewModel { ServiceFormId = 6 });

            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("ServiceOrder", redirect.ControllerName);
            repositoryMock.Verify(repo => repo.Insert(It.IsAny<CheckListViewModel>()), Times.Never);
        }

        // A service form has only one checklist, so the existing one is shown instead.
        [Fact]
        public void Index_ExistingCheckList_RedirectsToFilledOutCheckList()
        {
            var repositoryMock = new Mock<ICheckListRepository>();
            repositoryMock.Setup(repo => repo.GetRelevantData(5))
                .Returns(new CheckListViewModel { ChecklistId = 9, ServiceFormId = 5 });
            var controller = new CheckListController(repositoryMock.Object, ServiceFormExists(5));

            foreach (var result in new[]
                     {
                         controller.Index(5),
                         controller.Index(new CheckListViewModel { ServiceFormId = 5 })
                     })
            {
                var redirect = Assert.IsType<RedirectToActionResult>(result);
                Assert.Equal("FilledOutCheckList", redirect.ControllerName);
                Assert.Equal(9, redirect.RouteValues["id"]);
            }
            repositoryMock.Verify(repo => repo.Insert(It.IsAny<CheckListViewModel>()), Times.Never);
        }

        private static IServiceFormRepository ServiceFormExists(int id)
        {
            var mock = new Mock<IServiceFormRepository>();
            mock.Setup(repo => repo.GetRelevantData(id)).Returns(new ServiceFormViewModel { ServiceFormId = id });
            return mock.Object;
        }
    }
}
