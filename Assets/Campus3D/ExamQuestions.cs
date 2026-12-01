namespace KubGU.ThreeD {
    public sealed class ExamQuestion {
        public readonly string Prompt, Hint;
        public readonly string[] Answers;
        public readonly int Correct;

        public ExamQuestion(string prompt, string hint, int correct, params string[] answers) {
            Prompt = prompt;
            Hint = hint;
            Correct = correct;
            Answers = answers;
        }
    }

}
