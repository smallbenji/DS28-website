namespace DS.Domain.DTOs
{
    public class RegistrationDatesDto
    {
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
