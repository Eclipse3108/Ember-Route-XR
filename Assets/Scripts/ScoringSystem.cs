using System;
using UnityEngine;

// Only active in Self-Guided (Realistic) mode.
// Scoring: alarm pulled (25pts) + called 102 (25pts) + time (50/30/0pts) = 0-100
public class ScoringSystem : MonoBehaviour
{
    public static event Action<int, string> ScoreReady;

    private bool alarmPulled = false;
    private bool calledEmergency = false;

    void Start()
    {
        if (GameSettings.ShowHints || GameSettings.ExtinguisherPractice) return;

        AlarmStatus.alarmPulled += OnAlarmPulled;
        PhoneInteraction.calledEmergency += OnCalledEmergency;
        SimulationStatus.GameWon += OnGameWon;
    }

    void OnAlarmPulled() => alarmPulled = true;
    void OnCalledEmergency() => calledEmergency = true;

    void OnGameWon(object sender, float time)
    {
        int score = 0;
        if (alarmPulled) score += 25;
        if (calledEmergency) score += 25;

        int timePoints;
        string timeGrade;
        int minutes = (int)(time / 60);
        int seconds = (int)(time % 60);
        string timeStr = minutes + ":" + seconds.ToString("D2");

        if (time < 90f)       { timePoints = 50; timeGrade = "Very Good"; }
        else if (time < 150f) { timePoints = 30; timeGrade = "OK"; }
        else                  { timePoints = 0;  timeGrade = "Needs Improvement"; }

        score += timePoints;

        string overallGrade;
        if (score >= 75)      overallGrade = "Very Good!";
        else if (score >= 50) overallGrade = "OK";
        else                  overallGrade = "Needs Improvement";

        string details =
            "Score: " + score + "/100 - " + overallGrade + "\n\n" +
            "Alarm pulled: "  + (alarmPulled     ? "Yes +25" : "No  +0") + "\n" +
            "Called 102:  "   + (calledEmergency ? "Yes +25" : "No  +0") + "\n" +
            "Time: " + timeStr + " - " + timeGrade + " +" + timePoints;

        ScoreReady?.Invoke(score, details);
    }

    void OnDestroy()
    {
        AlarmStatus.alarmPulled -= OnAlarmPulled;
        PhoneInteraction.calledEmergency -= OnCalledEmergency;
        SimulationStatus.GameWon -= OnGameWon;
    }
}
