using AspCoreFirstApp.Models;

namespace AspCoreFirstApp.ViewModels;

// Groups two models so that a single view can display both (a view has only one @model).
public class MovieCustomerViewModel
{
    public Movie Movie { get; set; } = new();
    public List<Customer> Customers { get; set; } = new();
}
