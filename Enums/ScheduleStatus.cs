namespace SmsScheduler.Enums;

public enum ScheduleStatus
{
    Pending = 0,    // Laukiama siuntimo laiko
    Sent = 1,       // Sėkmingai išsiųsta
    Failed = 2,     // Klaida siunčiant
    Cancelled = 3   // Atšaukta
}