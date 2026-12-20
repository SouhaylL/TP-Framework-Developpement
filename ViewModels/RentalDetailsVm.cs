namespace TP2.ViewModels;

public class RentalDetailsVm
{
    public int RentalId { get; set; }
    public int MovieId { get; set; }
    public string Title { get; set; } = "";
    public DateTime RentedAt { get; set; }
    public string CustomerName { get; set; } = "";
    public string? CustomerEmail { get; set; }
}