namespace AppointmentSchedulingAssistant.Models
{
    public class AppointmentSlot
    {
        public string SlotId { get; set; } = "";
        public string ExamType { get; set; } = "";
        public string Location { get; set; } = "";
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
    }
}
