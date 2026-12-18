namespace PrintCostCalculator3d.Models
{
    public class Customer
    {
        public string CustomerId { get; set; } = string.Empty;
        public string Firstname { get; set; } = string.Empty;
        public string Lastname { get; set; } = string.Empty;

        public Customer() { }

        public Customer(string CustomerId, string Firstname, string Lastname)
        {
            this.CustomerId = CustomerId;
            this.Firstname = Firstname;
            this.Lastname = Lastname;
        }
    }
}
