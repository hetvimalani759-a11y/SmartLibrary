using SmartLibrary.Models;

namespace SmartLibrary.Models
{
    public class MembershipPaymentViewModel
    {
        public int MembershipId { get; set; }

        public decimal Amount { get; set; }

        public string KeyId { get; set; } = string.Empty;

        public string RazorpayOrderId { get; set; } = string.Empty;

        public string Currency { get; set; } = "INR";

        public string Name { get; set; } = "SmartLibrary";

        public string Description { get; set; } = "Annual Library Membership";
    }

}