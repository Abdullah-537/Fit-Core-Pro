// Models/ViewModels/TrainerDashboardViewModel.cs
using GYM_ABD.Models;

namespace GYM_ABD.Models.ViewModels
{
    public class TrainerDashboardViewModel
    {
        public Trainer TrainerInfo { get; set; }
        public int AssignedMembersCount { get; set; }
        public int TodayClassesCount { get; set; }
        public int TotalSessions { get; set; }
        public List<Class> TodayClasses { get; set; }
        public List<Member> AssignedMembers { get; set; }
        public List<Class> UpcomingClasses { get; set; }
        public Dictionary<string, int> WeeklySchedule { get; set; }
    }
}