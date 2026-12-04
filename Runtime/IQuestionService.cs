using UnityEngine;

namespace KruChaang.Games
{
    public interface IQuestionService
    {
        QuestionAvailability GetAvailability(QuestionPreset preset);
        IQuestionSession Open(QuestionPreset preset, RectTransform area);
    }
}
