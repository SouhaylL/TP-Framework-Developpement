namespace TP2.ViewModels;

public class RentalHistoryItemVm
{
    public int RentalId { get; set; }
    public int MovieId { get; set; }
    public string Title { get; set; } = "";
    public DateTime RentedAt { get; set; }
}