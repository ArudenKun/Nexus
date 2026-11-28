using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Nexus.Books;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
namespace Nexus.Web.Pages.Books;
public class EditModalModel : NexusPageModel
{
    [HiddenInput]
    [BindProperty(SupportsGet = true)]
    public Guid Id { get; set; }
    [BindProperty]
    public CreateUpdateBookDto Book { get; set; }
    public List<SelectListItem> Authors { get; set; } = new();
    private readonly IBookAppService _bookAppService;

    public EditModalModel(IBookAppService bookAppService)
    {
        _bookAppService = bookAppService;
    }

    public async Task OnGetAsync()
    {
        await LoadAuthorsAsync();
        var bookDto = await _bookAppService.GetAsync(Id);
        Book = ObjectMapper.Map<BookDto, CreateUpdateBookDto>(bookDto);
    }

    public async Task<IActionResult> OnPostAsync()
    {
        await _bookAppService.UpdateAsync(Id, Book);
        return NoContent();
    }

    private async Task LoadAuthorsAsync()
    {
        var authors = await _bookAppService.GetAuthorLookupAsync();
        Authors = authors.Items.Select(author => new SelectListItem(author.Name, author.Id.ToString())).ToList();
    }
}
