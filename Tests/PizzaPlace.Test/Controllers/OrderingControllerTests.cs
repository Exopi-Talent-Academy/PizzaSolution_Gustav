using Microsoft.AspNetCore.Mvc;
using PizzaPlace.Controllers;
using PizzaPlace.Models;
using PizzaPlace.Models.Types;
using PizzaPlace.Services;

namespace PizzaPlace.Test.Controllers;

[TestClass]
public class OrderingControllerTests
{
    private static OrderingController GetController(Mock<IOrderingService> orderingService) =>
        new(orderingService.Object);

    [TestMethod]
    public async Task PlacePizzaOrder_ReturnsAcceptedWithReceipt()
    {
        // Arrange
        var order = new PizzaOrder([new PizzaAmount(PizzaRecipeType.StandardPizza, 2)]);
        var orderId = Guid.NewGuid();
        var receipt = new OrderReceiptDto(orderId, "Preparing", 20.0, 10, "NormalPizzaOven", DateTimeOffset.UtcNow);

        var orderingService = new Mock<IOrderingService>(MockBehavior.Strict);
        orderingService.Setup(x => x.PlaceOrderAsync(order))
            .ReturnsAsync(receipt);

        var controller = GetController(orderingService);

        // Act
        var actual = await controller.PlacePizzaOrder(order);

        // Assert
        Assert.IsInstanceOfType<AcceptedAtActionResult>(actual);
        var acceptedResult = actual as AcceptedAtActionResult;
        Assert.AreEqual(receipt, acceptedResult?.Value);
        orderingService.VerifyAll();
    }

    [TestMethod]
    public void GetOrderStatus_WhenFound_ReturnsOk()
    {
        // Arrange
        var orderId = Guid.NewGuid();
        var tracking = new OrderTrackingDto(orderId, "Ready", 20.0, 10, "NormalPizzaOven", DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, []);

        var orderingService = new Mock<IOrderingService>(MockBehavior.Strict);
        orderingService.Setup(x => x.GetOrderStatus(orderId))
            .Returns(tracking);

        var controller = GetController(orderingService);

        // Act
        var actual = controller.GetOrderStatus(orderId);

        // Assert
        Assert.IsInstanceOfType<OkObjectResult>(actual);
        var okResult = actual as OkObjectResult;
        Assert.AreEqual(tracking, okResult?.Value);
        orderingService.VerifyAll();
    }

    [TestMethod]
    public void GetOrderStatus_WhenNotFound_ReturnsNotFound()
    {
        // Arrange
        var orderId = Guid.NewGuid();

        var orderingService = new Mock<IOrderingService>(MockBehavior.Strict);
        orderingService.Setup(x => x.GetOrderStatus(orderId))
            .Returns((OrderTrackingDto?)null);

        var controller = GetController(orderingService);

        // Act
        var actual = controller.GetOrderStatus(orderId);

        // Assert
        Assert.IsInstanceOfType<NotFoundObjectResult>(actual);
        orderingService.VerifyAll();
    }
}
