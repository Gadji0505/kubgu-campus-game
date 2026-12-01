using UnityEngine;

namespace KubGU.ThreeD {
    /// <summary>Four checks against the signed backup before a grade list can be published.</summary>
    internal sealed class CampusArchive {
        internal readonly struct Check {
            public readonly string Title, Evidence, Hint;
            public readonly string[] Records;
            public readonly int Correct;

            public Check(string title, string evidence, string hint, int correct, params string[] records) {
                Title = title;
                Evidence = evidence;
                Hint = hint;
                Correct = correct;
                Records = records;
            }
        }

        static readonly Check[] Checks = {
            new Check("Чей это список?",
                "Из сообщения Тани: пересдавали группа ИТ-21 и преподаватель, подписавший файл в 16:40.",
                "Нужны оба признака: ИТ-21 и подпись в 16:40.", 1,
                "ИТ-22   ·   подпись 16:40", "ИТ-21   ·   подпись 16:40", "ИТ-21   ·   подпись 15:55"),
            new Check("Какую версию вернуть?",
                "Выгрузили три версии. Рабочая версия должна быть подписана. Из подписанных выбирай самую свежую.",
                "Черновик 4 новее, но его подписи нет.", 2,
                "Версия 2   ·   подписана", "Версия 4   ·   черновик", "Версия 3   ·   подписана"),
            new Check("Совпадает ли контрольный код?",
                "На бумажной копии у преподавателя напечатан код K7F2. Восстанови файл с тем же кодом.",
                "Сравни код посимвольно. F2 и 2F — разные окончания.", 0,
                "Код K7F2   ·   5 работ", "Код K7F3   ·   5 работ", "Код K72F   ·   4 работы")
        };
        static readonly Check BackupSequence = new Check("В каком порядке восстановить запись?",
            "Сначала нужна подпись преподавателя. Сверка проходит до публикации, но после подписи.",
            "Подпись должна быть первой, а публикация последней.", 1,
            "Сверка  →  подпись  →  публикация", "Подпись  →  сверка  →  публикация", "Подпись  →  публикация  →  сверка");

        public const int Count = 4;
        public const float WrongPenalty = 5;
        public bool FromBackup { get; }
        public int Step { get; private set; }
        public int Errors { get; private set; }
        public bool Verified => Step == Count;
        public Check Current => FromBackup && Step == 1 ? BackupSequence :
            Step < Checks.Length ? Checks[Step] : controlDigit;
        int rejected;
        readonly int order;
        readonly Check controlDigit;

        public CampusArchive(bool fromBackup, int order) {
            FromBackup = fromBackup;
            this.order = Mathf.Abs(order % 3);
            int[] grades = {4,3+this.order,5,2+this.order,4};
            int sum = 0;
            foreach (int grade in grades) sum += grade;
            int digit = sum % 10;
            controlDigit = new Check("Контрольная цифра",
                "Оценки в резервной копии: "+string.Join(", ",grades)+". Сложи их и выбери последнюю цифру суммы.",
                "Сначала сложи все пять оценок. Например, у суммы 23 контрольная цифра 3.", 1,
                "Контрольная цифра   ·   "+((digit+1)%10),
                "Контрольная цифра   ·   "+digit,
                "Контрольная цифра   ·   "+((digit+2)%10));
        }

        int RecordIndex(int slot) => (slot + order + Step) % 3;
        public string Record(int slot) => Current.Records[RecordIndex(slot)];
        public bool Rejected(int slot) => (rejected & (1 << slot)) != 0;
        public int CorrectSlot => (Current.Correct - order - Step + 6) % 3;
        public AnswerOutcome Submit(int slot) {
            if (Verified || slot < 0 || slot >= 3 || Rejected(slot)) return AnswerOutcome.Ignored;
            if (slot == CorrectSlot) {
                Step++;
                rejected = 0;
                return AnswerOutcome.Correct;
            }
            rejected |= 1 << slot;
            Errors++;
            return AnswerOutcome.Incorrect;
        }
    }
}
