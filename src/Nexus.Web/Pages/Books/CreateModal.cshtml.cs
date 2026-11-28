using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Nexus.Books;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
namespace Nexus.Web.Pages.Books
{
    public class CreateModalModel : NexusPageModel
    {
    [BindProperty]
    public CreateUpdateBookDto Book { get; set; }
    public List<SelectListItem> Authors { get; set; } = new();
    private readonly IBookAppService _bookAppService;

    public CreateModalModel(IBookAppService bookAppService)
    {
        _bookAppService = bookAppService;
    }

    public async Task OnGetAsync()
    {
        await LoadAuthorsAsync();
        Book = new CreateUpdateBookDto
        {
            AuthorId = Authors.FirstOrDefault()?.Value is { } authorId ? Guid.Parse(authorId) : Guid.Empty
        };
    }

    public async Task<IActionResult> OnPostAsync()
    {
        await _bookAppService.CreateAsync(Book);
        return NoContent();
    }

    private async Task LoadAuthorsAsync()
    {
        var authors = await _bookAppService.GetAuthorLookupAsync();
        Authors = authors.Items.Select(author => new SelectListItem(author.Name, author.Id.ToString())).ToList();
    }
    }
}
