using PizzaPlace.Services;

namespace PizzaPlace.Test.Services;

[TestClass]
public class MenuServiceTests
{
    private static MenuService GetService() => new();

    [TestMethod]
    public void GetMenu_DuringLunchHours_ReturnsLunchMenu()
    {
        // Arrange
        var lunchTime = new DateTimeOffset(2026, 8, 18, 12, 0, 0, TimeSpan.Zero); // 12:00 UTC
        var service = GetService();

        // Act
        var actual = service.GetMenu(lunchTime);

        // Assert
        Assert.AreEqual("Lunch Menu", actual.Title);
        Assert.AreEqual(12, actual.Items.Count);
    }

    [TestMethod]
    public void GetMenu_OutsideLunchHours_ReturnsStandardMenu()
    {
        // Arrange
        var dinnerTime = new DateTimeOffset(2026, 8, 18, 18, 0, 0, TimeSpan.Zero); // 18:00 UTC
        var service = GetService();

        // Act
        var actual = service.GetMenu(dinnerTime);

        // Assert
        Assert.AreEqual("Standard Menu", actual.Title);
        Assert.AreEqual(12, actual.Items.Count);
    }

    [TestMethod]
    public void GetMenu_MenusDifferInPricingAndTitle()
    {
        // Arrange
        var lunchTime = new DateTimeOffset(2026, 8, 18, 12, 0, 0, TimeSpan.Zero);
        var dinnerTime = new DateTimeOffset(2026, 8, 18, 18, 0, 0, TimeSpan.Zero);
        var service = GetService();

        // Act
        var lunchMenu = service.GetMenu(lunchTime);
        var standardMenu = service.GetMenu(dinnerTime);

        // Assert
        Assert.AreNotEqual(lunchMenu.Title, standardMenu.Title);
        Assert.AreNotEqual(lunchMenu, standardMenu);

        // Verify lunch prices are discounted compared to standard prices
        for (var i = 0; i < 12; i++)
        {
            Assert.IsTrue(lunchMenu.Items[i].Price < standardMenu.Items[i].Price,
                $"Expected lunch price for {lunchMenu.Items[i].PizzaType} to be less than standard price.");
        }
    }

    [TestMethod]
    [DataRow(10, 49, 59, "Standard Menu")] // 10:49:59 UTC -> Before 10-min early buffer
    [DataRow(10, 50, 0, "Lunch Menu")]     // 10:50:00 UTC -> 10-min early lunch buffer begins
    [DataRow(11, 0, 0, "Lunch Menu")]      // 11:00:00 UTC -> Core lunch begins
    [DataRow(12, 30, 0, "Lunch Menu")]     // 12:30:00 UTC -> Mid-lunch
    [DataRow(13, 59, 59, "Lunch Menu")]    // 13:59:59 UTC -> Core lunch end
    [DataRow(14, 0, 0, "Lunch Menu")]      // 14:00:00 UTC -> In 10-min late grace buffer
    [DataRow(14, 9, 59, "Lunch Menu")]     // 14:09:59 UTC -> End of late grace buffer
    [DataRow(14, 10, 0, "Standard Menu")]  // 14:10:00 UTC -> Standard menu resumes
    [DataRow(20, 0, 0, "Standard Menu")]   // 20:00:00 UTC -> Evening dinner
    public void GetMenu_TimeBoundaries_ReturnsExpectedMenu(int hour, int minute, int second, string expectedTitle)
    {
        // Arrange
        var time = new DateTimeOffset(2026, 8, 18, hour, minute, second, TimeSpan.Zero);
        var service = GetService();

        // Act
        var actual = service.GetMenu(time);

        // Assert
        Assert.AreEqual(expectedTitle, actual.Title);
    }

    [TestMethod]
    public async Task GetFullMenuAsync_ReturnsCombosWith15PercentDiscount()
    {
        // Arrange
        var service = GetService();
        var time = new DateTimeOffset(2026, 8, 18, 18, 0, 0, TimeSpan.Zero);

        // Act
        var fullMenu = await service.GetFullMenuAsync(time);

        // Assert
        Assert.IsNotNull(fullMenu);
        Assert.IsTrue(fullMenu.Combos.Count >= 4);
        Assert.AreEqual(12, fullMenu.Pizzas.Count);
        Assert.IsTrue(fullMenu.Drinks.Count >= 5);
        Assert.IsTrue(fullMenu.Sides.Count >= 4);

        foreach (var combo in fullMenu.Combos)
        {
            Assert.AreEqual(15, combo.DiscountPercent);
            Assert.IsTrue(combo.ComboPrice < combo.OriginalPrice);
            var expectedPrice = Math.Round(combo.OriginalPrice * 0.85, 2);
            Assert.AreEqual(expectedPrice, combo.ComboPrice, 0.05);
        }
    }
}
