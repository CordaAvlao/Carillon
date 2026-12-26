using System;
using AlarmTray.MAUI.Helpers;
using AlarmTray.MAUI.Models;

namespace AlarmTray.MAUI.Services
{
    public interface IAlarmService
    {
        // Legacy support (optional, can be phased out)
        void ScheduleAlarm(DateTime time, SoundType soundType);
        void CancelAlarm();

        // New multi-alarm methods
        void ScheduleAlarm(AlarmModel alarm);
        void CancelAlarm(AlarmModel alarm);
    }
}
