using TP2.Models;
namespace TP2.ViewModels
{
    public class CustomerListItemViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string? Email { get; set; }
        public string MembershipName { get; set; } = "";
        public int DiscountPercent { get; set; }
    }
}
