namespace ImageSearch.Api.Services;

public interface IImageSearchDispatcher
{
    Guid Dispatch(string query, string connectionId);
}
