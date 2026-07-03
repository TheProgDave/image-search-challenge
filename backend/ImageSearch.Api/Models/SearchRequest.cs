using System.ComponentModel.DataAnnotations;

namespace ImageSearch.Api.Models;

public record SearchRequest(
    [Required(AllowEmptyStrings = false, ErrorMessage = "A search query is required.")]
    string Query);
