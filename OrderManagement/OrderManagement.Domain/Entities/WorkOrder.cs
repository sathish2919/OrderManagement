using OrderManagement.Domain.Common;
using OrderManagement.Domain.Exceptions;

namespace OrderManagement.Domain.Entities
{

    public class WorkOrder : AggregateRoot
    {
        public string Title { get; private set; } = string.Empty;

        public string? Description { get; private set; }

        public WorkOrderStatus Status { get; private set; }

        public WorkOrderPriority Priority { get; private set; }

        public string? AssignedTo { get; private set; }

        public DateTime CreatedAt { get; private set; }

        public DateTime? UpdatedAt { get; private set; }

        public Guid? TechnicianId { get; private set; }

        private WorkOrder() { } // For EF Core materialization

        public static WorkOrder Create(string title, string? description, WorkOrderPriority priority)
        {
            if (string.IsNullOrWhiteSpace(title))
                throw new DomainException("Work order title is required.");

            if (!Enum.IsDefined(priority))
                throw new DomainException("Work order priority is invalid.");

            return new WorkOrder
            {
                Id = Guid.NewGuid(),
                Title = title.Trim(),
                Description = description?.Trim(),
                Status = WorkOrderStatus.Open,
                Priority = priority,
                CreatedAt = DateTime.UtcNow
            };
        }

        public void Update(string title, string? description, WorkOrderStatus status, WorkOrderPriority priority)
        {
            if (string.IsNullOrWhiteSpace(title))
                throw new DomainException("Work order title is required.");

            if (!Enum.IsDefined(priority))
                throw new DomainException("Work order priority is invalid.");

            ValidateStatusChange(status);

            Title = title.Trim();
            Description = description?.Trim();
            Priority = priority;
            Status = status;
            UpdatedAt = DateTime.UtcNow;
        }

        public void ChangeStatus(WorkOrderStatus status)
        {
            ValidateStatusChange(status);
            Status = status;
            UpdatedAt = DateTime.UtcNow;
        }

        private void ValidateStatusChange(WorkOrderStatus status)
        {
            if (!Enum.IsDefined(status))
                throw new DomainException("Work order status is invalid.");

            if (Status is WorkOrderStatus.Completed or WorkOrderStatus.Cancelled && status != Status)
                throw new DomainException($"Cannot change a work order that is already {Status.ToString().ToLowerInvariant()}.");

            if (status == WorkOrderStatus.InProgress && TechnicianId is null)
                throw new DomainException("A work order must have an assigned technician before it can be in progress.");

            if (status == WorkOrderStatus.Open && TechnicianId is not null)
                throw new DomainException("Unassign the technician before reopening a work order.");
        }

        public void UnassignTechnician()
        {
            if (Status is WorkOrderStatus.Completed or WorkOrderStatus.Cancelled)
                throw new DomainException("Cannot unassign a technician from a completed or cancelled work order.");

            TechnicianId = null;
            AssignedTo = null;
            if (Status == WorkOrderStatus.InProgress)
                Status = WorkOrderStatus.Open;

            UpdatedAt = DateTime.UtcNow;
        }

        public void AssignTechnician(Guid technicianId, string technicianName)
        {
            if (technicianId == Guid.Empty)
                throw new DomainException("A valid technician is required.");

            if (string.IsNullOrWhiteSpace(technicianName))
                throw new DomainException("Technician name is required.");

            if (Status is WorkOrderStatus.Completed or WorkOrderStatus.Cancelled)
                throw new DomainException("Cannot assign a technician to a completed or cancelled work order.");

            TechnicianId = technicianId;
            AssignedTo = technicianName.Trim();
            if (Status == WorkOrderStatus.Open)
                Status = WorkOrderStatus.InProgress;

            UpdatedAt = DateTime.UtcNow;
        }

    }

    public enum WorkOrderStatus
    {
        Open = 0,
        InProgress = 1,
        Completed = 2,
        Cancelled = 3
    }

    public enum WorkOrderPriority
    {
        Low = 0,
        Medium = 1,
        High = 2,
        Critical = 3
    }
}
