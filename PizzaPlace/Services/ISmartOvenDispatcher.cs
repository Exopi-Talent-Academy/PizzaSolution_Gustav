using PizzaPlace.Factories;
using PizzaPlace.Models;

namespace PizzaPlace.Services;

public interface ISmartOvenDispatcher
{
    (IPizzaOven Oven, int EstimatedMinutes, string OvenName) SelectBestOven(ComparableList<PizzaPrepareOrder> prepareOrders);
}
