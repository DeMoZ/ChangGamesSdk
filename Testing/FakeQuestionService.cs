using System.Collections.Generic;
using UnityEngine;

namespace KruChaang.Games.Testing
{
    public class FakeQuestionService : IQuestionService
    {
        private readonly Dictionary<QuestionPreset, QuestionAvailability> _availability = new Dictionary<QuestionPreset, QuestionAvailability>();

        public FakeQuestionSession LastSession { get; private set; }

        public void SetAvailability(QuestionPreset preset, QuestionAvailability availability)
        {
            _availability[preset] = availability;
        }

        public QuestionAvailability GetAvailability(QuestionPreset preset)
        {
            return _availability.TryGetValue(preset, out var availability)
                ? availability
                : new QuestionAvailability(QuestionAvailabilityState.Available);
        }

        public IQuestionSession Open(QuestionPreset preset, RectTransform area)
        {
            if (!GetAvailability(preset).IsAvailable)
            {
                return null;
            }

            LastSession?.Close();
            LastSession = new FakeQuestionSession(preset, area);
            return LastSession;
        }

        public void AnswerNext(bool isCorrect) => LastSession?.AnswerNext(isCorrect);

        public void CloseFromTest() => LastSession?.CloseFromTest();
    }
}
