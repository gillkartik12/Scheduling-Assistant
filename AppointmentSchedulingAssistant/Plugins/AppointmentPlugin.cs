using AppointmentSchedulingAssistant.Models;
using Microsoft.SemanticKernel;
using System.ComponentModel;

namespace AppointmentSchedulingAssistant.Plugins
{
    public class AppointmentPlugin
    {
        [KernelFunction]
        [Description("Search appointment slots for exams such as MRI, CT, X-Ray, Or Ultrasound")]
        public List<AppointmentSlot> SearchAvailableSlots(
            [Description("Exam type requested by user, for example MRI.")]
            string examType,
            [Description("Requested date range, for example next week.")]
            string dateRange
            )
        {
            return new List<AppointmentSlot> {
                new()
                {
                    SlotId = "MRI-001",
                    ExamType = examType,
                    Location = "Downtown Imaging Center",
                    StartTime = DateTime.Today.AddDays(8).AddHours(9),
                    EndTime = DateTime.Today.AddDays(8).AddHours(10)
                },
                new()
                {
                    SlotId = "MRI-002",
                    ExamType = examType,
                    Location = "North Clinic",
                    StartTime = DateTime.Today.AddDays(9).AddHours(14),
                    EndTime = DateTime.Today.AddDays(9).AddHours(15)
                }
            };
        }
        [KernelFunction]
        [Description("Hold a selected appointment slot temporarily.")]
        public string HoldAppointmentSlot(string slotId)
        {
            return $"Slot {slotId} is held for 10 minutes.";
        }
         [KernelFunction]
        [Description("Confirm a held appointment slot for a patient.")]
        public string ConfirmAppointment(string slotId, string patientName)
        {
            return $"Appointment {slotId} confirmed for {patientName}.";
        }
    }
}
