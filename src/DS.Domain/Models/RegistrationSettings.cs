namespace DS.Domain.Models
{
    public class RegistrationSettings
    {
        public int Id { get; set; }
        public bool IsPreSignupOpen { get; set; }
        public bool IsSignupOpen { get; set; }
        public bool IsActivityWishRoundOpen { get; set; }
        public bool IsActivitySignupOpen { get; set; }
        public DateOnly? PreSignupOpensOn { get; set; }
        public DateOnly? PreSignupClosesOn { get; set; }
        public DateOnly? SignupOpensOn { get; set; }
        public DateOnly? SignupClosesOn { get; set; }
        public DateOnly? ActivityWishRoundOpensOn { get; set; }
        public DateOnly? ActivityWishRoundClosesOn { get; set; }
        public DateOnly? ActivitySignupOpensOn { get; set; }
        public DateOnly? ActivitySignupClosesOn { get; set; }
        public DateOnly? PaymentDueOn { get; set; }
    }
}
