namespace BackendApi.DTOs
{
    public class CreateRegistrationRecordDto
    {
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Identifier { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string? Department { get; set; }
        public string? Program { get; set; }
        public int? Year { get; set; }
    }
}