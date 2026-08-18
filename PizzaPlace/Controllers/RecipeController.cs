using Microsoft.AspNetCore.Mvc;
using PizzaPlace.Models;
using PizzaPlace.Models.Types;
using PizzaPlace.Repositories;

namespace PizzaPlace.Controllers;

[Route("api/recipe")]
public class RecipeController(IRecipeRepository recipeRepository) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> AddRecipe([FromBody] PizzaRecipeDto recipe)
    {
        var id = await recipeRepository.AddRecipe(recipe);
        return Ok(new { id });
    }

    [HttpGet("{recipeType}")]
    public async Task<IActionResult> GetRecipe(PizzaRecipeType recipeType)
    {
        var recipe = await recipeRepository.GetRecipe(recipeType);
        return Ok(recipe);
    }

    [HttpPut]
    public async Task<IActionResult> UpdateRecipe([FromBody] PizzaRecipeDto recipe)
    {
        await recipeRepository.UpdateRecipe(recipe);
        return Ok(recipe);
    }

    [HttpPost("standard")]
    public async Task<IActionResult> AddStandardRecipes()
    {
        await recipeRepository.AddStandardRecipes();
        return Ok("Standard recipes added.");
    }
}
