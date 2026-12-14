using OrderManagement.Domain.Common;
using OrderManagement.Domain.Exceptions;
using OrderManagement.Domain.ValueObjects;

namespace OrderManagement.Domain.Entities
{
    public class Technician : AggregateRoot
    {
        public string FullName { get; private set; } = string.Empty;
        public EmailAddress Email { get; private set; } = null!;
        public string? Specialty { get; private set; }
        public TechnicianStatus Status { get; private set; }
        public DateTime CreatedAt { get; private set; }
        public DateTime? UpdatedAt { get; private set; }

        private Technician() { } // For EF Core materialization

        public static Technician Create(string fullName, string email, string? specialty)
        {
            if (string.IsNullOrWhiteSpace(fullName))
                throw new DomainException("Technician full name is required.");

            if (string.IsNullOrWhiteSpace(email))
                throw new DomainException("Technician email is required.");

            return new Technician
            {
                Id = Guid.NewGuid(),
                FullName = fullName.Trim(),
                Email = EmailAddress.Create(email),
                Specialty = specialty?.Trim(),
                Status = TechnicianStatus.Available,
                CreatedAt = DateTime.UtcNow
            };
        }

        public void UpdateDetails(string fullName, string email, string? specialty)
        {
            if (string.IsNullOrWhiteSpace(fullName))
                throw new DomainException("Technician full name is required.");

            var emailAddress = EmailAddress.Create(email);

            FullName = fullName.Trim();
            Email = emailAddress;
            Specialty = specialty?.Trim();
            UpdatedAt = DateTime.UtcNow;
        }

        public void Update(string fullName, string email, string? specialty, TechnicianStatus status)
        {
            if (string.IsNullOrWhiteSpace(fullName))
                throw new DomainException("Technician full name is required.");

            var emailAddress = EmailAddress.Create(email);
            ValidateStatus(status);

            FullName = fullName.Trim();
            Email = emailAddress;
            Specialty = specialty?.Trim();
            ChangeStatus(status);
        }

        public void ChangeStatus(TechnicianStatus status)
        {
            ValidateStatus(status);
            Status = status;
            UpdatedAt = DateTime.UtcNow;
        }

        private void ValidateStatus(TechnicianStatus status)
        {
            if (!Enum.IsDefined(status))
                throw new DomainException("Technician status is invalid.");

            if (Status == TechnicianStatus.Inactive && status == TechnicianStatus.Busy)
                throw new DomainException("Inactive technicians cannot be marked busy.");
        }

        public void MarkBusy()
        {
            if (Status == TechnicianStatus.Inactive)
                throw new DomainException("Inactive technicians cannot be marked busy.");

            Status = TechnicianStatus.Busy;
            UpdatedAt = DateTime.UtcNow;
        }

        public void MarkAvailable()
        {
            if (Status == TechnicianStatus.Inactive)
                throw new DomainException("Inactive technicians must be reactivated before becoming available.");

            Status = TechnicianStatus.Available;
            UpdatedAt = DateTime.UtcNow;
        }

        public void Deactivate()
        {
            Status = TechnicianStatus.Inactive;
            UpdatedAt = DateTime.UtcNow;
        }

        public void Activate()
        {
            Status = TechnicianStatus.Available;
            UpdatedAt = DateTime.UtcNow;
        }
    }

    public enum TechnicianStatus
    {
        Available = 0,
        Busy = 1,
        Inactive = 2
    }
}
