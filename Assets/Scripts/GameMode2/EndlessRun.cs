using UnityEngine;

public static class EndlessRun
{
    private const string BestScoreKey =
        "GraveyardShift.Endless.BestScore.v1";

    public const int FailureLimit = 3;

    public static bool IsActive { get; private set; }
    public static int Score { get; private set; }
    public static int Successes { get; private set; }
    public static int Failures { get; private set; }
    public static int Streak { get; private set; }
    public static int LastPoints { get; private set; }

    public static bool HasEnded =>
        IsActive && Failures >= FailureLimit;

    public static int BestScore =>
        PlayerPrefs.GetInt(BestScoreKey, 0);

    public static int Difficulty =>
        Mathf.Min(3, 1 + Successes / 4);

    public static void Begin()
    {
        IsActive = true;
        Score = 0;
        Successes = 0;
        Failures = 0;
        Streak = 0;
        LastPoints = 0;
    }

    public static void Record(bool succeeded)
    {
        if (!IsActive || HasEnded)
            return;

        LastPoints = 0;

        if (succeeded)
        {
            Successes++;
            Streak++;

            LastPoints =
                100 + 10 * Mathf.Min(Streak - 1, 5);

            Score += LastPoints;

            if (Score > BestScore)
            {
                PlayerPrefs.SetInt(BestScoreKey, Score);
                PlayerPrefs.Save();
            }
        }
        else
        {
            Failures++;
            Streak = 0;
        }
    }

    public static void Leave()
    {
        IsActive = false;
    }
}