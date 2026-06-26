using System.ComponentModel.DataAnnotations;

namespace ImageSearch.Api.Models;

/// <summary>
/// Body of a search request submitted by the front end.
/// </summary>
public record SearchRequest(
    [Required(AllowEmptyStrings = false, ErrorMessage = "A search query is required.")]
    string Query);
