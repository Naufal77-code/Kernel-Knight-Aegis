using System;

namespace KernelKnight.Combat
{
    public interface IBossEncounter
    {
        string BossName { get; }
        float CurrentHealth { get; }
        float MaxHealth { get; }
        int CurrentPhase { get; }
        bool IsEncounterActive { get; }
        bool IsDefeated { get; }

        event Action<IBossEncounter> OnEncounterStarted;
        event Action<float, float> OnBossHealthChanged;
        event Action<int> OnBossPhaseChanged;
        event Action<IBossEncounter> OnBossDefeated;
    }
}
