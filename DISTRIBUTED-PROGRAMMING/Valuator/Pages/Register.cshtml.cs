using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Valuator.Services;

namespace Valuator.Pages;

public class RegisterModel : PageModel
{
    private readonly IUserStore _userStore;

    public RegisterModel(IUserStore userStore)
    {
        _userStore = userStore;
    }

    [BindProperty]
    [Required(ErrorMessage = "Укажите логин.")]
    public string Login { get; set; } = "";

    [BindProperty]
    [Required(ErrorMessage = "Укажите пароль.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [BindProperty]
    [Required(ErrorMessage = "Повторите пароль.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Пароли не совпадают.")]
    public string ConfirmPassword { get; set; } = "";

    public void OnGet()
    {
    }

    public IActionResult OnPost()
    {
        if (!ModelState.IsValid)
            return Page();

        if (!_userStore.Register(Login, Password, out var error))
        {
            ModelState.AddModelError(string.Empty, error ?? "Не удалось зарегистрироваться.");
            return Page();
        }

        return LocalRedirect("/login");
    }
}
